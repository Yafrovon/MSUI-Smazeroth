using Godot;
namespace Legends;

/// <summary>
/// How one gets about in the menus. There is one cursor, and stick, cross, arrows and mouse all move the same one. Held down it runs on, at the end it comes round again,
/// and when a page is built anew it stays where it was. The line at the bottom says what there is to press on whatever was touched last.
/// </summary>
public partial class Menu
{
    enum Touch { Mouse, Keys, Pad } /// <summary>What was touched last.</summary>
    static Touch touch = Input.GetConnectedJoypads().Count > 0 ? Touch.Pad : Touch.Mouse; static bool Mousing => touch == Touch.Mouse;
    void Touched(InputEvent e)
    {
        Touch? t = e switch { InputEventJoypadButton => Touch.Pad, /* a trigger may rest anywhere */ InputEventJoypadMotion { Axis: <= JoyAxis.RightY } m when Math.Abs(m.AxisValue) > .5f => Touch.Pad, InputEventKey => Touch.Keys, InputEventMouseButton => Touch.Mouse, InputEventMouseMotion m when m.Relative.Length() > 3 => Touch.Mouse, _ => null };
        if (t is not { } now || now == touch) return; touch = now; if (!Open || page is null) return; Pointer(); /* the button under the arrow was entered before the mouse was known to be in use */ if (Mousing && GetViewport().GuiGetHoveredControl() is Button { Disabled: false, FocusMode: FocusModeEnum.All } b && page.IsAncestorOf(b)) b.GrabFocus(); Refoot(); foreach (var k in page.FindChildren("*", "Control", true, false).OfType<Knob>()) k.Follow();
    }
    /// <summary>With a controller in the hand the arrow of the mouse is only in the way.</summary>
    static void Pointer() { if (!Main.Trying) Input.MouseMode = touch == Touch.Pad ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible; }

