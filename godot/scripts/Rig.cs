using Arpg.Client.World;
using Godot;
namespace Legends;

/// <summary>
/// A model that moves. Three layers lie over each other: what the legs do, what the arms do while the legs run, and what the game adds itself: the roll, which the client does not have, and the leaning into a blow.
/// A blow is not simply played. Its clip is stretched so that the blade arrives exactly when the rules say so, and an enemy holds the raised weapon for as long as its warning lasts.
/// </summary>
public sealed partial class Rig : Node3D
{
    public Node3D Model { get; private set; } = null!; public float Tall = 2, Wide = 1; readonly Node3D pivot = new(), body = new(); AnimationPlayer legs = null!, arms = null!; Skeleton3D bones = null!; readonly HashSet<string> upper = []; readonly List<ShaderMaterial> skin = []; CharacterInstance instance = null!; float hip; Tuck tuck = null!; Ease ease = null!; Waist waist = null!; float caught, feet; float? path; bool split, back;
    string current = ""; float flash; Color tint; public float Yaw; public bool Dissolving; float gone; /// <summary>How far one can look through the body: for something huge that stands between the camera and the hero.</summary>
    public float Thin; /// <summary>Goes on moving while the world stands still: for the figures in the menus.</summary>
    public bool Alive; ulong lived; /// <summary>How high above the ground the body is carried, on the back of an animal.</summary>
    public Vector3 Over; /// <summary>Frozen in the middle of a movement.</summary>
    public bool Stiff;
    public Rig(CharacterInstance instance) { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; AddChild(pivot); pivot.AddChild(body); Dress(instance); }
    /// <summary>Puts another model in, for example with a different weapon.</summary>
    public void Dress(CharacterInstance made)
    {
        if (Model is not null) { Stop(); Model.QueueFree(); body.RemoveChild(Model); upper.Clear(); skin.Clear(); sockets.Clear(); current = ""; }
        instance = made; Model = made.Root; body.AddChild(Model); legs = PackGltf.FindNodes<AnimationPlayer>(Model).First(p => p.HasAnimation("Stand")); bones = PackGltf.FindNodes<Skeleton3D>(Model).First();
        float top = 0; for (int i = 0; i < bones.GetBoneCount(); i++) top = Math.Max(top, bones.GetBoneGlobalRest(i).Origin.Y); Tall = Math.Clamp(top * made.Scale * 1.05f, .8f, 7); hip = Tall * .46f; pivot.Position = new(0, hip, 0); body.Position = new(0, -hip, 0); Mark(Find(4));
        arms = new AnimationPlayer { RootNode = legs.RootNode, Name = "Arms" }; arms.AddAnimationLibrary("", new AnimationLibrary()); legs.GetParent().AddChild(arms); foreach (var m in PackGltf.FindNodes<MeshInstance3D>(Model)) skin.AddRange(VanillaWorldMaterials.ActorMaterials(m)); ease = new Ease { Active = false }; bones.AddChild(ease); waist = new Waist(this) { Active = false }; bones.AddChild(waist); reach = new Reach(this) { Active = false }; bones.AddChild(reach); smash = -1; smashFade = 0; tuck = new Tuck(this) { Active = false }; bones.AddChild(tuck); Go("Stand");
    }
    /// <summary>For a body that is larger or smaller here than the client makes it.</summary>
    public void Stand(float tall) { Tall = tall; hip = Tall * .46f; pivot.Position = new(0, hip, 0); body.Position = new(0, -hip, 0); }
    /// <summary>Where a spell leaves the body, and where a shield is.</summary>
    public Vector3 Hand => (Socket(22) ?? Socket(1)) is { } n && n.IsInsideTree() ? n.GlobalPosition : GlobalPosition + new Vector3(Mathf.Sin(Yaw), 0, Mathf.Cos(Yaw)) * .6f + Vector3.Up * Tall * .6f; public Vector3 Shield => (Socket(0) ?? Socket(2) ?? Socket(1)) is { } n && n.IsInsideTree() ? n.GlobalPosition : Hand;
    /// <summary>The client numbers the bones that matter: 4 is the lower spine, 6 the head, 26 the root.</summary>
    int Find(int key) { for (int i = 0; i < bones.GetBoneCount(); i++) if (bones.GetBoneName(i).EndsWith("_k" + key)) return i; return -1; }
    void Mark(int bone) { if (bone < 0) return; upper.Add(bones.GetBoneName(bone)); foreach (int c in bones.GetBoneChildren(bone)) Mark(c); }
    /// <summary>Where the drawn model really looks, hips and shoulders, as angles. Read after everything has had its say. For tests.</summary>
    public (float Hips, float Chest) Real => witness is null ? default : (witness.Hips, witness.Chest); Witness? witness;
    public void Watch() => bones.AddChild(witness = new Witness(this));
    sealed partial class Witness(Rig rig) : SkeletonModifier3D
    {
        public float Hips, Chest; public override void _ProcessModificationWithDelta(double delta) { var s = rig.bones; Vector3 At(int b) => (s.GlobalTransform * s.GetBoneGlobalPose(b)).Origin; float Look(int left, int right) { var d = At(right) - At(left); return Mathf.Atan2(-d.Z, d.X) + Mathf.Pi; } var (l, r) = rig.tuck.Thighs(s); Hips = Look(l, r); int a = rig.Find(0), c = rig.Find(1); Chest = a < 0 || c < 0 ? Hips : Look(a, c); }
    }
    /// <summary>Bones that one clip moves and another leaves alone. For tests.</summary>
    public string Legs() { var p = tuck.Plan(bones); return $"{p.Count(x => x.Item2 < -1)} thighs, {p.Count(x => x.Item2 > 2)} knees"; } public string Forgotten(string from, string to) { HashSet<string> Of(string c) { var a = legs.GetAnimation(c); return [.. Enumerable.Range(0, a.GetTrackCount()).Where(i => a.TrackGetType(i) == Animation.TrackType.Rotation3D).Select(i => ((string)a.TrackGetPath(i)).Split(':')[^1])]; } var x = Of(from); int all = x.Count; x.ExceptWith(Of(to)); return $"{from} turns {all} bones, {to} leaves {x.Count} of them alone: {string.Join(" ", x.Take(12))}"; }
    /// <summary>Which way the feet point, and what they do. For tests.</summary>
    public float Feet => feet + (current == "Walkbackwards" ? Mathf.Pi : 0); public string Doing => current;
    public bool Has(string clip) => legs.HasAnimation(clip); public string? First(IEnumerable<string> clips) => clips.FirstOrDefault(Has); public float Long(string clip) => (float)legs.GetAnimation(clip).Length; public Skeleton3D Bones => bones;
    public Node3D? Socket(int id) => sockets.TryGetValue(id, out var n) ? n : sockets[id] = Model.FindChild("Attachment_" + id, true, false) as Node3D; readonly Dictionary<int, Node3D?> sockets = [];

