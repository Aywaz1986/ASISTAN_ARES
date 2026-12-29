using System.Runtime.InteropServices;
using Atlas.Core.Guardian;
using Atlas.Core.Mind;
using Interop.UIAutomationClient;

namespace Atlas.Hands;

/// <summary>The tabs of a browser window: listed, brought up and closed by name. Looked at afresh on every request.</summary>
public sealed partial class HandsService
{
    /// <summary>The tab strip only: a page can have "tabs" of its own, which are part of what it shows.</summary>
    static List<(string Name, IUIAutomationElement Element)> PageTabs(nint h)
    {
        var list = new List<(string, IUIAutomationElement)>();
        try
        {
            var root = Uia.Auto.ElementFromHandle(h);
            var pages = root.FindAll(TreeScope.TreeScope_Descendants, Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_DocumentControlTypeId));
            int top = int.MaxValue; for (int i = 0; pages != null && i < pages.Length; i++) { var r = pages.GetElement(i).CurrentBoundingRectangle; if (r.right - r.left > 300 && r.bottom - r.top > 300) top = Math.Min(top, r.top); }
            var all = root.FindAll(TreeScope.TreeScope_Descendants, Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, UIA_ControlTypeIds.UIA_TabItemControlTypeId));
            for (int i = 0; all != null && i < all.Length; i++) { var e = all.GetElement(i); var r = e.CurrentBoundingRectangle; if (r.top < top && e.CurrentName is { Length: > 0 } n) list.Add((string.Join(' ', n.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), e)); }
        }
        catch (COMException) { }
        return list;
    }

    public static List<string> TabNames(nint h) => [.. PageTabs(h).Select(t => t.Name)];

    /// <summary>Which tabs a few words mean, by place in the list.</summary>
    public static List<int> PickTabs(string said, IReadOnlyList<string> names)
    {
        var want = Match.Norm(said); if (want.Length == 0) return [];
        var scored = names.Select((n, i) => (i, s: (" " + Match.Norm(n) + " ").Contains(" " + want + " ") ? 1.0 : Onscreen.Fits(said, n))).Where(x => x.s >= .8).ToList();
        if (scored.Count == 0) return []; var best = scored.Max(x => x.s); return [.. scored.Where(x => best - x.s < .05).Select(x => x.i)];
    }

    static bool Selected(IUIAutomationElement e) { try { return e.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId) is IUIAutomationSelectionItemPattern { CurrentIsSelected: not 0 }; } catch (COMException) { return false; } }

    async Task<bool> Bring(IUIAutomationElement e, CancellationToken c)
    {
        if (Selected(e)) return true;
        try { if (e.GetCurrentPattern(UIA_PatternIds.UIA_SelectionItemPatternId) is IUIAutomationSelectionItemPattern pick) pick.Select(); else if (!Invoke(e)) return false; } catch (COMException) { return false; }
        for (int i = 0; i < 10; i++) { await Task.Delay(100, c); if (Selected(e)) return true; }
        return false;
    }

    public async Task<Outcome> SwitchTab(nint h, string said, CancellationToken c = default)
    {
        Guard(h); if (!await Desk.Focus(h, c)) return new(false, "I couldn't bring the browser to the front.");
        var tabs = PageTabs(h); var found = PickTabs(said, [.. tabs.Select(t => t.Name)]);
        if (found.Count == 0) return new(false, $"No tab fits “{said}”. Open tabs: {string.Join(" | ", tabs.Select(t => t.Name))}");
        if (found.Count > 1) return new(false, $"Several tabs fit “{said}”, so ask which: {string.Join(" | ", found.Select(i => tabs[i].Name))}");
        var (name, el) = tabs[found[0]];
        return await Bring(el, c) ? new(true, $"Now on the tab {name}.", true) : new(false, $"I couldn't switch to the tab {name}.");
    }

    /// <summary>Closes tabs one by one, each only after it is seen to be the one in front.</summary>
    /// <param name="others">Close everything except what <paramref name="said"/> names; with nothing named, except the tab in front.</param>
    public async Task<Outcome> CloseTabs(nint h, string said, bool others, CancellationToken c = default)
    {
        Guard(h); if (!await Desk.Focus(h, c)) return new(false, "I couldn't bring the browser to the front.");
        var tabs = PageTabs(h); var names = tabs.Select(t => t.Name).ToList(); if (tabs.Count == 0) return new(false, "I couldn't read the tabs, so I closed nothing.");
        var named = others && said.Trim().Length == 0 ? [.. Enumerable.Range(0, tabs.Count).Where(i => Selected(tabs[i].Element))] : PickTabs(said, names);
        if (named.Count == 0) return new(false, $"No tab fits “{said}”, so I closed nothing. Open tabs: {string.Join(" | ", names)}");
        if (!others && named.Count > 1) return new(false, $"Several tabs fit “{said}”, so ask which: {string.Join(" | ", named.Select(i => names[i]))}");
        var go = Enumerable.Range(0, tabs.Count).Where(i => others ? !named.Contains(i) : named.Contains(i)).Select(i => tabs[i]).ToList();
        int closed = 0; var stayed = new List<string>();
        foreach (var (name, el) in go)
        {
            c.ThrowIfCancellationRequested(); var before = PageTabs(h).Count; var gone = false;
            if (Win.GetForegroundWindow() != h) return new(false, $"You switched to another window, so I stopped after closing {closed}.");
            if (await Bring(el, c) && (await Keys("ctrl+w", h, c)).Ok) for (int i = 0; i < 12 && !gone; i++) { await Task.Delay(100, c); gone = !Win.IsWindow(h) || PageTabs(h).Count < before; }
            if (gone) closed++; else stayed.Add(name);
        }
        var left = Win.IsWindow(h) ? TabNames(h) : [];
        var what = $"Closed {closed} of {go.Count} tabs. Still open: {(left.Count > 0 ? string.Join(" | ", left) : "none")}.";
        return new(stayed.Count == 0, stayed.Count == 0 ? what : $"{what} Couldn't close: {string.Join(" | ", stayed)}.", stayed.Count == 0);
    }

    /// <summary>The Windows and screen this runs on, for the trace: clicks and places depend on them.</summary>
    public static string Machine() => $"{Environment.OSVersion.VersionString}; ekran {Win.GetSystemMetrics(0)}x{Win.GetSystemMetrics(1)}, tüm ekranlar {Win.GetSystemMetrics(78)}x{Win.GetSystemMetrics(79)}, {Win.GetSystemMetrics(80)} ekran; ölçek %{GetDpiForSystem() * 100 / 96}";
    [DllImport("user32.dll")] static extern uint GetDpiForSystem();

    /// <summary>Where a thing sits in its window, in percent from the left and the top, so “the third on the right” can be worked out.</summary>
    public static string Place(nint h, Target t) => Win.GetWindowRect(h, out var w) && w.W > 0 && w.H > 0 ? $" @{Math.Clamp((t.Cx - w.Left) * 100 / w.W, 0, 100)},{Math.Clamp((t.Cy - w.Top) * 100 / w.H, 0, 100)}" : "";
}
