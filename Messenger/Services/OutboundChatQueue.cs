using System;
using System.Collections.Generic;
using ECommons.DalamudServices;
using ECommons.ImGuiMethods;

namespace Messenger.Services;

// AI generated code. Bounded FIFO for ordinary fixed-recipient window tells only.
internal sealed class OutboundChatQueue
{
    internal const int MaximumCount = 32;
    internal const int MaximumBytes = 16384;
    internal const long ConfirmationAgeMs = 120000;
    private sealed record Pending(FixedTellRequest Request, int Bytes)
    {
        internal long EnqueuedAt;
    }
    private readonly Queue<Pending> waiting = new();
    private readonly Func<FixedTellRequest, string> dispatch;
    private readonly Func<long> clock;
    private long lastDispatch;
    private bool dispatched;
    internal bool Paused { get; private set; }
    internal int Count => waiting.Count;
    internal int RetainedBytes { get; private set; }

    internal OutboundChatQueue(Func<FixedTellRequest, string> dispatch, Func<long> clock = null)
    {
        this.dispatch = dispatch;
        this.clock = clock ?? (() => Environment.TickCount64);
    }

    internal string Add(FixedTellRequest request)
    {
        if(!Svc.ClientState.IsLoggedIn) return "Not logged in; input was not queued.";
        if(!FixedTellRequest.ShouldQueue(false, request.Message)) return "Only ordinary tell text can be queued; input was not queued.";
        FixedTellRequest.ValidateLiteral(request.Message);
        if(string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.WorldName) || request.WorldId == 0
            || request.Name.Contains('<') || request.Name.Contains('>'))
            return "Select a fixed tell recipient before sending; input was not queued.";
        var bytes = request.RetainedBytes;
        if(waiting.Count >= MaximumCount || bytes > MaximumBytes - RetainedBytes)
            return "Tell queue is full (32 messages or 16 KiB). Input was kept; wait or clear pending tells in Settings > General.";
        waiting.Enqueue(new(request, bytes) { EnqueuedAt = clock() });
        RetainedBytes += bytes;
        return null;
    }

    // Only the plugin's Framework.Update handler dispatches queued work.
    internal void Tick()
    {
        if(Paused || waiting.Count == 0 || !Svc.ClientState.IsLoggedIn) return;
        var item = waiting.Peek();
        var now = clock();
        if(now - item.EnqueuedAt >= ConfirmationAgeMs)
        {
            Paused = true;
            Notify.Error("Pending tells are over two minutes old. Nothing was dropped. Confirm/retry or clear them in Settings > General.");
            return;
        }
        if(dispatched && now - lastDispatch < Math.Clamp(Messenger.C.OutgoingChatGapMs, 500, 10000)) return;
        lastDispatch = now;
        dispatched = true;
        try
        {
            var error = dispatch(item.Request);
            if(error != null) throw new InvalidOperationException(error);
            if(waiting.Count > 0 && ReferenceEquals(waiting.Peek(), item))
            {
                waiting.Dequeue();
                RetainedBytes -= item.Bytes;
            }
        }
        catch(Exception)
        {
            Paused = true;
            Notify.Error("Tell queue paused after a send error. Pending text is retained; confirm/retry may duplicate an uncertain send. See Settings > General.");
        }
    }

    internal void Retry()
    {
        // Explicit confirmation renews stale messages, never their bound recipients.
        foreach(var item in waiting) item.EnqueuedAt = clock();
        Paused = false;
    }

    internal void Clear(bool announce = true)
    {
        var count = waiting.Count;
        waiting.Clear();
        RetainedBytes = 0;
        Paused = false;
        if(announce && count != 0) Notify.Info($"Cleared {count} pending tell message(s).");
        // Retain the last ordinary-tell timestamp. Slash commands never touch it.
    }
}