    // ───────────── what one carries ─────────────
    /// <summary>The places of the client for what is not in the hands: the main weapon, the one of the left hand, and the shield.</summary>
    static readonly (int Hand, int Back)[] rests = [(1, 26), (2, 27), (0, 28)]; readonly List<(Node3D What, Node3D From)> stowed = []; public bool Stowed => stowed.Count > 0;
    static IEnumerable<Node3D> Carried(Node3D at) => at.GetChildren().OfType<Node3D>().Where(n => n.HasMeta("gear_slot"));
    /// <summary>Puts weapons and shield onto the back, or into the hands again. Whoever needs their hands for something else puts away what they carry; it does not vanish.</summary>
    public void Stow(bool on)
    {
        if (!on) { foreach (var (what, from) in stowed) if (IsInstanceValid(what) && IsInstanceValid(from) && what.GetParent() != from) what.Reparent(from, false); stowed.Clear(); return; }
        if (Stowed) return; foreach (var (hand, back) in rests) if (Socket(hand) is { } from && Socket(back) is { } to) foreach (var what in Carried(from).ToArray()) { stowed.Add((what, from)); what.Reparent(to, false); }
    }
    /// <summary>What is carried and cannot be seen although the body can. Should be nothing at any time. For tests.</summary>
    public string[] Lost() => !IsVisibleInTree() ? [] : [.. rests.SelectMany(r => new[] { r.Hand, r.Back }).Select(Socket).OfType<Node3D>().SelectMany(Carried).Where(n => !n.IsVisibleInTree()).Select(n => n.GetMeta("gear_slot").AsString())]; public int Carries => rests.SelectMany(r => new[] { r.Hand, r.Back }).Select(Socket).OfType<Node3D>().Sum(s => Carried(s).Count());

