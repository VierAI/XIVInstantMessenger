// VierAI-fied fork support (AI generated code).
// Incoming/outgoing chat messages must never take or clear keyboard focus. XIM's windows
// (chat windows and tab windows) appear with NoFocusOnAppearing, and message-driven focus
// requests are dropped while any ImGui text input (XIM's own, Chat 2's, any plugin's) is active.
using Dalamud.Bindings.ImGui;

namespace Messenger.VierAIfied;

internal static class FocusGuard
{
    /// <summary>True while some text box anywhere in ImGui owns the keyboard.</summary>
    internal static bool TextInputActive
    {
        get
        {
            var io = ImGui.GetIO();
            return io.WantTextInput || ImGui.IsAnyItemActive() && io.WantCaptureKeyboard;
        }
    }

    /// <summary>Whether a message-triggered auto-focus may move keyboard focus into XIM.</summary>
    internal static bool MessageMayTakeFocus() => !TextInputActive && !Utils.IsAnyXIMWindowActive();

    /// <summary>The user is busy elsewhere: typing, or some other window has focus.</summary>
    internal static bool ShouldOpenBehind() => TextInputActive || ImGui.IsWindowFocused(ImGuiFocusedFlags.AnyWindow);

    /// <summary>
    /// Call inside Begin of an XIM window. On the window's first visible frame, if the user is busy,
    /// moves it to the back of ImGui's display order so it opens behind whatever they are using.
    /// Returns true when the window was sent back (callers then skip any bring-to-front).
    /// </summary>
    internal static bool SendBackIfAppearingWhileBusy()
    {
        if(!ImGui.IsWindowAppearing() || !ShouldOpenBehind()) return false;
        ECommons.ImGuiMethods.CImGui.igBringWindowToDisplayBack(ECommons.ImGuiMethods.CImGui.igGetCurrentWindow());
        return true;
    }

    /// <summary>Flags every XIM window that can be opened by a message should carry.</summary>
    internal const ImGuiWindowFlags NoFocusOnAppear = ImGuiWindowFlags.NoFocusOnAppearing;
}
