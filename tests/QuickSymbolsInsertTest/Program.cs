// Standalone checks for Messenger/VierAIfied/QuickSymbolsInsert.cs (AI generated code).
using System.Text;
using Messenger.VierAIfied;

var fails = 0;
void Check(string name, bool ok) { if(!ok) { fails++; Console.WriteLine("FAIL: " + name); } }
int B(string s) => Encoding.UTF8.GetByteCount(s);
bool Ins(string text, int caret, int a, int b, string[] syms, int max, out string r, out int c)
    => QuickSymbolsInsert.TryInsert(text, caret, a, b, syms, max, out r, out c, out _);

// plain insert in the middle, caret lands after it
Check("middle", Ins("abcd", 2, 2, 2, ["★"], -1, out var r, out var c) && r == "ab★cd" && c == 5);
// end and start
Check("end", Ins("ab", 2, 2, 2, ["♥"], -1, out r, out c) && r == "ab♥" && c == B(r));
Check("start", Ins("ab", 0, 0, 0, ["♥"], -1, out r, out c) && r == "♥ab" && c == 3);
// caret after multi-byte text counts bytes (é = 2, ★ = 3)
Check("bytes", Ins("é★x", 5, 5, 5, ["♪"], -1, out r, out c) && r == "é★♪x" && c == 8);
// caret inside a multi-byte char snaps to a boundary
Check("snap mid-char", Ins("★x", 1, 1, 1, ["a"], -1, out r, out c) && r == "a★x" && c == 1);
Check("snap mid-char 2", Ins("★x", 2, 2, 2, ["a"], -1, out r, out c) && r == "a★x");
// surrogate pair is one 4-byte character
var pair = "😀";
Check("pair is 4 bytes", B(pair) == 4);
Check("snap inside pair", Ins("x😀y", 3, 3, 3, ["★"], -1, out r, out c) && r == "x★😀y");
Check("after pair", Ins("x😀y", 5, 5, 5, ["★"], -1, out r, out c) && r == "x😀★y" && c == 8);
Check("insert pair", Ins("ab", 1, 1, 1, [pair], -1, out r, out c) && r == "a😀b" && c == 5);
// selection is replaced
Check("selection", Ins("hello world", 5, 6, 11, ["★"], -1, out r, out c) && r == "hello ★" && c == 9);
Check("selection reversed", Ins("hello world", 11, 11, 6, ["★"], -1, out r, out c) && r == "hello ★");
Check("selection snaps outward", Ins("a★b", 2, 2, 3, ["x"], -1, out r, out c) && r == "axb");
// caret past the end (stale) goes to the end; negative goes to the start
Check("stale caret", Ins("ab", 99, 99, 99, ["★"], -1, out r, out c) && r == "ab★");
Check("negative caret", Ins("ab", -5, -5, -5, ["★"], -1, out r, out c) && r == "★ab");
// several symbols keep order
Check("several", Ins("ab", 1, 1, 1, ["1", "★", "2"], -1, out r, out c) && r == "a1★2b" && c == 6);
// max bytes: whole symbols only
Check("fits exactly", Ins("ab", 2, 2, 2, ["★"], 5, out r, out c) && r == "ab★");
Check("one byte short", !Ins("ab", 2, 2, 2, ["★"], 4, out r, out c) && r == "ab");
Check("partial list", Ins("ab", 2, 2, 2, ["x", "★", "y"], 4, out r, out c) && r == "abx" && c == 3);
Check("pair does not fit", !Ins("abc", 3, 3, 3, [pair], 6, out r, out c) && r == "abc");
Check("pair fits", Ins("ab", 2, 2, 2, [pair], 6, out r, out c) && r == "ab😀");
Check("over cap blocks growth", !Ins("abcdef", 6, 6, 6, ["x"], 3, out r, out c));
Check("selection room exact", Ins("abcdef", 3, 1, 6, ["★"], 4, out r, out c) && r == "a★");
Check("selection room short", !Ins("abcdef", 3, 1, 6, ["★"], 3, out r, out c) && r == "abcdef");
// invalid symbols are skipped
Check("empty", !Ins("ab", 1, 1, 1, [""], -1, out r, out c));
Check("newline", !Ins("ab", 1, 1, 1, ["a\nb"], -1, out r, out c));
Check("lone high surrogate", !Ins("ab", 1, 1, 1, ["\ud83d"], -1, out r, out c));
Check("lone low surrogate", !Ins("ab", 1, 1, 1, ["\ude00x"], -1, out r, out c));
Check("skips invalid keeps valid", Ins("ab", 1, 1, 1, ["\n", "★"], -1, out r, out c) && r == "a★b");
// result is always well-formed UTF-16 and the caret is on a boundary, over many cases
var rnd = new Random(31);
string[] pool = ["a", "é", "★", "😀", "x y", "𝄞"];
for(var i = 0; i < 2000; i++)
{
    var sb = new StringBuilder();
    for(var k = rnd.Next(0, 8); k > 0; k--) sb.Append(pool[rnd.Next(pool.Length)]);
    var t = sb.ToString();
    var tb = B(t);
    var cur = rnd.Next(-2, tb + 4);
    var s1 = rnd.Next(0, 3) == 0 ? rnd.Next(0, tb + 1) : cur;
    var s2 = rnd.Next(0, 3) == 0 ? rnd.Next(0, tb + 1) : cur;
    var max = rnd.Next(0, 3) == 0 ? -1 : rnd.Next(0, tb + 12);
    var syms = new[] { pool[rnd.Next(pool.Length)], pool[rnd.Next(pool.Length)] };
    var ok = Ins(t, cur, s1, s2, syms, max, out r, out c);
    var enc = new UTF8Encoding(false, true);
    try { enc.GetBytes(r); } catch { Check("well-formed " + i, false); }
    if(ok)
    {
        Check("caret in range " + i, c >= 0 && c <= B(r));
        Check("caret on boundary " + i, QuickSymbolsInsert.CharIndexAtByte(r, c, false) == QuickSymbolsInsert.CharIndexAtByte(r, c, true));
        if(max >= 0 && B(t) <= max) Check("within max " + i, B(r) <= max);
    }
    else Check("unchanged " + i, r == t);
}
Console.WriteLine(fails == 0 ? "PASS: Quick Symbols insertion checks" : $"FAILED: {fails}");
return fails == 0 ? 0 : 1;
