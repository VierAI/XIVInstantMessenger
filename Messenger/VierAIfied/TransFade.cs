// AI generated code
// Per-frame window transparency step. Rise (hover/focus) and fall (mouse-off) can use different deltas.
namespace Messenger.VierAIfied;

internal static class TransFade
{
    public static float Step(float current, bool rising, float min, float max, float riseDelta, float fallDelta)
    {
        if(rising) return Math.Min(max, current + riseDelta);
        return Math.Max(min, current - fallDelta);
    }
}
