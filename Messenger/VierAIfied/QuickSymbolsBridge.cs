// VierAI-fied fork support (AI generated code).
// Quick Symbols support (1.5.0.2141). The Quick Symbols plugin types into the game's own text boxes; XIM's message input is an
// ImGui box, so it has to be told where to type through the plugin's IPC:
//  - QuickSymbols.WatchInput(string owner) -> bool: called every frame while an XIM message input has focus, with owner "XIM".
//    It tells Quick Symbols which plugin input the /qs picker should serve.
//  - QuickSymbols.SymbolSelected(string owner, string symbol): raised when a symbol is picked. Only owner "XIM" is used.
// A picked symbol is queued on the input that was focused last. That input inserts it at its saved caret (or over its saved
// selection) the next time it draws, then takes focus back with the caret after the symbol and nothing selected.
// Nothing happens, and nothing is logged repeatedly, when Quick Symbols is not installed or is reloaded.
using System;
using System.Collections.Generic;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;

namespace Messenger.VierAIfied;

internal static class QuickSymbolsBridge
{
    internal const string Owner = "XIM";
    private const string WatchName = "QuickSymbols.WatchInput";
    private const string SelectedName = "QuickSymbols.SymbolSelected";
    // A symbol picked later than this after the input last had focus is ignored (Quick Symbols itself uses 15 s).
    private const long WatchWindowMs = 30000;

    private static readonly object Sync = new();
    private static ICallGateSubscriber<string, bool> watch;
    private static ICallGateSubscriber<string, string, object> selected;
    private static readonly Action<string, string> Handler = OnSelected;
    private static WeakReference<QuickSymbolsSlot> active;
    private static long lastWatchMs;
    private static bool wasReady;
    private static bool loggedFailure;

    internal static void Init()
    {
        try
        {
            watch = Svc.PluginInterface.GetIpcSubscriber<string, bool>(WatchName);
            selected = Svc.PluginInterface.GetIpcSubscriber<string, string, object>(SelectedName);
            Subscribe();
        }
        catch(Exception ex)
        {
            LogOnce(ex);
        }
    }

    internal static void Dispose()
    {
        QuickSymbolsButton.Dispose(); // VierAIfied 1.5.0.2142
        try { selected?.Unsubscribe(Handler); }
        catch(Exception) { /* already gone */ }
        lock(Sync)
        {
            active = null;
        }
        watch = null;
        selected = null;
        wasReady = false;
    }

    private static void Subscribe()
    {
        if(selected == null) return;
        selected.Unsubscribe(Handler); // never twice, e.g. after Quick Symbols was reloaded
        selected.Subscribe(Handler);
    }

    /// <summary>Called every frame the given input has focus.</summary>
    internal static void Watch(QuickSymbolsSlot slot)
    {
        lock(Sync)
        {
            if(active == null || !active.TryGetTarget(out var current) || !ReferenceEquals(current, slot))
                active = new WeakReference<QuickSymbolsSlot>(slot);
            lastWatchMs = Environment.TickCount64;
        }
        if(watch == null) return;
        try
        {
            var ready = watch.HasFunction;
            if(ready && !wasReady) Subscribe(); // Quick Symbols just appeared (or came back after a reload)
            wasReady = ready;
            if(ready) watch.InvokeFunc(Owner);
        }
        catch(IpcError)
        {
            wasReady = false; // not installed, not loaded yet, or unloading: try again next frame
        }
        catch(Exception ex)
        {
            wasReady = false;
            LogOnce(ex);
        }
    }

    // VierAIfied 1.5.0.2142: button click selects this input's slot even if it was not focused yet.
    /// <summary>Marks the given input slot as the active Quick Symbols target if enabled.</summary>
    internal static void SelectTarget(QuickSymbolsSlot slot)
    {
        if(slot == null || !slot.Enabled) return;
        lock(Sync)
        {
            if(active == null || !active.TryGetTarget(out var current) || !ReferenceEquals(current, slot))
                active = new WeakReference<QuickSymbolsSlot>(slot);
            lastWatchMs = Environment.TickCount64;
        }
        try
        {
            Subscribe();
        }
        catch(IpcError)
        {
        }
        catch(Exception ex)
        {
            LogOnce(ex);
        }
    }

