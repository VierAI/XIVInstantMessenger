using Dalamud.Game.ClientState.Objects.SubKinds;
using ECommons.Automation;
using ECommons.Configuration;
using ECommons.Events;
using ECommons.ExcelServices;
using ECommons.Funding;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.PartyFunctions;
using ECommons.Singletons;
using ECommons.Throttlers;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;
using Messenger.Configuration;
using Messenger.FontControl;
using Messenger.FriendListManager;
using Messenger.Gui;
using Messenger.Gui.Settings;
using Messenger.Services;

namespace Messenger;

public unsafe class Messenger : IDalamudPlugin
{
    public string Name => "XIV Instant Messenger";
    public static Messenger P;
    public static Config C => P.Config;
    internal GameFunctions GameFunctions;
    internal OutboundChatQueue SendQueue;
    internal WindowSystem WindowSystemMain;
    internal WindowSystem WindowSystemChat;
    internal GuiSettings GuiSettings;
    private Config Config;
    internal ContextMenuManager ContextMenuManager;
    internal PartyFunctions PartyFunctions;
    internal Logger Logger;
    internal QuickButton QuickButton;
    internal MessageHistory lastHistory = null;
    internal string[] TargetCommands;
    internal bool Hidden = false;
    internal FontManager FontManager = null;
    internal Dictionary<float, string> WhitespaceMap = [];
    internal TabSystem TabSystem;
    internal List<TabSystem> TabSystems = [];
    public string CurrentPlayer = null;

    public Messenger(IDalamudPluginInterface pi)
    {
        P = this;
        ECommonsMain.Init(pi, this);
        // Import the official XIM settings on first start.
        VierAIfiedMigration.ImportOfficialSettings(pi, msg => ECommons.Logging.PluginLog.Information(msg));
        PatreonBanner.IsOfficialPlugin = () => true;
        new TickScheduler(delegate
        {
            EzConfig.Migrate<Config>();
            Config = EzConfig.Init<Config>();
            SendQueue = new(DispatchQueuedTell);
            VierAIfied.AutoTranslateWords.Preload(); // VierAIfied: warm the auto-translate list for Tab
            WindowSystemMain = new();
            WindowSystemChat = new();
            SingletonServiceManager.Initialize(typeof(S));
            GameFunctions = new();
            GuiSettings = new();
            WindowSystemMain.AddWindow(GuiSettings);
            Svc.PluginInterface.UiBuilder.Draw += WindowSystemMain.Draw;
            Svc.PluginInterface.UiBuilder.OpenConfigUi += delegate { GuiSettings.IsOpen = true; };
            Svc.PluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
            Svc.Commands.AddHandler("/xim", new(OnCommand)
            {
                HelpMessage = "open main control window\n/xim h|hide → temporarily hide/show all message windows\n/xim c|close → close all active windows and reset cascading positions\n/xim <partial player name> - attempt to open chat history with specified player",
            });
            Svc.Commands.AddHandler("/msg", new(OnCommand) { HelpMessage = "Alias" });
            PartyFunctions = new();
            Logger = new();
            QuickButton = new();
            WindowSystemMain.AddWindow(QuickButton);
            Svc.Framework.Update += Tick;
            VierAIfiedShared.CopyKeyGuard.Init(Svc.KeyState); // VierAIfied: keep Ctrl+C on a selection from the game
            Svc.Framework.Update += VierAIfiedShared.CopyKeyGuard.OnUpdate;
            VierAIfied.QuickSymbolsBridge.Init(); // VierAIfied 1.5.0.2141: Quick Symbols IPC
            TargetCommands = Svc.Data.GetExcelSheet<TextCommand>()
                .Where(x => (x.Unknown0 == 2 && x.Unknown1 == 1 && x.Unknown2 == 2 && x.RowId != 401) || x.Command.ToString() == "/trade")
                .SelectMulti(x => x.Command.ToString(), x => x.Alias.ToString(),
                    x => x.ShortCommand.ToString(), x => x.ShortAlias.ToString())
                .Where(x => !string.IsNullOrEmpty(x)).ToArray();
            TabSystem = new(null);
            WindowSystemMain.AddWindow(TabSystem);
            Tabs(C.Tabs);
            Svc.ClientState.Logout += ClientState_Logout;
            Svc.ClientState.TerritoryChanged += ClearSendQueueOnTerritory;
            FontManager = new();
            RebuildTabSystems();
            ProperOnLogin.RegisterAvailable(OnLogin, true);
            ReapplyVisibilitySettings();
        });
    }

