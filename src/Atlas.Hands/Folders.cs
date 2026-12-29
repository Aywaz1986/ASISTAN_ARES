using System.Runtime.InteropServices;
using Atlas.Core.Guardian;
using Interop.UIAutomationClient;

namespace Atlas.Hands;

/// <summary>Folders open in File Explorer, which can be tabs inside one window. Looked at afresh on every request.</summary>
public sealed partial class HandsService
{
    static List<(string Name, IUIAutomationElement Element)> Tabs(nint h)
    {
        var list = new List<(string, IUIAutomationElement)>();
        try
        {
            var all = Uia.Auto.ElementFromHandle(h).FindAll(TreeScope.TreeScope_Descendants, Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_TabItemControlTypeId));
            for (int i = 0; all != null && i < all.Length; i++) { var e = all.GetElement(i); if (e.CurrentName is { Length: > 0 } n) list.Add((Match.Folder(n), e)); }
        }
        catch (COMException) { }
        return list;
    }

    /// <summary>What was meant: one window, or several that fit equally well. A tab is named when it is one of several in Explorer.</summary>
    public static Task<List<(Win32Window Window, string? Tab)>> Locate(string said, CancellationToken c = default) => Task.Run(() =>
    {
        var all = Desk.All().Where(x => !Desk.Own.Contains(x.Pid)).ToList();
        if (Match.AnyFolder(said)) return all.Where(Desk.Explorer).Select(w => (w, (string?)null)).ToList();
        var ranked = Desk.Rank(said);
        var best = ranked.Where(x => ranked[0].Score - x.Score < .03).Select(x => (x.Window, Tab: (string?)null)).ToList();
        if (best.Count > 0 && !Desk.Explorer(best[0].Window)) return best;
        var thing = Match.Thing(said); var tabbed = new List<(Win32Window, string?)>();
        foreach (var e in all.Where(Desk.Explorer))
        {
            var tabs = Tabs(e.Handle); if (tabs.Count < 2) continue;
            var t = tabs.Select(t => (t.Name, s: Match.Score(thing, t.Name))).MaxBy(x => x.s);
            if (t.s >= .9) tabbed.Add((e, t.Name));
        }
        return tabbed.Count > 0 ? tabbed : best;
    }, c);

    /// <summary>Every open window, front to back, with what tells them apart.</summary>
    public static string List()
    {
        var front = Desk.Front()?.Handle;
        return string.Join("\n", Desk.All().Where(x => !Desk.Own.Contains(x.Pid)).Take(40).Select(w => Line(w, front)));
    }

    public static string Line(Win32Window w, nint? front = null)
    {
        var tabs = Desk.Explorer(w) ? Tabs(w.Handle) : [];
        var title = w.Title.Length > 90 ? w.Title[..88] + "…" : w.Title;
        return $"id {w.Handle}: {Desk.Name(w)} | {title}{(tabs.Count > 1 ? " | tabs: " + string.Join(", ", tabs.Select(t => t.Name)) : "")} | {(w.Minimized ? "minimised" : w.Handle == front ? "in front" : "open behind")}{(!w.Minimized && Side(w.Handle) is { Length: > 0 } side ? $", on the {side}" : "")}";
    }

    /// <summary>What is open, by name only: programs, and the folders in Explorer. Page titles are left out.</summary>
    public static string OpenNow()
    {
        var names = new List<string>();
        foreach (var w in Desk.All().Where(x => !Desk.Own.Contains(x.Pid)))
            if (!Desk.Explorer(w)) names.Add(Desk.Name(w));
            else if (Tabs(w.Handle) is { Count: > 0 } tabs) names.AddRange(tabs.Select(t => t.Name));
            else names.Add(Match.Folder(w.Title));
        return string.Join(", ", names.Distinct().Take(20));
    }

    public async Task<bool> ShowTab(nint h, string tab, CancellationToken c = default)
    {
        Guard(h); if (!await Desk.Focus(h, c)) return false;
        var el = Tabs(h).FirstOrDefault(t => t.Name == tab).Element;
        if (el?.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId) is not IUIAutomationSelectionItemPattern pick) return false;
        pick.Select();
        // The title follows the tab in front. Without that proof nothing more is done.
        for (int i = 0; i < 10; i++) { await Task.Delay(100, c); if (Match.Norm(Match.Folder(Win.Title(h))) == Match.Norm(tab)) return true; }
        return false;
    }

    public async Task<Outcome> CloseTab(nint h, string tab, CancellationToken c = default)
    {
        if (!await ShowTab(h, tab, c)) return new(false, "I couldn't open that tab, so I closed nothing.");
        var before = Tabs(h).Count; var k = await Keys("ctrl+w", h, c); if (!k.Ok) return k;
        for (int i = 0; i < 12; i++) { await Task.Delay(100, c); if (Tabs(h).Count < before) return new(true, $"Closed the {tab} tab.", true); }
        return new(true, $"I pressed close, but the {tab} tab is still there.", false);
    }
}
