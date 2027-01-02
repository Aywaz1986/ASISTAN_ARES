using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Interop.UIAutomationClient;

namespace Atlas.Hands;

/// <summary>Something the owner was seen doing while ATLAS was asked to watch.</summary>
public abstract record Observed;
/// <summary>A program came to the front.</summary>
public sealed record InApp(string App) : Observed;
public sealed record InFolder(string Path) : Observed;
public sealed record OpenedFile(string Path) : Observed;
public sealed record Clicked(string App, string Name) : Observed;
/// <summary>A field as it reads now. For a document, only what was added to it.</summary>
public sealed record Typed(string App, string Field, string Value, bool Document) : Observed;
public sealed record Shortcut(string App, string Combo) : Observed;
/// <summary>A digit or sum sign pressed where there is no field, as on a calculator.</summary>
public sealed record Tapped(string App, char Key) : Observed;
/// <summary>Something that was done but could not, or must not, be written down.</summary>
public sealed record Missed(string Why) : Observed;

/// <summary>
/// Watches the owner's mouse and keyboard, only between “beni izle” and “bitti”. What is kept is the name of what was
/// pressed, the text of the field typed into, shortcuts, and digits pressed outside a field: no pictures and nothing from a
/// password field, ATLAS itself, a password manager or a command window.
/// </summary>
public sealed class Watcher : IDisposable
{
    readonly Action<Observed> _say;
    readonly BlockingCollection<Raw> _queue = [];
    readonly Thread _hooks, _work;
    readonly ManualResetEventSlim _ready = new();
    uint _hookThread; bool _hooked; int _done;

    record struct Raw(bool Mouse, int Message, uint Vk, int X, int Y, bool Ctrl, bool Shift, bool Alt, bool Win, uint Time);

    /// <returns>Null when Windows won't let the mouse and keyboard be watched.</returns>
    public static IDisposable? Start(Action<Observed> say)
    {
        var w = new Watcher(say);
        if (w._ready.Wait(3000) && w._hooked) return w;
        w.Dispose(); return null;
    }

    Watcher(Action<Observed> say)
    {
        _say = say;
        _hooks = new(Hooks) { IsBackground = true, Name = "watch-hooks" }; _work = new(Work) { IsBackground = true, Name = "watch" };
        _hooks.Start(); _work.Start();
    }

