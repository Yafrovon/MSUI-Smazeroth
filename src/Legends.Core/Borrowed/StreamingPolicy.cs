namespace Arpg.Core;
/// <summary>Near-first residency with a lead band and a wider exit band to prevent seam churn.</summary>
public static class StreamingPolicy
{
    public const float Lead=160,Retain=220;
    public static (int Col,int Row)[] Wanted(int col,int row,float x,float z,float size,int radius,float lead=Lead)
    {
        if(!float.IsFinite(x)||!float.IsFinite(z)||size<=0||!float.IsFinite(size)||radius<0)throw new ArgumentOutOfRangeException(nameof(size));
        int minC=col-radius,maxC=col+radius,minR=row-radius,maxR=row+radius;
        if(radius==0){if(x<lead)minC--;if(x>size-lead)maxC++;if(z<lead)minR--;if(z>size-lead)maxR++;}
        var wanted=new List<(int Col,int Row)>();for(int r=minR;r<=maxR;r++)for(int c=minC;c<=maxC;c++)wanted.Add((c,r));
        return wanted.OrderBy(t=>Math.Abs(t.Col-col)+Math.Abs(t.Row-row)).ToArray();
    }
    public static (int Col,int Row)[] Visible(float worldX,float worldZ,float size,float distance)
    {
        if(!float.IsFinite(worldX)||!float.IsFinite(worldZ)||!float.IsFinite(size)||size<=0||!float.IsFinite(distance)||distance<0)throw new ArgumentOutOfRangeException(nameof(distance));
        var tiles=new List<(int Col,int Row)>();
        for(int row=(int)MathF.Floor((worldZ-distance)/size);row<=(int)MathF.Floor((worldZ+distance)/size);row++)
        for(int col=(int)MathF.Floor((worldX-distance)/size);col<=(int)MathF.Floor((worldX+distance)/size);col++){
            float dx=MathF.Max(MathF.Max(col*size-worldX,worldX-(col+1)*size),0),dz=MathF.Max(MathF.Max(row*size-worldZ,worldZ-(row+1)*size),0);
            if(dx*dx+dz*dz<=distance*distance)tiles.Add((col,row));
        }
        return tiles.OrderBy(t=>Math.Abs(t.Col-(int)MathF.Floor(worldX/size))+Math.Abs(t.Row-(int)MathF.Floor(worldZ/size))).ToArray();
    }
    public static bool Retire(int col,int row,float x,float z,float size) => x<col*size-Retain||x>(col+1)*size+Retain||z<row*size-Retain||z>(row+1)*size+Retain;
}
