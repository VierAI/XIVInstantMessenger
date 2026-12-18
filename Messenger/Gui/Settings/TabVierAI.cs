using Dalamud.Interface.Components;

namespace Messenger.Gui.Settings;

// VierAI-fied: every setting the fork added lives here (AI generated code).
internal class TabVierAI
{
    internal void Draw()
    {
        ImGuiEx.Text("Settings added by the VierAI-fied fork.");

        ImGui.Separator();
        ImGuiEx.Text("Window fade");
        ImGui.SetNextItemWidth(50f);
        ImGui.DragFloat("Fade-in speed (delta per frame)", ref C.TransDeltaIn, 0.001f, 0f, 1f);
        C.TransDeltaIn.ValidateRange(0f, 1f);
        ImGuiComponents.HelpMarker("How fast the window becomes solid when you hover over or focus it. Higher is faster. The fade-out speed when the mouse leaves is under Style.");

        ImGui.Separator();
        ImGuiEx.Text("Tabs");
        ImGui.Checkbox("Alt+Left/Right switches tabs", ref C.VierAITabArrowKeys);
        ImGuiComponents.HelpMarker("While a tabbed chat window is focused, Alt+Left selects the previous open tab and Alt+Right the next one, wrapping around. Works with horizontal and vertical tabs.");

        ImGui.Separator();
        ImGuiEx.Text("Message selection");
        ImGui.Checkbox("Drag to select and copy messages", ref C.VierAIDragSelect);
        ImGuiComponents.HelpMarker("Ctrl+C or right-click > Copy selection. A plain click still opens links, and dragging empty space still moves the window.");

        ImGui.Separator();
        ImGuiEx.Text("Spell check");
        ImGui.Checkbox("Check spelling in the message input", ref C.VierAISpellCheck);
        ImGuiComponents.HelpMarker("Hover over or right-click a marked word for suggestions.");
        if(C.VierAISpellCheck)
        {
            ImGui.Indent();
            VierAIfiedShared.SpellChecker.DrawSettings(); // marking style, colour, hover popup, ignored words
            ImGui.Unindent();
        }

        ImGui.Separator();
        ImGuiEx.Text("Outgoing tell queue");
        ImGui.SetNextItemWidth(120f);
        ImGui.InputInt("Ordinary tell gap (ms)", ref C.OutgoingChatGapMs);
        C.OutgoingChatGapMs = Math.Clamp(C.OutgoingChatGapMs, 500, 10000);
        ImGuiComponents.HelpMarker("Spacing between queued ordinary tells. Default 2500 ms; this is not a verified server limit.");
        ImGuiEx.TextWrapped("Only ordinary messages in fixed-recipient tell windows are queued. Slash commands and channel windows are immediate and do not count toward the gap. Capacity: 32 messages / 16 KiB. After two minutes, confirm pending tells before sending. Logout or territory changes clear them.");
        ImGui.TextUnformatted($"Pending tells: {P.SendQueue.Count} / 32 ({P.SendQueue.RetainedBytes} bytes)" + (P.SendQueue.Paused ? " (paused)" : ""));
        if(ImGui.Button("Clear pending tells")) P.SendQueue.Clear();
        if(P.SendQueue.Paused)
        {
            ImGui.SameLine();
            if(ImGui.Button("Confirm/retry pending tells")) P.SendQueue.Retry();
        }
    }
}
