// VierAI-fied fork support (AI generated code).
// Click-and-drag selection with copy in a conversation's message log. 1.5.0.2119: character-level. A left drag that
// starts on or near message text selects from that character, within a line or across lines and messages; a plain
// click still opens links (on release). While the pointer is over a message log the window does not move (decided from
// the pointer position before the window begins, in both the single-window and the tabbed layout), so a drag there
// always selects; the title bar and the rest of the window still move it. Ctrl+C copies (and is kept from the game);
// the existing right-click message menu gets "Copy link" for the web address under the mouse and "Copy selection".
// 1.5.0.2120: copies are whole lines: every message the selection touches is copied with its "[time] Name: " prefix.
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using VierAIfiedShared;

namespace Messenger.VierAIfied;

internal sealed class ChatSelect
{
    // Shared with link click handlers while a log is being drawn (draw is single threaded).
    internal static bool ClickOnRelease;
    internal static bool BlockRelease = true;

    /// <summary>Left click on the last item: on release (and not after a drag) while selection is on, else on press.</summary>
    internal static bool LeftClicked()
    {
        if(!ClickOnRelease)
            return ImGui.IsItemClicked(ImGuiMouseButton.Left);
        return !BlockRelease && ImGui.IsMouseReleased(ImGuiMouseButton.Left) && ImGui.IsItemHovered();
    }

    // ---- recording of drawn text pieces (Utils.DrawWrappedText calls Rec / Advance) ----
    private static TextSelection? recorder;
    private static ChatSelect? recOwner;
    private static Guid recMsg;
    private static int recBase;

    /// <summary>1.5.0.2121: record the last drawn item (a timestamp, "[", name, "] " piece drawn before the message text) as a
    /// selectable text segment at the start of the message, so the highlight covers it and a drag can start on it.</summary>
    internal static void RecPrefix(string text)
    {
        if(recorder == null || recOwner == null || string.IsNullOrEmpty(text)) return;
        var min = ImGui.GetItemRectMin();
        var size = ImGui.GetItemRectSize();
        recorder.AddSeg(new TextSelection.Seg(recMsg, recBase, text, 0, text.Length, min.X, min.Y, size.X, size.Y));
        recBase += text.Length;
        recOwner.prefixLen[recMsg] = recOwner.prefixLen.GetValueOrDefault(recMsg) + text.Length;
    }

    internal static void Rec(string line, int start, int len, int lineOfs)
    {
        if(recorder == null || len <= 0) return;
        var min = ImGui.GetItemRectMin();
        var size = ImGui.GetItemRectSize();
        recorder.AddSeg(new TextSelection.Seg(recMsg, recBase + lineOfs + start, line, start, len, min.X, min.Y, size.X, size.Y));
    }

    internal static void Advance(int chars)
    {
        if(recorder != null) recBase += chars;
    }

    // ---- message log rectangles, for NoMove before the window begins ----
    private static readonly List<(Vector2 Min, Vector2 Max)> logRects = new(4);
    private static readonly List<(Vector2 Min, Vector2 Max)> lastLogRects = new(4);
    private static int logRectFrame = -1;

    /// <summary>Call inside the message log child each frame.</summary>
    internal static void RecordLogRect()
    {
        var f = ImGui.GetFrameCount();
        if(f != logRectFrame)
        {
            lastLogRects.Clear();
            lastLogRects.AddRange(logRects);
            logRects.Clear();
            logRectFrame = f;
        }
        var p = ImGui.GetWindowPos();
        logRects.Add((p, p + ImGui.GetWindowSize()));
    }

    /// <summary>True when the pointer is over a message log drawn last frame (window position is from last frame,
    /// the pointer is this frame's). Used in PreDraw so a press on the log never starts a window move.</summary>
    internal static bool PointerOverLog()
    {
        var m = ImGui.GetMousePos();
        var list = logRectFrame == ImGui.GetFrameCount() ? lastLogRects : logRects;
        foreach(var (a, b) in list)
            if(m.X >= a.X && m.X < b.X && m.Y >= a.Y && m.Y < b.Y) return true;
        return false;
    }

    // ---- 1.5.0.2121: block the window move only for a press on (or near) text, not on blank log space ----
    private static readonly List<WeakReference<ChatSelect>> all = new();
    private int segFrame = -1;

    internal ChatSelect() { lock(all) all.Add(new(this)); }

