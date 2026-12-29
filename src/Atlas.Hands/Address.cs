using System.Runtime.InteropServices;
using Atlas.Core.Guardian;
using Interop.UIAutomationClient;

namespace Atlas.Hands;

public sealed partial class HandsService
{
    /// <summary>
    /// The site a browser window is on, read only from its own address box: never from anything inside the page, which
    /// could be made to look like one. Null whenever that isn't certain.
    /// </summary>
    public static async Task<string?> SiteAt(nint h, CancellationToken c = default)
    {
        for (var i = 0; ; i++)
        {
            var found = await Within(() => new List<string?> { ReadSite(h) }, 3000, c);
            if (found?[0] is { } site || i == 1) return found?[0];
            await Task.Delay(350, c); // a browser describes itself only once somebody has asked
        }
    }

    static string? ReadSite(nint h)
    {
        try
        {
            var root = Uia.Auto.ElementFromHandle(h);
            IUIAutomationElementArray All(int type) => root.FindAll(TreeScope.TreeScope_Descendants, Uia.Auto.CreatePropertyCondition(UIA_PropertyIds.UIA_ControlTypePropertyId, type));
            var pages = All(UIA_ControlTypeIds.UIA_DocumentControlTypeId); tagRECT page = default; long size = 0;
            for (var i = 0; i < pages.Length; i++) { var r = pages.GetElement(i).CurrentBoundingRectangle; var area = (r.right - r.left) * (long)(r.bottom - r.top); if (area > size) (page, size) = (r, area); }
            if (size == 0) return null; // without knowing where the page is, a box of its own could pass for the browser's
            var boxes = All(UIA_ControlTypeIds.UIA_EditControlTypeId); var sites = new HashSet<string>();
            for (var i = 0; i < boxes.Length; i++)
            {
                var e = boxes.GetElement(i); var r = e.CurrentBoundingRectangle;
                if (e.CurrentIsOffscreen != 0 || r.right <= r.left || r.top + r.bottom > 2 * page.top) continue; // the toolbar lies above the page
                if (e.CurrentHasKeyboardFocus != 0) return null; // half-typed words are not where the window is
                if (e.GetCurrentPattern(UIA_PatternIds.UIA_ValuePatternId) is IUIAutomationValuePattern v && Site.Of(v.CurrentValue) is { } site) sites.Add(site);
            }
            return sites.Count == 1 ? sites.First() : null;
        }
        catch (COMException) { return null; }
    }
}
