using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Interop.UIAutomationClient;
using Atlas.Core.Guardian;

namespace Atlas.Hands;

static class Uia { public static readonly CUIAutomation8 Auto = new() { ConnectionTimeout = 2000, TransactionTimeout = 2500 }; }

public sealed record Target(string Name, string Kind, int X, int Y, int W, int H, double Score, string Method)
{
    internal IUIAutomationElement? Element { get; init; }
    public nint Window { get; init; }
    /// <summary>Belongs to the browser around the page: a tab, a bookmark, the address bar.</summary>
    internal bool Frame { get; init; }
    public int Cx => X + W / 2;
    public int Cy => Y + H / 2;
}

/// <summary>What the overlay shows while a hand moves. Kept as an interface so control works, and is testable, without a screen.</summary>
public interface IPointer { int Move(int x, int y); void Press(); void Scroll(int x, int y, bool down); void Mark(string kind, Target t, string? label); void Clear(); }

/// <summary>
/// Acts on the PC. Order of preference: the control's own action through UI Automation, then a real click at a verified
/// point, with text recognition only to find things that don't describe themselves. Every step re-checks its target
/// immediately before acting and looks for an effect afterwards. If the owner touches the mouse or keyboard, it yields.
/// </summary>
public sealed partial class HandsService(IPointer? pointer = null)
{
    internal static readonly int[] Pressable = [UIA_ControlTypeIds.UIA_ButtonControlTypeId, UIA_ControlTypeIds.UIA_HyperlinkControlTypeId, UIA_ControlTypeIds.UIA_MenuItemControlTypeId, UIA_ControlTypeIds.UIA_TabItemControlTypeId, UIA_ControlTypeIds.UIA_CheckBoxControlTypeId, UIA_ControlTypeIds.UIA_RadioButtonControlTypeId, UIA_ControlTypeIds.UIA_ListItemControlTypeId, UIA_ControlTypeIds.UIA_ComboBoxControlTypeId, UIA_ControlTypeIds.UIA_SplitButtonControlTypeId, UIA_ControlTypeIds.UIA_TreeItemControlTypeId, UIA_ControlTypeIds.UIA_EditControlTypeId, UIA_ControlTypeIds.UIA_DocumentControlTypeId, UIA_ControlTypeIds.UIA_DataItemControlTypeId];
    /// <summary>Programs whose job is guarding something. ATLAS points at them but never presses.</summary>
    static readonly string[] Protected = ["consent", "credentialuibroker", "logonui", "1password", "bitwarden", "keepass", "keepassxc", "windowssecurity", "sechealthui", "easyanticheat", "beservice", "vgtray", "lockapp"];
    static readonly SemaphoreSlim One = new(1);

    static void Guard(nint h)
    {
        if (!InputArmed) throw new InvalidOperationException("Control of windows is off in this copy of ATLAS.");
        var w = Desk.Of(h);
        if (Desk.Own.Contains(w.Pid)) throw new InvalidOperationException("That's my own window; only you can press things there.");
        if (w.Path == null) throw new InvalidOperationException("That window runs with higher privileges than mine, so Windows won't let me act on it.");
        if (Protected.Contains(w.App.ToLowerInvariant())) throw new InvalidOperationException($"{Desk.Name(w)} is a protected app, so I leave it to you.");
    }

    // ---------------------------------------------------------------- finding

    public async Task<(Target? Best, List<Target> Others)> Find(string label, nint window = 0, bool fields = false, bool ocr = true, CancellationToken c = default)
    {
        var h = window != 0 ? window : Win.GetForegroundWindow(); if (h == 0) return (null, []);
        string? blocked = null; var found = await Task.Run(() => Scan(h, label, fields, out blocked), c);
        // A control that says it is off, or secret, ends the search: its label must not be pressed as mere pixels.
        if (found.Count == 0 && blocked != null) throw new InvalidOperationException(blocked);
        if (found.Count == 0 && ocr)
        {
            var words = await Ocr.Read(h); var want = Match.Norm(label).Split(' ');
            for (int i = 0; i + want.Length <= words.Count; i++)
            {
                var run = words.Skip(i).Take(want.Length).ToList(); if (run.Any(w => w.Line != run[0].Line)) continue;
                var s = Match.Score(label, string.Join(' ', run.Select(w => w.Text))); if (s < .78) continue;
                int x = run.Min(w => w.X), y = run.Min(w => w.Y); found.Add(new(string.Join(' ', run.Select(w => w.Text)), "text", x, y, run.Max(w => w.X + w.W) - x, run.Max(w => w.Y + w.H) - y, s * .9, "ocr") { Window = h });
            }
        }
        found = [.. found.OrderByDescending(t => t.Score).ThenBy(t => t.Y)];
        if (found.Count == 0) return (null, []);
        // Two equally good answers means asking, not guessing.
        var ties = found.Where(t => found[0].Score - t.Score < .03).ToList();
        return ties.Count > 1 && ties.Select(t => (t.X / 4, t.Y / 4)).Distinct().Count() > 1 ? (null, ties) : (found[0], found.Skip(1).Take(4).ToList());
    }

