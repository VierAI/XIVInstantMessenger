// VierAIfied: clickable links in the message log (party finder, items, players, map flags, web links).
// Handlers follow the VierAI-fied Chat 2 PayloadHandler / GameFunctions approach.
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Messenger.Configuration;
using Messenger.Gui;
using Messenger.Services.MessageParsingService.Segments;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using LuminaItem = Lumina.Excel.Sheets.Item;

namespace Messenger.VierAIfied;

/// <summary>Text drawn as a clickable link. Link is a Dalamud payload or a URL string.</summary>
public class SegmentLink : ISegment
{
    public string Text;
    public object Link;

    public SegmentLink(string text, object link)
    {
        Text = text ?? "";
        Link = link;
    }

    public void Draw(Action? postMessageFunctions)
    {
        var id = $"##ximlink{RuntimeHelpers.GetHashCode(this)}";
        ImGui.PushStyleColor(ImGuiCol.Text, ChatLinks.LinkColor(Link));
        try
        {
            Utils.DrawWrappedText(Text, () =>
            {
                ChatLinks.OnItem(Link, id);
                postMessageFunctions?.Invoke();
            });
        }
        finally
        {
            ImGui.PopStyleColor();
        }
        ImGui.SameLine(0, 0);
        ChatLinks.DrawPopup(Link, id);
    }
}

public static unsafe partial class ChatLinks
{
    private static int HoveredFrame = -1;
    /// <summary>True when the last drawn item is a link segment hovered this frame (the old whole-message URL tooltip steps aside).</summary>
    public static bool LinkHoveredThisFrame => HoveredFrame == ImGui.GetFrameCount();

    [GeneratedRegex(@"(https?://[^\s]+)", RegexOptions.IgnoreCase)]
    public static partial Regex UrlRegex();

    public static bool IsLinkPayload(Payload p) => p is PartyFinderPayload or ItemPayload or MapLinkPayload or PlayerPayload;

    public static bool IsLinkTerminator(Payload p) => p is RawPayload r && r.Equals(RawPayload.LinkTerminator);

    public static Vector4 LinkColor(object link) => link switch
    {
        PartyFinderPayload => new Vector4(0.55f, 0.85f, 1f, 1f),
        ItemPayload => new Vector4(1f, 0.85f, 0.45f, 1f),
        MapLinkPayload => new Vector4(0.6f, 1f, 0.6f, 1f),
        PlayerPayload => new Vector4(0.9f, 0.75f, 1f, 1f),
        _ => new Vector4(0.45f, 0.7f, 1f, 1f),
    };

