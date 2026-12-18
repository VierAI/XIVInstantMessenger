// VierAI-fied fork support (AI generated code).
// Alt+Left / Alt+Right switch between the open tabs of the focused tabbed window (1.5.0.2140).
using Messenger.Configuration;
using Messenger.Gui;

namespace Messenger.VierAIfied;

internal static class TabArrowKeys
{
    private static int hiddenFrame = -1;
    private static float savedLeft, savedRight;

    /// <summary>Call at the start of TabSystem.Draw, before the tabs are drawn. Returns -1 for Alt+Left (previous tab),
    /// +1 for Alt+Right (next tab), or 0 when nothing should switch. Nothing switches while a popup (emoji picker,
    /// spell-check suggestions, context menu) is open.</summary>
    internal static int Poll(bool windowFocused)
    {
        RestoreArrows(); // safety net if a previous frame did not reach its PostDraw
        if(!C.VierAITabArrowKeys || !windowFocused)
            return 0;
        if(ImGui.IsPopupOpen(string.Empty, ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel))
            return 0;
        var io = ImGui.GetIO();
        if(!io.KeyAlt || io.KeyCtrl || io.KeyShift || io.KeySuper)
            return 0;
        var left = ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true);
        var right = ImGui.IsKeyPressed(ImGuiKey.RightArrow, true);
        if(left == right)
            return 0;
        // The text input reads the arrows later in this frame (and would move the caret, or jump a word on macOS
        // behaviour). Mark both arrows as "not pressed" in ImGui's key data until this window finishes drawing;
        // TabSystem.PostDraw puts the saved values back.
        var keys = io.KeysData;
        var li = (int)ImGuiKey.LeftArrow - (int)ImGuiKey.KeysDataOffset;
        var ri = (int)ImGuiKey.RightArrow - (int)ImGuiKey.KeysDataOffset;
        if(li >= 0 && ri >= 0 && li < keys.Length && ri < keys.Length)
        {
            savedLeft = keys[li].DownDuration;
            savedRight = keys[ri].DownDuration;
            keys[li].DownDuration = -1f;
            keys[ri].DownDuration = -1f;
            hiddenFrame = ImGui.GetFrameCount();
        }
        return left ? -1 : 1;
    }

    /// <summary>Call from TabSystem.PostDraw.</summary>
    internal static void RestoreArrows()
    {
        if(hiddenFrame < 0)
            return;
        var keys = ImGui.GetIO().KeysData;
        var li = (int)ImGuiKey.LeftArrow - (int)ImGuiKey.KeysDataOffset;
        var ri = (int)ImGuiKey.RightArrow - (int)ImGuiKey.KeysDataOffset;
        keys[li].DownDuration = savedLeft;
        keys[ri].DownDuration = savedRight;
        hiddenFrame = -1;
    }

    /// <summary>Open tabs of this tabbed window, in submission order (the order the vertical list draws them). The tabbed
    /// window is only drawn while at least one of its open tabs is not hidden by combat, so an open tab is a shown tab.</summary>
    internal static List<ChatWindow> OpenTabs(TabSystem ts) => ts.Windows.Where(w => w.IsOpen).ToList();

    /// <summary>Horizontal bar: the open tabs in the order they were drawn on screen last frame (left to right), which
    /// follows drag reordering. Tabs not recorded last frame (just opened) are added at the end in submission order.
    /// Falls back to submission order when nothing was recorded yet.</summary>
    internal static List<ChatWindow> VisualOrder(List<(ChatWindow Window, float X)> drawnLastFrame, List<ChatWindow> open)
    {
        if(drawnLastFrame.Count == 0)
            return open;
        var result = drawnLastFrame.Where(e => open.Contains(e.Window)).OrderBy(e => e.X).Select(e => e.Window).Distinct().ToList();
        foreach(var w in open)
            if(!result.Contains(w))
                result.Add(w);
        return result;
    }

    /// <summary>The tab <paramref name="dir"/> steps away from <paramref name="current"/>, wrapping around. Null if there is nowhere to go.</summary>
    internal static ChatWindow Next(List<ChatWindow> open, ChatWindow current, int dir)
    {
        if(open.Count < 2)
            return null;
        var idx = current == null ? -1 : open.IndexOf(current);
        if(idx < 0)
            return dir > 0 ? open[0] : open[^1];
        var next = open[(idx + dir + open.Count) % open.Count];
        return next == current ? null : next;
    }
}
