// VierAI-fied fork support (AI generated code).
// Fill colour for the message length bar under the input. It never uses the theme colour: solid white up to
// half of the game's 500-byte line limit (250 bytes), shading to yellow by 75% (375 bytes), to red by 90%
// (450 bytes), and red from there on, past the limit included (1.5.0.2124). Same scheme as the VierAI-fied Chat 2 bar.
using System.Numerics;

namespace Messenger.VierAIfied;

internal static class LimitBarColour
{
    private const float LineLimit = 500f;
    private const float WhiteUntil = 0.50f;
    private const float YellowAt = 0.75f;
    private const float RedAt = 0.90f;

    // lineBytes: bytes of the whole line the game receives, command prefix such as "/tell Name@World " included.
    internal static Vector4 For(int lineBytes)
    {
        var used = lineBytes / LineLimit;
        if (used >= RedAt)
            return new Vector4(1f, 0f, 0f, 1f);
        if (used <= WhiteUntil)
            return new Vector4(1f, 1f, 1f, 1f);
        if (used <= YellowAt)
        {
            var toYellow = (used - WhiteUntil) / (YellowAt - WhiteUntil);
            return new Vector4(1f, 1f, 1f - toYellow, 1f);
        }
        var toRed = (used - YellowAt) / (RedAt - YellowAt);
        return new Vector4(1f, 1f - toRed, 0f, 1f);
    }
}