    /// <summary>Stops watching. What was still waiting to be looked at is looked at first.</summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _done, 1) != 0) return;
        if (_hookThread != 0) PostThreadMessageW(_hookThread, 0x12, 0, 0);
        _hooks.Join(2000); _queue.CompleteAdding(); _work.Join(8000);
    }

    // ---------------------------------------------------------------- the hooks: note it down and get out of the way

    void Hooks()
    {
        bool lc = false, rc = false, ls = false, rs = false, la = false, ra = false, win = false;
        HookProc keyboard = (code, w, l) =>
        {
            if (code >= 0)
            {
                var k = Marshal.PtrToStructure<KBD>(l); var down = w == 0x100 || w == 0x104;
                if ((k.Flags & 0x10) == 0) // what programs type, ATLAS included, is not the owner
                {
                    switch (k.Vk) { case 0xA2 or 0x11: lc = down; break; case 0xA3: rc = down; break; case 0xA0 or 0x10: ls = down; break; case 0xA1: rs = down; break; case 0xA4 or 0x12: la = down; break; case 0xA5: ra = down; break; case 0x5B or 0x5C: win = down; break; }
                    // Right Alt is AltGr on a Turkish keyboard: it types @ and €, it is not a shortcut.
                    var altGr = ra; Add(new(false, down ? 0x100 : 0x101, k.Vk, 0, 0, !altGr && (lc || rc), ls || rs, la && !altGr, win, k.Time));
                }
            }
            return CallNextHookEx(0, code, w, l);
        };
        HookProc mouse = (code, w, l) =>
        {
            if (code >= 0 && (w == 0x201 || w == 0x204))
            {
                var m = Marshal.PtrToStructure<MS>(l);
                if ((m.Flags & 1) == 0) Add(new(true, (int)w, 0, m.X, m.Y, false, false, false, false, m.Time));
            }
            return CallNextHookEx(0, code, w, l);
        };
        PeekMessageW(out _, 0, 0, 0, 0); // makes the queue the quit message goes to
        _hookThread = Atlas.Hands.Win.GetCurrentThreadId();
        var module = GetModuleHandleW(null);
        var kh = SetWindowsHookExW(13, keyboard, module, 0); var mh = SetWindowsHookExW(14, mouse, module, 0);
        _hooked = kh != 0 && mh != 0; _ready.Set();
        if (_hooked) while (GetMessageW(out _, 0, 0, 0) > 0) { }
        if (kh != 0) UnhookWindowsHookEx(kh); if (mh != 0) UnhookWindowsHookEx(mh);
        GC.KeepAlive(keyboard); GC.KeepAlive(mouse);
    }

    void Add(Raw r) { try { if (!_queue.IsAddingCompleted) _queue.Add(r); } catch (InvalidOperationException) { } }

    // ---------------------------------------------------------------- making sense of it

    nint _front, _settling; string _folderTitle = "";
    (string Id, string? Value)? _before;
    (string Id, string App, string Name, bool Document, string Start)? _field;
    Raw _lastClick; string? _lastItem;
    readonly HashSet<string> _told = [];

    void Work()
    {
        _front = Atlas.Hands.Win.GetForegroundWindow(); // where the owner already was is not something they did
        while (!_queue.IsCompleted)
        {
            try
            {
                if (_queue.TryTake(out var r, 200)) { if (r.Mouse) Mouse(r); else Key(r); }
                else if (!_queue.IsAddingCompleted) Look();
            }
            catch (Exception e) when (e is COMException or InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception) { Atlas.Core.Journal.Write("İZLEME", "bir adım okunamadı: " + e.GetType().Name); }
        }
    }

    void Tell(string why) { if (_told.Add(why)) _say(new Missed(why)); }

    static bool Shell(nint h, Win32Window w) => Atlas.Hands.Win.Class(h) is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd"
        || w.App.ToLowerInvariant() is "startmenuexperiencehost" or "searchhost" or "searchapp" or "shellexperiencehost" or "textinputhost";
    static bool DesktopWindow(nint h) => Atlas.Hands.Win.Class(h) is "Progman" or "WorkerW";
    static bool FileWindow(nint h) => Atlas.Hands.Win.Class(h) == "CabinetWClass";

    /// <summary>The window's program, or null when nothing done in it is to be noted.</summary>
    string? Noted(nint h, out Win32Window w)
    {
        w = Desk.Of(h);
        if (h == 0 || Desk.Own.Contains(w.Pid) || w.App.StartsWith("Atlas", StringComparison.OrdinalIgnoreCase) || Shell(h, w)) return null;
        if (w.Path == null) { Tell("Yönetici olarak çalışan pencereleri göremiyorum."); return null; }
        if (HandsService.Guarded(w.App)) { Tell("Parola ve güvenlik programlarında yaptıklarınızı kaydetmiyorum."); return null; }
        return HandsService.Called(w);
    }

    /// <summary>Between the owner's actions: has another program or folder come to the front, and what does the field they are in hold?</summary>
    void Look()
    {
        var h = Atlas.Hands.Win.GetForegroundWindow(); if (h == 0) return;
        if (h != _front)
        {
            // Only one that stays: windows flash by while a program starts.
            if (h != _settling) { _settling = h; return; }
            _front = h; _field = null; _folderTitle = ""; Entered(h);
        }
        else if (FileWindow(h) && Atlas.Hands.Win.Title(h) != _folderTitle) Entered(h);
        if (_field == null && Focused() is { } f) _before = (f.Id, f.Password ? null : Text(f.Element));
    }

    void Entered(nint h)
    {
        if (DesktopWindow(h) || Noted(h, out _) is not { } app) return;
        if (!FileWindow(h)) { _say(new InApp(app)); return; }
        var title = Atlas.Hands.Win.Title(h); var first = _folderTitle.Length == 0; _folderTitle = title;
        if (FolderOf(h, title) is { } path) _say(new InFolder(path)); else if (first) _say(new InApp(app));
    }

    void Mouse(Raw r)
    {
        var at = new Point { X = r.X, Y = r.Y }; var h = Atlas.Hands.Win.GetAncestor(Atlas.Hands.Win.WindowFromPoint(at), 2);
        var twice = r.Time - _lastClick.Time <= GetDoubleClickTime() && Math.Abs(r.X - _lastClick.X) < 6 && Math.Abs(r.Y - _lastClick.Y) < 6;
        _lastClick = twice ? default : r;
        if (Noted(h, out var w) is not { } app) return;
        _field = null;
        if (r.Message == 0x204) { Tell("Sağ tık kaydedilmiyor."); return; }
        var e = Uia.Auto.ElementFromPoint(new tagPOINT { x = r.X, y = r.Y });
        var walker = Uia.Auto.ControlViewWalker;
        for (var up = 0; e != null && up < 5; up++, e = walker.GetParentElement(e))
        {
            if (e.CurrentIsPassword != 0) return;
            var type = e.CurrentControlType; var name = (e.CurrentName ?? "").Trim();
            // Typing into it will say which field it was.
            if (type == UIA_ControlTypeIds.UIA_EditControlTypeId || type == UIA_ControlTypeIds.UIA_DocumentControlTypeId) return;
            if (type == UIA_ControlTypeIds.UIA_WindowControlTypeId) break;
            if (name.Length == 0 || !HandsService.Pressable.Contains(type)) continue;
            var item = type == UIA_ControlTypeIds.UIA_ListItemControlTypeId || type == UIA_ControlTypeIds.UIA_DataItemControlTypeId;
            if (item && (DesktopWindow(h) || FileWindow(h)))
            {
                // One click only picks it; two open it. A folder shows up by itself when the window goes there.
                if (twice && _lastItem == name) { var folder = DesktopWindow(h) ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) : FolderOf(h, Atlas.Hands.Win.Title(h)); if (folder != null && FileNamed(folder, name) is { } path) _say(new OpenedFile(path)); }
                _lastItem = name; return;
            }
            if (name.Length > 100) break;
            _say(new Clicked(app, name)); return;
        }
        if (!DesktopWindow(h)) Tell($"{app} içinde adı olmayan bir yere tıkladınız, o adım kaydedilmedi.");
    }

    static string? FileNamed(string folder, string name)
    {
        try
        {
            var exact = Path.Combine(folder, name); if (File.Exists(exact)) return exact;
            if (Directory.Exists(exact)) return null;
            // Windows often hides the ending; only one file may answer to the name.
            var same = Directory.EnumerateFiles(folder).Where(f => Path.GetFileNameWithoutExtension(f).Equals(name, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
            return same.Count == 1 && !same[0].EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? same[0] : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    static readonly Dictionary<uint, string> Named = new() { [0x0D] = "enter", [0x1B] = "esc", [0x2E] = "delete", [8] = "backspace", [9] = "tab", [0x20] = "space", [0x24] = "home", [0x23] = "end", [0x25] = "left", [0x26] = "up", [0x27] = "right", [0x28] = "down", [0x21] = "pageup", [0x22] = "pagedown", [0xBB] = "plus", [0xBD] = "minus" };
    static string? KeyName(uint vk) => Named.TryGetValue(vk, out var n) ? n : vk is >= 'A' and <= 'Z' or >= '0' and <= '9' ? char.ToLowerInvariant((char)vk).ToString() : vk is >= 0x60 and <= 0x69 ? (vk - 0x60).ToString() : vk is >= 0x70 and <= 0x78 ? "f" + (vk - 0x6F) : null;
    /// <summary>The digit or sum sign this key gives on the window's keyboard layout, or null.</summary>
    static char? Sign(uint vk, bool shift, nint window)
    {
        if (vk is >= 0x60 and <= 0x69) return (char)('0' + (vk - 0x60));
        if (vk is 0x6A or 0x6B or 0x6D or 0x6E or 0x6F) return vk switch { 0x6A => '*', 0x6B => '+', 0x6D => '-', 0x6E => ',', _ => '/' };
        var state = new byte[256]; if (shift) state[0x10] = 0x80;
        var letters = new char[4]; var layout = GetKeyboardLayout(GetWindowThreadProcessId(window, 0));
        return ToUnicodeEx(vk, 0, state, letters, letters.Length, 4, layout) == 1 && HandsService.Tappable(letters[0]) ? letters[0] : null;
    }

    static bool Modifier(uint vk) => vk is 0x10 or 0x11 or 0x12 or 0x14 or (>= 0xA0 and <= 0xA5) or 0x5B or 0x5C;

    void Key(Raw r)
    {
        var down = r.Message == 0x100; if (Modifier(r.Vk)) return;
        var h = Atlas.Hands.Win.GetForegroundWindow();
        if (Noted(h, out var w) is not { } app) return;
        // Ctrl+Alt is ATLAS's own: opening its bar or answering it is not part of the job.
        if (r.Win || r.Ctrl && r.Alt) return;
        var f = Focused();
        if (HandsService.Terminal(w.App)) { Tell("Komut penceresine yazılanları kaydetmiyorum; onun için komut adımı ekleyin."); return; }
        if (f is { Password: true }) { Tell("Parola alanına yazılanı kaydetmedim."); _field = null; return; }
        var key = KeyName(r.Vk); var editing = f is { Editable: true };
        // Inside a field these change its text, which is read as it is.
        var edit = editing && (r.Ctrl && !r.Alt && key is "a" or "c" or "v" or "x" or "z" or "y" or "backspace" or "delete" or "left" or "right" or "home" or "end" || !r.Ctrl && !r.Alt && key is "backspace" or "delete" or "home" or "end" or "left" or "right" or "up" or "down");
        // In a document Enter only starts a new line, which is read with the rest of the text.
        var line = key == "enter" && !r.Ctrl && !r.Alt && f is { Editable: true, Document: true };
        var command = !edit && !line && (r.Ctrl || r.Alt || key is "enter" or "esc" || key is ['f', _, ..] || !editing && key == "delete");
        if (r.Alt && key == "tab") return;
        if (command)
        {
            if (!down) return;
            if (key == "enter" && r.Shift && !r.Ctrl && editing) return;
            _field = null;
            if (key == null) { Tell("Bazı kısayolları kaydedemiyorum."); return; }
            _say(new Shortcut(app, (r.Ctrl ? "ctrl+" : "") + (r.Alt ? "alt+" : "") + (r.Shift && (r.Ctrl || r.Alt || key != "enter") ? "shift+" : "") + key));
            return;
        }
        if (key is "tab") { _field = null; return; }
        if (!editing)
        {
            if (down && !r.Ctrl && !r.Alt && Sign(r.Vk, r.Shift, h) is { } sign) { _say(new Tapped(app, sign)); return; }
            if (down && key is { Length: 1 }) Tell("Bir yazı alanında olmayan tuş vuruşları kaydedilmez; düğmelere fareyle basın.");
            return;
        }
        var x = f!;
        if (down)
        {
            if (_field is not { } now || now.Id != x.Id) _field = (x.Id, app, x.Name, x.Document, _before is { } b && b.Id == x.Id ? b.Value ?? "" : x.Document ? Text(x.Element) ?? "" : "");
            return;
        }
        if (_field is not { } field || field.Id != x.Id) return;
        if (Text(x.Element) is not { } value) { Tell($"{app} içinde yazdığınız metni okuyamadım."); return; }
        var said = field.Document ? Added(field.Start, value) : value;
        _say(new Typed(field.App, field.Name, said, field.Document));
    }

    /// <summary>What is in the new text that was not in the old: everything between the part they start and end with alike.</summary>
    public static string Added(string was, string now)
    {
        var start = 0; while (start < was.Length && start < now.Length && was[start] == now[start]) start++;
        var end = 0; while (end < was.Length - start && end < now.Length - start && was[^(end + 1)] == now[^(end + 1)]) end++;
        return now[start..(now.Length - end)].Replace("\r\n", "\n").Replace('\r', '\n');
    }

    sealed record Field(string Id, string Name, bool Document, bool Editable, bool Password, IUIAutomationElement Element);

    static Field? Focused()
    {
        try
        {
            var e = Uia.Auto.GetFocusedElement(); if (e == null) return null;
            var type = e.CurrentControlType; var doc = type == UIA_ControlTypeIds.UIA_DocumentControlTypeId;
            var editable = doc || type == UIA_ControlTypeIds.UIA_EditControlTypeId || type == UIA_ControlTypeIds.UIA_ComboBoxControlTypeId;
            if (e.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern { CurrentIsReadOnly: not 0 }) editable = false;
            return new(string.Join('.', (int[])e.GetRuntimeId()), (e.CurrentName ?? "").Trim(), doc, editable, e.CurrentIsPassword != 0, e);
        }
        catch (COMException) { return null; }
    }

    static string? Text(IUIAutomationElement e)
    {
        try { if (e.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern v) return v.CurrentValue; if (e.GetCurrentPattern(UIA_PatternIds.UIA_TextPatternId) is IUIAutomationTextPattern t) return t.DocumentRange.GetText(20000); } catch (COMException) { }
        return null;
    }

    /// <summary>The folder a File Explorer window is showing; null for places that are not folders on disk.</summary>
    static string? FolderOf(nint h, string title)
    {
        string? found = null;
        var t = new Thread(() =>
        {
            try
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
                var shown = new List<string>();
                foreach (dynamic w in shell.Windows()) if (w != null && (nint)(long)w!.HWND == h) shown.Add((string)w!.Document.Folder.Self.Path);
                // With several tabs the title names the one that is shown.
                found = shown.Count == 1 ? shown[0] : shown.FirstOrDefault(p => title.StartsWith(Path.GetFileName(p.TrimEnd('\\')), StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException) { }
        });
        t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(2000);
        return found != null && Directory.Exists(found) ? found : null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, [Out] char[] letters, int size, uint flags, nint layout);
    [DllImport("user32.dll")] static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, nint process);
    delegate nint HookProc(int code, nint w, nint l);
    [StructLayout(LayoutKind.Sequential)] struct KBD { public uint Vk, Scan, Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] struct MS { public int X, Y; public uint Data, Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public nint Window; public uint Message; public nint W, L; public uint Time; public int X, Y; }
    [DllImport("user32.dll", SetLastError = true)] static extern nint SetWindowsHookExW(int id, HookProc f, nint module, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(nint h);
    [DllImport("user32.dll")] static extern nint CallNextHookEx(nint h, int code, nint w, nint l);
    [DllImport("user32.dll")] static extern int GetMessageW(out MSG m, nint h, uint from, uint to);
    [DllImport("user32.dll")] static extern bool PeekMessageW(out MSG m, nint h, uint from, uint to, uint remove);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, nint w, nint l);
    [DllImport("user32.dll")] static extern uint GetDoubleClickTime();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern nint GetModuleHandleW(string? name);
}
