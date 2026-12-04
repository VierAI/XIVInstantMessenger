using ECommons.Configuration;
using ECommons.Funding;
using ECommons.Reflection;

namespace Messenger.Gui.Settings;

internal class GuiSettings : Window
{
    internal readonly TabHistory TabHistory = new();
    internal readonly TabSettings TabSettings = new();
    internal readonly TabStyle TabStyle = new();
    internal readonly TabFonts TabFonts = new();
    internal readonly TabVierAI TabVierAI = new();
    internal readonly TabIndividual TabIndividual = new();
    internal readonly TabDebug TabDebug = new();

    public GuiSettings() : base($"{P.Name} v{Svc.PluginInterface.Manifest.AssemblyVersion}")
    {
        SizeConstraints = new()
        {
            MaximumSize = new(99999, 99999),
            MinimumSize = new(500, 300)
        };
    }

    private bool SelectVierAITab;

    public override void Draw()
    {
        PatreonBanner.DrawRight();
        var openTab = SelectVierAITab ? "VierAI" : null;
        SelectVierAITab = false;
        ImGuiEx.EzTabBar("MessengerBar", PatreonBanner.Text, openTab,
            ("VierAI", TabVierAI.Draw, null, true),
            ("History", TabHistory.Draw, null, true),
            ("Engagements", TabEngagement.Draw, null, true),
            ("Settings", TabSettings.Draw, null, true),
            ("Style", TabStyle.Draw, null, true),
            ("Fonts", TabFonts.Draw, null, true),
            ("Recent", TabRecent.Draw, null, true),
            ("Generic channels", TabIndividual.Draw, null, true),
            ("Translation", TabTranslation.Draw, null, true),
            ("Log", InternalLog.PrintImgui, ImGuiColors.DalamudGrey3, false),
            ("Debug", TabDebug.Draw, ImGuiColors.DalamudGrey3, true)
            );
    }

    public override void OnOpen()
    {
        base.OnOpen();
        // First open after this version: land on VierAI so the new tab is visible.
        // After that, EzTabBar/ImGui keeps whichever tab the user last picked.
        if(!C.VierAISettingsTabSeen)
        {
            SelectVierAITab = true;
            C.VierAISettingsTabSeen = true;
        }
    }

    public override void OnClose()
    {
        base.OnClose();
        EzConfig.Save();
    }
}
