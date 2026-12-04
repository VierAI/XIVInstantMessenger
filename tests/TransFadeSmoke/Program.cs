// AI generated code
using Messenger.VierAIfied;

void Check(string name, float actual, float expected)
{
    if(Math.Abs(actual - expected) > 1e-6f) throw new Exception($"{name}: expected {expected}, got {actual}");
}

const float min = 0.5f;
const float max = 1f;
const float rise = 0.08f; // default TransDeltaIn, 4x the shared TransDelta
const float fall = 0.02f; // default TransDelta, unchanged

// Defaults: rise is 4x the fall rate.
if(Math.Abs(rise / fall - 4f) > 1e-6f) throw new Exception($"rise is not 4x fall: {rise}/{fall}");

// One rise step from the unfocused default.
Check("one rise", TransFade.Step(min, true, min, max, rise, fall), 0.58f);

// One fall step from fully opaque. Fall rate is the old TransDelta.
Check("one fall", TransFade.Step(max, false, min, max, rise, fall), 0.98f);

// Fall rate is independent of a faster rise: 10 fall steps match the old shared delta.
var faded = max;
var oldShared = max;
for(var i = 0; i < 10; i++)
{
    faded = TransFade.Step(faded, false, min, max, rise, fall);
    oldShared = Math.Max(min, oldShared - 0.02f);
}
Check("ten fall steps match old delta", faded, oldShared);
Check("ten fall value", faded, 0.80f);

// Rise from TransMin reaches TransMax in 7 frames (0.5 / 0.08).
var t = min;
var frames = 0;
while(t < max - 1e-6f)
{
    var next = TransFade.Step(t, true, min, max, rise, fall);
    if(next <= t) throw new Exception("rise stalled");
    t = next;
    frames++;
    if(frames > 20) throw new Exception("rise took too many frames");
}
Check("rise frame count", frames, 7f);
Check("rise clamped at max", t, max);

// The old shared rise of 0.02 would have taken 25 frames for the same span.
var oldRiseFrames = 0;
t = min;
while(t < max - 1e-6f)
{
    t = Math.Min(max, t + 0.02f);
    oldRiseFrames++;
}
if(oldRiseFrames != 25) throw new Exception($"old rise frames {oldRiseFrames}");
if(frames * 4 > oldRiseFrames + 4) throw new Exception($"new rise {frames} is not about 4x faster than {oldRiseFrames}");

// Fall from TransMax reaches TransMin in 25 frames and does not go below it.
t = max;
frames = 0;
while(t > min + 1e-6f)
{
    var next = TransFade.Step(t, false, min, max, rise, fall);
    if(next >= t) throw new Exception("fall stalled");
    t = next;
    frames++;
    if(frames > 40) throw new Exception("fall took too many frames");
}
Check("fall frame count", frames, 25f);
Check("fall clamped at min", t, min);
Check("fall stays at min", TransFade.Step(min, false, min, max, rise, fall), min);

// Rise already at max stays put; zero rise delta does not move.
Check("rise at max", TransFade.Step(max, true, min, max, rise, fall), max);
Check("zero rise delta", TransFade.Step(min, true, min, max, 0f, fall), min);

// Custom rates stay independent: a slow rise does not change a custom fall.
Check("custom slow rise unused on fall", TransFade.Step(1f, false, 0.5f, 1f, 0.01f, 0.05f), 0.95f);
Check("custom fast rise", TransFade.Step(0.5f, true, 0.5f, 1f, 0.25f, 0.02f), 0.75f);

Console.WriteLine("PASS: eleven hover fade-in rate checks");
