// VierAI-fied fork support (AI generated code).
// Auto-translate phrases for the XIM input, the same list the game's auto-translate dictionary offers
// (Completion sheet, as in the Chat 2 fork). Tab inserts a phrase as the game's arrow glyphs around the text;
// when the message is sent each arrow-wrapped phrase is turned into the real auto-translate payload.
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using Dalamud.Utility;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.Payloads;
using Lumina.Text.ReadOnly;

namespace Messenger.VierAIfied;

internal static partial class AutoTranslateWords
{
    internal const char Open = '\uE040';
    internal const char Close = '\uE041';

    internal sealed record Entry(uint Group, uint Row, string Text, bool PlainText);

    private static List<Entry> Entries;
    private static readonly ConcurrentDictionary<string, (uint Group, uint Row)> Known = new();
    private static readonly object Lock = new();

    internal static List<Entry> All()
    {
        if(Entries != null) return Entries;
        lock(Lock)
        {
            Entries ??= Build();
            return Entries;
        }
    }

    internal static void Preload() => new System.Threading.Thread(() => { try { All(); } catch { } }) { IsBackground = true }.Start();

    internal static List<Entry> Matching(string prefix, int max = 200)
    {
        var whole = new List<Entry>();
        var starts = new List<Entry>();
        var contains = new List<Entry>();
        foreach(var e in All())
        {
            if(e.Text.Equals(prefix, StringComparison.OrdinalIgnoreCase)) whole.Add(e);
            else if(e.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) starts.Add(e);
            else if(e.Text.Contains(prefix, StringComparison.OrdinalIgnoreCase)) contains.Add(e);
        }
        return whole.Concat(starts.OrderBy(x => x.Text, StringComparer.OrdinalIgnoreCase))
            .Concat(contains.OrderBy(x => x.Text, StringComparer.OrdinalIgnoreCase))
            .GroupBy(x => x.Text, StringComparer.Ordinal).Select(g => g.First())
            .Take(max).ToList();
    }

    internal static string Insertion(Entry e)
    {
        if(e.PlainText) return e.Text;
        Known[e.Text] = (e.Group, e.Row);
        return $"{Open}{e.Text}{Close}";
    }

    private static bool Resolve(string text, out (uint Group, uint Row) id)
    {
        if(Known.TryGetValue(text, out id)) return true;
        foreach(var e in All())
        {
            if(!e.PlainText && e.Text == text)
            {
                id = (e.Group, e.Row);
                Known[text] = id;
                return true;
            }
        }
        return false;
    }

    // Evaluate the actual encoded macros, not just their input/display labels.
    private static string EvaluateFinalPayload(byte[] bytes)
    {
        var evaluated = Svc.SeStringEvaluator.Evaluate(new ReadOnlySeString(bytes));
        foreach(var payload in evaluated)
            if(payload.Type == ReadOnlySePayloadType.Macro && payload.MacroCode == MacroCode.Fixed)
                throw new ArgumentException("An auto-translate phrase could not be resolved safely; input was kept.");
        return evaluated.ExtractText();
    }
    private static byte[] Fixed(uint group, uint key)
    {
        return new Lumina.Text.SeStringBuilder()
            .BeginMacro(MacroCode.Fixed)
            .AppendUIntExpression(group - 1)
            .AppendUIntExpression(key)
            .EndMacro()
            .ToArray();
    }

    private static List<Entry> Build()
    {
        var list = new List<Entry>();
        foreach(var row in Svc.Data.GetExcelSheet<Completion>())
        {
            string lookup;
            try
            {
                lookup = string.Concat(row.LookupTable.Select(p => p.Type == ReadOnlySePayloadType.Text
                    ? Encoding.UTF8.GetString(p.Body.Span)
                    : p.MacroCode == MacroCode.Num && p.TryGetExpression(out var num) && num.TryGetInt(out var val)
                        ? val.ToString(CultureInfo.InvariantCulture)
                        : ",,,unexpected,,,")).Replace(" ", "");
            }
            catch
            {
                continue;
            }

            try
            {
                if(lookup == "@")
                    continue;
                if(lookup == "")
                {
                    var text = row.Text.ToString();
                    if(!string.IsNullOrEmpty(text))
                        list.Add(new(row.Group, row.RowId, text, false));
                    continue;
                }

                var bracket = lookup.IndexOf('[');
                var sheetName = bracket < 0 ? lookup : lookup[..bracket];
                var columns = new List<int>();
                var ranges = new List<(uint From, uint To)>();
                if(bracket >= 0)
                {
                    var inner = lookup[(bracket + 1)..].TrimEnd(']');
                    foreach(var part in inner.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if(part.StartsWith("col-") && int.TryParse(part[4..], out var col)) columns.Add(col);
                        else if(part == "noun") continue;
                        else
                        {
                            var b = part.Split('-');
                            if(!uint.TryParse(b[0], out var from)) continue;
                            var to = from;
                            if(b.Length == 2 && !uint.TryParse(b[1], out to)) continue;
                            ranges.Add((from, to));
                        }
                    }
                }
                if(columns.Count == 0) columns.Add(0);

                var sheet = Svc.Data.Excel.GetSheet<RawRow>(name: sheetName);
                if(ranges.Count == 0)
                    ranges.Add((0, sheet.GetRowAt(sheet.Count - 1).RowId));

                var isCommand = sheetName == "TextCommand";
                foreach(var (from, to) in ranges)
                {
                    for(var id = from; id <= to; id++)
                    {
                        if(!sheet.TryGetRow(id, out var r)) continue;
                        foreach(var col in columns)
                        {
                            var name = r.ReadStringColumn(col).ToString();
                            if(string.IsNullOrEmpty(name)) continue;
                            list.Add(new(row.Group, id, name, isCommand && name.StartsWith('/')));
                        }
                    }
                }
            }
            catch(Exception ex)
            {
                PluginLog.Verbose($"Auto-translate lookup skipped ({lookup}): {ex.Message}");
            }
        }
        return list;
    }
}
