// VierAI-fied fork support (AI generated code).
// Keeps the message history where the user scrolled it. A mouse-wheel scroll up while the history is hovered
// (the window does not need focus or a click first) holds it; auto-scroll to the newest message (new messages,
// "keep history scrolled down when typing", the log load) is skipped while held. The hold ends when the user
// is back at the bottom, clicks the scroll-to-bottom button, or types / sends in the message input.
// Call Update() inside the history child, before any SetScrollHereY.
using Dalamud.Bindings.ImGui;

namespace Messenger.VierAIfied;

internal sealed class ScrollHold
{
    internal bool Held { get; private set; }

    internal void Release() => Held = false;

    internal void Update()
    {
        var io = ImGui.GetIO();
        var wheel = io.MouseWheel;
        var hovered = ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var atBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 1f;
        // Back at the bottom (wheel, scrollbar or button): auto-scroll follows new messages again.
        if(Held && wheel <= 0f && atBottom) Held = false;
        // Wheel up over the history: hold it, even in a new chat window that has not been clicked.
        if(hovered && wheel > 0f && ImGui.GetScrollMaxY() > 0f) Held = true;
        // Dragging the scrollbar up counts too.
        if(hovered && !atBottom && ImGui.IsMouseDragging(ImGuiMouseButton.Left) && io.MouseDelta.Y < 0f
            && ImGui.GetMousePos().X > ImGui.GetWindowPos().X + ImGui.GetWindowWidth() - ImGui.GetStyle().ScrollbarSize - 2f)
            Held = true;
    }
}
