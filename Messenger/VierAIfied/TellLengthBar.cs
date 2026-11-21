// VierAI-fied fork support (AI generated code). MIT-style helper written for this fork.
// Length bar numbers for the message input (1.5.0.2129). The game takes 500 bytes of UTF-8 per line, and the
// hidden "/tell Name@World " prefix uses some of them, so the bar counts only the typed message against what is
// left after the prefix: an empty input reads 0 used, and the bar is full exactly at the usable limit (the same
// limit as InputByteCap and the Enter check in Utils.GetLength).
using System.Text;

namespace Messenger.VierAIfied;

internal static class TellLengthBar
{
    internal const int LineLimit = 500;

    /// <summary>(used, usable) in UTF-8 bytes for a message to the given Name@World.</summary>
    internal static (int used, int usable) For(string destination, string message)
    {
        var prefix = Encoding.UTF8.GetByteCount($"/tell {destination} ");
        return (Encoding.UTF8.GetByteCount(message ?? ""), System.Math.Max(0, LineLimit - prefix));
    }
}
