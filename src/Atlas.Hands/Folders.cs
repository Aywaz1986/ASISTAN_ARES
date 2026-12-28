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

    /// <summary>The window that was meant and, when it is one of several Explorer tabs, which tab.</summary>
    public static Task<(Win32Window? Window, string? Tab)> Locate(string said, CancellationToken c = default) => Task.Run<(Win32Window?, string?)>(() =>
    {
        var w = Desk.Find(said);
        if (w != null && !Desk.Explorer(w)) return (w, null);
        var thing = Match.Thing(said);
        var explorers = Desk.All().Where(x => Desk.Explorer(x) && !Desk.Own.Contains(x.Pid)).OrderByDescending(x => x.Handle == w?.Handle);
        foreach (var e in explorers)
        {
            var tabs = Tabs(e.Handle); if (tabs.Count < 2) continue;
            var best = tabs.Select(t => (t.Name, s: Match.Score(thing, t.Name))).MaxBy(x => x.s);
            if (best.s >= .9) return (e, best.Name);
        }
        return (w, null);
    }, c);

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