    /// <summary>True when the pointer is over a message log and on or near a text segment drawn last frame. Called in PreDraw,
    /// before this frame's text exists. Blank space (right of short lines, below the last message, gaps) still moves the window.</summary>
    internal static bool PointerOverText()
    {
        if(!PointerOverLog()) return false;
        var m = ImGui.GetMousePos();
        var f = ImGui.GetFrameCount();
        lock(all)
        {
            all.RemoveAll(w => !w.TryGetTarget(out _));
            foreach(var w in all)
            {
                if(!w.TryGetTarget(out var cs)) continue;
                var segs = cs.segFrame == f ? cs.Sel.LastSegs : cs.Sel.Segs;
                if(TextSelection.NearText(segs, m.X, m.Y, PadX, PadY)) return true;
            }
        }
        return false;
    }

    internal static bool PointerInRect(Vector2 m, Vector2 a, Vector2 b) => m.X >= a.X && m.X < b.X && m.Y >= a.Y && m.Y < b.Y;

    /// <summary>1.5.0.2120: the plain-text message path draws this literal in front of the text (ChatWindow, non-IRC); the copy
    /// prefix already has the real timestamp, so it is dropped from copies.</summary>
    internal const string DrawnTimestampLead = "[{timestamp}] ";

    internal readonly TextSelection Sel = new();
    internal bool MouseNearText;
    internal string? MenuText;
    internal int MenuCount;
    internal string? MenuLink;
    private int fromChar, toChar;
    private readonly Dictionary<Guid, int> prefixLen = new();
    private bool rowSelected;

    private static float PadX => 12f * ImGuiHelpers.GlobalScale;
    private static float PadY => 3f * ImGuiHelpers.GlobalScale;
    private static float Measure(string s) => ImGui.CalcTextSize(s).X;

    internal void BeginFrame(bool on)
    {
        Sel.BeginFrame();
        segFrame = ImGui.GetFrameCount();
        prefixLen.Clear();
        recorder = null;
        recOwner = null;
        ClickOnRelease = on;
        BlockRelease = Sel.BlockRelease;
        if(!on && (Sel.Anchor != null || Sel.End != null)) Sel.Clear();
        if(on) RecordLogRect();
    }

    /// <summary>Before a message is drawn: selection range for it, and start recording its text pieces.</summary>
    internal void BeginMessage(bool on, Guid id)
    {
        rowSelected = Sel.Step(id, out fromChar, out toChar);
        if(!on) return;
        recorder = Sel;
        recOwner = this;
        recMsg = id;
        recBase = 0;
    }

    /// <summary>After a message is drawn: stop recording and draw its highlight.</summary>
    internal void EndMessage(bool on, Guid id)
    {
        recorder = null;
        recOwner = null;
        if(!on || !rowSelected) return;
        var dl = ImGui.GetWindowDrawList();
        var col = ImGui.GetColorU32(ImGuiCol.TextSelectedBg);
        var segs = Sel.Segs;
        for(var i = segs.Count - 1; i >= 0; i--)
        {
            var s = segs[i];
            if(s.Id != id) break;
            var a = Math.Max(fromChar, s.Start);
            var b = Math.Min(toChar, s.Start + s.Len);
            if(b <= a) continue;
            var x0 = TextSelection.XAt(s, a - s.Start, Measure);
            var x1 = TextSelection.XAt(s, b - s.Start, Measure);
            dl.AddRectFilled(new Vector2(x0, s.Y), new Vector2(Math.Max(x1, x0 + 1), s.Y + s.H), col);
        }
    }

    /// <summary>The drawn text of every message this frame, rebuilt from the recorded pieces (gaps are line breaks).</summary>
    private Dictionary<Guid, string> DrawnTexts()
    {
        var parts = new Dictionary<Guid, System.Text.StringBuilder>();
        foreach(var s in Sel.Segs)
        {
            if(!parts.TryGetValue(s.Id, out var sb)) parts[s.Id] = sb = new System.Text.StringBuilder();
            while(sb.Length < s.Start) sb.Append('\n');
            if(sb.Length > s.Start) continue; // overlapping piece (should not happen)
            sb.Append(s.Src, s.SrcStart, s.Len);
        }
        var d = new Dictionary<Guid, string>(parts.Count);
        foreach(var (k, v) in parts) d[k] = v.ToString();
        return d;
    }

