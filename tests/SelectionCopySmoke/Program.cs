// AI generated code
using VierAIfiedShared;
var first = Guid.NewGuid();
var second = Guid.NewGuid();
var third = Guid.NewGuid();
var items = new[]
{
    (Id: first, Text: "[18:00] [Alice] Hello world"),
    (Id: second, Text: "[18:01] [Bob] Next message"),
    (Id: third, Text: "[18:02] [Cara] logged a data point"),
};
var selection = new TextSelection();
void Check(TextSelection.Pos a, TextSelection.Pos b, string expected)
{
    selection.Set(a, b);
    var actual = selection.BuildText(items, m => m.Id, m => m.Text, out _);
    if(actual != expected) throw new Exception($"Expected '{expected}', got '{actual}'");
    if(selection.Anchor != a || selection.End != b) throw new Exception("Copy changed the selection");
}
var hello = items[0].Text.IndexOf("Hello", StringComparison.Ordinal);
var midBody = items[2].Text.IndexOf("ed a data", StringComparison.Ordinal);
var next = items[1].Text.IndexOf("Next", StringComparison.Ordinal);
if(hello < 0 || midBody < 0 || next < 0) throw new Exception("fixture text missing expected substring");
Check(new(first, hello), new(first, hello + 5), "Hello");
Check(new(first, hello + 5), new(first, hello), "Hello");
Check(new(first, hello + 1), new(first, items[0].Text.Length), "ello world");
Check(new(third, midBody), new(third, items[2].Text.Length), "ed a data point");
Check(new(first, 1), new(first, 6), "18:00");
Check(new(first, 0), new(first, hello), "[18:00] [Alice] ");
Check(new(first, 0), new(first, items[0].Text.Length), items[0].Text);
Check(new(first, hello + 6), new(second, next + 4), "world\n[18:01] [Bob] Next");
Check(new(first, hello), new(third, midBody + "ed a data".Length), "Hello world\n[18:01] [Bob] Next message\n[18:02] [Cara] logged a data");
Check(new(first, hello), new(first, hello), "");
Console.WriteLine("PASS: ten exact-character selection copy checks");

// Non-IRC recording: a one-character gap after the From-header becomes a newline.
// The formatted timestamp lead copies as the real time, not a placeholder string.
var nonIrc = Guid.NewGuid();
var header = "From Alice";
var body = "[18:00:00] Hello";
var rec = new TextSelection();
rec.AddSeg(new(nonIrc, 0, header, 0, header.Length, 0, 0, header.Length, 1));
rec.AddSeg(new(nonIrc, header.Length + 1, body, 0, body.Length, 0, 1, body.Length, 1));
var joined = rec.DrawnTexts()[nonIrc];
var expectedJoined = header + "\n" + body;
if(joined != expectedJoined) throw new Exception($"Expected drawn '{expectedJoined}', got '{joined}'");
if(joined.Contains("[{timestamp}]")) throw new Exception("drawn text contained the uninterpolated placeholder");
var recItems = new[] { (Id: nonIrc, Text: joined) };
void CheckRec(TextSelection.Pos a, TextSelection.Pos b, string expected)
{
    rec.Set(a, b);
    var actual = rec.BuildText(recItems, m => m.Id, m => m.Text, out _);
    if(actual != expected) throw new Exception($"Expected '{expected}', got '{actual}'");
    if(rec.Anchor != a || rec.End != b) throw new Exception("Copy changed the selection");
}
CheckRec(new(nonIrc, 0), new(nonIrc, joined.Length), expectedJoined);
CheckRec(new(nonIrc, 0), new(nonIrc, header.Length), header);
CheckRec(new(nonIrc, header.Length + 1), new(nonIrc, joined.Length), body);
CheckRec(new(nonIrc, header.IndexOf('A', StringComparison.Ordinal)), new(nonIrc, joined.Length), "Alice\n[18:00:00] Hello");
CheckRec(new(nonIrc, header.Length + 1 + body.IndexOf("ello", StringComparison.Ordinal)), new(nonIrc, joined.Length), "ello");
Console.WriteLine("PASS: five non-IRC header-gap and formatted-timestamp copy checks");