    // ───────────── legs ─────────────
    /// <summary>Lets the feet go one way while the body looks another. `way` is the direction of walking, or nothing for standing. Says whether the feet have to step backwards for it.</summary>
    public bool Walk(float? way)
    {
        split = true; if (way is not { } w) { path = null; return back = false; } back = Math.Abs(Mathf.AngleDifference(Yaw, w)) > (back ? 1.6f : 2.0f); path = back ? w + Mathf.Pi : w; return back;
    }
    public void Go(string clip, float speed = 1)
    {
        if (act is { Whole: true }) return; if (!Has(clip)) clip = Has("Stand") ? "Stand" : legs.GetAnimationList()[0]; var a = legs.GetAnimation(clip); if (a.LoopMode != Animation.LoopModeEnum.Linear && clip is not ("Death" or "JumpStart" or "Knockdown")) a.LoopMode = Animation.LoopModeEnum.Linear; if (current == clip) { legs.SpeedScale = speed; return; } ease.Begin(); current = clip; legs.SpeedScale = speed; legs.Play(clip, 0); Settle(clip);
    }
    static readonly Dictionary<ulong, (int[] Turn, int[] At, int[] Size)> unmoved = [];
    /// <summary>
    /// A clip only knows the bones that it moves. Whatever the last one has turned beyond that would stay as it is: a whirlwind turns the root, and broken off halfway it left the whole body askew until some other clip touched the root again.
    /// So every bone that the new clip does not move goes back to where it belongs.
    /// </summary>
    void Settle(string clip)
    {
        if (!Has(clip) || Main.Has("--no-settle")) return; var a = legs.GetAnimation(clip); ulong id = a.GetInstanceId(); if (!unmoved.TryGetValue(id, out var s))
        {
            HashSet<string> turn = [], at = [], size = []; for (int i = 0; i < a.GetTrackCount(); i++) { string p = a.TrackGetPath(i); p = p[(p.LastIndexOf(':') + 1)..]; switch (a.TrackGetType(i)) { case Animation.TrackType.Rotation3D: turn.Add(p); break; case Animation.TrackType.Position3D: at.Add(p); break; case Animation.TrackType.Scale3D: size.Add(p); break; } }
            int[] Not(HashSet<string> has) => [.. Enumerable.Range(0, bones.GetBoneCount()).Where(i => !has.Contains(bones.GetBoneName(i)))]; unmoved[id] = s = (Not(turn), Not(at), Not(size));
        }
        foreach (int i in s.Turn) bones.SetBonePoseRotation(i, bones.GetBoneRest(i).Basis.GetRotationQuaternion()); foreach (int i in s.At) bones.SetBonePosePosition(i, bones.GetBoneRest(i).Origin); foreach (int i in s.Size) bones.SetBonePoseScale(i, bones.GetBoneRest(i).Basis.Scale);
    }
    // ───────────── blows ─────────────
    sealed class Act { public string Clip = ""; public float Lead, Length, Contact, Clock, Held, Tail; public bool Whole, Hold, Tell; public AnimationPlayer Player = null!; }
    Act? act; public bool Acting => act is not null;
    /// <summary>Plays the first of the clips that the model has, so that its blow arrives after `lead`. With `tell` the weapon goes up early and waits there. `whole` takes the legs along; otherwise they go on running.</summary>
    public void Strike(IEnumerable<string> clips, float lead, float length, bool whole = true, bool tell = false, float? contact = null, bool finish = false)
    {
        if (First(clips) is not { } clip) return; if (upper.Count == 0) whole = true; Stop(); act = new() { Clip = clip, Lead = Math.Max(.02f, lead), Length = Math.Max(lead + .05f, length), Contact = contact ?? Contact(clip), Whole = whole, Tell = tell, Tail = finish ? 1 : 1.25f, Player = whole ? legs : arms };
        if (!whole) Half(clip); var a = act.Player.GetAnimation(clip); a.LoopMode = Animation.LoopModeEnum.None; act.Player.SpeedScale = 1; act.Player.Play(clip, 0); if (whole) Settle(clip); act.Player.Seek(tell ? 0 : act.Contact * .28, false); current = whole ? "" : current;
    }
    /// <summary>Works out ahead of time what the first use of each movement would otherwise stall on.</summary>
    public void Learn(IEnumerable<string[]> all) { foreach (string clip in all.Select(First).OfType<string>().Distinct()) { Contact(clip); if (upper.Count > 0) Half(clip); } }
    /// <summary>Takes up a pose and stays in it: a raised shield, a drawn bow.</summary>
    public void Hold(IEnumerable<string> clips, float at, bool whole = false, float from = 0)
    {
        if (First(clips) is not { } clip) return; if (upper.Count == 0) whole = true; if (act is { Hold: true } h && h.Clip == clip && h.Whole == whole) return; Stop(); act = new() { Clip = clip, Hold = true, Held = at * Long(clip), Whole = whole, Player = whole ? legs : arms }; if (!whole) Half(clip); act.Player.GetAnimation(clip).LoopMode = Animation.LoopModeEnum.None; act.Player.SpeedScale = 1; act.Player.Play(clip, 0); if (from > 0) act.Player.Seek(from * Long(clip), false); if (whole) Settle(clip); act.Player.Seek(act.Held * .55, false); if (whole) current = "";
    }
    /// <summary>How often the body went over into another movement. For tests.</summary>
    public int Switches { get; private set; }
    /// <summary>Holds the movement for a moment, because a blade has met something. Only this body stops, never the game, and it catches up right after.</summary>
    public void Catch(float time) => caught = Math.Max(caught, time);
    /// <summary>Lets the legs go in the middle of a spell, when somebody who stood starts to walk.</summary>
    public void Loosen() { if (act is not { Whole: true, Hold: false } a || upper.Count == 0) return; float at = (float)legs.CurrentAnimationPosition; ease.Begin(); Half(a.Clip); a.Whole = false; a.Player = arms; arms.Play(a.Clip, 0); arms.Seek(at, false); current = ""; }
    public void Stop() { ease.Begin(); Switches++; if (act is null) return; if (!act.Whole) { arms.Stop(true); Settle(current); } else current = ""; act = null; }
    public void Let() { if (act is { Hold: true }) Stop(); }
    /// <summary>Only the tracks above the waist, so that the legs can go on running.</summary>
    void Half(string clip)
    {
        var lib = arms.GetAnimationLibrary(""); if (lib.HasAnimation(clip)) return; var a = (Animation)legs.GetAnimation(clip).Duplicate(true); for (int i = a.GetTrackCount() - 1; i >= 0; i--) { string p = a.TrackGetPath(i); int k = p.LastIndexOf(':'); if (k < 0 || !upper.Contains(p[(k + 1)..])) a.RemoveTrack(i); } lib.AddAnimation(clip, a);
    }
    static readonly Dictionary<string, float> contacts = [];
    /// <summary>When the hand of a clip is fastest: that is when the blow lands. Measured once for each model and clip.</summary>
    float Contact(string clip)
    {
        string key = instance.Root.SceneFilePath + bones.GetBoneCount() + ":" + bones.GetBoneGlobalRest(bones.GetBoneCount() / 2).Origin + clip; if (contacts.TryGetValue(key, out float known)) return known; float len = Long(clip); int bone = HandBone(); if (bone < 0) return contacts[key] = len * .42f; var a = legs.GetAnimation(clip); var chain = new List<(int Bone, int Pos, int Rot)>(); for (int b = bone; b >= 0; b = bones.GetBoneParent(b)) { int pos = -1, rot = -1; for (int i = 0; i < a.GetTrackCount(); i++) if (((string)a.TrackGetPath(i)).EndsWith(":" + bones.GetBoneName(b))) { if (a.TrackGetType(i) == Animation.TrackType.Position3D) pos = i; else if (a.TrackGetType(i) == Animation.TrackType.Rotation3D) rot = i; } chain.Add((b, pos, rot)); }
        Vector3 At(double t) { var x = Transform3D.Identity; foreach (var (b, pos, rot) in Enumerable.Reverse(chain)) { var rest = bones.GetBoneRest(b); x *= new Transform3D(new Basis(rot >= 0 ? a.RotationTrackInterpolate(rot, t) : rest.Basis.GetRotationQuaternion()), pos >= 0 ? a.PositionTrackInterpolate(pos, t) : rest.Origin); } return x * new Vector3(0, 0, .6f); }
        float best = len * .42f, most = 0; const int n = 48; var before = At(len * .1f); for (int i = (int)(n * .1f) + 1; i < n * .8f; i++) { var now = At(len * i / n); float v = now.DistanceTo(before); if (v > most) { most = v; best = len * (i - .5f) / n; } before = now; } return contacts[key] = best;
    }
    int HandBone() { var s = Socket(1) ?? Socket(22); for (Node? n = s; n is not null; n = n.GetParent()) if (n is BoneAttachment3D b) return bones.FindBone(b.BoneName); return -1; }

