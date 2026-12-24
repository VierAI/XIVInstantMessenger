using Messenger.Configuration;

namespace Messenger.Gui;

internal class TabSystem : Window
{
    private float Transparency = C.TransMax;
    private bool IsTransparent = true;
    private bool IsTitleColored = false;
    internal string Name = null;
    internal IEnumerable<ChatWindow> Windows => P.WindowSystemChat.Windows.Cast<ChatWindow>().Where(x => (Name == null && !C.TabWindows.Contains(x.OwningTab)) || x.OwningTab == Name);
    internal ChatWindow SelectedWindowforVerticalTabs = null;
    private ChatWindow HorizontalSelected = null; // VierAIfied 1.5.0.2140: tab shown in the horizontal tab bar
    private readonly List<(ChatWindow Window, float X)> HorizontalDrawn = []; // VierAIfied 1.5.0.2140: last frame's tab items with their screen X

    public TabSystem(string name) : base($"XIV Instant Messenger - {name ?? "Default Window"}", ImGuiWindowFlags.NoScrollbar | VierAIfied.FocusGuard.NoFocusOnAppear)
    {
        RespectCloseHotkey = false;
        IsOpen = true;
        SizeConstraints = new()
        {
            MinimumSize = new(300, 200),
            MaximumSize = new(9999, 9999)
        };
        Name = name;
    }

    internal void SetTransparency(bool isTransparent)
    {
        Transparency = !isTransparent ? C.TransMax : C.TransMin;
    }

    public override bool DrawConditions()
    {
        return C.Tabs && Windows.Any(x => x.IsOpen && !x.HideByCombat);
    }

    public override void OnClose()
    {
        foreach(var w in Windows)
        {
            w.Input.ClearHistory(); // VierAIfied
            w.IsOpen = false;
        }
        IsOpen = true;
    }

