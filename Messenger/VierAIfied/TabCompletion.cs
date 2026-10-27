// VierAI-fied fork support (AI generated code).
// Tab completion for slash commands in the message input (game text commands and emotes such as /balldance,
// their aliases, and commands registered by other plugins). Completions are inserted as plain text.
// Other words complete from the game's auto-translate dictionary as arrow-wrapped phrases.
// Tab completes the word; pressing Tab again cycles through the other matches. A small list of the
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
    private Vector2 HintSize; // last drawn size of the candidate list, used to keep it on screen
    private string Inserted = "";

    private bool PhraseMode;
    private int InsertStart;
    private string Snapshot = "";

    // Called from the input's ImGui callback when Tab is pressed (ImGuiInputTextFlags.CallbackCompletion).
    // A slash command in the first word completes from the command list; any other word before the caret
    // completes from the game's auto-translate dictionary (VierAIfied/AutoTranslateWords.cs).
    internal int OnCompletion(ImGuiInputTextCallbackData* data)
    {
        try
        {
            var cursor = data->CursorPos;
            var full = Normalize(Encoding.UTF8.GetString(data->Buf, data->BufTextLen));

            // Tab again right after a completion: cycle to the next match in place.
            if(Index >= 0 && Matches.Count > 0 && full == Snapshot && cursor == InsertStart + Encoding.UTF8.GetByteCount(Inserted))
            {
                Index = (Index + 1) % Matches.Count;
                Replace(data, InsertStart, cursor, Matches[Index]);
                return 0;
            }

            Reset();
            var white = cursor - 1;
            while(white >= 0 && data->Buf[white] != (byte)' ' && data->Buf[white] != (byte)'\n') white--;
            var start = white + 1;
            var token = Encoding.UTF8.GetString(data->Buf + start, cursor - start);

            if(start == 0 && token.StartsWith('/'))
            {
                PhraseMode = false;
                Matches = Find(token);
            }
            else
            {
                if(token.Length == 0 || token.IndexOf(AutoTranslateWords.Close) >= 0 || token.IndexOf(AutoTranslateWords.Open) >= 0)
                    return 0;
                PhraseMode = true;
                Matches = AutoTranslateWords.Matching(token).Select(AutoTranslateWords.Insertion).ToList();
            }

            if(Matches.Count == 0)
                return 0;

            Index = 0;
            Replace(data, start, cursor, Matches[0]);
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Tab completion failed: {ex.Message}");
        }
        return 0;
    }

    private void Replace(ImGuiInputTextCallbackData* data, int start, int end, string text)
    {
        data->DeleteChars(start, end - start);
        data->InsertChars(start, text);
        InsertStart = start;
        Inserted = text;
        Snapshot = Normalize(Encoding.UTF8.GetString(data->Buf, data->BufTextLen));
    }

    private static string Normalize(string s) => s.Replace('\n', ' ');

    internal void Reset()
    {
        Matches.Clear();
        Index = -1;
        Inserted = "";
        Snapshot = "";
    }

    // Call right after the input widget was drawn, with the whole input text.
    internal void AfterInput(bool inputActive, string text)
    {
        if(Index < 0)
            return;
        if(Normalize(text) != Snapshot)
        {
            Reset();
            return;
        }
        if(!inputActive || Matches.Count < 2)
            return;

        // Above the input by default; below when there is no room above; kept on screen both ways.
        ImGui.SetNextWindowPos(VierAIfiedShared.SpellCheckBox.PlaceNear(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), HintSize, 4f, preferAbove: true), ImGuiCond.Always);
        ImGui.BeginTooltip();
        {
            var first = Math.Clamp(Index - MaxHint / 2, 0, Math.Max(0, Matches.Count - MaxHint));
            var last = Math.Min(Matches.Count, first + MaxHint);
            for(var i = first; i < last; i++)
            {
                var label = PhraseMode ? Matches[i].Trim(AutoTranslateWords.Open, AutoTranslateWords.Close) : Matches[i];
                if(i == Index)
                    ImGui.TextColored(ImGuiColors.ParsedGold, label);
                else
                    ImGui.TextUnformatted(label);
            }
            if(last < Matches.Count)
                ImGui.TextDisabled($"... {Matches.Count - last} more (Tab)");
            HintSize = ImGui.GetWindowSize();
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