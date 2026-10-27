// VierAI-fied fork support (AI generated code).
// Up/Down recall of sent messages and slash commands. Each conversation tab keeps its own list,
// in memory only; it is cleared when that tab or window is closed. Nothing is written to disk.
namespace Messenger.VierAIfied;

// Up/Down handling for one input box. Up recalls older entries, Down walks forward again and finally
// gives back the text that was being typed. Editing a recalled entry starts a fresh walk next time.
internal sealed unsafe class HistoryNavigator
{
    private const int MaxEntries = 200;
    private readonly List<string> Entries = [];

    // Called after a message or command was sent from this tab.
    internal void Add(string text)
    {
        if(string.IsNullOrWhiteSpace(text)) return;
        if(Entries.Count > 0 && Entries[^1] == text) return;
        Entries.Add(text);
        if(Entries.Count > MaxEntries) Entries.RemoveRange(0, Entries.Count - MaxEntries);
    }

    // Called when the tab or window closes.
    internal void Clear()
    {
        Entries.Clear();
        Index = -1;
        Draft = null;
        Shown = null;
    }

    private int Index = -1;
    private string? Draft;
    private string? Shown;
    private int LastCursor;

    // Single-line box: ImGui's CallbackHistory event.
    internal int OnHistory(ImGuiInputTextCallbackData* data)
    {
        Step(data, data->EventKey == ImGuiKey.UpArrow);
        return 0;
    }

    // Multi-line box, from CallbackAlways: Up only recalls when the caret was on the top line,
    // Down only when it was on the bottom line, so moving between wrapped lines still works.
    internal void OnAlways(ImGuiInputTextCallbackData* data)
    {
        var up = ImGui.IsKeyPressed(ImGuiKey.UpArrow);
        var down = !up && ImGui.IsKeyPressed(ImGuiKey.DownArrow);
        if(up || down)
        {
            var text = Read(data);
            var first = text.IndexOf('\n');
            var last = text.LastIndexOf('\n');
            var cursor = Math.Min(LastCursor, data->BufTextLen);
            if(up && (first == -1 || cursor <= first)) Step(data, true);
            else if(down && (last == -1 || cursor > last)) Step(data, false);
        }
        LastCursor = data->CursorPos;
    }

    private void Step(ImGuiInputTextCallbackData* data, bool up)
    {
        var current = Read(data).Replace('\n', ' ');
        if(Index != -1 && current != Shown)
        {
            Index = -1;
            Draft = null;
        }
        var list = Entries;
        var index = Math.Min(Index, list.Count - 1);
        if(up)
        {
            if(list.Count == 0) return;
            if(index == -1)
            {
                Draft = current;
                index = list.Count - 1;
            }
            else if(index > 0) index--;
            else return;
        }
        else
        {
            if(index == -1) return;
            if(++index >= list.Count) index = -1;
        }
        Index = index;
        var replacement = index >= 0 ? list[index] : Draft ?? string.Empty;
        if(index == -1) Draft = null;
        Shown = replacement.Replace('\n', ' ');
        data->DeleteChars(0, data->BufTextLen);
        data->InsertChars(0, replacement);
        data->CursorPos = data->BufTextLen;
        data->SelectionStart = data->SelectionEnd = data->CursorPos;
        LastCursor = data->CursorPos;
    }

    private static string Read(ImGuiInputTextCallbackData* data)
    {
        return System.Text.Encoding.UTF8.GetString(data->Buf, data->BufTextLen);
    }
}
