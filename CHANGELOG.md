# XIV Instant Messenger (VierAI-fied) changelog

Cumulative list of changes from upstream XIV Instant Messenger. Updated as changes land.

## Features

- Spell checker in the message input: misspelled words are highlighted, hover or right-click for suggestions, Add to dictionary or Ignore; skips commands, links, auto-translate, numbers, ALL CAPS and the names of your chat partners and nearby players; includes an FFXIV word list
- Spell check settings: Highlight, Wavy or Straight style, colour, highlight fill slider, hover suggestions on/off, Clear ignored words; ignored words and the user dictionary are shared between the VierAI-fied XIM and Chat 2 (vierai-config.json)
- Tab completion of slash commands and emotes in the message input (inserts plain text such as /balldance; Tab again cycles matches)
- Up/Down recalls previously sent messages and slash commands (Up on the top line, Down on the bottom line, Down past the newest restores your draft); the history is saved and shared with the VierAI-fied Chat 2
- The plugin installer's main window button now opens the XIM settings
- Installs as its own plugin (MessengerVierAIfied) and imports the official XIM settings on first start; chat logs keep going to the official folder unless a custom folder is set, and the Messenger.* IPC names are unchanged so other plugins keep working

## Fixes

- More responsive typing: typed characters no longer wait in the one-key-per-frame queue, so fast typing and frame hitches no longer delay or drop letters; editing keys and shortcuts (Backspace, arrows, Alt channel hotkeys) still get their own frame
- Enter sends the message even when it is pressed in the same frame as other keys (it was ignored when typing fast)
- Vertical tabs: clicking a chat tab puts the cursor in its message input straight away
- Vertical tabs: clicking a tab's close (X) button no longer also selects that tab
- Up/Down move between wrapped input lines again; the emoji picker only takes the arrow keys while its list is open
- After an emoji or spelling fix is inserted, the cursor lands after it with nothing left selected
- The input history shared with Chat 2 is saved safely when both plugins write at once

## Other

- Own plugin icon and AI-generated code disclosure
- Version is the upstream version with its 4th part x100 plus a two-digit fork revision
