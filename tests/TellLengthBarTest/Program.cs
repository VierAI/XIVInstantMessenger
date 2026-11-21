// AI generated code. Tests for Messenger.VierAIfied.TellLengthBar (1.5.0.2129).
using System;
using System.Text;
using Messenger.VierAIfied;

int fail = 0, ok = 0;
void Check(string name, bool cond) { if (cond) { ok++; Console.WriteLine($"ok {name}"); } else { fail++; Console.WriteLine($"FAILED {name}"); } }

var dest = "Aa Bb@World";
var prefix = Encoding.UTF8.GetByteCount($"/tell {dest} ");
var e = TellLengthBar.For(dest, "");
Check("empty input = 0 used", e.used == 0);
Check("usable = 500 - prefix bytes", e.usable == 500 - prefix);
Check("ascii counted", TellLengthBar.For(dest, "hello").used == 5);
Check("multibyte message counted in UTF-8 bytes", TellLengthBar.For(dest, "é日🙂").used == 2 + 3 + 4);
var dj = "Ünïcödé Nâmé@World";
Check("multibyte prefix subtracted in bytes", TellLengthBar.For(dj, "").usable == 500 - Encoding.UTF8.GetByteCount($"/tell {dj} "));
var full = new string('a', e.usable);
var f = TellLengthBar.For(dest, full);
Check("full usable length = bar full", f.used == f.usable);
Check("full usable length + prefix = 500-byte line", Encoding.UTF8.GetByteCount($"/tell {dest} {full}") == 500);
Check("one byte over is over", TellLengthBar.For(dest, full + "a").used > e.usable);
Check("null message = 0", TellLengthBar.For(dest, null!).used == 0);
Console.WriteLine(fail == 0 ? $"ALL PASS ({ok})" : $"FAILED {fail}");
return fail == 0 ? 0 : 1;