    public void ReapplyVisibilitySettings()
    {
        Svc.PluginInterface.UiBuilder.DisableGposeUiHide = C.UIShowGPose;
        Svc.PluginInterface.UiBuilder.DisableAutomaticUiHide = C.UIShowHidden;
        Svc.PluginInterface.UiBuilder.DisableCutsceneUiHide = C.UIShowCutscene;
    }

    private void OnLogin()
    {
        CurrentPlayer = Player.NameWithWorld;
        if(C.SplitLogging)
        {
            if(C.SplitAutoUnload)
            {
                Utils.UnloadAllChat();
            }
            else
            {
                Utils.ReloadAllChat();
            }
        }
    }

    private void ClearSendQueueOnTerritory(uint _) => SendQueue.Clear();

    internal void ClientState_Logout(int a, int b)
    {
        SendQueue.Clear();
        if(C.CloseLogout)
        {
            foreach(var x in S.MessageProcessor.Chats)
            {
                x.Value.ChatWindow.Input.ClearHistory(); // VierAIfied 1.5.0.2141: tabbed mode skips ChatWindow.OnClose
                x.Value.ChatWindow.IsOpen = false;
            }
        }
    }

    internal void RebuildTabSystems()
    {
        TabSystems.Each(WindowSystemMain.RemoveWindow);
        TabSystems.Clear();
        foreach(var x in C.TabWindows)
        {
            TabSystems.Add(new(x));
        }
        TabSystems.Each(WindowSystemMain.AddWindow);
        PluginLog.Verbose($"Tab systems: {TabSystems.Select(x => x.Name).Join(",")}");
    }

    public void Dispose()
    {
        Svc.PluginInterface.UiBuilder.OpenMainUi -= OpenMainUi;
        Svc.PluginInterface.UiBuilder.Draw -= WindowSystemMain.Draw;
        Svc.PluginInterface.UiBuilder.Draw -= WindowSystemChat.Draw;
        Svc.Commands.RemoveHandler("/msg");
        Svc.Commands.RemoveHandler("/xim");
        Safe(() => GameFunctions.Dispose());
        Svc.Framework.Update -= Tick;
        Svc.Framework.Update -= VierAIfiedShared.CopyKeyGuard.OnUpdate;
        Safe(() => VierAIfied.QuickSymbolsBridge.Dispose()); // VierAIfied 1.5.0.2141
        Safe(() => Logger.Dispose());
        Safe(() => PartyFunctions.Dispose());
        if(FontManager != null) Safe(() => FontManager.Dispose());
        Svc.ClientState.Logout -= ClientState_Logout;
        Svc.ClientState.TerritoryChanged -= ClearSendQueueOnTerritory;
        SendQueue?.Clear(false);
        ECommonsMain.Dispose();
        P = null;
    }

    internal void Tabs(bool useTabs)
    {
        if(useTabs)
        {
            Svc.PluginInterface.UiBuilder.Draw -= WindowSystemChat.Draw;
        }
        else
        {
            Svc.PluginInterface.UiBuilder.Draw += WindowSystemChat.Draw;
        }
    }

    internal MessageHistory GetPreviousMessageHistory(MessageHistory current)
    {
        MessageHistory previous = null;
        var timeDiff = long.MaxValue;
        var timeCurrent = current.GetLatestMessageTime();
        foreach(var x in S.MessageProcessor.Chats.Values)
        {
            var latest = x.GetLatestMessageTime();
            if(latest != 0)
            {
                var curDiff = timeCurrent - latest;
                if(curDiff < timeDiff && curDiff > 0)
                {
                    timeDiff = curDiff;
                    previous = x;
                }
            }
        }
        return previous ?? GetMostRecentChat(current.HistoryPlayer);
    }

    internal MessageHistory GetMostRecentChat(Sender? exclude = null)
    {
        MessageHistory chat = null;
        long time = 0;
        foreach(var x in S.MessageProcessor.Chats.Values)
        {
            var latest = x.GetLatestMessageTime();
            if(latest > time && (exclude == null || exclude.Value != x.HistoryPlayer))
            {
                chat = x;
                time = latest;
            }
        }
        return chat;
    }

