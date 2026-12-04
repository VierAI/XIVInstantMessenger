// AI generated code
using System.Numerics;
using Messenger.VierAIfied;

void Check(string name, uint actual, uint expected)
{
    if(actual != expected) throw new Exception($"{name}: expected 0x{expected:X8}, got 0x{actual:X8}");
}

void CheckVec(string name, Vector4 actual, Vector4 expected)
{
    if(Math.Abs(actual.X - expected.X) > 1e-6f || Math.Abs(actual.Y - expected.Y) > 1e-6f ||
       Math.Abs(actual.Z - expected.Z) > 1e-6f || Math.Abs(actual.W - expected.W) > 1e-6f)
        throw new Exception($"{name}: expected {expected}, got {actual}");
}

// Dalamud Standard TabActive is a red highlight with its own alpha.
var tabActive = new Vector4(0.47963798f, 0.15843244f, 0.15843244f, 0.7647059f);
var opaqueRed = new Vector4(0.48f, 0.16f, 0.16f, 1f);

// Full window alpha keeps the color's own alpha (not forced to 1).
CheckVec("full alpha keeps color W", TabFade.ApplyWindowAlpha(tabActive, 1f), tabActive);
Check("full alpha packed", TabFade.ToUint(opaqueRed, 1f), 0xFF29297Au);

// Unfocused default TransMin 0.5 scales alpha; RGB is unchanged.
var faded = TabFade.ApplyWindowAlpha(opaqueRed, 0.5f);
CheckVec("half alpha rgb", new Vector4(faded.X, faded.Y, faded.Z, 0f), new Vector4(0.48f, 0.16f, 0.16f, 0f));
if(Math.Abs(faded.W - 0.5f) > 1e-6f) throw new Exception($"half alpha W: expected 0.5, got {faded.W}");
Check("half alpha packed", TabFade.ToUint(opaqueRed, 0.5f), 0x8029297Au);

// Color alpha and window alpha both apply (0.7647059 * 0.5).
var both = TabFade.ApplyWindowAlpha(tabActive, 0.5f);
if(Math.Abs(both.W - (0.7647059f * 0.5f)) > 1e-6f) throw new Exception($"combined W: {both.W}");
var packedBoth = TabFade.ToUint(tabActive, 0.5f);
if(((packedBoth >> 24) & 0xFF) != (uint)(0.7647059f * 0.5f * 255f + 0.5f))
    throw new Exception($"combined packed alpha nibble 0x{packedBoth:X8}");

// Clamps
CheckVec("clamp low", TabFade.ApplyWindowAlpha(opaqueRed, -1f), new Vector4(0.48f, 0.16f, 0.16f, 0f));
Check("zero alpha packed", TabFade.ToUint(opaqueRed, 0f), 0x0029297Au);
Check("clamp high packed", TabFade.ToUint(opaqueRed, 2f), 0xFF29297Au);

// Without ApplyWindowAlpha, a packed color would stay at its own alpha (the bug).
var unscaled = TabFade.ToUint(opaqueRed, 1f);
var scaled = TabFade.ToUint(opaqueRed, 0.5f);
if(unscaled == scaled) throw new Exception("window alpha did not change the packed color");
if(((unscaled >> 24) & 0xFF) != 0xFF) throw new Exception("unscaled should be opaque");
if(((scaled >> 24) & 0xFF) != 0x80) throw new Exception("scaled should be half");

Console.WriteLine("PASS: eight tab-fade window-alpha checks");
