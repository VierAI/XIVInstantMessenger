// VierAIfied 1.5.0.2142: Quick Symbols picker button beside the chat input (AI generated code).
using System;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Ipc.Exceptions;

namespace Messenger.VierAIfied;

internal static class QuickSymbolsButton
{
    private const string OpenPickerName = "QuickSymbols.OpenPicker";
    private const string ButtonId = "QuickSymbolsPicker";
    private const long RefreshIntervalMs = 1000;

    private static ICallGateSubscriber<string, bool> openPicker;
    private static bool cachedAvailable;
    private static long lastCheckMs = long.MinValue;
    private static bool loggedFailure;

    /// <summary>Draws the Quick Symbols button on the current input bar row when Quick Symbols is loaded.</summary>
    internal static void Draw(QuickSymbolsSlot slot)
    {
        if(slot == null || !slot.Enabled || !IsAvailable()) return;
        ImGui.SameLine(0, 2);
        if(ImGuiEx.IconButton(FontAwesomeIcon.Icons, ButtonId))
        {
            Open(slot);
        }
        ImGuiEx.Tooltip("Quick Symbols");
    }

    private static void Open(QuickSymbolsSlot slot)
    {
        QuickSymbolsBridge.SelectTarget(slot);
        try
        {
            var sub = GetSubscriber();
            if(sub != null && sub.HasFunction)
            {
                sub.InvokeFunc(QuickSymbolsBridge.Owner);
            }
        }
        catch(IpcError)
        {
            cachedAvailable = false;
            lastCheckMs = long.MinValue;
        }
        catch(Exception ex)
        {
            LogOnce(ex);
        }
    }

    private static bool IsAvailable()
    {
        var now = Environment.TickCount64;
        if(lastCheckMs != long.MinValue && now - lastCheckMs < RefreshIntervalMs)
        {
            return cachedAvailable;
        }
        lastCheckMs = now;
        cachedAvailable = ProbeAvailable();
        return cachedAvailable;
    }

    private static bool ProbeAvailable()
    {
        try
        {
            var pi = Svc.PluginInterface;
            if(pi == null) return false;
            var loaded = false;
            foreach(var plugin in pi.InstalledPlugins)
            {
                if(plugin.IsLoaded &&
                   (string.Equals(plugin.InternalName, "QuickSymbolsVierAIfied", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(plugin.InternalName, "QuickSymbols", StringComparison.OrdinalIgnoreCase)))
                {
                    loaded = true;
                    break;
                }
            }
            if(!loaded) return false;
            var sub = GetSubscriber();
            return sub != null && sub.HasFunction;
        }
        catch(Exception)
        {
            return false;
        }
    }

    private static ICallGateSubscriber<string, bool> GetSubscriber()
    {
        return openPicker ??= Svc.PluginInterface?.GetIpcSubscriber<string, bool>(OpenPickerName);
    }

    /// <summary>Clears cached IPC subscriber and availability state on plugin disposal.</summary>
    internal static void Dispose()
    {
        openPicker = null;
        cachedAvailable = false;
        lastCheckMs = long.MinValue;
        loggedFailure = false;
    }

    private static void LogOnce(Exception ex)
    {
        if(loggedFailure) return;
        loggedFailure = true;
        PluginLog.Verbose($"Quick Symbols picker button failed: {ex.Message}");
    }
}
