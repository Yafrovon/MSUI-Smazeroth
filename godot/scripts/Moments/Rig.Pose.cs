using Godot;
namespace Legends;

/// <summary>
/// One posture of a body, free of the client's clips. Places are (right, up, ahead) from the ground between the feet, and 1 is the height of the body, so that an orc and a gnome read the same lines.
/// Turns are in degrees: (forward, right, sideways to the right).
/// </summary>
public struct Stance
{
    public Vector3 Hips, Tilt, Back, Head, R, L, ElbowR, ElbowL, Along, FootR, FootL, Go, Spin, Toes; public float Grip;
    public static Stance Rest => new() { R = new(.20f, .47f, .08f), L = new(-.20f, .47f, .08f), ElbowR = new(.6f, -.4f, -.6f), ElbowL = new(-.6f, -.4f, -.6f), Along = new(.1f, .5f, .8f), FootR = new(.09f, 0, -.02f), FootL = new(-.09f, 0, .02f) };
    static readonly Vector3 chest = new(0, .8f, 0);
    /// <summary>Hands travel in arcs around the shoulders and not in straight lines through the body.</summary>
    static Vector3 Arc(Vector3 a, Vector3 b, float k) { a -= chest; b -= chest; float la = a.Length(), lb = b.Length(); if (la < .02f || lb < .02f) return chest + a.Lerp(b, k); return chest + Way(a / la, b / lb, k) * Mathf.Lerp(la, lb, k); }
    static Vector3 Way(Vector3 a, Vector3 b, float k) { if (a.LengthSquared() < .0001f || b.LengthSquared() < .0001f) return a.Lerp(b, k); a = a.Normalized(); b = b.Normalized(); float d = a.Dot(b); if (d > .9995f) return a.Lerp(b, k).Normalized(); if (d < -.995f) b = (b + new Vector3(.05f, .12f, .05f)).Normalized(); return a.Slerp(b, k).Normalized(); }
    public static Stance Between(in Stance a, in Stance b, float k) => new() { Hips = a.Hips.Lerp(b.Hips, k), Tilt = a.Tilt.Lerp(b.Tilt, k), Back = a.Back.Lerp(b.Back, k), Head = a.Head.Lerp(b.Head, k), R = Arc(a.R, b.R, k), L = Arc(a.L, b.L, k), ElbowR = a.ElbowR.Lerp(b.ElbowR, k), ElbowL = a.ElbowL.Lerp(b.ElbowL, k), Along = Way(a.Along, b.Along, k), FootR = a.FootR.Lerp(b.FootR, k), FootL = a.FootL.Lerp(b.FootL, k), Go = a.Go.Lerp(b.Go, k), Spin = a.Spin.Lerp(b.Spin, k), Toes = a.Toes.Lerp(b.Toes, k), Grip = a.Grip > 0 && b.Grip > 0 ? Mathf.Lerp(a.Grip, b.Grip, k) : k < .5f ? a.Grip : b.Grip };
    /// <summary>Reads what changes from one line: a letter, then its numbers. H hips, T tilt of the hips, B back, N head, R and L hands, E and F their elbows, W weapon, G how far below the right hand the left one holds it, r and l feet, t toes, J where the whole body goes in yards, S how it turns.</summary>
    public Stance With(string line)
    {
        var s = this; var w = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); for (int i = 0; i < w.Length;) { string key = w[i++]; float F() => float.Parse(w[i++], System.Globalization.CultureInfo.InvariantCulture); if (key == "G") { s.Grip = F(); continue; } var v = new Vector3(F(), F(), F()); switch (key) { case "H": s.Hips = v; break; case "T": s.Tilt = v; break; case "B": s.Back = v; break; case "N": s.Head = v; break; case "R": s.R = v; break; case "L": s.L = v; break; case "E": s.ElbowR = v; break; case "F": s.ElbowL = v; break; case "W": s.Along = v; break; case "r": s.FootR = v; break; case "l": s.FootL = v; break; case "t": s.Toes = v; break; case "J": s.Go = v; break; case "S": s.Spin = v; break; default: throw new FormatException($"'{key}' in '{line}'"); } }
        return s;
    }
}