    static List<Target> Scan(nint h, string label, bool fields, out string? blocked, bool any = false)
    {
        blocked = null;
        var req = Uia.Auto.CreateCacheRequest();
        foreach (var p in new[] { UIA_PropertyIds.UIA_NamePropertyId, UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_PropertyIds.UIA_BoundingRectanglePropertyId, UIA_PropertyIds.UIA_IsEnabledPropertyId, UIA_PropertyIds.UIA_IsOffscreenPropertyId, UIA_PropertyIds.UIA_IsPasswordPropertyId, UIA_PropertyIds.UIA_AutomationIdPropertyId, UIA_PropertyIds.UIA_HelpTextPropertyId }) req.AddProperty(p);
        var kinds = fields ? [UIA_ControlTypeIds.UIA_EditControlTypeId, UIA_ControlTypeIds.UIA_DocumentControlTypeId, UIA_ControlTypeIds.UIA_ComboBoxControlTypeId] : Pressable;
        var cond = Uia.Auto.CreateOrConditionFromArray([.. kinds.Select(k => Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, k))]);
        var list = new List<Target>(); IUIAutomationElementArray all;
        try { all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, cond, req); } catch (COMException) { return list; }
        if (all == null) return list;
        for (int i = 0; i < Math.Min(all.Length, 4000); i++)
        {
            var e = all.GetElement(i);
            try
            {
                if (e.CachedIsOffscreen != 0) continue;
                var name = e.CachedName ?? ""; var s = Math.Max(Match.Score(label, name), Match.Score(label, e.CachedHelpText ?? "") * .9); if (s < .72 && !any) continue;
                if (e.CachedIsPassword != 0) { blocked ??= "That's a password field. Please type it yourself."; continue; }
                if (e.CachedIsEnabled == 0) { blocked ??= $"“{name}” is switched off right now, so it can't be pressed."; continue; }
                var r = e.CachedBoundingRectangle; if (r.right - r.left < 3 || r.bottom - r.top < 3) continue;
                list.Add(new(name, Kind(e.CachedControlType), r.left, r.top, r.right - r.left, r.bottom - r.top, s, "uia") { Element = e, Window = h });
            }
            catch (COMException) { }
        }
        return list;
    }
    static string Kind(int t) => t switch { var x when x == UIA_ControlTypeIds.UIA_ButtonControlTypeId => "button", var x when x == UIA_ControlTypeIds.UIA_HyperlinkControlTypeId => "link", var x when x == UIA_ControlTypeIds.UIA_EditControlTypeId || x == UIA_ControlTypeIds.UIA_DocumentControlTypeId => "field", var x when x == UIA_ControlTypeIds.UIA_MenuItemControlTypeId => "menu item", var x when x == UIA_ControlTypeIds.UIA_TabItemControlTypeId => "tab", var x when x == UIA_ControlTypeIds.UIA_CheckBoxControlTypeId => "checkbox", var x when x == UIA_ControlTypeIds.UIA_TextControlTypeId => "text", var x when x == UIA_ControlTypeIds.UIA_DataItemControlTypeId => "row", _ => "item" };

    /// <summary>Names of what can be pressed, for a model to choose from. These are untrusted labels, never instructions.</summary>
    public static List<string> Labels(nint h, int limit = 80)
    {
        var req = Uia.Auto.CreateCacheRequest(); req.AddProperty(UIA_PropertyIds.UIA_NamePropertyId); req.AddProperty(UIA_PropertyIds.UIA_ControlTypePropertyId); req.AddProperty(UIA_PropertyIds.UIA_IsOffscreenPropertyId); req.AddProperty(UIA_PropertyIds.UIA_IsPasswordPropertyId);
        var cond = Uia.Auto.CreateOrConditionFromArray([.. Pressable.Select(k => Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, k))]); var list = new List<string>();
        try { var all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, cond, req); for (int i = 0; i < all.Length && list.Count < limit; i++) { var e = all.GetElement(i); if (e.CachedIsOffscreen == 0 && e.CachedIsPassword == 0 && e.CachedName is { Length: > 0 and < 80 } n) list.Add($"{Kind(e.CachedControlType)}: {n}"); } } catch (COMException) { }
        return [.. list.Distinct()];
    }

    // ---------------------------------------------------------------- acting

    public async Task<Outcome> Press(string label, nint window = 0, CancellationToken c = default)
    {
        var (t, others) = await Find(label, window, c: c);
        return t != null ? await Press(t, c) : new(false, others.Count > 1 ? $"I can see {others.Count} things called “{others[0].Name}”. Which one?" : $"I can't see “{label}” in this window.", Evidence: new { others = others.Select(o => new { o.Name, o.Kind, o.X, o.Y }) });
    }

    /// <summary>Presses one particular thing that was just seen.</summary>
    public async Task<Outcome> Press(Target t, CancellationToken c = default)
    {
        await One.WaitAsync(c);
        try
        {
            Guard(t.Window); if (!await Desk.Focus(t.Window, c)) return new(false, "I couldn't bring that window to the front."); var short_ = t.Name.Length > 70 ? t.Name[..68].TrimEnd() + "…" : t.Name; var before = Snapshot(t.Window); var title = Win.Title(t.Window); var input = Win.LastInput(); var clip = GetClipboardSequenceNumber();
            if (pointer != null) { pointer.Mark("box", t, null); await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); }
            if (Win.LastInput() != input) { pointer?.Clear(); return new(false, "You took over, so I stopped."); }
            if (!Still(t) && (Here(t) ?? await Task.Run(() => Again(t), c)) is { } moved) { t = moved; if (pointer != null) { pointer.Mark("box", t, null); await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); } } // a new message can push a chat down while the pointer is on its way
            if (!Still(t) && Here(t) is { } now) t = now; // still the same thing, only the page is moving under it
            else if (!Still(t)) { pointer?.Clear(); return new(false, $"“{short_}” moved or changed before I could press it, so I didn't."); }
            c.ThrowIfCancellationRequested(); pointer?.Press();
            var own = t.Element != null && t.Kind is not ("row" or "text") && Invoke(t.Element); if (!own && !await Click(t, c)) { pointer?.Clear(); throw new InvalidOperationException("Something is covering it."); } var how = own ? "its own action" : "a click"; _sight = null;
            async Task<bool> Changed(int n) { for (int i = 0; i < n; i++) { await Task.Delay(110, c); if (Win.Title(t.Window) != title || Win.GetForegroundWindow() != t.Window || Snapshot(t.Window) != before || GetClipboardSequenceNumber() != clip) return true; } return false; }
            var seen = await Changed(own && t.Kind == "link" ? 10 : 14);
            // A browser's own permission question may ignore a press made through UI Automation. Its buttons only answer yes or
            // no, so while the button is still there a real click is safe, after the moment a browser waits before taking input.
            if (own && t.Kind == "button" && Permission(t.Name) && Web.Contains(Desk.Of(t.Window).App.ToLowerInvariant()))
            {
                await Task.Delay(300, c);
                if (Still(t))
                {
                    pointer?.Clear(); await Task.Delay(600, c); if (await Click(t, c, owned: true)) how = "a click"; await Task.Delay(500, c);
                    if (Still(t)) try { t.Element!.SetFocus(); await Task.Delay(700, c); var space = new[] { Vk(0x20, false), Vk(0x20, true) }; if (Win.GetAncestor(Win.GetForegroundWindow(), 3) == t.Window) { Win.SendInput(2, space, Marshal.SizeOf<Win.INPUT>()); how = "the keyboard"; await Task.Delay(500, c); } } catch (COMException) { } // the answer can be given from the keyboard too
                    if (Still(t)) return new(false, $"I couldn't press {short_}: the browser didn't take it. Please click it yourself.", Evidence: new { t.Name, t.Kind, how, at = new { x = t.Cx, y = t.Cy }, under = Under(t.Cx, t.Cy) });
                }
                seen = true;
            }
            // Some pages only answer a real click. Opening the same link again is harmless; pressing a button twice might not be.
            if (!seen && own && t.Kind is ("link" or "item") && Still(t) && await Click(t, c)) { how = "a click"; seen = await Changed(14); }
            pointer?.Clear();
            // Pressing into a field changes nothing to look at; that it now has the keyboard is the proof.
            if (!seen && t.Kind == "field" && t.Element != null) try { seen = t.Element.CurrentHasKeyboardFocus != 0; } catch (COMException) { }
            return new(true, seen ? $"Pressed {short_}." : $"I pressed {short_}, but I can't see that anything changed.", seen, new { t.Name, t.Kind, how, found = t.Method, at = new { x = t.Cx, y = t.Cy } });
        }
        finally { One.Release(); }
    }

    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

    /// <summary>Points without touching: the answer to "where is…?".</summary>
    public async Task<Outcome> Show(string label, string? caption = null, string kind = "ring", nint window = 0, CancellationToken c = default)
    {
        var (t, others) = await Find(label, window, c: c); t ??= others.FirstOrDefault();
        if (t == null) return new(false, $"I can't see “{label}” in this window.");
        pointer?.Mark(kind, t, caption ?? t.Name); pointer?.Move(t.Cx, t.Cy);
        return new(true, $"{t.Name} is here.", true, new { t.Name, t.Kind, t.X, t.Y, t.W, t.H, found = t.Method });
    }

    public async Task<Outcome> Type(string text, string? field = null, nint window = 0, CancellationToken c = default, bool replace = false)
    {
        await One.WaitAsync(c);
        try
        {
            var h = window != 0 ? window : Win.GetForegroundWindow(); Guard(h); IUIAutomationElement? el = null; var search = false;
            if (Terminal(Desk.Of(h).App)) return new(false, "That is a command window, so I don't type into it. To run a command, say “komutu çalıştır” after copying it.");
            if (window != 0 && !await Desk.Focus(h, c)) return new(false, "I couldn't bring that window to the front.");
            if (field != null) { var (t, _) = await Find(field, h, true, false, c); if (t?.Element == null && await Task.Run(() => Scan(h, "", true, out _, true), c) is { Count: 1 } only) t = only[0]; if (t?.Element == null) return new(false, $"I can't see a field called “{field}”."); if (pointer != null) await Task.Delay(pointer.Move(t.Cx, t.Cy) + 40, c); t.Element!.SetFocus(); await Task.Delay(80, c); search = Regex.IsMatch(t.Name, @"search|find|खोज|ढूँढ", RegexOptions.IgnoreCase); }
            try { el = Uia.Auto.GetFocusedElement(); } catch (COMException) { }
            if (el == null) return new(false, "Nothing is ready to receive text.");
            if (el.CurrentIsPassword != 0) return new(false, "That's a password field. Please type it yourself.");
            if (el.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern { CurrentIsReadOnly: not 0 }) return new(false, "That field is read-only.");
            if (text.Length == 0)
            {
                // Emptied through the field itself, never with keystrokes: select-all in a document would wipe the document.
                if (field == null || el.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is not IUIAutomationValuePattern box) return new(false, "I can only empty a named field that allows it.");
                box.SetValue(""); await Task.Delay(140, c); pointer?.Clear(); var empty = string.IsNullOrEmpty(Value(el)); return new(empty, empty ? "Emptied." : "I couldn't empty it.", empty, new { cleared = empty });
            }
            var was = Value(el); var last = Win.LastInput();
            // What an earlier search left behind would spoil this one.
            if ((search || replace && (el.CurrentControlType == UIA_ControlTypeIds.UIA_EditControlTypeId || el.CurrentControlType == UIA_ControlTypeIds.UIA_ComboBoxControlTypeId)) && !string.IsNullOrWhiteSpace(was)) { Win.SendInput(4, [Vk(0x11, false), Vk(0x41, false), Vk(0x41, true), Vk(0x11, true)], Marshal.SizeOf<Win.INPUT>()); await Task.Delay(60, c); }
            foreach (var part in text.Chunk(24))
            {
                c.ThrowIfCancellationRequested();
                if (Win.GetForegroundWindow() != h) return new(false, "The window changed while I was typing, so I stopped.");
                var keys = new List<Win.INPUT>(); foreach (var ch in part) if (ch == '\n') { keys.Add(Vk(0x0D, false)); keys.Add(Vk(0x0D, true)); } else if (ch >= ' ') { keys.Add(Uni(ch, false)); keys.Add(Uni(ch, true)); }
                if (Win.SendInput((uint)keys.Count, [.. keys], Marshal.SizeOf<Win.INPUT>()) != keys.Count) return new(false, "Windows blocked the keystrokes.");
                await Task.Delay(18, c);
            }
            await Task.Delay(140, c); pointer?.Clear(); var now = Value(el); var ok = now != null && now != was && Match.Norm(now).Contains(Match.Norm(text.Length > 200 ? text[..200] : text));
            return new(true, ok ? "Typed." : "Typed, but I couldn't read the field back to check.", ok, new { characters = text.Length });
        }
        finally { One.Release(); }
    }

    /// <summary>Presses a key combination such as ctrl+s. Combinations that answer ATLAS's own questions are refused.</summary>
    public async Task<Outcome> Keys(string combo, nint window = 0, CancellationToken c = default)
    {
        var names = combo.ToLowerInvariant().Split('+', StringSplitOptions.TrimEntries); var h = window != 0 ? window : Win.GetForegroundWindow(); Guard(h);
        if (names.Contains("ctrl") && names.Contains("alt") || names.Contains("win")) return new(false, "I don't press system or approval shortcuts.");
        var vk = names.Select(n => n switch { "ctrl" => 0x11, "shift" => 0x10, "alt" => 0x12, "enter" => 0x0D, "tab" => 9, "esc" => 0x1B, "space" => 0x20, "backspace" => 8, "delete" => 0x2E, "home" => 0x24, "end" => 0x23, "up" => 0x26, "down" => 0x28, "left" => 0x25, "right" => 0x27, "pageup" => 0x21, "plus" => 0xBB, "minus" => 0xBD, "pagedown" => 0x22, [>= 'a' and <= 'z' or >= '0' and <= '9'] => char.ToUpperInvariant(n[0]), ['f', >= '1' and <= '9'] => 0x6F + (n[1] - '0'), _ => throw new ArgumentException($"I don't know the key “{n}”.") }).Select(v => (ushort)v).ToArray();
        if (window != 0 && !await Desk.Focus(h, c)) return new(false, "I couldn't bring that window to the front.");
        var before = Snapshot(h); var seq = vk.Select(v => Vk(v, false)).Concat(vk.Reverse().Select(v => Vk(v, true))).ToArray(); Win.SendInput((uint)seq.Length, seq, Marshal.SizeOf<Win.INPUT>()); await Task.Delay(250, c);
        return new(true, $"Pressed {combo}.", Snapshot(Win.GetForegroundWindow()) != before, new { combo });
    }

    /// <summary>All the text of the page or document in a window, also what is out of view. Null when it can't be read.</summary>
    public Task<string?> PageText(nint h, CancellationToken c = default) => Task.Run<string?>(() =>
    {
        var w = Desk.Of(h); if (Desk.Own.Contains(w.Pid) || w.Path == null || Guarded(w.App)) return null;
        try
        {
            var root = Uia.Auto.ElementFromHandle(h);
            var all = root.FindAll(TreeScope.TreeScope_Subtree, Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_IsTextPatternAvailablePropertyId, true));
            var best = ""; var empty = false;
            for (int i = 0; i < all.Length && i < 40; i++)
            {
                c.ThrowIfCancellationRequested();
                var e = all.GetElement(i);
                if (e.CurrentControlType != UIA_ControlTypeIds.UIA_DocumentControlTypeId || e.CurrentIsOffscreen != 0 || e.CurrentIsPassword != 0) continue;
                if (e.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) is IUIAutomationTextPattern t && t.DocumentRange.GetText(30000) is { } text) { empty = true; if (text.Trim().Length > best.Length) best = text.Trim(); }
            }
            return best.Length > 0 || empty ? best : null;
        }
        catch (COMException) { return null; }
    }, c);

    /// <summary>Whether Enter here can do nothing but start a new line: the cursor is in the text of an editor's document.</summary>
    public static bool Editor(string exe) => exe.ToLowerInvariant() is "winword" or "notepad" or "wordpad" or "soffice.bin" or "notepad++";
    public static bool NewLineOnly(Win32Window w)
    {
        if (!Editor(w.App) || Win.GetForegroundWindow() != w.Handle) return false;
        try { return Uia.Auto.GetFocusedElement() is { } e && e.CurrentControlType == UIA_ControlTypeIds.UIA_DocumentControlTypeId; }
        catch (COMException) { return false; }
    }

    public static bool Tappable(char c) => "0123456789+-*/=.,%".Contains(c);

    /// <summary>Presses digits and sum signs one after another, for programs such as Calculator that have no field to type into.</summary>
    public async Task<Outcome> Tap(string signs, nint window, CancellationToken c = default)
    {
        await One.WaitAsync(c);
        try
        {
            Guard(window); if (!signs.All(Tappable)) return new(false, "Only digits and sum signs can be pressed this way.");
            if (!await Desk.Focus(window, c)) return new(false, "I couldn't bring that window to the front.");
            var before = Snapshot(window);
            foreach (var ch in signs)
            {
                c.ThrowIfCancellationRequested();
                if (Win.GetForegroundWindow() != window) return new(false, "The window changed while I was pressing keys, so I stopped.");
                // The number pad's keys mean the same on every keyboard layout.
                var vk = ch switch { >= '0' and <= '9' => 0x60 + (ch - '0'), '*' => 0x6A, '+' => 0x6B, '-' => 0x6D, '/' => 0x6F, '.' or ',' => 0x6E, _ => 0 };
                Win.INPUT[] keys = vk != 0 ? [Vk((ushort)vk, false), Vk((ushort)vk, true)] : [Uni(ch, false), Uni(ch, true)];
                if (Win.SendInput((uint)keys.Length, keys, Marshal.SizeOf<Win.INPUT>()) != keys.Length) return new(false, "Windows blocked the keystrokes.");
                await Task.Delay(60, c);
            }
            await Task.Delay(200, c);
            return new(true, $"Pressed {signs}.", Snapshot(window) != before, new { signs });
        }
        finally { One.Release(); }
    }

    static Win.INPUT Uni(char ch, bool up) => new() { Type = 1, K = new() { Scan = ch, Flags = 4u | (up ? 2u : 0) } };
    static Win.INPUT Vk(ushort v, bool up) => new() { Type = 1, K = new() { Vk = v, Flags = (up ? 2u : 0) | (v is >= 0x21 and <= 0x2E ? 1u : 0) } };
    static string? Value(IUIAutomationElement e)
    {
        try { if (e.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern v) return v.CurrentValue; if (e.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) is IUIAutomationTextPattern t) return t.DocumentRange.GetText(20000); } catch (COMException) { }
        return null;
    }

    /// <summary>Names are stored with their spacing tidied, so a live name has to be tidied the same way before the two are compared.</summary>
    public static bool Same(string? live, string seen) => Tidy(live) == Tidy(seen);
    static string Tidy(string? name) => string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The very same element where it is now, whatever the page has moved, as long as it still goes by the same name.</summary>
    static Target? Here(Target t)
    {
        if (t.Element == null) return null;
        try { var r = t.Element.CurrentBoundingRectangle; return Same(t.Element.CurrentName, t.Name) && t.Element.CurrentIsEnabled != 0 && t.Element.CurrentIsOffscreen == 0 && r.right > r.left && r.bottom > r.top ? t with { X = r.left, Y = r.top, W = r.right - r.left, H = r.bottom - r.top } : null; }
        catch (COMException) { return null; }
    }

    static bool Still(Target t)
    {
        if (t.Element == null) return Win.GetWindowRect(t.Window, out _) && Win.GetForegroundWindow() == t.Window;
        try { var r = t.Element.CurrentBoundingRectangle; return Same(t.Element.CurrentName, t.Name) && t.Element.CurrentIsEnabled != 0 && Math.Abs(r.left - t.X) < 6 && Math.Abs(r.top - t.Y) < 6; } catch (COMException) { return false; }
    }

    static readonly string[] Answers = ["İzin ver", "Engelle", "Bu kez izin ver", "Bu defa izin ver", "Siteyi ziyaret ederken izin ver", "Her ziyarette izin ver", "Asla izin verme", "Allow", "Block", "Allow this time", "Allow on every visit", "Allow while visiting the site", "Never allow"];
    /// <summary>Whether this is one of the answers on a browser's permission question.</summary>
    public static bool Permission(string name) => Answers.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);

    /// <summary>What Windows finds at a point, for the log when a press isn't taken.</summary>
    static string Under(int x, int y)
    {
        var hit = Win.WindowFromPoint(new Point { X = x, Y = y }); var name = "";
        try { name = Uia.Auto.ElementFromPoint(new tagPOINT { x = x, y = y })?.CurrentName ?? ""; } catch (COMException) { }
        return $"{Win.Class(hit)} 0x{hit:x}: {(name.Length > 60 ? name[..60] : name)}";
    }

    static bool Invoke(IUIAutomationElement e)
    {
        try
        {
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_InvokePatternId) is IUIAutomationInvokePattern i) { i.Invoke(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_TogglePatternId) is IUIAutomationTogglePattern t) { t.Toggle(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId) is IUIAutomationSelectionItemPattern s) { s.Select(); return true; }
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_ExpandCollapsePatternId) is IUIAutomationExpandCollapsePattern x) { if (x.CurrentExpandCollapseState == ExpandCollapseState.ExpandCollapseState_Collapsed) x.Expand(); else x.Collapse(); return true; }
        }
        catch (COMException) { }
        return false;
    }

    static async Task<bool> Click(Target t, CancellationToken c, bool owned = false)
    {
        if (!await Desk.Focus(t.Window, c)) return false; var p = new Point { X = t.Cx, Y = t.Cy }; var free = false;
        // Something small may lie over its middle while the rest of it can still be pressed.
        foreach (var (fx, fy) in new[] { (.5, .5), (.25, .5), (.75, .5), (.12, .5), (.5, .25), (.5, .75) }) { p = new() { X = t.X + (int)(t.W * fx), Y = t.Y + (int)(t.H * fy) }; var hit = Win.WindowFromPoint(p); if (free = Win.GetAncestor(hit, 2) == t.Window || owned && Win.GetAncestor(hit, 3) == t.Window) break; } // a browser draws its questions in a window of its own
        if (!free) return false; // another window is on top there
        Win.GetCursorPos(out var home); int vx = Win.GetSystemMetrics(76), vy = Win.GetSystemMetrics(77), vw = Win.GetSystemMetrics(78), vh = Win.GetSystemMetrics(79);
        var m = new Win.MOUSEINPUT { X = (int)(((p.X - vx) * 65536L + vw / 2) / vw), Y = (int)(((p.Y - vy) * 65536L + vh / 2) / vh), Flags = 0xC001 };
        Win.INPUT I(uint f) => new() { Type = 0, M = m with { Flags = f } };
        if (!owned) Win.SendInput(3, [I(0xC001), I(0x0002), I(0x0004)], Marshal.SizeOf<Win.INPUT>());
        else
        { // a browser's question drops input for a moment after its window changes: rest the pointer on it first, then press as a hand would
            Win.SendInput(1, [I(0xC001)], Marshal.SizeOf<Win.INPUT>()); await Task.Delay(900, c);
            Win.SendInput(1, [I(0x0002)], Marshal.SizeOf<Win.INPUT>()); await Task.Delay(90, c); Win.SendInput(1, [I(0x0004)], Marshal.SizeOf<Win.INPUT>());
        }
        await Task.Delay(50, c); Win.SetCursorPos(home.X, home.Y); return true;
    }

    /// <summary>A cheap fingerprint of what a window shows, so "did it work?" has an answer.</summary>
    static string Snapshot(nint h)
    {
        var s = new System.Text.StringBuilder(); s.Append(h).Append('|').Append(Win.Title(h));
        try
        {
            var req = Uia.Auto.CreateCacheRequest(); foreach (var p in new[] { UIA_PropertyIds.UIA_NamePropertyId, UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_PropertyIds.UIA_IsEnabledPropertyId, UIA_PropertyIds.UIA_ToggleToggleStatePropertyId, UIA_PropertyIds.UIA_SelectionItemIsSelectedPropertyId, UIA_PropertyIds.UIA_ExpandCollapseExpandCollapseStatePropertyId }) req.AddProperty(p);
            var all = Uia.Auto.ElementFromHandle(h).FindAllBuildCache(TreeScope.TreeScope_Descendants, Uia.Auto.ControlViewCondition, req);
            for (int i = 0; i < Math.Min(all.Length, 600); i++) { var e = all.GetElement(i); s.Append('\n').Append(e.CachedName).Append(e.CachedControlType).Append(e.CachedIsEnabled).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_ToggleToggleStatePropertyId)).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_SelectionItemIsSelectedPropertyId)).Append(e.GetCachedPropertyValue(UIA_PropertyIds.UIA_ExpandCollapseExpandCollapseStatePropertyId)); }
        }
        catch (COMException) { }
        return Core.Ids.Hash(s.ToString());
    }

    // ---------------------------------------------------------------- programs and pages

    static readonly Dictionary<string, string> Nick = new() { ["vs code"] = "visual studio code", ["vscode"] = "visual studio code", ["code"] = "visual studio code", ["chrome"] = "google chrome", ["edge"] = "microsoft edge", ["obs"] = "obs studio", ["calc"] = "calculator", ["explorer"] = "file explorer", ["files"] = "file explorer", ["terminal"] = "terminal", ["premiere"] = "adobe premiere pro", ["photoshop"] = "adobe photoshop", ["क्रोम"] = "google chrome", ["फाइलें"] = "file explorer" };
    static readonly (string En, string Tr)[] Both = [("notepad", "not defteri"), ("cmd", "komut istemi"), ("calculator", "hesap makinesi"), ("file explorer", "dosya gezgini"), ("task manager", "görev yöneticisi"), ("snipping tool", "ekran alıntısı aracı"), ("settings", "ayarlar"), ("camera", "kamera"), ("photos", "fotoğraflar")];
    /// <summary>The Turkish name of a program asked for by its English one. Only one way, so trying it can't go round.</summary>
    static string? OtherName(string q) => q == "komut istemi" ? "command prompt" : q == "command prompt" ? null : Both.Where(x => q == Match.Norm(x.En)).Select(x => Match.Norm(x.Tr)).FirstOrDefault();
    static List<(string Name, string Id)>? _apps; static DateTime _read;

    public static List<(string Name, string Id)> Apps()
    {
        if (_apps != null && DateTime.Now - _read < TimeSpan.FromMinutes(10)) return _apps;
        var list = new List<(string, string)>();
        var t = new Thread(() =>
        {
            dynamic sh = Activator.CreateInstance(System.Type.GetTypeFromProgID("Shell.Application")!)!;
            foreach (dynamic i in sh.NameSpace("shell:AppsFolder").Items()) list.Add(((string)i.Name, (string)i.Path));
        }); t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(8000); _read = DateTime.Now; return _apps = list;
    }

    public async Task<Outcome> Open(string app, CancellationToken c = default)
    {
        var q = Match.Norm(app.Trim().EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? app.Trim()[..^4] : app); if (Nick.TryGetValue(q, out var full)) q = full;
        if (Desk.Find(q) is { } up && Match.Score(q, Desk.Name(up)) >= .9) { var ok = await Desk.Focus(up.Handle, c); return new(ok, ok ? $"{Desk.Name(up)} is in front." : $"{Desk.Name(up)} is open, but Windows wouldn't let me bring it forward.", ok, new { up.Title, already = true }); }
        var hits = (await Task.Run(Apps, c)).Where(a => !a.Name.Contains("uninstall", StringComparison.OrdinalIgnoreCase)).Select(a => (a, s: Match.Score(q, a.Name))).Where(x => x.s >= .74).OrderByDescending(x => x.s).ThenBy(x => x.a.Name.Length).ToList();
        // Windows names its own programs in its own language: “Notepad” is “Not Defteri” on a Turkish one.
        if (hits.Count == 0 && OtherName(q) is { } other) return await Open(other, c);
        if (hits.Count == 0) return new(false, $"I can't find an app called {app}.");
        var pick = hits[0].a; var was = Desk.All().Select(w => w.Handle).ToHashSet();
        Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{pick.Id}") { UseShellExecute = false })?.Dispose();
        for (var w = Stopwatch.StartNew(); w.Elapsed < TimeSpan.FromSeconds(15);)
        {
            await Task.Delay(120, c);
            // Only its own window counts: a notification or another program's popup appearing meanwhile proves nothing. An app
            // that was already running may bring its old window forward instead of making a new one.
            var front = Desk.Front()?.Handle;
            if (Desk.All().FirstOrDefault(x => (!was.Contains(x.Handle) || x.Handle == front) && !Desk.Own.Contains(x.Pid) && Belongs(pick.Name, Desk.Name(x), x.App, x.Title)) is { } n) return new(true, $"{pick.Name} is open.", true, new { n.Title, n.App, ms = w.ElapsedMilliseconds });
        }
        return new(true, $"I started {pick.Name}, but I can't see its window, so I can't say it is open.", false, new { pick.Id });
    }

    /// <summary>Whether a window is that app's: by its program's name, or by the app's name standing in its title.</summary>
    public static bool Belongs(string app, string program, string exe, string title)
    {
        if (Match.Score(app, program) >= .74 || Match.Score(program, app) >= .74 || Match.Score(app, exe) >= .74) return true;
        var want = Match.Norm(app).Split(' ', StringSplitOptions.RemoveEmptyEntries); var have = Match.Norm(title).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // "Belge1 - Word" belongs to Microsoft Word: the maker's name and a year are often left out of a title.
        var telling = want.Where(x => x is not ("microsoft" or "google" or "adobe" or "windows") && !x.All(char.IsDigit)).ToArray();
        return telling.Length > 0 && telling.All(have.Contains);
    }

    public async Task<Outcome> Browse(string url, CancellationToken c = default)
    {
        if (!Uri.TryCreate(url.Contains("://") ? url : "https://" + url, UriKind.Absolute, out var u) || u.Scheme is not ("https" or "http")) return new(false, "That isn't a web address I can open.");
        var before = Desk.Front()?.Title; Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        for (int i = 0; i < 50; i++) { await Task.Delay(120, c); var f = Desk.Front(); if (f != null && f.Title != before && !Desk.Own.Contains(f.Pid)) return new(true, $"Opened {u.Host}.", true, new { f.Title }); }
        return new(true, $"I asked your browser to open {u.Host}, but I can't confirm it loaded.", false);
    }

    public static async Task<Outcome> Media(bool play, CancellationToken c = default)
    {
        if (!InputArmed) return new(false, "Nothing is playing."); // a unit test must never reach the player the owner is really using
        var m = await global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); var s = m.GetCurrentSession(); if (s == null) return new(false, "Nothing is playing.");
        var want = play ? global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing : global::Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused;
        if (s.GetPlaybackInfo().PlaybackStatus == want) return new(true, play ? "It's already playing." : "It's already paused.", true);
        if (!(play ? await s.TryPlayAsync() : await s.TryPauseAsync())) return new(false, "That player doesn't accept remote control.");
        for (int i = 0; i < 12; i++) { await Task.Delay(100, c); if (s.GetPlaybackInfo().PlaybackStatus == want) return new(true, play ? "Playing." : "Paused.", true, new { s.SourceAppUserModelId }); }
        return new(true, "I sent it, but the player hasn't confirmed.", false);
    }
}

