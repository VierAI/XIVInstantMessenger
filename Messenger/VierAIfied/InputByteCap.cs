// VierAI-fied fork support (AI generated code).
// Hard stop for the message input at the game's line limit, the same byte cap the length bar and the
// "Message is too long!" check on Enter use (Utils.GetLength: 500 bytes minus the "/tell Name@World " prefix,
// counted in UTF-8). Without it the input kept accepting text past the cap and Enter then refused to send.
//
// Works on ImGui's own buffer from the input's CallbackAlways event, which runs in the same frame right after
// typing, pasting or an IME commit, before the text is drawn. When the buffer grew past the cap, the newly added
// bytes just before the caret are removed (only as many as needed and never more than were added), so:
//  - typing at the cap inserts nothing,
//  - a paste is cut so the text ends exactly at the cap,
//  - the cut always lands on a whole character: it moves back to the first byte of a UTF-8 sequence, so a
//    multi-byte character (4-byte UTF-8 emoji included, which is one code point, a surrogate pair in .NET) is
//    never split, and it moves back to the start of an auto-translate phrase (U+E040 ... U+E041) it would cut.
// Text that was already over the cap without growing (e.g. a longer tell target was picked) is left alone;
// only further growth is blocked, and Enter still reports it as too long.
// Off when the message splitter is enabled, since long messages are then split instead of refused.
using System;
using System.Text;
using Dalamud.Bindings.ImGui;

namespace Messenger.VierAIfied;

internal sealed unsafe class InputByteCap
{
    // UTF-8 for U+E040 / U+E041 (auto-translate phrase arrows).
    private const byte P0 = 0xEE, P1 = 0x81, OpenB2 = 0x80, CloseB2 = 0x81;

    // Bytes allowed in the input; -1 = no cap. Set by the chat window every frame before the input is drawn.
    internal int Cap = -1;

    // Text length in bytes after the previous frame's input, to know how much was just added.
    private int PrevLen;

    // Call right after the input widget, with its text.
    internal void Sync(string text) => PrevLen = Encoding.UTF8.GetByteCount(text);

    // Call from the input's CallbackAlways event.
    internal void Apply(ImGuiInputTextCallbackData* data)
    {
        var len = data->BufTextLen;
        if(Cap < 0 || len <= Cap) return;
        var grown = len - PrevLen;
        if(grown <= 0) return;
        var remove = Math.Min(len - Cap, grown);
        var end = data->CursorPos;
        if(end < remove || end > len) end = len; // caret not after the new text: cut from the end instead
        var start = end - remove;
        while(start > 0 && (data->Buf[start] & 0xC0) == 0x80) start--; // whole characters only
        start = PhraseStart(data->Buf, start);
        if(end > start) data->DeleteChars(start, end - start);
    }

    // If an auto-translate phrase is open (U+E040 without its U+E041) before pos, return where it starts.
    private static int PhraseStart(byte* buf, int pos)
    {
        var open = -1;
        for(var i = 0; i + 2 < pos; i++)
        {
            if(buf[i] != P0 || buf[i + 1] != P1) continue;
            if(buf[i + 2] == OpenB2) open = i;
            else if(buf[i + 2] == CloseB2) open = -1;
        }
        return open >= 0 ? open : pos;
    }
}