    // ───────────── the cursor ─────────────
    /// <summary>Where the cursor stood on each page, and where it goes when nothing is known.</summary>
    readonly Dictionary<string, string> stood = []; Control? home; /// <summary>What left and right change instead of going there.</summary>
    readonly Dictionary<Control, Action<int>> turns = []; /// <summary>What left and right do where nothing lies beside the cursor.</summary>
    Action<int>? across; ulong deaf;
    Control[] Stops() => page is null || !IsInstanceValid(page) ? [] : [.. page.FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c.FocusMode == FocusModeEnum.All && c is Button { Disabled: false } or Godot.Range or LineEdit && c.IsVisibleInTree())];
    (Control C, string Id)[] Named() { var seen = new Dictionary<string, int>(); return [.. Stops().Select(c => { string n = c.HasMeta("name") ? c.GetMeta("name").AsString() : c is Button { Text.Length: > 0 } b ? b.Text : c.GetType().Name; int k = seen[n] = seen.GetValueOrDefault(n) + 1; return (c, $"{n} {k}"); })]; }
    Control? Here() => page is not null && IsInstanceValid(page) && GetViewport().GuiGetFocusOwner() is { } c && page.IsAncestorOf(c) ? c : null;
    /// <summary>Before a page goes: where the cursor is. The title and the pause are places one comes back to; everywhere else one begins anew.</summary>
    void Remember(string next) { if (Here() is { } c) stood[Page] = Named().FirstOrDefault(x => x.C == c).Id ?? ""; if (!Open || next != Page && next is not ("Front" or "Break")) stood.Remove(next); }
    void Aim(Control? c) { home = c; Callable.From(Settle).CallDeferred(); }
    void Settle() { if (!Open || page is null || Here() is not null) return; var all = Named(); var to = stood.TryGetValue(Page, out var id) ? all.FirstOrDefault(x => x.Id == id).C : null; to ??= all.Any(x => x.C == home) ? home : all.FirstOrDefault().C; to?.GrabFocus(); }

    // ───────────── which way ─────────────
    readonly Dictionary<int, Vector2> sticks = []; Vector2I held, lean; ulong runs;
    static Vector2I Arrow(Key k) => k switch { Key.Up or Key.W => Vector2I.Up, Key.Down or Key.S => Vector2I.Down, Key.Left or Key.A => Vector2I.Left, Key.Right or Key.D => Vector2I.Right, _ => Vector2I.Zero };
    static Vector2I Arrow(JoyButton b) => b switch { JoyButton.DpadUp => Vector2I.Up, JoyButton.DpadDown => Vector2I.Down, JoyButton.DpadLeft => Vector2I.Left, JoyButton.DpadRight => Vector2I.Right, _ => Vector2I.Zero };
    /// <summary>The stick has to go half the way to count, and nearly home again before it counts anew. Of several controllers the one that is pushed furthest is heard.</summary>
    void Lean()
    {
        var to = held; if (to == Vector2I.Zero) { var s = sticks.Values.DefaultIfEmpty().MaxBy(v => v.LengthSquared()); if (s.Length() > (lean == Vector2I.Zero ? .5f : .32f)) { bool flat = Math.Abs(s.X) > Math.Abs(s.Y) * (/* it does not change its mind on the diagonal */ lean.X != 0 ? .7f : lean.Y != 0 ? 1.4f : 1); to = flat ? new(Math.Sign(s.X), 0) : new(0, Math.Sign(s.Y)); } }
        if (to == lean) return; lean = to; if (to == Vector2I.Zero) return; runs = Time.GetTicksMsec() + 380; Step(to);
    }
    public override void _Process(double delta) { if (lean == Vector2I.Zero) return; if (!Open) { lean = held = Vector2I.Zero; return; } if (Time.GetTicksMsec() < runs) return; runs = Time.GetTicksMsec() + 105; Step(lean, true); }
    public override void _Notification(int what) { if (what == NotificationApplicationFocusOut) { sticks.Clear(); lean = held = Vector2I.Zero; } }
    void Step(Vector2I d, bool runs_ = false)
    {
        if (waits is not null) return; var now = Here(); if (now is null && Stops().Length > 0) { Settle(); return; }
        if (now is not null && d.X != 0) { if (turns.TryGetValue(now, out var turn)) { Tick(-13); turn(d.X); return; } if (now is Godot.Range r) { r.Value += d.X * Math.Max(r.Step, (r.MaxValue - r.MinValue) / 20); return; } }
        if (now is not null && Next(now, d, !runs_) is { } to) { to.GrabFocus(); Tick(-17); } else if (d.X != 0 && across is { } a && !runs_) a(d.X);
    }
    static void Tick(float loud) => Sounds.Play("ui/click", null, loud);
    /// <summary>What lies next in a direction: first what is straight ahead, then what is a little aside, then round to the other end. Two buttons side by side also go with up and down.</summary>
    Control? Next(Control from, Vector2I d, bool round)
    {
        var a = from.GetGlobalRect(); float k = root.Scale.Y; var all = Stops().Where(c => c != from).Select(c => (C: c, R: c.GetGlobalRect())).ToArray();
        (float Along, float Aside, float Off) Far(Rect2 r, Vector2I d)
        {
            bool flat = d.X != 0; float along = flat ? d.X > 0 ? r.Position.X - a.End.X : a.Position.X - r.End.X : d.Y > 0 ? r.Position.Y - a.End.Y : a.Position.Y - r.End.Y; var (lo, hi, l, h) = flat ? (r.Position.Y, r.End.Y, a.Position.Y, a.End.Y) : (r.Position.X, r.End.X, a.Position.X, a.End.X);
            return (along, Math.Max(0, Math.Max(lo - h, l - hi)), Math.Abs(lo + hi - l - h) / 2);
        }
        Control? Best(Vector2I d, float aside) => all.Select(x => (x.C, F: Far(x.R, d))).Where(x => x.F.Along > -3 * k && x.F.Aside <= aside * k).OrderBy(x => x.F.Along + x.F.Aside * 3 + x.F.Off * .15f).FirstOrDefault().C;
        Control? Round(Vector2I d) => all.Select(x => (x.C, F: Far(x.R, -d))).Where(x => x.F.Along > -3 * k && x.F.Aside <= 0).OrderByDescending(x => x.F.Along).ThenBy(x => x.F.Off).FirstOrDefault().C;
        return Best(d, 0) ?? Best(d, d.Y != 0 ? 420 : 90) ?? (round ? Round(d) : null) ?? (round && d.Y != 0 ? Best(new(d.Y, 0), 0) ?? Round(new(d.Y, 0)) : null);
    }
    /// <summary>Presses what the cursor is on. It counts when the button goes down, not when it comes up again.</summary>
    void Choose() { if (Time.GetTicksMsec() < deaf) return; if (Here() is Button b) b.EmitSignal(BaseButton.SignalName.Pressed); else Settle(); }
    /// <summary>Everything a hand can do in a menu but "back". Says whether that was it.</summary>
    bool Steered(InputEvent e)
    {
        bool writes = GetViewport().GuiGetFocusOwner() is LineEdit; switch (e)
        {
            case InputEventJoypadMotion { Axis: JoyAxis.LeftX or JoyAxis.LeftY } m: { var s = sticks.GetValueOrDefault(m.Device); if (m.Axis == JoyAxis.LeftX) s.X = m.AxisValue; else s.Y = m.AxisValue; sticks[m.Device] = s; if (waits is null) Lean(); return true; }
            case InputEventJoypadButton b when Arrow(b.ButtonIndex) is var d && d != Vector2I.Zero: if (b.Pressed) held = d; else if (held == d) held = Vector2I.Zero; Lean(); return true;
            case InputEventKey k when !writes && Arrow(k.PhysicalKeycode) is var d && d != Vector2I.Zero: if (k.Echo) return true; if (k.Pressed) held = d; else if (held == d) held = Vector2I.Zero; Lean(); return true;
            case InputEventJoypadButton { ButtonIndex: JoyButton.A } b: if (b.Pressed) Choose(); return true;
            case InputEventKey { PhysicalKeycode: Key.Enter or Key.KpEnter or Key.Space } k when !writes: if (k.Pressed && !k.Echo) Choose(); return true;
        }
        string? key = e switch { InputEventJoypadButton { Pressed: true } b => b.ButtonIndex switch { JoyButton.X => "X", JoyButton.Y => "Y", JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB", _ => null }, InputEventKey { Pressed: true, Echo: false } k when !writes => k.PhysicalKeycode switch { Key.F => "X", Key.G => "Y", Key.Q => "LB", Key.E => "RB", _ => null }, _ => null };
        if (key is null || feet.FirstOrDefault(f => f.Key == key || key is "LB" or "RB" && f.Key == "LBRB") is not { Do: not null } f) return false; Tick(-8); if (key == "LB") f.Less!(); else f.Do(); return true;
    }

    // ───────────── the line at the bottom ─────────────
    /// <summary>One thing that can be pressed on this page. For the pair of shoulder buttons `Less` is the left one.</summary>
    sealed record Hint_(string Key, string Say, Action? Do = null, Action? Less = null);
    Hint_[] feet = []; Control? foot; void Foot(params Hint_[] what) { feet = what; Refoot(); }
    void Refoot()
    {
        if (page is null || !IsInstanceValid(page)) return; if (foot is not null && IsInstanceValid(foot)) { foot.GetParent()?.RemoveChild(foot); foot.QueueFree(); } foot = null; if (feet.Length == 0) return;
        foot = In(page, new Control { Position = new(0, 850), Size = new(W, 50), MouseFilter = MouseFilterEnum.Ignore }); In(foot, new ColorRect { Size = foot.Size, Color = new(.02f, .012f, .012f, .78f), MouseFilter = MouseFilterEnum.Ignore }); In(foot, new ColorRect { Size = new(W, 1), Color = edge with { A = .6f }, MouseFilter = MouseFilterEnum.Ignore });
        var row = Row(foot, 14); row.Size = new(W, 50); row.Alignment = BoxContainer.AlignmentMode.Center; foreach (var f in feet) { var sign = new Knob(f.Key, f.Say, 30); var go = f.Do; var b = In(row, new Button { Flat = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = sign.CustomMinimumSize + new Vector2(16, 0), SizeFlagsVertical = SizeFlags.ExpandFill, Disabled = go is null }); foreach (string s in new[] { "normal", "disabled", "pressed" }) b.AddThemeStyleboxOverride(s, new StyleBoxEmpty()); b.AddThemeStyleboxOverride("hover", Box(new(.30f, .21f, .14f, .8f), edge, 1, 5, 0)); b.SetMeta("name", f.Say); if (go is not null) b.Pressed += () => { Tick(-8); go(); }; In(b, sign).Position = new(8, 10); }
    }

    /// <summary>A button as it looks in the hand, and a word behind it. It follows whatever was touched last.</summary>
    sealed partial class Knob : Control
    {
        readonly string key, say; readonly float high;
        public Knob(string key, string say, float high = 27) { this.key = key; this.say = say; this.high = high; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(Put(false), high); Size = CustomMinimumSize; }
        public override void _Draw() => Put(true); public void Follow() { CustomMinimumSize = new(Put(false), high); Size = CustomMinimumSize; QueueRedraw(); }
        float Put(bool draw)
        {
            float x = 0, h = high; int size = (int)(h * .62f), small = (int)(h * .52f); float Wide(string t, int s) => Face.GetStringSize(t, HorizontalAlignment.Left, -1, s).X; void Word(string t, int s, Color c, float at) { if (draw) DrawString(Face, new(at, h / 2 + s * .36f), t, HorizontalAlignment.Left, -1, s, c); }
            void Cap(string t) { float w = Math.Max(h, Wide(t, small) + h * .6f); if (draw) DrawStyleBox(Box(new(.13f, .11f, .11f), new(.80f, .70f, .54f), 2, 5, 0), new(x, 1, w, h - 2)); Word(t, small, Colors.White, x + (w - Wide(t, small)) / 2); x += w; }
            void Round(string t, Color tone)
            {
                float r = h / 2; var c = new Vector2(x + r, r); x += h; if (!draw) return; DrawCircle(c, r, new(.09f, .08f, .08f), true, -1, true); DrawArc(c, r - 1.5f, 0, Mathf.Tau, 32, tone, 2.4f, true); if (!Caps.Sony) { Word(t, size, tone, c.X - Wide(t, size) / 2); return; } float q = r * .42f; switch (t)
                {
                    case "A": DrawLine(c - new Vector2(q, q), c + new Vector2(q, q), tone, 2.2f, true); DrawLine(c - new Vector2(q, -q), c + new Vector2(q, -q), tone, 2.2f, true); break; case "B": DrawArc(c, q * 1.1f, 0, Mathf.Tau, 24, tone, 2.2f, true); break; case "X": DrawRect(new(c - new Vector2(q, q), new(q * 2, q * 2)), tone, false, 2.2f); break;
                    default: DrawPolyline([c + new Vector2(0, -q * 1.15f), c + new Vector2(q * 1.1f, q * .8f), c + new Vector2(-q * 1.1f, q * .8f), c + new Vector2(0, -q * 1.15f)], tone, 2.2f, true); break;
                }
            }
            void Point(float to) { if (draw) DrawColoredPolygon([new(x + 6 + to * 6, h / 2), new(x + 6 - to * 4, h / 2 - 7), new(x + 6 - to * 4, h / 2 + 7)], new(1, .85f, .52f)); x += 13; }
            bool pad = touch == Touch.Pad; foreach (string k in key == "LBRB" ? new[] { "LB", "RB" } : [key]) { if (x > 0) x += 5; switch (k) { case "LR": Point(-1); x += 4; Point(1); break; case "A" when pad: Round("A", new(.45f, .85f, .40f)); break; case "B" when pad: Round("B", new(1, .40f, .34f)); break; case "X" when pad: Round("X", new(.42f, .66f, 1)); break; case "Y" when pad: Round("Y", new(1, .80f, .30f)); break; default: Cap(pad ? k switch { "LB" => Caps.Words("{LB}"), "RB" => Caps.Words("{RB}"), _ => k } : k switch { "A" => "Enter", "B" => "Esc", "X" => "F", "Y" => "G", "LB" => "Q", "RB" => "E", _ => k }); break; } }
            if (say != "") { x += 9; Word(say, (int)(h * .66f), ink, x); x += Wide(say, (int)(h * .66f)); } return x;
        }
    }

    // ───────────── builders that go with it ─────────────
    /// <summary>One thing that can be set. Left and right change it, and so does a press; with the mouse there are two arrows. With `share` it is a bar.</summary>
    Button Dial(Node to, string name, float wide, Func<string> now, Action<int> turn, Func<float>? share = null, Action<float>? put = null, int many = 0, Func<int>? which = null)
    {
        const float high = 54; float half = wide * .5f, x = wide - half - 12; var b = In(to, new Button { CustomMinimumSize = new(wide, high) }); b.SetMeta("name", name); b.MouseEntered += () => { if (Mousing) b.GrabFocus(); }; b.FocusEntered += Untip;
        var l = In(b, Text(name, 20, ink)); l.Position = new(18, 0); l.Size = new(wide - half - 34, high); l.VerticalAlignment = VerticalAlignment.Center; var v = In(b, Text(now(), 20, head)); v.Position = new(x + 40, 0); v.Size = new(half - 80, many > 1 ? high - 9 : high); v.HorizontalAlignment = share is null ? HorizontalAlignment.Center : HorizontalAlignment.Right; v.VerticalAlignment = VerticalAlignment.Center; v.ClipText = true;
        var pips = new List<ColorRect>(); if (many > 1) for (int i = 0; i < many; i++) pips.Add(In(b, new ColorRect { Position = new(x + half / 2 - many * 9 + i * 18 + 2, high - 13), Size = new(14, 3), MouseFilter = MouseFilterEnum.Ignore })); ColorRect? full = null; float bar = half - 150; if (share is not null) { var under = In(b, new Control { Position = new(x + 40, 0), Size = new(bar, high), MouseFilter = MouseFilterEnum.Stop }); In(under, new ColorRect { Position = new(0, high / 2 - 4), Size = new(bar, 8), Color = new(.03f, .025f, .025f), MouseFilter = MouseFilterEnum.Ignore }); full = In(under, new ColorRect { Position = new(0, high / 2 - 4), Size = new(0, 8), Color = head, MouseFilter = MouseFilterEnum.Ignore }); under.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } m) { put!(Math.Clamp(m.Position.X / bar, 0, 1)); Tell(); } else if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } q) { put!(Math.Clamp(q.Position.X / bar, 0, 1)); Tell(); } }; }
        void Tell() { if (!IsInstanceValid(v) || !v.IsInsideTree()) return; v.Text = now(); for (int i = 0; i < pips.Count; i++) pips[i].Color = i == which!() ? head : edge with { A = .55f }; if (full is not null) full.Size = new(bar * Math.Clamp(share!(), 0, 1), 8); }
        void Turn(int by) { turn(by); Tell(); } turns[b] = Turn; b.Pressed += () => { if (share is not null) return; Tick(-8); Turn(1); };
        foreach (int by in new[] { -1, 1 }) { int d = by; var a = In(b, new Button { Text = d < 0 ? "‹" : "›", Flat = true, FocusMode = FocusModeEnum.None, Position = new(d < 0 ? x : x + half - 38, 3), Size = new(38, high - 6) }); a.AddThemeFontSizeOverride("font_size", 30); a.AddThemeStyleboxOverride("normal", new StyleBoxEmpty()); a.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty()); a.AddThemeStyleboxOverride("hover", Box(new(1, .85f, .5f, .18f), new(0, 0, 0, 0), 0, 5, 0)); a.AddThemeColorOverride("font_color", head); a.SetMeta("name", $"{(d < 0 ? "less" : "more")} {name}"); a.Pressed += () => { Tick(-8); Turn(d); }; } Tell(); return b;
    }
    Button Pick<T>(Node to, string name, float wide, (string Say, T Is)[] what, Func<T> now, Action<T> set) { int At() => Math.Max(0, Array.FindIndex(what, w => Equals(w.Is, now()))); return Dial(to, name, wide, () => what[At()].Say, by => set(what[(At() + by + what.Length) % what.Length].Is), many: what.Length, which: At); }
    /// <summary>A large button with a name, and under it what it is.</summary>
    Button Card(Node to, string name, string say, Action go, float wide, float high, bool on = true, int size = 24, Color? tone = null)
    {
        var b = In(to, Do("", go, wide, 17, on)); b.CustomMinimumSize = new(wide, high); b.SetMeta("name", name); var v = Col(b, 1); v.MouseFilter = MouseFilterEnum.Ignore; v.Position = new(20, 0); v.Size = new(wide - 36, high); v.Alignment = BoxContainer.AlignmentMode.Center; var n = In(v, Text(name, size, tone ?? (on ? ink : dim))); n.ClipText = true; if (say != "") { var s = In(v, Text(say, Math.Max(16, size - 8), on ? soft : dim, true, wide - 36)); s.AddThemeConstantOverride("line_spacing", 0); } return b;
    }
    /// <summary>Tabs over a page: the shoulder buttons go through them, and the mouse can press them.</summary>
    void Tabs(float x, float y, (string Name, string Say, bool On)[] what, int now, float wide, Action<int> to)
    {
        var r = Row(page!, 8); r.Position = new(x, y); In(r, new Knob("LB", "", 30) { SizeFlagsVertical = SizeFlags.ShrinkCenter }); for (int i = 0; i < what.Length; i++) { int n = i; var b = In(r, Do(what[i].Say, () => to(n), wide, 19)); b.CustomMinimumSize = new(wide, 46); b.FocusMode = FocusModeEnum.None; b.SetMeta("name", what[i].Name); if (!what[i].On) b.AddThemeColorOverride("font_color", new(.45f, .42f, .4f)); Lit(b, i == now); } In(r, new Knob("RB", "", 30) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
    }
    int looks; /// <summary>Does something as soon as the cursor rests, and not for everything it only passes over.</summary>
    async void Soon(Action what) { int n = ++looks; var on = page; await ToSignal(GetTree().CreateTimer(.09, true, false, true), SceneTreeTimer.SignalName.Timeout); if (n == looks && page == on && IsInstanceValid(on)) what(); }
}