    internal string GetWhitespacesForLen(float len)
    {
        if(WhitespaceMap.TryGetValue(len, out var x))
        {
            return x;
        }
        else
        {
            var spc = " ";
            for(var i = 0; i < 500; i++)
            {
                if(ImGui.CalcTextSize(spc).X < len)
                {
                    spc += " ";
                }
                else
                {
                    break;
                }
            }
            if(!C.IncreaseSpacing) spc = spc[0..^1];
            WhitespaceMap[len] = spc;
            return spc;
        }
    }

    private void OpenMainUi() => GuiSettings.IsOpen = true;

    private void OnCommand(string cmd, string args)
    {
        if(args == "")
        {
            GuiSettings.IsOpen = true;
        }
        else if(args.EqualsAny("hide", "h"))
        {
            Hidden = !Hidden;
            Notify.Success($"Current chat windows have been {(Hidden ? "hidden" : "shown")}");
        }
        else if(args.EqualsAny("close", "c"))
        {
            foreach(var x in S.MessageProcessor.Chats.Values)
            {
                x.ChatWindow.Input.ClearHistory(); // VierAIfied 1.5.0.2141: tabbed mode skips ChatWindow.OnClose
                x.ChatWindow.IsOpen = false;
            }
            Notify.Success($"All chat windows have been closed");
        }
        else
        {
            foreach(var x in S.MessageProcessor.Chats)
            {
                if(x.Key.GetChannelName().Contains(args, StringComparison.OrdinalIgnoreCase))
                {
                    P.OpenMessenger(x.Key, true);
                    S.MessageProcessor.Chats[x.Key].SetFocusAtNextFrame();
                    return;
                }
            }
            Notify.Info("Searching in logs...");
            Utils.OpenOffline(args);
        }
    }

    private bool spellInitDone;
    private void Tick(object framework)
    {
        SendQueue.Tick();
        // Same text-ahead-of-keys bypass as ChatTwo.
        VierAIfied.InputQueue.PassTextAheadOfKeyEdges(PluginLog.Warning);
        if (!spellInitDone) { spellInitDone = true; // VierAIfied 1.5.0.2122: init once (Poll() re-checks the config every 2 s), not every frame
        VierAIfiedShared.SpellChecker.Init(Svc.PluginInterface.ConfigDirectory.FullName, msg => PluginLog.Information(msg), () => S.MessageProcessor.Chats.Keys.Select(x => x.Name).Concat(Svc.Objects.Where(o => o.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Pc).Select(o => o.Name.ToString())).ToList()); // VierAIfied: spell checker (VierAIfied/SpellCheck.cs)
        }

        if(C.EnableKey)
        {
            if((ImGuiEx.IsKeyPressed((int)C.Key, false) || Svc.KeyState.GetRawValue(C.Key) != 0)
                && ModifierKeyMatch(C.ModifierKey))
            {
                Svc.KeyState.SetRawValue(C.Key, 0);
                var toOpen = lastHistory;
                if(C.CycleChatHotkey)
                {
                    foreach(var x in S.MessageProcessor.Chats.Values)
                    {
                        if(x.ChatWindow.IsFocused)
                        {
                            toOpen = GetPreviousMessageHistory(x) ?? toOpen;
                            break;
                        }
                    }
                }
                if(toOpen != null)
                {
                    toOpen.ChatWindow.IsOpen = true;
                    toOpen.SetFocusAtNextFrame();
                    if(Svc.Condition[ConditionFlag.InCombat])
                    {
                        toOpen.ChatWindow.KeepInCombat = true;
                        Notify.Info("This chat will not be hidden in combat");
                    }
                }
                else
                {
                    Notify.Error("There are no chats yet");
                }
            }
        }
    }

    private static bool ModifierKeyMatch(ModifierKey k)
    {
        if(k == ModifierKey.None)
        {
            return !ImGui.GetIO().KeyAlt && !ImGui.GetIO().KeyCtrl && !ImGui.GetIO().KeyShift;
        }
        else if(k == ModifierKey.Alt)
        {
            return ImGui.GetIO().KeyAlt && !ImGui.GetIO().KeyCtrl && !ImGui.GetIO().KeyShift;
        }
        else if(k == ModifierKey.Ctrl)
        {
            return !ImGui.GetIO().KeyAlt && ImGui.GetIO().KeyCtrl && !ImGui.GetIO().KeyShift;
        }
        else if(k == ModifierKey.Shift)
        {
            return !ImGui.GetIO().KeyAlt && !ImGui.GetIO().KeyCtrl && ImGui.GetIO().KeyShift;
        }
        return false;
    }