    internal static void OnItem(object link, string id)
    {
        if(!ImGui.IsItemHovered()) return;
        if(link is string && !C.ClickToOpenLink) return;
        HoveredFrame = ImGui.GetFrameCount();
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudWhite);
        try
        {
            ImGui.BeginTooltip();
            DrawTooltip(link);
            ImGui.EndTooltip();
        }
        finally { ImGui.PopStyleColor(); }
        if(ChatSelect.LeftClicked()) // VierAIfied: a drag selects, a click activates
        {
            try { LeftClick(link, id); }
            catch(Exception e) { e.Log(); }
        }
    }

    private static void DrawTooltip(object link)
    {
        switch(link)
        {
            case PartyFinderPayload pf:
                ImGuiEx.Text(pf.LinkType == PartyFinderPayload.PartyFinderLinkType.PartyFinderNotification ? "Party Finder" : $"Party Finder listing #{pf.ListingId}");
                ImGuiEx.Text(ImGuiColors.DalamudGrey, "Click to open");
                break;
            case ItemPayload item:
                var row = Svc.Data.GetExcelSheet<LuminaItem>().GetRowOrDefault(item.ItemId);
                if(row != null)
                {
                    ImGuiEx.Text($"{row.Value.Name}{(item.IsHQ ? " (HQ)" : "")}");
                    var desc = row.Value.Description.ToString();
                    if(desc.Length > 0)
                    {
                        ImGui.Separator();
                        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 25f);
                        ImGui.TextUnformatted(desc);
                        ImGui.PopTextWrapPos();
                    }
                }
                ImGuiEx.Text(ImGuiColors.DalamudGrey, "Click for item options");
                break;
            case MapLinkPayload map:
                ImGuiEx.Text($"{map.PlaceName} {map.CoordinateString}");
                ImGuiEx.Text(ImGuiColors.DalamudGrey, "Click to open the map");
                break;
            case PlayerPayload pl:
                ImGuiEx.Text($"{pl.PlayerName}@{pl.World.ValueNullable?.Name}");
                ImGuiEx.Text(ImGuiColors.DalamudGrey, "Click for player options");
                break;
            case string url:
                ImGuiEx.Text(url);
                ImGuiEx.Text(ImGuiColors.DalamudGrey, "Click to open (asks first unless turned off in settings)");
                break;
        }
    }

    private static void LeftClick(object link, string id)
    {
        switch(link)
        {
            case PartyFinderPayload pf:
                if(pf.LinkType == PartyFinderPayload.PartyFinderLinkType.PartyFinderNotification) OpenPartyFinder();
                else AgentLookingForGroup.Instance()->OpenListing(pf.ListingId);
                break;
            case MapLinkPayload map:
                Svc.GameGui.OpenMapWithMapLink(map);
                break;
            case ItemPayload:
            case PlayerPayload:
                ImGui.OpenPopup(id);
                break;
            case string url:
                new OpenLinkWindow(url);
                break;
        }
    }

    // Same as the Chat 2 GameFunctions.OpenPartyFinder() without a listing id.
    private static void OpenPartyFinder()
    {
        var lfg = AgentLookingForGroup.Instance();
        if(lfg->IsAgentActive())
        {
            var addonId = lfg->GetAddonId();
            var atkModule = RaptureAtkModule.Instance();
            var vtbl = (void**)atkModule->AtkModule.VirtualTable;
            var vf27 = (delegate* unmanaged<RaptureAtkModule*, ulong, ulong, byte>)vtbl[27];
            vf27(atkModule, addonId, 1);
        }
        else
        {
            lfg->Show();
        }
    }

    internal static void DrawPopup(object link, string id)
    {
        if(link is not (ItemPayload or PlayerPayload)) return;
        if(!ImGui.BeginPopup(id)) return;
        try
        {
            if(link is ItemPayload item) DrawItemPopup(item);
            else if(link is PlayerPayload pl) DrawPlayerPopup(pl);
        }
        catch(Exception e) { e.Log(); }
        ImGui.EndPopup();
    }

    private static void DrawItemPopup(ItemPayload item)
    {
        var row = Svc.Data.GetExcelSheet<LuminaItem>().GetRowOrDefault(item.ItemId);
        if(row == null) { ImGuiEx.Text("Unknown item"); return; }
        var name = row.Value.Name.ToString();
        ImGuiEx.Text($"{name}{(item.IsHQ ? " (HQ)" : "")}");
        ImGui.Separator();
        var raw = item.RawItemId;
        if(row.Value.EquipSlotCategory.RowId != 0 && ImGui.Selectable("Try on")) AgentTryon.TryOn(0xFF, raw, 0);
        if(ImGui.Selectable("Search for item")) ItemFinderModule.Instance()->SearchForItem(raw);
        if(ImGui.Selectable("Link in chat")) AgentChatLog.Instance()->LinkItem(raw);
        if(ImGui.Selectable("Print item link to chat log"))
            Svc.Chat.Print(new SeStringBuilder().Add(Utils.GetItemPayload(row, item.IsHQ)).BuiltString);
        if(ImGui.Selectable("Copy item name")) ImGui.SetClipboardText(name);
    }

    private static void DrawPlayerPopup(PlayerPayload pl)
    {
        var world = pl.World.RowId;
        var worldName = pl.World.ValueNullable?.Name.ToString() ?? "";
        ImGuiEx.Text($"{pl.PlayerName}@{worldName}");
        ImGui.Separator();
        if(ImGui.Selectable("Open chat window (tell)"))
        {
            var s = new Sender(pl.PlayerName, world);
            P.OpenMessenger(s, true);
            if(S.MessageProcessor.Chats.TryGetValue(s, out var h)) h.SetFocusAtNextFrame();
        }
        if(ImGui.Selectable("Target"))
        {
            if(Svc.Objects.TryGetFirst(x => x is Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter pc && pc.Name.ToString() == pl.PlayerName && pc.HomeWorld.RowId == world && x.IsTargetable, out var obj))
                Svc.Targets.Target = obj;
            else Notify.Error("Player is not nearby");
        }
        if(ImGui.Selectable("Copy name@world")) ImGui.SetClipboardText($"{pl.PlayerName}@{worldName}");
    }

    /// <summary>Splits plain text into text and URL segments.</summary>
    public static IEnumerable<ISegment> SplitUrls(string text)
    {
        foreach(var part in UrlRegex().Split(text))
        {
            if(part.Length == 0) continue;
            if(UrlRegex().IsMatch(part) && part.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                yield return new SegmentLink(part, part);
            else
                yield return new SegmentText(part);
        }
    }
}



