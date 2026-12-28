using System.Numerics;

namespace Arpg.Core;

// One index per streamed tile. Match both triangles of the rendered liquid
// mesh, including sloping river quads and rotated building pools.
public sealed class WaterSurface
{
    private readonly Dictionary<(int,int),List<(Vector3 A,Vector3 B,Vector3 C)>> _cells=[];
    private static int Cell(float n)=>(int)MathF.Floor(n/8);

    public void Add(int kind,float[] vertices)
    {
        if(kind is not (0 or 1))return; // lava and slime are not water
        if(vertices.Length%12!=0)throw new InvalidDataException("Incomplete water quad.");
        Vector3 Point(int i)=>new(vertices[i],vertices[i+1],vertices[i+2]);
        for(int i=0;i<vertices.Length;i+=12)
        {
            Triangle(Point(i),Point(i+3),Point(i+6));
            Triangle(Point(i),Point(i+6),Point(i+9));
        }
    }

    private void Triangle(Vector3 a,Vector3 b,Vector3 c)
    {
        var low=Vector3.Min(a,Vector3.Min(b,c));
        var high=Vector3.Max(a,Vector3.Max(b,c));
        for(int x=Cell(low.X);x<=Cell(high.X);x++)
        for(int z=Cell(low.Z);z<=Cell(high.Z);z++)
        {
            if(!_cells.TryGetValue((x,z),out var bucket))_cells[(x,z)]=bucket=[];
            bucket.Add((a,b,c));
        }
    }

    public float? Level(float x,float z,float feet,bool aboveOnly=false)
    {
        if(!_cells.TryGetValue((Cell(x),Cell(z)),out var bucket))return null;
        float? best=null;
        foreach(var (a,b,c) in bucket)
        {
            var u=b-a;
            var v=c-a;
            float det=u.X*v.Z-u.Z*v.X;
            if(Math.Abs(det)<.00001f)continue;
            float r=((x-a.X)*v.Z-(z-a.Z)*v.X)/det;
            float s=((z-a.Z)*u.X-(x-a.X)*u.Z)/det;
            if(r<-.00001f||s<-.00001f||r+s>1.00001f)continue;
            float y=a.Y+u.Y*r+v.Y*s;
            // A lake above a tunnel or below a bridge cannot support the actor.
            // Loot can start on the bed. Its caller checks the whole
            // ascent for solid obstacles before accepting this surface.
            if(aboveOnly?y<=feet:y<feet-1||y>feet+2.5f)continue;
            if(best is null||Math.Abs(y-feet)<Math.Abs(best.Value-feet))best=y;
        }
        return best;
    }
}
