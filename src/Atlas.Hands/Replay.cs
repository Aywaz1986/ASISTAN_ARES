using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Atlas.Hands;

/// <summary>Finding the same place again, for a step that was learned by watching.</summary>
public sealed partial class HandsService
{
    /// <summary>Password managers and security programs: nothing there is watched or pressed.</summary>
    public static bool Guarded(string exe) => Protected.Contains(exe.ToLowerInvariant());
    /// <summary>A command window. Typing into one would be running a command without its card.</summary>
    public static bool Terminal(string exe) => exe.ToLowerInvariant() is "cmd" or "powershell" or "powershell_ise" or "pwsh" or "windowsterminal" or "wt" or "conhost" or "openconsole" or "mintty" or "alacritty" or "wsl" or "bash";

    /// <summary>What a watched step calls the program. Store apps such as Calculator share one host, so their window says which they are.</summary>
    public static string Called(Win32Window w) => w.App.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) ? w.Title : Desk.Name(w);

    /// <summary>The window of that program to act on: the one in front if it is that program's, else its front-most one.</summary>
    static Win32Window? WindowOf(string app)
    {
        var want = Match.Norm(app);
        bool Is(Win32Window w) => !Desk.Own.Contains(w.Pid) && Match.Norm(Called(w)) == want;
        return Desk.Front() is { } f && Is(f) ? f : Desk.All().FirstOrDefault(Is);
    }

    /// <summary>Menus and drop-down lists are often windows of their own, which belong to no list of windows.</summary>
    static List<nint> Popups(uint pid, nint main)
    {
        var list = new List<nint>();
        Win.EnumWindows((h, _) => { if (h != main && Win.IsWindowVisible(h) && Win.Pid(h) == pid) list.Add(h); return true; }, 0);
        return list;
    }

    /// <summary>
    /// Waits for the program's window and, when a name is given, for the one thing called that. Only the same name will
    /// do: something merely alike means this is not the place that was shown.
    /// </summary>
    public async Task<(nint Window, Target? Target, string? Why)> Seek(string app, string? name, TimeSpan wait, CancellationToken c = default)
    {
        var timer = Stopwatch.StartNew(); var why = $"{app} açık değil, durdum.";
        while (true)
        {
            c.ThrowIfCancellationRequested();
            if (WindowOf(app) is { } w)
            {
                if (Terminal(w.App)) return (0, null, "Komut penceresine beceriyle basmam ve yazmam; onun için komut adımı var.");
                if (name == null) return (w.Handle, null, null);
                why = $"{app} penceresinde “{name}” yok, doğru yerde olmayabilirim; durdum.";
                foreach (var h in new[] { w.Handle }.Concat(Popups(w.Pid, w.Handle)))
                {
                    try
                    {
                        var (t, others) = await Find(name, h, false, false, c);
                        if (t is { Score: >= .9 }) return (w.Handle, t with { Window = w.Handle }, null);
                        if (others.Count(o => o.Score >= .9) > 1) why = $"“{name}” adında birden fazla şey var, hangisi olduğunu bilemiyorum; durdum.";
                    }
                    catch (InvalidOperationException e) { why = e.Message; }
                    catch (COMException) { }
                }
            }
            if (timer.Elapsed >= wait) return (0, null, why);
            await Task.Delay(300, c);
        }
    }
}