    internal void OpenMessenger(Sender s, bool open = true)
    {
        PluginLog.Verbose($"Sender is {s.Name}");
        if(s.Name != null)
        {
            if(!S.MessageProcessor.Chats.TryGetValue(s, out var value))
            {
                value = new(s);
                S.MessageProcessor.Chats[s] = value;
            }
            if(open) value.ChatWindow.IsOpen = true;
        }
    }

    internal string SendDirectMessage(string destination, string message, bool generic = false)
    {
        // Commands and channel windows retain their original immediate behavior and never reset the tell gap.
        if(!FixedTellRequest.ShouldQueue(generic, message))
            return SendDirectMessageNow(destination, message, generic);
        try
        {
            FixedTellRequest.ValidateLiteral(message);
            VierAIfied.AutoTranslateWords.ValidateLiteralForQueue(message);
            var parts = destination.Split('@');
            if(parts.Length != 2 || parts[0].Contains('<') || parts[0].Contains('>'))
                return "Select a fixed conversation recipient before queueing; input was kept.";
            var world = ExcelWorldHelper.Get(parts[1]);
            if(world == null || !world.Value.IsPublic)
                return "The conversation recipient has no public home world; input was kept.";
            var recipient = new Sender(parts[0], world.Value.RowId);
            S.MessageProcessor.TryFindCID(recipient, out var cid);
            var request = new FixedTellRequest(recipient.Name, world.Value.Name.ToString(), (ushort)recipient.HomeWorld, cid, message);
            return SendQueue.Add(request); // The GUI clears input only after successful admission.
        }
        catch(Exception e)
        {
            return e.Message;
        }
    }

    private string DispatchQueuedTell(FixedTellRequest request) => SendDirectMessageNow(request.Address, request.Message, false, request);

    private string SendDirectMessageNow(string destination, string message, bool generic = false, FixedTellRequest bound = null)
    {
        try
        {
            if(Svc.ClientState.LocalPlayer == null) return "Not logged in";
            if(generic)
            {
                VierAIfied.AutoTranslateWords.Send($"/{destination} {message}");
                return null;
            }

            // Contextual helpers never receive slash literals; use an explicit named tell instead.
            FixedTellRequest.ValidateText(message);
            Sender recipient;
            if(bound != null)
                recipient = new Sender(bound.Name, bound.WorldId);
            else
            {
                var parts = destination.Split('@');
                if(parts.Length != 2) return "Invalid fixed tell recipient.";
                var world = ExcelWorldHelper.Get(parts[1]);
                if(world == null || !world.Value.IsPublic) return "Invalid tell home world.";
                recipient = new Sender(parts[0], world.Value.RowId);
            }
            if(message.TrimStart().StartsWith('/'))
            {
                // Passthrough-disabled slash text is literal, immediate and never counted by the queue.
                VierAIfied.AutoTranslateWords.SendExplicitTell(destination, message);
                return null;
            }
            if(Utils.IsInForay())
                return Utils.SendTellInForay(recipient, message, bound?.ContentId ?? 0);

            var acquaintance = S.PartyFinderMonitor.CanSendMessage(destination)
                ? Utils.SendReplyViaAcq(recipient, message, bound?.ContentId ?? 0)
                : TellSendAttempt.Unavailable;
            return acquaintance.OrFallback(() =>
            {
                // Explicit recipient only; no /reply or target placeholder is retained in queued work.
                VierAIfied.AutoTranslateWords.SendExplicitTell(destination, message);
                return null;
            });
        }
        catch(ArgumentException e)
        {
            return e.Message;
        }
        catch(Exception e)
        {
            e.Log();
            return "Tell dispatch failed; pending text was retained.";
        }
    }

    internal bool IsFriend(Sender s)
    {
        foreach(var x in FriendList.Get())
        {
            if(x.Name.ToString() == s.Name && x.HomeWorld == s.HomeWorld)
            {
                return true;
            }
        }
        return false;
    }

