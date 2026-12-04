// AI generated code
using System.Numerics;

namespace Messenger.VierAIfied;

// TableSetBgColor takes a packed color and does not multiply ImGuiStyleVar.Alpha.
// Apply the same window fade the rest of the UI gets from Style.Alpha.
internal static class TabFade
{
    public static Vector4 ApplyWindowAlpha(Vector4 color, float windowAlpha)
    {
        if(windowAlpha < 0f) windowAlpha = 0f;
        else if(windowAlpha > 1f) windowAlpha = 1f;
        color.W *= windowAlpha;
        return color;
    }

    // Pack as ImGui ColorConvertFloat4ToU32 / IM_COL32 (ABGR).
    public static uint ToUint(Vector4 color, float windowAlpha)
    {
        color = ApplyWindowAlpha(color, windowAlpha);
        return Channel(color.X) | (Channel(color.Y) << 8) | (Channel(color.Z) << 16) | (Channel(color.W) << 24);
    }

    private static uint Channel(float c)
    {
        if(c < 0f) c = 0f;
        else if(c > 1f) c = 1f;
        return (uint)(c * 255f + 0.5f);
    }
}