    /// <summary>The input is closed or gone: forget it and drop anything queued for it.</summary>
    internal static void Forget(QuickSymbolsSlot slot)
    {
        lock(Sync)
        {
            if(active != null && active.TryGetTarget(out var current) && ReferenceEquals(current, slot))
                active = null;
        }
    }

    private static void OnSelected(string owner, string symbol)
    {
        if(owner != Owner || string.IsNullOrEmpty(symbol)) return;
        QuickSymbolsSlot target;
        lock(Sync)
        {
            if(active == null || !active.TryGetTarget(out target)) return;
            if(Environment.TickCount64 - lastWatchMs > WatchWindowMs) return;
        }
        target.Queue(symbol);
    }

    private static void LogOnce(Exception ex)
    {
        if(loggedFailure) return;
        loggedFailure = true;
        PluginLog.Verbose($"Quick Symbols support is off: {ex.Message}");
    }
}

/// <summary>One per message input: its saved caret and selection, and the symbols waiting to be inserted.</summary>
internal sealed class QuickSymbolsSlot
{
    // A queued symbol that has not been inserted after this long is dropped (the input was hidden or its tab was left).
    private const long PendingLifetimeMs = 5000;

    private readonly List<(string symbol, long at)> pending = [];
    private int caret = int.MaxValue, selStart, selEnd; // UTF-8 byte offsets; no caret yet = the end
    private bool windowFocusPending;
    internal bool Enabled = true;

    /// <summary>Call from the input's CallbackAlways event, after the other edits to the buffer are done.</summary>
    internal void Remember(int cursorPos, int selectionStart, int selectionEnd)
    {
        caret = cursorPos;
        selStart = selectionStart;
        selEnd = selectionEnd;
    }

    /// <summary>Call right after the input is drawn.</summary>
    internal void AfterInput(bool inputActive)
    {
        if(Enabled && inputActive) QuickSymbolsBridge.Watch(this);
    }

    internal void Queue(string symbol)
    {
        lock(pending) pending.Add((symbol, Environment.TickCount64));
    }

    /// <summary>Call before the input is drawn. When symbols are waiting, puts them into <paramref name="text"/> and returns
    /// true with the caret (in UTF-8 bytes) to set after the input regains focus.</summary>
    internal bool TakeInsert(ref string text, int maxLength, int byteCap, out int caretBytes)
    {
        caretBytes = -1;
        string[] symbols;
        lock(pending)
        {
            if(pending.Count == 0) return false;
            var now = Environment.TickCount64;
            symbols = pending.Where(x => now - x.at <= PendingLifetimeMs).Select(x => x.symbol).ToArray();
            pending.Clear();
        }
        if(symbols.Length == 0) return false;
        // ImGui keeps one byte of the buffer for its terminator; the game's line cap (when on) is stricter.
        var limit = maxLength > 0 ? maxLength - 1 : -1;
        if(byteCap >= 0 && (limit < 0 || byteCap < limit)) limit = byteCap;
        if(!QuickSymbolsInsert.TryInsert(text, caret, selStart, selEnd, symbols, limit, out var result, out var newCaret, out _))
            return false;
        text = result;
        caret = selStart = selEnd = newCaret;
        caretBytes = newCaret;
        windowFocusPending = true;
        return true;
    }

    /// <summary>True once after an insert: the window should take focus back too (the picker took it).</summary>
    internal bool TakeWindowFocus()
    {
        var r = windowFocusPending;
        windowFocusPending = false;
        return r;
    }

    /// <summary>The window of this input was closed.</summary>
    internal void Close()
    {
        lock(pending) pending.Clear();
        windowFocusPending = false;
        QuickSymbolsBridge.Forget(this);
    }
}