    // ───────────── what the game adds ─────────────
    float roll = -1, rollTime; Vector3 rollAxis; float lean, leanWish;
    /// <summary>Over the shoulder and back on the feet, in the direction `way`.</summary>
    public void Roll(float time) { Stop(); path = null; feet = Yaw; roll = 0; rollTime = time; }
    /// <summary>Stops in the middle of a roll, to look at it.</summary>
    public void Pose(float k) { Roll(1); roll = k; still = true; }
    bool still; public bool Rolling => roll >= 0; public void Flash(float a) => flash = Math.Max(flash, a); public void Tint(Color c) => tint = c; public void Lean(float a) => leanWish = a;
    float shake; public void Shake(float a) => shake = Math.Max(shake, a);
    public void Fade() => Dissolving = true;
    public override void _Process(double delta)
    {
        float dt = (float)delta; if (Alive) { /* Menus stop the time of the game, and a blend that waits for it would never end: the figure would hang in the pose of its model file. */ ease.End(); ulong t = (Main.Now / 1000); dt = lived == 0 ? 0 : Math.Min(.1f, (t - lived) / 1000f); lived = t; legs.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual; legs.Advance(dt); } if (GetParentOrNull<CharacterBody3D>() is { } owner) { TopLevel = true; GlobalPosition = owner.GetGlobalTransformInterpolated().Origin + Over; } if (!split) feet = Yaw; else feet = Mathf.LerpAngle(feet, act is { Whole: true } || roll >= 0 ? Yaw : path ?? Yaw, 1 - MathF.Exp(-dt * 20)); Model.Rotation = new(0, feet - Mathf.Pi / 2, 0); waist.Turn = Math.Clamp(Mathf.AngleDifference(feet, Yaw), -1.7f, 1.7f); waist.Active = split && Math.Abs(waist.Turn) > .02f;
        Swing(dt); if (act is { } a)
        {
            a.Clock += dt; var p = a.Player; float now = (float)p.CurrentAnimationPosition, len = Long(a.Clip), next = a.Clock + dt, want;
            if (a.Hold) want = a.Held; else if (next <= a.Lead) { float k = next / a.Lead; if (a.Tell) { float up = a.Contact * .62f; want = k < .38f ? up * Mathf.Sin(k / .38f * Mathf.Pi / 2) : k < .80f ? up + a.Contact * .06f * (k - .38f) / .42f : Mathf.Lerp(a.Contact * .68f, a.Contact, (k - .80f) / .20f); } else want = Mathf.Lerp(a.Contact * .28f, a.Contact, k * k * (1.6f - .6f * k)); }
            else want = Mathf.Lerp(a.Contact, len * .92f, Math.Min(1, (next - a.Lead) / Math.Max(.05f, (a.Length - a.Lead) * a.Tail)));
            p.SpeedScale = p.CurrentAnimation == a.Clip ? caught > 0 || Stiff ? 0 : Math.Clamp((want - now) / Math.Max(.001f, dt), 0, 9) : 1; if (!a.Hold && a.Clock >= a.Length) { ease.Begin(); Switches++; act = null; if (!a.Whole) { arms.Stop(true); Settle(current); } else { legs.SpeedScale = 1; current = ""; } }
        }
        if (Stiff && act is null) legs.SpeedScale = 0; caught = Math.Max(0, caught - dt); lean = Mathf.Lerp(lean, leanWish, Math.Min(1, dt * 10)); shake = Math.Max(0, shake - dt * 4); var turned = Basis.Identity; float drop = 0;
        if (roll >= 0) { if (!still) roll += dt; float k = Math.Min(1, roll / rollTime); float e = k < .12f ? k * .6f : k > .9f ? 1 - (1 - k) * .5f : .072f + (k - .12f) / .78f * .878f; turned = new Basis(new Vector3(Mathf.Cos(Yaw), 0, -Mathf.Sin(Yaw)), e * Mathf.Tau); float t = Mathf.Sin(Math.Clamp(k * 1.12f, 0, 1) * Mathf.Pi); tuck.Amount = Math.Min(1, t * 1.7f); drop = Tall * .19f * Math.Min(1, t * 1.5f); if (k >= 1) { roll = -1; tuck.Amount = 0; } }
        else if (lean != 0) turned = new Basis(new Vector3(Mathf.Cos(Yaw), 0, -Mathf.Sin(Yaw)), lean); tuck.Active = tuck.Amount > .01f; pivot.Basis = turned; pivot.Position = new(shake > 0 ? Mathf.Sin(shake * 70) * .06f * shake : 0, hip - drop, 0);
        flash = Math.Max(0, flash - dt * 5.5f); if (Dissolving) gone = Math.Min(1, gone + dt / 1.2f); var state = new Vector4(flash, gone, Thin, 0); if (state != shown || tint != shownTint) { shown = state; shownTint = tint; foreach (var m in skin) { m.SetShaderParameter("fx_state", state); m.SetShaderParameter("fx_tint", tint); } }
    }
    Vector4 shown; Color shownTint;