    public override void PreDraw()
    {
        if(C.NoResize && !ImGui.GetIO().KeyCtrl)
        {
            Flags |= ImGuiWindowFlags.NoResize;
        }
        else
        {
            Flags &= ~ImGuiWindowFlags.NoResize;
        }
        if(C.NoMove && !ImGui.GetIO().KeyCtrl)
        {
            Flags |= ImGuiWindowFlags.NoMove;
        }
        else
        {
            Flags &= ~ImGuiWindowFlags.NoMove;
        }
        // VierAIfied: tabbed layout too; a left drag over a message log selects instead of moving the window.
        if(C.VierAIDragSelect && VierAIfied.ChatSelect.PointerOverText())
            Flags |= ImGuiWindowFlags.NoMove;
        IsTransparent = Transparency < 1f;
        if(IsTransparent) ImGui.PushStyleVar(ImGuiStyleVar.Alpha, Transparency);
        if(!C.FontNoTabs) P.FontManager.PushFont();
        if(C.ColorTitleFlashTab && Windows.Any(x => x.IsOpen && x is ChatWindow w && w.Unread))
        {
            IsTitleColored = true;
            ImGui.PushStyleColor(ImGuiCol.TitleBg, ImGuiCol.TitleBg.GetFlashColor(C.DefaultChannelCustomization));
            ImGui.PushStyleColor(ImGuiCol.TitleBgActive, ImGuiCol.TitleBgActive.GetFlashColor(C.DefaultChannelCustomization));
            ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, ImGuiCol.TitleBgCollapsed.GetFlashColor(C.DefaultChannelCustomization));
        }
    }

    HashSet<Sender> HoveredChannels = [];

    public override void Draw()
    {
        if(P.FontManager.FontPushed && !P.FontManager.FontReady)
        {
            ImGuiEx.Text($"Loading font, please wait...");
            return;
        }
        VierAIfied.FocusGuard.SendBackIfAppearingWhileBusy();
        var arrowStep = VierAIfied.TabArrowKeys.Poll(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)); // VierAIfied 1.5.0.2140: Alt+Left/Right
        if(ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
        {
            Transparency = VierAIfied.TransFade.Step(Transparency, true, C.TransMin, C.TransMax, C.TransDeltaIn, C.TransDelta);
        }
        else
        {
            if(!C.DisallowTransparencyHovered && ImGui.IsWindowHovered(ImGuiHoveredFlags.RootAndChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByPopup))
            {
                Transparency = VierAIfied.TransFade.Step(Transparency, true, C.TransMin, C.TransMax, C.TransDeltaIn, C.TransDelta);
            }
            else
            {
                Transparency = VierAIfied.TransFade.Step(Transparency, false, C.TransMin, C.TransMax, C.TransDeltaIn, C.TransDelta);
            }
        }
        if(!C.VerticalTabs)
        {
            if(ImGui.BeginTabBar("##MessengerTabs", ImGuiTabBarFlags.FittingPolicyScroll | ImGuiTabBarFlags.Reorderable))
            {
                ChatWindow arrowTarget = null; // VierAIfied 1.5.0.2140
                if(arrowStep != 0)
                {
                    var openTabs = VierAIfied.TabArrowKeys.OpenTabs(this);
                    var order = VierAIfied.TabArrowKeys.VisualOrder(HorizontalDrawn, openTabs); // on-screen order, after drag reordering
                    var current = HorizontalSelected;
                    if(current == null || !openTabs.Contains(current))
                        current = HorizontalDrawn.Select(e => e.Window).LastOrDefault(w => openTabs.Contains(w));
                    arrowTarget = VierAIfied.TabArrowKeys.Next(order, current, arrowStep);
                    if(arrowTarget != null)
                    {
                        HorizontalSelected = arrowTarget; // take effect now, so a repeat next frame steps on from here
                        arrowTarget.MessageHistory.SetFocusAtNextFrame(); // the new tab's page is drawn next frame
                    }
                }
                HorizontalDrawn.Clear();
                foreach(var w in Windows.ToArray())
                {
                    var isOpen = w.IsOpen;
                    var submitted = isOpen;
                    var flags = ImGuiTabItemFlags.None;
                    if(w.MessageHistory.ShouldSetFocus())
                    {
                        flags = ImGuiTabItemFlags.SetSelected;
                    }
                    if(arrowTarget != null && w == arrowTarget)
                    {
                        flags |= ImGuiTabItemFlags.SetSelected; // VierAIfied 1.5.0.2140
                    }
                    var titleColored = false;
                    if(w.Unread)
                    {
                        titleColored = true;
                        ImGui.PushStyleColor(ImGuiCol.TabActive, ImGuiCol.TabActive.GetFlashColor(w.Cust));
                        ImGui.PushStyleColor(ImGuiCol.Tab, ImGuiCol.Tab.GetFlashColor(w.Cust));
                        ImGui.PushStyleColor(ImGuiCol.TabHovered, ImGuiCol.TabHovered.GetFlashColor(w.Cust));
                    }
                    if(isOpen && ImGui.BeginTabItem(w.MessageHistory.HistoryPlayer.GetChannelName(!C.TabsNoWorld) + $"###{w.WindowName}", ref isOpen, flags))
                    {
                        if(submitted) HorizontalDrawn.Add((w, ImGui.GetItemRectMin().X)); // VierAIfied 1.5.0.2140: tab item rect (before the page is drawn)
                        if(arrowTarget == null || w == arrowTarget) HorizontalSelected = w; // VierAIfied 1.5.0.2140: on a switch frame the old tab is still drawn once; keep the target
                        Associate(w);
                        if(titleColored)
                        {
                            ImGui.PopStyleColor(3);
                        }
                        DrawInnerWindow(w);
                        ImGui.EndTabItem();
                    }
                    else
                    {
                        Associate(w);
                        if(submitted) HorizontalDrawn.Add((w, ImGui.GetItemRectMin().X)); // VierAIfied 1.5.0.2140: tab item rect
                        if(ImGui.IsItemClicked())
                        {
                            w.MessageHistory.SetFocusAtNextFrame();
                        }
                        if(titleColored)
                        {
                            ImGui.PopStyleColor(3);
                        }
                    }
                    if(w.IsOpen && !isOpen) w.Input.ClearHistory(); // VierAIfied: per-tab input history ends with the tab
                    w.IsOpen = isOpen;
                }
                ImGui.EndTabBar();
            }
        }
        else
        {
            ApplyVerticalTabAutoSelection();
            if(arrowStep != 0) // VierAIfied 1.5.0.2140: Alt+Left/Right
            {
                var arrowTarget = VierAIfied.TabArrowKeys.Next(VierAIfied.TabArrowKeys.OpenTabs(this), SelectedWindowforVerticalTabs, arrowStep);
                if(arrowTarget != null)
                {
                    SelectedWindowforVerticalTabs = arrowTarget;
                    // Same as clicking a vertical tab: the input is drawn later in this frame, so focus it now.
                    arrowTarget.MessageHistory.SetFocusThisFrame();
                }
            }
            if(ImGui.BeginTable("##MessengerVerticalTabsLayout", 2, ImGuiTableFlags.Resizable))
            {
                float initialTabListColWidth = ImGui.GetContentRegionAvail().X * 0.2f;
                float initialTabContentColWidth = ImGui.GetContentRegionAvail().X * 0.8f;
                ImGui.TableSetupColumn("TabList", ImGuiTableColumnFlags.None, initialTabListColWidth);
                ImGui.TableSetupColumn("TabContent", ImGuiTableColumnFlags.None, initialTabContentColWidth);
                ImGui.TableNextColumn();
                if(ImGui.BeginTable("##MessengerVerticalTabList", 1, ImGuiTableFlags.ScrollY))
                {
                    ImGui.TableSetupColumn("User");
                    foreach(var w in Windows.ToArray())
                    {
                        ImGui.PushID(w.WindowName);
                        if(w.IsOpen)
                        {
                            if(w.MessageHistory.ShouldSetFocus())
                            {
                                SelectedWindowforVerticalTabs = w;
                            }
                            ImGui.TableNextRow();
                            if(SelectedWindowforVerticalTabs == w)
                            {
                                var selected = VierAIfied.TabFade.ToUint(ImGui.GetStyle().Colors[(int)ImGuiCol.TabActive], ImGui.GetStyle().Alpha);
                                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, selected);
                                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, selected);
                            }
                            else if(w.Unread)
                            {
                                var unread = VierAIfied.TabFade.ToUint(ImGuiCol.TableRowBg.GetFlashColor(w.Cust), ImGui.GetStyle().Alpha);
                                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, unread);
                                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, unread);
                            }
                            ImGui.TableNextColumn();


                            // VierAIfied 1.5.0.2143: measure the X glyph with IconFont and vertically center
                            // the hit target and visible badge inside the Selectable row.
                            var style = ImGui.GetStyle();
                            var rowHeight = ImGui.GetTextLineHeight();
                            var closeIcon = FontAwesomeIcon.Times.ToIconString();
                            ImGui.PushFont(UiBuilder.IconFont);
                            var iconSize = ImGui.CalcTextSize(closeIcon);
                            ImGui.PopFont();
                            var buttonSize = new Vector2(iconSize.X + style.FramePadding.X * 2f, iconSize.Y);
                            var storeCurPos = ImGui.GetCursorPos();
                            var buttonCurPos = new Vector2(
                                MathF.Round(storeCurPos.X + ImGui.GetContentRegionAvail().X - buttonSize.X),
                                MathF.Round(storeCurPos.Y + (rowHeight - buttonSize.Y) * 0.5f));
                            var transparent = !HoveredChannels.Contains(w.MessageHistory.HistoryPlayer);
                            var hovered = false;
                            ImGui.SetCursorPos(buttonCurPos);
                            var closedTab = false;
                            if(ImGui.InvisibleButton("##CloseTab", buttonSize))
                            {
                                closedTab = true;
                                w.Input.ClearHistory(); // VierAIfied
                                w.IsOpen = false;
                                if(SelectedWindowforVerticalTabs == w)
                                {
                                    SelectedWindowforVerticalTabs = null;
                                }
                            }
                            var hitMin = ImGui.GetItemRectMin();
                            var hitMax = ImGui.GetItemRectMax();
                            if(ImGui.IsItemHovered()) hovered = true;
                            ImGui.SameLine(0, 0);
                            ImGui.SetCursorPos(storeCurPos);

                            var channelName = w.MessageHistory.HistoryPlayer.GetChannelName(!C.TabsNoWorld);
                            if(ImGui.Selectable(channelName) && !closedTab)
                            {
                                SelectedWindowforVerticalTabs = w;
                                // The input is drawn later in this same frame, so focus now.
                                // Horizontal tabs wait a frame because their page is not drawn yet.
                                w.MessageHistory.SetFocusThisFrame();
                            }
                            Associate(w);
                            ImGuiEx.Tooltip(channelName);
                            if(ImGui.IsItemHovered()) hovered = true;
                            if(!transparent)
                            {
                                var dl = ImGui.GetWindowDrawList();
                                var col = style.Colors[(int)ImGuiCol.WindowBg];
                                dl.AddRectFilled(hitMin, hitMax, ImGui.GetColorU32(col), style.FrameRounding);
                                var textPos = new Vector2(
                                    MathF.Round(hitMin.X + (hitMax.X - hitMin.X - iconSize.X) * 0.5f),
                                    MathF.Round(hitMin.Y + (hitMax.Y - hitMin.Y - iconSize.Y) * 0.5f));
                                ImGui.PushFont(UiBuilder.IconFont);
                                dl.AddText(textPos, ImGui.GetColorU32(ImGuiColors.DalamudRed), closeIcon);
                                ImGui.PopFont();
                            }
                            if(hovered)
                            {
                                HoveredChannels.Add(w.MessageHistory.HistoryPlayer);
                            }
                            else
                            {
                                HoveredChannels.Remove(w.MessageHistory.HistoryPlayer);
                            }
                        }
                        ImGui.PopID();
                    }
                    ImGui.EndTable();
                }
                ApplyVerticalTabAutoSelection();
                ImGui.TableNextColumn();
                if(SelectedWindowforVerticalTabs != null)
                {
                    DrawInnerWindow(SelectedWindowforVerticalTabs);
                }
                ImGui.EndTable();
            }
        }
    }

    public readonly List<TitleBarButton> EmptyTitleBarList = [];

    public override void Update()
    {
        TitleBarButtons = EmptyTitleBarList;
    }

    public override void PostDraw()
    {
        VierAIfied.TabArrowKeys.RestoreArrows(); // VierAIfied 1.5.0.2140
        if(!C.FontNoTabs) P.FontManager.PopFont();
        if(IsTransparent) ImGui.PopStyleVar();
        if(IsTitleColored)
        {
            ImGui.PopStyleColor(3);
            IsTitleColored = false;
        }
    }

    private void Associate(ChatWindow w)
    {
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup($"Associate{w.MessageHistory.HistoryPlayer}");
        }
        if (ImGui.BeginPopup($"Associate{w.MessageHistory.HistoryPlayer}"))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGuiColors.DalamudYellow);
            if (ImGui.Selectable("Default window"))
            {
                C.TabWindowAssociations.Remove(w.MessageHistory.HistoryPlayer.ToString());
            }
            ImGui.PopStyleColor();
            foreach (var x in C.TabWindows)
            {
                if (ImGui.Selectable(x))
                {
                    C.TabWindowAssociations[w.MessageHistory.HistoryPlayer.ToString()] = x;
                }
            }
            ImGui.EndPopup();
        }
    }

    private void DrawInnerWindow(ChatWindow w)
    {
        w.BringToFront = false;
        w.SetPosition = false;
        w.UpdateLastFrame();
        if(C.FontNoTabs) P.FontManager.PushFont();
        w.Draw();
        TitleBarButtons = w.TitleBarButtons;
        if(C.FontNoTabs) P.FontManager.PopFont();
    }

    private void ApplyVerticalTabAutoSelection()
    {
        if (SelectedWindowforVerticalTabs != null && !SelectedWindowforVerticalTabs.IsOpen)
        {
            SelectedWindowforVerticalTabs = null;
        }
        // if we have no selected tab. Select the first open tab.
        if (SelectedWindowforVerticalTabs == null)
        {
            foreach (var w in Windows.ToArray())
            {
                if (w.IsOpen)
                {
                    SelectedWindowforVerticalTabs = w;
                    break;
                }
            }
        }
    }
}
