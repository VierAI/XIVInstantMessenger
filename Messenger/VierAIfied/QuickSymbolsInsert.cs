// VierAI-fied fork support (AI generated code).
// Quick Symbols insertion rules (1.5.0.2141): where a picked symbol goes in the message input's text, and how much of it
// fits. Pure string logic with no game or ImGui types, so a standalone test can compile this file on its own.
//
// The input's caret and selection are UTF-8 byte offsets (that is what ImGui reports), but the text is a .NET (UTF-16)
// string, so offsets are converted by walking whole code points: a byte offset that falls inside a multi-byte character
// snaps to the character boundary, and a surrogate pair is always handled as one 4-byte character.
// Each symbol is inserted whole or not at all: a symbol that does not fit in the remaining bytes (and every symbol after
// it) is dropped, so a character or a multi-part symbol is never cut in half.
using System;
using System.Collections.Generic;
using System.Text;

namespace Messenger.VierAIfied;

internal static class QuickSymbolsInsert
{
    /// <summary>The index in <paramref name="text"/> (UTF-16 chars) of the character boundary at byte offset
    /// <paramref name="byteOffset"/> of its UTF-8 form. An offset inside a character gives the start of that character, or the
    /// end of it when <paramref name="roundUp"/> is set. Offsets past the end give the text length.</summary>
    internal static int CharIndexAtByte(string text, int byteOffset, bool roundUp)
    {
        if(byteOffset <= 0) return 0;
        var bytes = 0;
        var i = 0;
        while(i < text.Length)
        {
            var step = 1;
            int size;
            var c = text[i];
            if(char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1])) { step = 2; size = 4; }
            else size = c < 0x80 ? 1 : c < 0x800 ? 2 : 3; // a lone surrogate encodes as 3 bytes (U+FFFD), like Encoding.UTF8
            if(bytes == byteOffset) return i;
            if(bytes + size > byteOffset) return roundUp ? i + step : i;
            bytes += size;
            i += step;
        }
        return text.Length;
    }

    /// <summary>True when the symbol is safe to type into the input: not empty, no control characters (a newline would send
    /// or wrap the message) and no lone surrogate halves.</summary>
    internal static bool IsInsertable(string symbol)
    {
        if(string.IsNullOrEmpty(symbol)) return false;
        for(var i = 0; i < symbol.Length; i++)
        {
            var c = symbol[i];
            if(char.IsControl(c)) return false;
            if(char.IsHighSurrogate(c))
            {
                if(i + 1 >= symbol.Length || !char.IsLowSurrogate(symbol[i + 1])) return false;
                i++;
            }
            else if(char.IsLowSurrogate(c)) return false;
        }
        return true;
    }

    /// <summary>Insert <paramref name="symbols"/> in order at the caret, or over the selection when there is one.
    /// <paramref name="maxBytes"/> is the most UTF-8 bytes the whole text may have afterwards (negative: no limit). Text that is
    /// already over the limit only blocks growth. Returns false, with the text unchanged, when nothing was inserted.
    /// <paramref name="newCaretBytes"/> is the byte offset right after the inserted text.</summary>
    internal static bool TryInsert(string text, int caretBytes, int selStartBytes, int selEndBytes, IReadOnlyList<string> symbols,
        int maxBytes, out string result, out int newCaretBytes, out int insertedCount)
    {
        result = text;
        newCaretBytes = caretBytes;
        insertedCount = 0;
        text ??= "";
        var total = Encoding.UTF8.GetByteCount(text);
        var hasSelection = selStartBytes != selEndBytes;
        var a = hasSelection ? Math.Min(selStartBytes, selEndBytes) : caretBytes;
        var b = hasSelection ? Math.Max(selStartBytes, selEndBytes) : caretBytes;
        a = Math.Clamp(a, 0, total);
        b = Math.Clamp(b, 0, total);
        var start = CharIndexAtByte(text, a, false);
        var end = hasSelection ? Math.Max(start, CharIndexAtByte(text, b, true)) : start; // a plain caret replaces nothing
        var removedBytes = Encoding.UTF8.GetByteCount(text.AsSpan(start, end - start));
        var room = maxBytes < 0 ? long.MaxValue : (long)maxBytes - (total - removedBytes);

        var add = new StringBuilder();
        foreach(var symbol in symbols)
        {
            if(!IsInsertable(symbol)) continue;
            var size = Encoding.UTF8.GetByteCount(symbol);
            if(size > room) break; // whole symbols only; keep the order of the rest
            add.Append(symbol);
            room -= size;
            insertedCount++;
        }
        if(insertedCount == 0) return false;
        result = string.Concat(text.AsSpan(0, start), add.ToString(), text.AsSpan(end));
        newCaretBytes = Encoding.UTF8.GetByteCount(text.AsSpan(0, start)) + Encoding.UTF8.GetByteCount(add.ToString());
        return true;
    }
}
