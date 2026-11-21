// VierAI-fied fork support (AI generated code).
// Jump the chat history to the newest message when the user works in the message input: the input gains
// focus, a key that types or edits is pressed in it (key repeat counts, so a key held at the byte cap still
// counts even though the cap lets nothing in), its text is edited (paste, cut, delete), or a message is sent.
// A history scrolled up for reading is left where it is while the input is not being typed in.
// The jump itself is MessageHistory.JumpToLatest (a few frames of DoScroll, which the history child already uses).
using Dalamud.Bindings.ImGui;

namespace Messenger.VierAIfied;

internal sealed class InputScrollJump
{
    // Set by the input widget this frame; read (and cleared) by the chat window after the input is drawn.
    private bool pending;

    // Call right after the input widget (it must be the last item). enterReturned: the widget reported Enter.
    internal void AfterInput(bool enterReturned)
    {
        if(ImGui.IsItemActivated() || ImGui.IsItemEdited() || enterReturned
            || (ImGui.IsItemActive() && AnyEditKeyPressed()))
        {
            pending = true;
        }
    }

    // True once after the input asked for a jump.
    internal bool Take()
    {
        var p = pending;
        pending = false;
        return p;
    }

    // Keys that put text in or edit it: Tab..Enter, the digit and letter rows, punctuation, the keypad.
    // Left out on purpose: Page Up/Down, Esc, modifier keys on their own, Menu, F1-F12, the lock keys,
    // Print Screen, Pause and gamepad keys.
    internal static bool IsEditKey(ImGuiKey key) => key switch
    {
        ImGuiKey.PageUp or ImGuiKey.PageDown or ImGuiKey.Escape => false,
        >= ImGuiKey.Tab and <= ImGuiKey.Enter => true,
        >= ImGuiKey.Key0 and <= ImGuiKey.Z => true,
        >= ImGuiKey.Apostrophe and <= ImGuiKey.GraveAccent => true,
        >= ImGuiKey.Keypad0 and <= ImGuiKey.KeypadEqual => true,
        _ => false,
    };

    private static bool AnyEditKeyPressed()
    {
        for(var key = ImGuiKey.Tab; key <= ImGuiKey.KeypadEqual; key++)
        {
            if(IsEditKey(key) && ImGui.IsKeyPressed(key, true)) return true;
        }
        return false;
    }
}
