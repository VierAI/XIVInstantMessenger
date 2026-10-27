# Modification notice

This repository is a modified version of XIV Instant Messenger (https://github.com/NightmareXIV/XIVInstantMessenger), distributed under the AGPL-3.0 (see LICENSE.md).

It was modified by VierAI between 2026-10-18 and 2026-10-26. The changes are AI generated code and are not supported by the original authors. This notice is provided for section 5(a) of the AGPL-3.0.

Files changed relative to upstream commit 93da4ef (the `upstream-pin` branch); the full history of every change is in this repository's git log:

- Messenger/Configuration/Config.cs (changed)
- Messenger/Gui/ChatWindow.cs (changed)
- Messenger/VierAIfied/ChatSelect.cs (added; 1.5.0.2118: click-and-drag message selection in the message log, Ctrl+C and right-click Copy selection, AI generated code)
- Messenger/VierAIfied/DragSelection.cs (added in 1.5.0.2118, removed in 1.5.0.2119: replaced by TextSelection.cs)
- Messenger/VierAIfied/TextSelection.cs (added; 1.5.0.2119: character-level selection within and across messages, per-URL hit test for Copy link, AI generated code)
- Messenger/VierAIfied/CopyKeyGuard.cs (added; 1.5.0.2119: keeps Ctrl+C on a selection from reaching the game, AI generated code)
- Messenger/VierAIfied/ChatSelect.cs (changed; 1.5.0.2119: records drawn text runs, character highlight, Copy link and Copy selection menu entries)
- Messenger/VierAIfied/TextSelection.cs, Messenger/VierAIfied/ChatSelect.cs and Messenger/Gui/ChatWindow.cs (changed; 1.5.0.2120: copies are whole lines with the "[time] Name: " prefix for every message touched, AI generated code)
- Messenger/VierAIfied/ChatSelect.cs, Messenger/Gui/ChatWindow.cs and Messenger/Gui/TabSystem.cs (changed; 1.5.0.2121: IRC-style timestamp and [Name] pieces recorded as selectable text segments with offsets that include the prefix, so the highlight covers them; the window move is blocked only when the press lands on or near text, blank log space moves the window again; TextSelection.cs unchanged, AI generated code)
- Messenger/Utils.cs (changed; 1.5.0.2119: wrapped text records character offsets for selection)
- Messenger/Gui/TabSystem.cs and Messenger/Gui/ChatWindow.cs (changed; 1.5.0.2119: a drag over the message log selects instead of moving the window)
- Messenger/Messenger.cs (changed; 1.5.0.2119: registers the copy key guard)
- Messenger/Gui/ChatWindow.cs (changed; 1.5.0.2118: drag selection hooks, Copy selection in the message menu, links open on click release)
- Messenger/VierAIfied/ChatLinks.cs (changed; 1.5.0.2118: link segments activate on click release so a drag can select)
- Messenger/Gui/PseudoMultilineInput.cs (changed)
- Messenger/Gui/Settings/TabSettings.cs (changed)
- Messenger/Gui/TabSystem.cs (changed)
- Messenger/MessageHistory.cs (changed)
- Messenger/Messenger.cs (changed)
- Messenger/Messenger.csproj (changed)
- Messenger/Messenger.json (removed)
- Messenger/MessengerVierAIfied.json (added)
- Messenger/Services/IPCProvider.cs (changed)
- Messenger/Services/MessageParsingService/ParsedMessage.cs (changed: link payloads and web links become clickable link segments)
- Messenger/VierAIfied/ChatLinks.cs (added: clickable links in the message log; party finder, item, map and player handlers follow the approach of the VierAI-fied Chat 2 payload handler)
- Messenger/VierAIfied/FocusGuard.cs (added: new messages never take or clear keyboard focus; a window that appears while you are typing or using another window is sent to the back of the display order)
- Messenger/Gui/TabSystem.cs (changed: tab windows open with NoFocusOnAppearing and open behind the window in use)
- Messenger/Gui/ChatWindow.cs (changed: no bring-to-front while a text input is active; new windows open behind the window in use)
- Messenger/Services/MessageProcessorService/MessageProcessor.cs (changed: outgoing auto-activate input is skipped while any text input is active)
- Messenger/Utils.cs (changed)
- Messenger/VierAIfied/InputHistory.cs (added; 1.5.0.2117: Up/Down input history is kept per conversation tab, in memory only, cleared when the tab closes, and no longer shared with Chat 2, AI generated code)
- Messenger/VierAIfied/InputQueue.cs (added)
- Messenger/VierAIfied/ScrollToBottomButton.cs (added)
- Messenger/VierAIfied/SpellCheck.cs (added)
- Messenger/VierAIfied/SpellCheckInput.cs (added; 1.5.0.2116: suggestion popup flips above and is clamped to the screen, AI generated code)
- Messenger/VierAIfied/Dictionaries/ (added: en_US.dic, en_US.aff, en_US-LICENSE.txt, ffxiv-words.txt, THIRD-PARTY-NOTICES.txt)
- Messenger/packages.lock.json (changed)
- Messenger/VierAIfied/TabCompletion.cs (added: slash command and auto-translate Tab completion; 1.5.0.2116: candidate list kept on screen, AI generated code)
- Messenger/VierAIfied/AutoTranslateWords.cs (added: auto-translate dictionary from the game's Completion sheet, following the VierAI-fied Chat 2 approach; arrow-wrapped phrases are sent as auto-translate payloads)
- Messenger/VierAIfied/AtomicPhrases.cs (added: auto-translate phrases in the input act as one block; same file as in the VierAI-fied Chat 2)
- Messenger/VierAIfiedMigration.cs (added)
- README.md (changed)
- TODO.md (added)

## Shared settings files

- pluginConfigs/ChatTwoVierAIfied/vierai-config.json: shared VierAI settings (section "SpellCheck": ignored words, marking style Highlight/Wavy/Straight, colour, highlight fill, hover suggestions on/off), read and written by both VierAI-fied XIM and Chat 2.
- pluginConfigs/ChatTwoVierAIfied/vierai-user-dictionary.txt: shared spell-check dictionary (input history is no longer shared or saved, 1.5.0.2117).

## Third-party components

- WeCantSpell.Hunspell 7.0.1 (https://github.com/aarondandy/WeCantSpell.Hunspell): unmodified library, tri-licensed MPL-1.1 / GPL-2.0-or-later / LGPL-2.1-or-later; used under LGPL-2.1-or-later.
- en_US Hunspell dictionary from SCOWL 2020.12.07 via https://github.com/wooorm/dictionaries: SCOWL/Ispell permissive (BSD-style) licence, full text in Messenger/VierAIfied/Dictionaries/en_US-LICENSE.txt.
- Notices are shipped in the plugin zip under VierAIfied/Dictionaries/.

## Third-party components added by VierAI
WeCantSpell.Hunspell 7.0.1 (MPL-1.1/GPL-2.0/LGPL-2.1, used under LGPL-2.1-or-later as an unmodified library) and the SCOWL en_US Hunspell dictionary (BSD-style, Kevin Atkinson and others). SixLabors.ImageSharp is an upstream dependency under the Six Labors Split License (Apache-2.0 for open-source use). Full notices: Messenger/VierAIfied/Dictionaries/THIRD-PARTY-NOTICES.txt and en_US-LICENSE.txt (both shipped in the release zip).
