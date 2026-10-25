// VierAI-fied fork support (AI generated code).
// Tab completion for slash commands in the message input (game text commands and emotes such as /balldance,
// their aliases, and commands registered by other plugins). Completions are inserted as plain text.
// Tab completes the first word; pressing Tab again cycles through the other matches. A small list of the
// candidates is shown above the input while cycling.
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace Messenger.VierAIfied;

internal sealed unsafe class TabCompletion
{
    private const int MaxHint = 8;
    private static List<string> AllCommands;

    private List<string> Matches = [];
    private int Index = -1;
    private string Inserted = "";

    // Called from the input's ImGui callback when Tab is pressed (ImGuiInputTextFlags.CallbackCompletion).
    internal int OnCompletion(ImGuiInputTextCallbackData* data)
    {
        try
        {
            var cursor = data->CursorPos;
            // Only the first word of the message can be a command.
            for(var i = 0; i < cursor; i++)
            {
                if(data->Buf[i] == (byte)' ' || data->Buf[i] == (byte)'\n')
                {
                    Reset();
                    return 0;
                }
            }

            var token = Encoding.UTF8.GetString(data->Buf, cursor);
            if(!token.StartsWith('/'))
            {
                Reset();
                return 0;
            }

            if(Index < 0 || !token.Equals(Inserted, StringComparison.Ordinal))
            {
                Matches = Find(token);
                Index = -1;
            }

            if(Matches.Count == 0)
                return 0;

            Index = (Index + 1) % Matches.Count;
            Inserted = Matches[Index];
            data->DeleteChars(0, cursor);
            data->InsertChars(0, Inserted);
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Tab completion failed: {ex.Message}");
        }
        return 0;
    }

    internal void Reset()
    {
        Matches.Clear();
        Index = -1;
        Inserted = "";
    }

    // Call right after the input widget was drawn.
    internal void AfterInput(bool inputActive, string currentFirstWord)
    {
        if(!inputActive || Index < 0 || Matches.Count < 2 || !currentFirstWord.Equals(Inserted, StringComparison.Ordinal))
        {
            if(Index >= 0 && !currentFirstWord.Equals(Inserted, StringComparison.Ordinal)) Reset();
            return;
        }

        var min = ImGui.GetItemRectMin();
        ImGui.SetNextWindowPos(new Vector2(min.X, min.Y - 4f), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.BeginTooltip();
        {
            var first = Math.Clamp(Index - MaxHint / 2, 0, Math.Max(0, Matches.Count - MaxHint));
            var last = Math.Min(Matches.Count, first + MaxHint);
            for(var i = first; i < last; i++)
            {
                if(i == Index)
                    ImGui.TextColored(ImGuiColors.ParsedGold, Matches[i]);
                else
                    ImGui.TextUnformatted(Matches[i]);
            }
            if(last < Matches.Count)
                ImGui.TextDisabled($"... {Matches.Count - last} more (Tab)");
            ImGui.EndTooltip();
        }
    }

    internal static string FirstWord(string text)
    {
        var end = text.IndexOfAny([' ', '\n']);
        return end < 0 ? text : text[..end];
    }

    private static List<string> Find(string prefix)
    {
        AllCommands ??= BuildList();
        var starts = AllCommands.Where(x => x.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();
        if(starts.Count > 0)
            return starts;

        return AllCommands.Where(x => x.Contains(prefix, StringComparison.OrdinalIgnoreCase)).Take(50).ToList();
    }

    private static List<string> BuildList()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            // Same rows the game's auto-translate offers for text commands (Completion group 62);
            // all rows when that cannot be read.
            var rows = TextCommandRows();
            foreach(var row in Svc.Data.GetExcelSheet<TextCommand>())
            {
                if(rows != null && !rows.Contains(row.RowId))
                    continue;

                Add(set, row.Command.ToString());
                Add(set, row.ShortCommand.ToString());
                Add(set, row.Alias.ToString());
                Add(set, row.ShortAlias.ToString());
            }
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Could not read the game's text commands for tab completion: {ex.Message}");
        }

        try
        {
            foreach(var key in Svc.Commands.Commands.Keys)
                Add(set, key);
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Could not read plugin commands for tab completion: {ex.Message}");
        }

        return set.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void Add(HashSet<string> set, string command)
    {
        if(!string.IsNullOrWhiteSpace(command) && command.StartsWith('/') && command.Length > 1)
            set.Add(command.Trim());
    }

    // "TextCommand[col-8,col-5,1-31,33-271, 273]" -> row ids. null if the data is not in that shape.
    private static HashSet<uint> TextCommandRows()
    {
        try
        {
            foreach(var row in Svc.Data.GetExcelSheet<Completion>())
            {
                if(row.Group != 62)
                    continue;

                var lookup = string.Concat(row.LookupTable.Select(p => p.Type == ReadOnlySePayloadType.Text
                    ? Encoding.UTF8.GetString(p.Body.Span)
                    : p.MacroCode == Lumina.Text.Payloads.MacroCode.Num && p.TryGetExpression(out var num) && num.TryGetInt(out var val)
                        ? val.ToString(CultureInfo.InvariantCulture)
                        : ",,,unexpected,,,")).Replace(" ", "");
                var m = Regex.Match(lookup, @"^TextCommand\[(.*)\]$");
                if(!m.Success)
                    return null;

                var result = new HashSet<uint>();
                foreach(var part in m.Groups[1].Value.Split(','))
                {
                    if(part.StartsWith("col-"))
                        continue;

                    var bounds = part.Split('-');
                    if(!uint.TryParse(bounds[0], out var from))
                        return null;

                    var to = from;
                    if(bounds.Length == 2 && !uint.TryParse(bounds[1], out to))
                        return null;

                    for(var i = from; i <= to; i++)
                        result.Add(i);
                }
                return result.Count > 0 ? result : null;
            }
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Could not read the text command list: {ex.Message}");
        }
        return null;
    }
}