    /// <summary>Goes over from one pose into the next within a tenth of a second, whichever player moves which half of the body. Without it the arms jump.</summary>
    sealed partial class Ease : SkeletonModifier3D
    {
        const float Time = .11f; float left; Quaternion[] turn = [], lastTurn = []; Vector3[] at = [], lastAt = [];
        public void Begin()
        {
            if (GetParentOrNull<Skeleton3D>() is not { } s) return; int n = s.GetBoneCount(); if (turn.Length != n) { turn = new Quaternion[n]; lastTurn = new Quaternion[n]; at = new Vector3[n]; lastAt = new Vector3[n]; left = 0; }
            if (left > 0 && left < Time) { lastTurn.CopyTo(turn, 0); lastAt.CopyTo(at, 0); } else if (left <= 0) for (int i = 0; i < n; i++) { turn[i] = s.GetBonePoseRotation(i); at[i] = s.GetBonePosePosition(i); } left = Time; Active = true;
        }
        public void End() { if (!Active) return; left = 0; Active = false; }
        /// <summary>Some of the client's bones carry a rotation that is a hair off length one, and Godot refuses to turn those.</summary>
        static Quaternion Whole(Quaternion q) => q.LengthSquared() > .0001f ? q.Normalized() : Quaternion.Identity;
        public override void _ProcessModificationWithDelta(double delta)
        {
            if (left <= 0 || GetSkeleton() is not { } s || turn.Length != s.GetBoneCount()) return; left -= (float)delta; if (left <= 0) { Active = false; return; } float k = 1 - left / Time; k = k * k * (3 - 2 * k);
            for (int i = 0; i < turn.Length; i++) { var r = Whole(turn[i]).Slerp(Whole(s.GetBonePoseRotation(i)), k); var p = at[i].Lerp(s.GetBonePosePosition(i), k); s.SetBonePoseRotation(i, r); s.SetBonePosePosition(i, p); lastTurn[i] = r; lastAt[i] = p; }
        }
    }
    /// <summary>Turns everything above the waist, so that somebody can run one way and strike another.</summary>
    sealed partial class Waist(Rig rig) : SkeletonModifier3D
    {
        public float Turn; int bone = -2;
        public override void _ProcessModificationWithDelta(double delta) { var s = rig.bones; if (bone == -2) bone = rig.Find(4); if (bone < 0) return; var made = new Basis(Vector3.Up, Turn) * s.GetBoneGlobalPose(bone).Basis; int up = s.GetBoneParent(bone); var above = up < 0 ? Basis.Identity : s.GetBoneGlobalPose(up).Basis; s.SetBonePoseRotation(bone, (above.Inverse() * made).Orthonormalized().GetRotationQuaternion()); }
    }
    /// <summary>Pulls the knees to the chest and the head to the knees while the body rolls. It works on any skeleton of the client by looking which bones lie where.</summary>
    sealed partial class Tuck(Rig rig) : SkeletonModifier3D
    {
        public float Amount; (int Bone, float Angle)[]? plan;
        public override void _ProcessModificationWithDelta(double delta)
        {
            var s = rig.bones; plan ??= Plan(s); if (Amount <= .01f) return;
            foreach (var (bone, angle) in plan) { var g = s.GetBoneGlobalPose(bone); int up = s.GetBoneParent(bone); var turn = new Basis(rig.Side, angle * Amount); var made = turn * g.Basis; var above = up < 0 ? Basis.Identity : s.GetBoneGlobalPose(up).Basis; s.SetBonePoseRotation(bone, (above.Inverse() * made).Orthonormalized().GetRotationQuaternion()); }
        }
        public (int L, int R) Thighs(Skeleton3D s) { plan ??= Plan(s); var t = plan.Where(p => p.Angle < 0).Select(p => p.Bone).ToArray(); if (t.Length < 2) return (0, 0); return s.GetBoneGlobalRest(t[0]).Origin.Z < 0 ? (t[0], t[1]) : (t[1], t[0]); }
        public (int, float)[] Plan(Skeleton3D s)
        {
            // Legs are the two chains that end lowest on either side. Side is z in the client's axes.
            // They hang from the pelvis, number 5. Some models also have marks on the ground that are no feet.
            int pelvis = rig.Find(5); bool Under(int b, int top) { if (top < 0) return true; for (; b >= 0; b = s.GetBoneParent(b)) if (b == top) return true; return false; }
            var ends = Enumerable.Range(0, s.GetBoneCount()).Where(i => !rig.upper.Contains(s.GetBoneName(i)) && Under(i, pelvis)).Select(i => (i, s.GetBoneGlobalRest(i).Origin)).ToArray(); float tall = Enumerable.Range(0, s.GetBoneCount()).Max(i => s.GetBoneGlobalRest(i).Origin.Y); var list = new List<(int, float)>(); int spine = rig.Find(4), head = rig.Find(6);
            foreach (int side in new[] { -1, 1 })
            {
                var foot = ends.Where(e => e.Origin.Z * side > .02f && e.Origin.Y < tall * .12f).OrderBy(e => e.Origin.Y).Select(e => e.i).DefaultIfEmpty(-1).First(); if (foot < 0) foot = ends.Where(e => e.Origin.Z * side > .02f && e.Origin.Y < tall * .3f).OrderBy(e => e.Origin.Y).Select(e => e.i).DefaultIfEmpty(-1).First(); if (foot < 0) continue; var chain = new List<int>(); for (int b = foot; b >= 0; b = s.GetBoneParent(b)) chain.Add(b); chain.Reverse();
                int thigh = chain.FirstOrDefault(b => s.GetBoneGlobalRest(b).Origin is var o && o.Z * side > .02f && o.Y > tall * .36f, -1), knee = chain.FirstOrDefault(b => s.GetBoneGlobalRest(b).Origin is var o && o.Y > tall * .17f && o.Y < tall * .36f, -1); if (thigh < 0) { thigh = chain.FirstOrDefault(b => s.GetBoneGlobalRest(b).Origin is var o && o.Z * side > .02f && o.Y > tall * .2f, -1); knee = chain.FirstOrDefault(b => s.GetBoneGlobalRest(b).Origin is var o && o.Y > tall * .06f && o.Y < tall * .2f && b != thigh, -1); } if (thigh >= 0) list.Add((thigh, -2.0f)); if (knee >= 0) list.Add((knee, 2.2f));
            }
            if (spine >= 0) list.Add((spine, .95f)); if (head >= 0) list.Add((head, .7f)); return [.. list];
        }
    }
    /// <summary>The axis from one shoulder to the other in the skeleton's own space. The client's models look along x.</summary>
    Vector3 Side => new(0, 0, -1);
}
