# Modification notice

This repository is a modified version of XIV Instant Messenger (https://github.com/NightmareXIV/XIVInstantMessenger), distributed under the AGPL-3.0 (see LICENSE.md).

It was modified by VierAI between 2026-10-18 and 2026-10-25. The changes are AI generated code and are not supported by the original authors. This notice is provided for section 5(a) of the AGPL-3.0.

Files changed relative to upstream commit 93da4ef (the `upstream-pin` branch); the full history of every change is in this repository's git log:

- Messenger/Configuration/Config.cs (changed)
- Messenger/Gui/ChatWindow.cs (changed)
- Messenger/Gui/PseudoMultilineInput.cs (changed)
- Messenger/Gui/Settings/TabSettings.cs (changed)
- Messenger/Gui/TabSystem.cs (changed)
- Messenger/MessageHistory.cs (changed)
- Messenger/Messenger.cs (changed)
- Messenger/Messenger.csproj (changed)
- Messenger/Messenger.json (removed)
- Messenger/MessengerVierAIfied.json (added)
- Messenger/Services/IPCProvider.cs (changed)
- Messenger/Utils.cs (changed)
- Messenger/VierAIfied/InputHistory.cs (added)
- Messenger/VierAIfied/InputQueue.cs (added)
- Messenger/VierAIfied/SpellCheck.cs (added)
- Messenger/VierAIfied/SpellCheckInput.cs (added)
- Messenger/VierAIfied/Dictionaries/ (added: en_US.dic, en_US.aff, en_US-LICENSE.txt, ffxiv-words.txt, THIRD-PARTY-NOTICES.txt)
- Messenger/packages.lock.json (changed)
- Messenger/VierAIfied/TabCompletion.cs (added)
- Messenger/VierAIfiedMigration.cs (added)
- README.md (changed)

## Shared settings files

- pluginConfigs/ChatTwoVierAIfied/vierai-config.json: shared VierAI settings (section "SpellCheck": ignored words, marking style Highlight/Wavy/Straight, colour, highlight fill, hover suggestions on/off), read and written by both VierAI-fied XIM and Chat 2.
- pluginConfigs/ChatTwoVierAIfied/vierai-user-dictionary.txt and vierai-input-history.json: shared spell-check dictionary and input history.

## Third-party components

- WeCantSpell.Hunspell 7.0.1 (https://github.com/aarondandy/WeCantSpell.Hunspell): unmodified library, tri-licensed MPL-1.1 / GPL-2.0-or-later / LGPL-2.1-or-later; used under LGPL-2.1-or-later.
- en_US Hunspell dictionary from SCOWL 2020.12.07 via https://github.com/wooorm/dictionaries: SCOWL/Ispell permissive (BSD-style) licence, full text in Messenger/VierAIfied/Dictionaries/en_US-LICENSE.txt.
- Notices are shipped in the plugin zip under VierAIfied/Dictionaries/.
- vierai/icon.png (added)