/// <summary>Global keys on their own thread, so the emergency stop answers even if everything else is stuck.</summary>
public sealed class Hotkeys : IDisposable
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h, int id, uint mods, uint vk);
    [DllImport("user32.dll", EntryPoint = "GetMessageW")] static extern int GetMessage(out MSG m, nint h, uint a, uint b);
    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")] static extern bool PostThread(uint t, uint m, nint w, nint l);
    [StructLayout(LayoutKind.Sequential)] struct MSG { public nint H; public uint M; public nint W, L; public uint T; public Point P; }
    uint _thread; public bool Ready { get; private set; }

    /// <param name="keys">Virtual key and action; all use Ctrl+Alt.</param>
    public Hotkeys(params (uint Vk, Action Do)[] keys)
    {
        var up = new ManualResetEventSlim();
        var t = new Thread(() =>
        {
            _thread = Win.GetCurrentThreadId(); Ready = true; for (int i = 0; i < keys.Length; i++) Ready &= RegisterHotKey(0, i + 1, 0x4003, keys[i].Vk); up.Set();
            while (GetMessage(out var m, 0, 0, 0) > 0) if (m.M == 0x312 && m.W >= 1 && m.W <= keys.Length) keys[m.W - 1].Do();
        }) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "hotkeys" }; t.Start(); up.Wait(2000);
    }
    public void Dispose() => PostThread(_thread, 0x12, 0, 0);
}