    /// <summary>1.5.0.2121: copy text. Drawn prefix pieces (timestamp, name) are part of the selection offsets, but the copy keeps
    /// the 1.5.0.2120 format (linePrefix + message text), so offsets are shifted past each message's drawn prefix first.
    /// A selection starting on a timestamp or name copies that line whole.</summary>
    private string CopyText<T>(IReadOnlyList<T> items, Func<T, Guid> id, Func<T, string> linePrefix, out int lines)
    {
        var texts = DrawnTexts();
        if(Sel.Anchor is not { } a || Sel.End is not { } e) { lines = 0; return ""; }
        TextSelection.Pos Shift(TextSelection.Pos p) => new(p.Id, Math.Max(0, p.Char - prefixLen.GetValueOrDefault(p.Id)));
        string Body(T m)
        {
            var g = id(m);
            var t = texts.GetValueOrDefault(g) ?? "";
            var n = Math.Min(prefixLen.GetValueOrDefault(g), t.Length);
            return n > 0 ? t[n..] : t;
        }
        Sel.Set(Shift(a), Shift(e));
        try { return Sel.BuildText(items, id, Body, out lines, linePrefix, true, DrawnTimestampLead); }
        finally { Sel.Set(a, e); }
    }

    internal void EndFrame<T>(bool on, IReadOnlyList<T> items, Func<T, Guid> id, Func<T, string> linePrefix)
    {
        recorder = null;
        recOwner = null;
        ClickOnRelease = false;
        if(!on)
        {
            MouseNearText = false;
            MenuLink = null;
            return;
        }
        var mouse = ImGui.GetMousePos();
        var hovered = ImGui.IsWindowHovered();
        var segs = Sel.Segs;
        MouseNearText = hovered && TextSelection.NearText(segs, mouse.X, mouse.Y, PadX, PadY);
        var clicked = ImGui.IsMouseClicked(ImGuiMouseButton.Left);
        var dragging = ImGui.IsMouseDragging(ImGuiMouseButton.Left, 4f * ImGuiHelpers.GlobalScale);
        TextSelection.Pos? hit = null;
        if((clicked && MouseNearText) || (Sel.PressedOnText && dragging))
            hit = TextSelection.Hit(segs, mouse.X, mouse.Y, Measure, true);
        Sel.UpdateMouse(hovered, clicked, dragging, ImGui.IsMouseReleased(ImGuiMouseButton.Left), MouseNearText, hit);

        if(Sel.Dragging)
        {
            var top = ImGui.GetWindowPos().Y;
            var bottom = top + ImGui.GetWindowHeight();
            if(mouse.Y < top) ImGui.SetScrollY(Math.Max(0, ImGui.GetScrollY() - (top - mouse.Y) * 0.5f));
            else if(mouse.Y > bottom) ImGui.SetScrollY(Math.Min(ImGui.GetScrollMaxY(), ImGui.GetScrollY() + (mouse.Y - bottom) * 0.5f));
        }

        // The existing right-click message menu opens this frame: snapshot the link under the mouse and the selection.
        if(hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
        {
            MenuLink = null; MenuText = null;
            var texts = DrawnTexts();
            if(TextSelection.Hit(segs, mouse.X, mouse.Y, Measure, false) is { } at && texts.TryGetValue(at.Id, out var mt))
                MenuLink = TextSelection.UrlAt(mt, at.Char);
            if(Sel.HasSelection)
            {
                var t = CopyText(items, id, linePrefix, out var n);
                MenuText = t.Length > 0 ? t : null;
                MenuCount = n;
            }
        }

        if(!Sel.HasSelection)
        {
            MenuText = null;
            return;
        }
        var io = ImGui.GetIO();
        var winHov = ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var winFoc = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        var typing = io.WantTextInput; // recomputed by NewFrame from last frame's active text box
        if((winHov || winFoc) && !typing)
        {
            CopyKeyGuard.MarkCopyable();
            if(io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.C, false))
            {
                var t = CopyText(items, id, linePrefix, out _);
                if(t.Length > 0) ImGui.SetClipboardText(t);
            }
            else if(winFoc && ImGui.IsKeyPressed(ImGuiKey.Escape, false))
                Sel.Clear();
        }
        // Keep Ctrl+C from reaching the game (it opens the currency window) while Ctrl is held over a selection.
        if(CopyKeyGuard.ShouldArm(Sel.HasSelection, winHov, winFoc, typing, io.KeyCtrl))
            CopyKeyGuard.Arm();
    }

    /// <summary>Menu entries for the existing right-click message menu.</summary>
    internal void DrawMenuItem()
    {
        if(MenuLink is { } l)
        {
            if(ImGui.Selectable("Copy link")) ImGui.SetClipboardText(l);
            if(ImGui.IsItemHovered()) ImGui.SetTooltip(l);
        }
        if(MenuText is { } t && ImGui.Selectable(MenuCount <= 1 ? "Copy selection" : $"Copy selection ({MenuCount} lines)"))
            ImGui.SetClipboardText(t);
        if(MenuLink != null || MenuText != null) ImGui.Separator();
    }
}