public sealed partial class Rig
{
    Poser? poser;
    /// <summary>Puts the body into a posture. `weight` 0 leaves it to its clips.</summary>
    public void Posed(in Stance s, float weight) { if (poser is null) bones.AddChild(poser = new Poser(this)); poser.S = s; poser.Weight = weight; poser.Active = weight > .001f; }
    sealed partial class Poser(Rig rig) : SkeletonModifier3D
    {
        public Stance S; public float Weight; bool read; float tall; int root, head, clavR, clavL, shieldless; int[] spine = [], armR = [], armL = [], legR = [], legL = [], all = []; float ankle; Quaternion[] was = [];
        static Vector3 V(Vector3 v) => new(v.Z, v.Y, v.X);
        /// <summary>(forward, right, sideways) in the skeleton's own axes: it looks along x, its right is z.</summary>
        static Quaternion Q(Vector3 d) => (new Basis(Vector3.Up, -Mathf.DegToRad(d.Y)) * new Basis(Vector3.Back, -Mathf.DegToRad(d.X)) * new Basis(Vector3.Right, Mathf.DegToRad(d.Z))).GetRotationQuaternion();
        static void Turn(Skeleton3D s, int bone, Quaternion by) { var made = new Basis(by) * s.GetBoneGlobalPose(bone).Basis.Orthonormalized(); Face(s, bone, made); }
        static void Face(Skeleton3D s, int bone, Basis made) { int up = s.GetBoneParent(bone); var above = up < 0 ? Basis.Identity : s.GetBoneGlobalPose(up).Basis.Orthonormalized(); s.SetBonePoseRotation(bone, (above.Inverse() * made).Orthonormalized().GetRotationQuaternion()); }
        static Quaternion Between(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); float d = a.Dot(b); if (d > .99999f) return Quaternion.Identity; if (d < -.9999f) { var side = Math.Abs(a.Y) < .9f ? a.Cross(Vector3.Up) : a.Cross(Vector3.Right); return new Quaternion(side.Normalized(), Mathf.Pi); } return new Quaternion(a, b); }
        static void Limb(Skeleton3D s, int[] limb, Vector3 to, Vector3 pole)
        {
            Vector3 At(int i) => s.GetBoneGlobalPose(limb[i]).Origin; Vector3 a = At(0), b = At(1), c = At(2); float one = a.DistanceTo(b), two = b.DistanceTo(c); var d = to - a; float far = Math.Clamp(d.Length(), Math.Abs(one - two) + .03f, (one + two) * .992f); d = d.Normalized(); pole = pole - d * pole.Dot(d); if (pole.LengthSquared() < .0001f) pole = d.Cross(Vector3.Right); pole = pole.Normalized(); float cos = Math.Clamp((one * one + far * far - two * two) / (2 * one * far), -1, 1);
            var elbow = a + d * cos * one + pole * Mathf.Sqrt(1 - cos * cos) * one; Turn(s, limb[0], Between(b - a, elbow - a)); b = At(1); c = At(2); Turn(s, limb[1], Between(c - b, a + d * far - b));
        }
        void Read(Skeleton3D s)
        {
            read = true; Vector3 At(int i) => s.GetBoneGlobalRest(i).Origin; head = rig.Find(6); tall = At(head).Y * 1.10f; // Some bodies (the blood elves) have no bone marked as upper arm. What is marked as their shoulder is the upper arm, and the collarbone above it has no mark at all.
            int upR = rig.Find(1), upL = rig.Find(0); clavR = rig.Find(3); clavL = rig.Find(2); if (upR < 0 && clavR >= 0) { upR = clavR; clavR = s.GetBoneParent(clavR); } if (upL < 0 && clavL >= 0) { upL = clavL; clavL = s.GetBoneParent(clavL); } root = s.GetBoneParent(rig.Find(4)); if (root < 0) root = rig.Find(4);
            var up = new List<int>(); for (int b = clavR >= 0 ? s.GetBoneParent(clavR) : s.GetBoneParent(head); b >= 0 && b != root; b = s.GetBoneParent(b)) up.Add(b); up.Reverse(); spine = [.. up];
            int[] Three(int top, int end) { var way = new List<int>(); for (int b = end; b >= 0; b = s.GetBoneParent(b)) { way.Add(b); if (b == top) break; } way.Reverse(); float all_ = At(top).DistanceTo(At(end)); int mid = way.Skip(1).SkipLast(1).OrderBy(i => Math.Abs(At(top).DistanceTo(At(i)) - all_ * .5f)).DefaultIfEmpty(end).First(); return [top, mid, end]; }
            int Holder(int socket) { for (Node? n = rig.Socket(socket); n is not null; n = n.GetParent()) if (n is BoneAttachment3D b) return s.FindBone(b.BoneName); return -1; } int hr = Holder(1), hl = Holder(2), ur = upR, ul = upL; if (hr >= 0 && ur >= 0) armR = Three(ur, hr); if (hl >= 0 && ul >= 0) armL = Three(ul, hl);
            var plan = rig.tuck.Plan(s); var thighs = plan.Where(p => p.Item2 < -1).Select(p => p.Item1).ToArray(); foreach (int t in thighs)
            {
                // The ankle is the last joint of the leg that still stands clear of the ground; toes lie lower and further ahead.
                bool Under(int b) { for (; b >= 0; b = s.GetBoneParent(b)) if (b == t) return true; return false; } var below = Enumerable.Range(0, s.GetBoneCount()).Where(b => b != t && Under(b)).ToArray(); int foot = below.Where(b => At(b).Y < tall * .13f && At(b).Y > tall * .025f).OrderBy(b => { int n = 0; for (int x = b; x != t; x = s.GetBoneParent(x)) n++; return n; }).ThenByDescending(b => At(b).Y).DefaultIfEmpty(-1).First(); if (foot < 0) foot = below.OrderBy(b => At(b).Y).DefaultIfEmpty(-1).First(); if (foot < 0) continue; var leg = Three(t, foot); if (At(t).Z > 0) legR = leg; else legL = leg; ankle = At(foot).Y;
            }
            all = [.. new[] { root, head, clavR, clavL }.Concat(spine).Concat(armR).Concat(armL).Concat(legR).Concat(legL).Where(b => b >= 0).Distinct()]; was = new Quaternion[all.Length]; if (armR.Length == 0 || armL.Length == 0 || legR.Length == 0 || legL.Length == 0 || spine.Length == 0) GD.PushError($"[pose] a body without arms, legs or back: postures do not reach it (arms {armR.Length} {armL.Length}, legs {legR.Length} {legL.Length}, back {spine.Length})"); if (Main.Has("--bones")) GD.Print($"[pose] tall {tall:0.00}, spine {spine.Length}, arms {string.Join('/', armR)} {string.Join('/', armL)}, legs {string.Join('/', legR)} {string.Join('/', legL)}, ankle {ankle:0.00}");
        }
        public override void _ProcessModificationWithDelta(double delta)
        {
            var s = rig.bones; if (!read) Read(s); if (Weight <= .001f) return; for (int i = 0; i < all.Length; i++) { was[i] = s.GetBonePoseRotation(all[i]); s.SetBonePoseRotation(all[i], s.GetBoneRest(all[i]).Basis.GetRotationQuaternion()); }
            var stood = s.GetBonePosePosition(root); var rest = s.GetBoneRest(root).Origin; int over = s.GetBoneParent(root); var frame = over < 0 ? Basis.Identity : s.GetBoneGlobalPose(over).Basis; s.SetBonePosePosition(root, stood.Lerp(rest + frame.Inverse() * (V(S.Hips) * tall), Weight));
            var tilt = Q(S.Tilt); Turn(s, root, tilt); if (spine.Length > 0) { var part = tilt * Quaternion.Identity.Slerp(Q(S.Back), 1f / spine.Length) * tilt.Inverse(); foreach (int b in spine) Turn(s, b, part); }
            var chest = tilt * Q(S.Back); if (head >= 0) Face(s, head, new Basis(Quaternion.Identity.Slerp(chest, .35f) * Q(S.Head)) * s.GetBoneGlobalRest(head).Basis.Orthonormalized());
            void Clavicle(int bone, int[] arm, Vector3 hand, float side) { if (bone < 0 || arm.Length < 3) return; var from = s.GetBoneGlobalPose(arm[0]).Origin; var d = (V(hand) * tall - from) / tall; float lift = Math.Clamp(d.Y * 1.6f, 0, .5f), ahead = Math.Clamp(d.X * .7f, -.25f, .3f); Turn(s, bone, new Quaternion(chest * Vector3.Right, -lift * side) * new Quaternion(chest * Vector3.Up, -ahead * -side)); }
            Clavicle(clavR, armR, S.R, 1); Clavicle(clavL, armL, S.L, -1);
            if (armR.Length == 3) { Limb(s, armR, V(S.R) * tall, V(S.ElbowR)); if (rig.reach.Shaft.Length() > .05f && S.Along.LengthSquared() > .01f) { var now = s.GetBoneGlobalPose(armR[2]).Basis.Orthonormalized() * rig.reach.Shaft.Normalized(); Turn(s, armR[2], Between(now, V(S.Along))); } }
            if (armL.Length == 3) { var to = V(S.L) * tall; if (S.Grip > 0 && armR.Length == 3) to = s.GetBoneGlobalPose(armR[2]).Origin - V(S.Along).Normalized() * S.Grip * tall; Limb(s, armL, to, V(S.ElbowL)); }
            void Leg(int[] leg, Vector3 foot, float toe, float side) { if (leg.Length < 3) return; float up = Mathf.Sin(Mathf.DegToRad(Math.Clamp(toe, 0, 80))) * .11f; Limb(s, leg, (V(foot) + new Vector3(0, up, 0)) * tall + Vector3.Up * ankle, tilt * new Vector3(1, .15f, side * .28f)); Face(s, leg[2], new Basis(Q(new(toe, S.Tilt.Y * .6f + side * 9, 0))) * s.GetBoneGlobalRest(leg[2]).Basis.Orthonormalized()); }
            Leg(legR, S.FootR, S.Toes.X, 1); Leg(legL, S.FootL, S.Toes.Y, -1); if (Weight < .999f) for (int i = 0; i < all.Length; i++) { var a = was[i].LengthSquared() > .0001f ? was[i].Normalized() : Quaternion.Identity; s.SetBonePoseRotation(all[i], a.Slerp(s.GetBonePoseRotation(all[i]).Normalized(), Weight)); }
        }
    }
}
