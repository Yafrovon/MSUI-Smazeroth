using Godot;
namespace Legends;

/// <summary>
/// The smash that the client does not have: the weapon goes up over the head, stays there while light gathers in it, and comes down on the ground while the body drops on one knee.
/// The arms are worked out bone by bone, so that every people can do it with every weapon. Only the knees are the client's own.
/// </summary>
public sealed partial class Rig
{
    Reach reach = null!; float smash = -1, smashLead, smashLong, smashFade; bool knelt; const float Fall = .12f; public bool Smashing => smash >= 0;
    /// <summary>What is in the right hand, from the grip to the tip, as the hand's own bone sees it. `both`: the left hand holds it, too.</summary>
    public void Holds(Vector3 low, Vector3 tip, Node3D? hand, bool both)
    {
        reach.Shaft = Vector3.Zero; reach.Both = both; if (hand is null) return; var rel = Transform3D.Identity; for (Node? n = hand; n is Node3D d; n = n.GetParent()) { if (n is BoneAttachment3D b) { reach.Hand = bones.FindBone(b.BoneName); reach.Shaft = rel * tip; return; } rel = d.Transform * rel; }
    }
    public void Smash(float lead, float length) { Stop(); smash = 0; smashLead = Math.Max(Fall + .08f, lead); smashLong = Math.Max(lead + .2f, length); knelt = false; }
    /// <summary>Broken off: the arms go back to whatever else the body does.</summary>
    public void Unsmash() { if (smash < 0) return; smash = -1; smashFade = reach.Weight; if (act is { Clip: "KneelStart" }) Stop(); }
    /// <summary>For looking at it: how far the smash has come, from 0 to 1.</summary>
    public void SmashAt(float k) { Smash(.6f, 1.1f); smash = k * 1.1f; still = true; }
    void Swing(float dt)
    {
        if (smash < 0) { smashFade = Math.Max(0, smashFade - dt / .14f); reach.Weight = smashFade; reach.Active = smashFade > .001f; return; }
        if (caught <= 0 && !still) smash += dt; reach.Active = true; float t = smash, up = Math.Min(.26f, smashLead * .45f), drop = smashLead - Fall, noise = 0; float k; const float high = 1.42f, tilt = 2.02f;
        if (t < up) { k = t / up; k = 1 - (1 - k) * (1 - k); reach.Weight = k; reach.Lift = Mathf.Lerp(.5f, 1.25f, k); reach.Tilt = Mathf.Lerp(1.2f, 1.8f, k); reach.Down = 0; reach.Lean = -.10f * k; }
        else if (t < drop) { k = (t - up) / Math.Max(.01f, drop - up); reach.Weight = 1; noise = Mathf.Sin(t * 83) * .018f * k; reach.Lift = Mathf.Lerp(1.25f, high, k) + noise; reach.Tilt = Mathf.Lerp(1.8f, tilt, k) - noise * 2; reach.Down = 0; reach.Lean = -.10f - .13f * k; }
        else if (t < smashLead)
        {
            if (!knelt) Kneel();
            k = (t - drop) / Fall; k *= k; reach.Weight = 1; reach.Lift = high; reach.Tilt = tilt; reach.Down = k; reach.Lean = Mathf.Lerp(-.23f, .30f, k);
        }
        else { if (!knelt) Kneel(); float left = smashLong - t; reach.Down = 1; reach.Lean = .30f * Math.Clamp(left / .15f, 0, 1); reach.Weight = Math.Clamp(left / .16f, 0, 1); if (left <= 0) { smash = -1; smashFade = 0; } }
    }
    void Kneel() { knelt = true; if (Has("KneelStart")) Strike(["KneelStart"], Fall * 1.15f, smashLong - smashLead + Fall, true, contact: Long("KneelStart") * .70f, finish: true); }
    sealed partial class Reach(Rig rig) : SkeletonModifier3D
    {
        /// <summary>Angles are measured from straight ahead: `Lift` for the hands seen from the shoulders, `Tilt` for the weapon. `Down` goes from there to the ground.</summary>
        public float Weight, Lift, Tilt, Down, Lean; public Vector3 Shaft; public bool Both; public int Hand = -1; int[]? right, left; int spine = -2;
        int[]? Chain(Skeleton3D s, int upper, int hand)
        {
            if (upper < 0 || hand < 0) return null; var way = new List<int>(); int b = hand; for (; b >= 0 && b != upper; b = s.GetBoneParent(b)) way.Add(b); if (b < 0) return null; way.Add(upper); way.Reverse(); if (way.Count < 3) return null; Vector3 At(int i) => s.GetBoneGlobalRest(i).Origin; float all = At(upper).DistanceTo(At(hand)); int elbow = way.Skip(1).SkipLast(1).MinBy(i => Math.Abs(At(upper).DistanceTo(At(i)) - all * .5f)); return [upper, elbow, hand];
        }
        /// <summary>The left hand is the bone that lies where the right one does, on the other side.</summary>
        int Other(Skeleton3D s, int hand) { var p = s.GetBoneGlobalRest(hand).Origin; p.Z = -p.Z; return Enumerable.Range(0, s.GetBoneCount()).Where(i => rig.upper.Contains(s.GetBoneName(i))).MinBy(i => s.GetBoneGlobalRest(i).Origin.DistanceSquaredTo(p)); }
        static void Turn(Skeleton3D s, int bone, Quaternion by) { var made = new Basis(by) * s.GetBoneGlobalPose(bone).Basis.Orthonormalized(); int up = s.GetBoneParent(bone); var above = up < 0 ? Basis.Identity : s.GetBoneGlobalPose(up).Basis.Orthonormalized(); s.SetBonePoseRotation(bone, (above.Inverse() * made).Orthonormalized().GetRotationQuaternion()); }
        static Quaternion Between(Vector3 a, Vector3 b) { a = a.Normalized(); b = b.Normalized(); float d = a.Dot(b); if (d > .99999f) return Quaternion.Identity; if (d < -.9999f) { var side = Math.Abs(a.Y) < .9f ? a.Cross(Vector3.Up) : a.Cross(Vector3.Right); return new Quaternion(side.Normalized(), Mathf.Pi); } return new Quaternion(a, b); }
        static void Arm(Skeleton3D s, int[] arm, Vector3 to, Vector3 pole, float weight)
        {
            Vector3 At(int i) => s.GetBoneGlobalPose(arm[i]).Origin; Vector3 a = At(0), b = At(1), c = At(2); float one = a.DistanceTo(b), two = b.DistanceTo(c); to = c.Lerp(to, weight); var d = to - a; float far = Math.Clamp(d.Length(), Math.Abs(one - two) + .02f, (one + two) * .985f); d = d.Normalized(); pole = (pole - d * pole.Dot(d)).Normalized(); float cos = Math.Clamp((one * one + far * far - two * two) / (2 * one * far), -1, 1);
            var elbow = a + d * cos * one + pole * Mathf.Sqrt(1 - cos * cos) * one; elbow = a + (b - a).Normalized().Slerp((elbow - a).Normalized(), weight) * one; Turn(s, arm[0], Between(b - a, elbow - a)); b = At(1); c = At(2); Turn(s, arm[1], Between(c - b, a + d * far - b));
        }
        public override void _ProcessModificationWithDelta(double delta)
        {
            if (Weight <= .001f || Hand < 0) return; var s = rig.bones; right ??= Chain(s, rig.Find(1) is >= 0 and var r ? r : rig.Find(3), Hand); if (right is null) return; left ??= Chain(s, rig.Find(0) is >= 0 and var l ? l : rig.Find(2), Other(s, Hand)); if (spine == -2) spine = rig.Find(4); var turn = new Basis(Vector3.Up, rig.waist.Active ? rig.waist.Turn : 0); Vector3 ahead = turn * Vector3.Right, side = turn * Vector3.Back, up = Vector3.Up; if (spine >= 0 && Lean != 0) Turn(s, spine, new Quaternion(-side, Lean * Weight));
            Vector3 At(int b) => s.GetBoneGlobalPose(b).Origin; float arm = At(right[0]).DistanceTo(At(right[1])) + At(right[1]).DistanceTo(At(right[2])), shaft = Shaft.Length(); var mid = left is null ? At(right[0]) - side * arm * .3f : (At(right[0]) + At(left[0])) / 2; Vector3 On(float a, float far) => mid + (ahead * Mathf.Cos(a) + up * Mathf.Sin(a)) * far * arm;
            // From over the head in an arc to the ground: the hands go first, the head of the weapon follows and arrives with them.
            float lift = Mathf.Lerp(Lift, -.62f, Down); var hand = On(lift, Mathf.Lerp(.93f, .88f, Down)) + side * arm * (Both ? .08f : .20f); float low = Mathf.Asin(-Math.Clamp((hand.Y - .05f * rig.Tall) / Math.Max(.1f, shaft), .10f, .95f)), tilt = Mathf.Lerp(Tilt, low, Down * Down); var along = ahead * Mathf.Cos(tilt) + up * Mathf.Sin(tilt);
            Arm(s, right, hand, side * .9f + ahead * .35f - up * .25f, Weight); if (shaft > .05f) { var now = s.GetBoneGlobalPose(Hand).Basis.Orthonormalized() * Shaft.Normalized(); Turn(s, Hand, Quaternion.Identity.Slerp(Between(now, along), Weight)); }
            if (Both && left is not null) Arm(s, left, At(Hand) - along * arm * .42f - side * arm * .06f, -side * .9f + ahead * .35f - up * .25f, Weight);
        }
    }
}
