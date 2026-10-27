# XIV Instant Messenger (VierAI-fied) changelog

Cumulative list of changes from upstream XIV Instant Messenger. Updated as changes land.

## Features

- Selection fixes (1.5.0.2121): the selection highlight now covers the timestamp and [Name] at the start of each line too, and a drag can start on them. Dragging blank parts of the message log (right of short lines, below the last message, gaps) moves the window again; only a press on text starts a selection. Copy is unchanged (whole lines, `[12:34] Name: text`).
- Whole-line copy (1.5.0.2120): Ctrl+C and right-click > Copy selection now copy every message the selection touches as a whole line with its timestamp and sender, e.g. `[12:34] Name: text` (emotes: `[12:34] Name waves`), even when only part of one message is selected. Selecting still works character by character; Copy link, scrolling and the message input are unchanged.
- Character selection (1.5.0.2119): drag selects individual characters within a message and across several messages; dragging over the message log no longer moves the window (use the title bar or the empty area outside the log). Ctrl+C copies the selection and is no longer passed to the game. Right-click a URL > Copy link copies that URL, even when a line has several; Copy selection copies the selected text.
- Drag to select and copy (1.5.0.2118): press on or near message text and drag to select one or more messages (wrapped lines included), then Ctrl+C or right-click > Copy selection to copy them as plain text (Name: message per line); Escape or a click clears it. A plain click still opens links; dragging empty space still moves the window. Toggle in Settings (on by default)

- New messages no longer steal keyboard focus: when a tell arrives while you are typing in XIM, Chat 2 or anywhere else, your text box keeps focus and your keys no longer move the character. A closed XIM window still opens on a new message (if your settings say so) but without taking focus, and a new conversation tab is added without switching away from the tab you are in. In separate-window mode, and for the tab window, a window that opens while you are typing or using another window opens behind it instead of on top
- Clickable links in the message log: party finder links open the listing, item links show a tooltip and an options menu (try on, search, link in chat, copy name), map flags open the map, player names open a menu (open chat, target, copy name@world), and web links open after the usual confirmation. Links in messages loaded from older chat logs show as plain text, except web links, which stay clickable
- Scroll-to-bottom button: when you scroll up in the message log, a small down-arrow button appears in its bottom-right corner; click it to jump back to the newest message
- Spell checker in the message input: misspelled words are highlighted, hover or right-click for suggestions, Add to dictionary or Ignore; skips commands, links, auto-translate, numbers, ALL CAPS and the names of your chat partners and nearby players; includes an FFXIV word list
- Spell check settings: Highlight, Wavy or Straight style, colour, highlight fill slider, hover suggestions on/off, Clear ignored words; ignored words and the user dictionary are shared between the VierAI-fied XIM and Chat 2 (vierai-config.json)
- Tab completion in the message input: slash commands and emotes in the first word (plain text such as /balldance), and any other word from the game's auto-translate dictionary, inserted as an auto-translate phrase between the game's arrows and sent as real auto-translate; Tab again cycles matches
- Auto-translate phrases in the input act as one block: the cursor cannot land inside one, Backspace or Delete on any part (including either arrow) removes the whole phrase, and a selection that touches one covers all of it
- Up/Down recalls previously sent messages and slash commands (Up on the top line, Down on the bottom line, Down past the newest restores your draft); the history is saved and shared with the VierAI-fied Chat 2
- The plugin installer's main window button now opens the XIM settings
- Installs as its own plugin (MessengerVierAIfied) and imports the official XIM settings on first start; chat logs keep going to the official folder unless a custom folder is set, and the Messenger.* IPC names are unchanged so other plugins keep working

## Fixes

- Spell check suggestion popup stays on screen: when the input is near the bottom of the screen it opens above the word instead of below, and it is always kept inside the game window, left and right too (AI generated code); the Tab completion list flips below the input when there is no room above (AI generated code)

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