    internal void OpenCharaCard(Sender player)
    {
        if(!EzThrottler.Throttle($"CharaCard{player.GetPlayerName()}", 1000))
        {
            Notify.Error("Too fast, please wait!");
        }
        foreach(var x in Svc.Objects)
        {
            if(x is IPlayerCharacter pc && pc.Name.ToString() == player.Name && pc.HomeWorld.RowId == player.HomeWorld && pc.IsTargetable)
            {
                AgentCharaCard.Instance()->OpenCharaCard(x.Struct());
                PluginLog.Verbose($"Opening characard via gameobject {x}");
                return;
            }
        }
        if(S.MessageProcessor.TryFindCID(player, out var cid))
        {
            AgentCharaCard.Instance()->OpenCharaCard(cid);
            PluginLog.Verbose($"Opening characard via cid {cid:X16}");
            return;
        }
        else
        {
            Notify.Error("Unable to open adventurer plate at this moment");
        }
    }

    internal string InviteToParty(Sender player, bool sameWorld, ulong? cidOverride = null)
    {
        //Notify.Error("Invite to party is temporarily disabled");
        //return "Invite to party is temporarily disabled";
        if(Svc.ClientState.LocalPlayer == null)
        {
            return "Not logged in";
        }
        if(Svc.Condition[ConditionFlag.ParticipatingInCrossWorldPartyOrAlliance])
        {
            return "Cross-world parties are not supported";
        }
        if(TryGetAddonByName<FFXIVClientStructs.FFXIV.Component.GUI.AtkUnitBase>("ChatLog", out var addon) && addon->IsVisible)
        {
            var party = Svc.Party;
            var leader = (ulong?)party[(int)party.PartyLeaderIndex]?.ContentId;
            var isLeader = party.Length == 0 || Svc.ClientState.LocalContentId == leader;
            var isInParty = UniversalParty.Members.Any(x => x.NameWithWorld == player.ToString());
            var inInstance = GameFunctions.IsInInstance();
            var isValidInstanceForInvite = Player.TerritoryIntendedUse.EqualsAny(
                TerritoryIntendedUseEnum.Eureka,
                TerritoryIntendedUseEnum.Bozja,
                TerritoryIntendedUseEnum.Occult_Crescent,
                TerritoryIntendedUseEnum.Diadem_3,
                TerritoryIntendedUseEnum.Large_Scale_Raid,
                TerritoryIntendedUseEnum.Large_Scale_Savage_Raid
                );
            if(isLeader)
            {
                if(!isInParty)
                {
                    if(!inInstance)
                    {
                        if(sameWorld)
                        {
                            if(!EzThrottler.Throttle($"Invite{player.GetPlayerName()}", 2000)) return "Please wait before attempting to invite this player again";
                            PartyFunctions.InviteSameWorld(player.Name, (ushort)player.HomeWorld, cidOverride ?? 0);
                            return null;
                        }
                        else
                        {
                            if(cidOverride != null && cidOverride.Value != 0)
                            {
                                if(!EzThrottler.Throttle($"Invite{player.GetPlayerName()}", 2000)) return "Please wait before attempting to invite this player again";
                                PartyFunctions.InviteOtherWorld(cidOverride.Value, (ushort)player.HomeWorld);
                                return null;
                            }
                            else if(S.MessageProcessor.TryFindCID(player, out var cid))
                            {
                                if(!EzThrottler.Throttle($"Invite{player.GetPlayerName()}", 2000)) return "Please wait before attempting to invite this player again";
                                PartyFunctions.InviteOtherWorld(cid, (ushort)player.HomeWorld);
                                return null;
                            }
                            else
                            {
                                return "Content ID is unknown; please have a chat with player before inviting them.";
                            }
                        }
                    }
                    else if(isValidInstanceForInvite)
                    {
                        if(cidOverride != null && cidOverride.Value != 0)
                        {
                            if(!EzThrottler.Throttle($"Invite{player.GetPlayerName()}", 2000)) return "Please wait before attempting to invite this player again";
                            PartyFunctions.InviteInInstance(cidOverride.Value);
                            return null;
                        }
                        else if(S.MessageProcessor.TryFindCID(player, out var cid))
                        {
                            if(!EzThrottler.Throttle($"Invite{player.GetPlayerName()}", 2000)) return "Please wait before attempting to invite this player again";
                            PartyFunctions.InviteInInstance(cid);
                            return null;
                        }
                        else
                        {
                            return "Content ID is unknown; please have a chat with player before inviting them.";
                        }
                    }
                    else
                    {
                        return "Unable to invite now.";
                    }
                }
                else
                {
                    return "This member is in the party";
                }
            }
            else
            {
                return "You are not a leader, can not invite";
            }
        }
        else
        {
            return "It appears that you can not invite to party right now.\nIf you believe this is an error, please contact developer.";
        }
    }
}
