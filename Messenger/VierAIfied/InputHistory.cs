// VierAI-fied fork support (AI generated code).
// Up/Down recall of sent messages and slash commands. The list is saved as a JSON list of strings in
// the same file the VierAI-fied Chat 2 uses (pluginConfigs\ChatTwoVierAIfied\vierai-input-history.json)
// when that folder exists, so both plugins share one history; otherwise it is kept in XIM's own folder.
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace Messenger.VierAIfied;

internal static class InputHistory
{
    private const int MaxEntries = 200;
    private const string FileName = "vierai-input-history.json";
    private const string ChatTwoFolder = "ChatTwoVierAIfied";

    private static readonly List<string> Entries = [];
    private static DateTime loadedStamp = DateTime.MinValue;

    private static string FilePath
    {
        get
        {
            var own = Svc.PluginInterface.ConfigDirectory;
            var shared = own.Parent == null ? null : Path.Combine(own.Parent.FullName, ChatTwoFolder);
            return shared != null && Directory.Exists(shared) ? Path.Combine(shared, FileName) : Path.Combine(own.FullName, FileName);
        }
    }

    // Re-reads the file when it changed on disk (for example Chat 2 saved a new entry).
    internal static List<string> Current()
    {
        try
        {
            var path = FilePath;
            if(File.Exists(path))
            {
                var stamp = File.GetLastWriteTimeUtc(path);
                if(stamp != loadedStamp)
                {
                    var items = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(path));
                    Entries.Clear();
                    if(items != null) Entries.AddRange(items.Where(x => !string.IsNullOrWhiteSpace(x)).TakeLast(MaxEntries));
                    loadedStamp = stamp;
                }
            }
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Could not read the saved input history: {ex.Message}");
        }
        return Entries;
    }

    // Chat 2 and XIM both write the file, so the read-merge-write runs under a session-wide mutex
    // (same name in both plugins) and goes through a uniquely named temp file.
    private const string MutexName = @"Local\VierAI-fied-input-history";

    // Called after a message or command was sent.
    internal static void Add(string text)
    {
        if(string.IsNullOrWhiteSpace(text)) return;
        Mutex? mutex = null;
        var owned = false;
        try
        {
            mutex = new Mutex(false, MutexName);
            try { owned = mutex.WaitOne(TimeSpan.FromSeconds(2)); }
            catch(AbandonedMutexException) { owned = true; }
            var list = Current();
            if(list.Count > 0 && list[^1] == text) return;
            list.Add(text);
            if(list.Count > MaxEntries) list.RemoveRange(0, list.Count - MaxEntries);
            if(!owned)
            {
                PluginLog.Warning("Input history is busy (Chat 2 is saving); kept the entry in memory only");
                return;
            }
            var path = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(temp, JsonSerializer.Serialize(list));
                File.Move(temp, path, true);
            }
            finally
            {
                try { if(File.Exists(temp)) File.Delete(temp); } catch { }
            }
            loadedStamp = File.GetLastWriteTimeUtc(path);
        }
        catch(Exception ex)
        {
            PluginLog.Warning($"Could not save the input history: {ex.Message}");
        }
        finally
        {
            if(owned) mutex!.ReleaseMutex();
            mutex?.Dispose();
        }
    }
}

// Up/Down handling for one input box. Up recalls older entries, Down walks forward again and finally
// gives back the text that was being typed. Editing a recalled entry starts a fresh walk next time.
internal sealed unsafe class HistoryNavigator
{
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
        var list = InputHistory.Current();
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
