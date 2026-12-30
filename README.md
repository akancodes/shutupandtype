<p align="center"><img src="docs/icon.png" width="112" height="112" alt=""></p>

<h1 align="center">shutupandtype</h1>

<p align="center">
  <b>A free, open-source Wispr Flow alternative for Windows &amp; macOS.</b><br>
  Hold a key, talk, let go. Your words land wherever the cursor is. Your keyboard finally gets a day off.
</p>

<p align="center">
  <a href="https://github.com/akancodes/shutupandtype/releases/latest"><b>Download</b></a> ·
  No subscription, bring your own key: about $0.27 per hour of talking ·
  No account, no tracking ·
  <a href="README.tr.md">Türkçe</a> ·
  <a href="https://madeat3am.dev">madeat3am.dev</a>
</p>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshot-dark.png">
  <img src="docs/screenshot-light.png" alt="shutupandtype's window: a big ink key tile, 'Hold Mouse 4' in key caps, the writing modes, and the recent dictations">
</picture>

## Why shutupandtype

You talk at 150 words a minute and type at 40, then spend the difference arguing with autocorrect.
Dictation apps fix that for a monthly fee, which is a lot of money for "a microphone and an API call".

shutupandtype is that, minus the fee. It sits in the tray (the menu bar on a Mac), listens only while you hold the
hotkey, sends the recording to a speech-to-text model with **your own OpenAI key** and pastes the result into the window
in front of you: Claude Code in a terminal, a chat box, an email, a commit message. With `gpt-transcribe` an hour of
talking costs about **$0.27**. You will run out of things to say long before you run out of money.

## Use it

**Windows 10 / 11**

1. Download `shutupandtype-windows.exe` from the [latest release](https://github.com/akancodes/shutupandtype/releases/latest)
   and run it. It is one file with nothing to install; put it wherever you keep tools. It is not signed (certificates
   cost more than this app ever will), so SmartScreen may ask: **More info → Run anyway**.
2. Copy your [OpenAI API key](https://platform.openai.com/api-keys) and click **Paste key**. It is checked, then stored
   encrypted for your Windows user (DPAPI).
3. Click into any text field and **hold `Ctrl + Win`**, speak, release.

It keeps itself up to date from this repo's releases, only while you are not talking, and only with a file whose size
and SHA-256 match what GitHub says.

**macOS 13 or later** (Apple silicon and Intel)

1. Download `shutupandtype-mac.zip` from the [latest release](https://github.com/akancodes/shutupandtype/releases/latest),
   unzip it and drag **shutupandtype** into **Applications**.
2. It is not notarized by Apple, so the first launch is refused once. Open **System Settings → Privacy & Security**,
   scroll down and click **Open Anyway** next to shutupandtype.
3. Turn shutupandtype on under **Accessibility** when it asks (it hears the shortcut and pastes with it) and allow the
   **microphone**. Then paste your API key; it is kept in your login keychain.
4. Click into any text field and **hold `Fn` (🌐)**, speak, release. If the 🌐 key also opens emoji or switches the
   keyboard language, set **System Settings → Keyboard → Press 🌐 key to → Do Nothing**; the window says so too.

After an update, macOS forgets the Accessibility permission of an unsigned app: remove shutupandtype from the list
with **−** and turn it on again.

**iPhone:** the code for an iPhone app and keyboard is in `ios/`, but it is not built or shipped yet. Later. Probably
at 3am.

The window (open it from the tray icon or by starting `shutupandtype.exe` again) shows the shortcut, your words as you talk,
the mode, and your recent dictations; Settings sits behind the slider icon. Closing it leaves shutupandtype running in the tray.

While you talk, **live text** (Windows) transcribes what you have said so far at each pause and shows it in the pill at
the bottom of the screen, so letting go leaves only the last few seconds to wait for. **Clean up** (on by default) takes
out ums, stutters, repeats and false starts and applies your self-corrections, keeping your wording; switch it off on
Home to get the words exactly as heard.

| Do this | And |
|---|---|
| Hold `Ctrl + Win` (Mac: `Fn`) | Listens while you hold, pastes when you let go |
| Tap the tap shortcut (none by default, e.g. `Mouse 5`) | Starts listening hands-free; the next tap sends |
| Press `Space` while holding | Goes hands-free: keep talking with your hands off; the shortcut again sends |
| `Esc` | Cancels the recording, or the transcript still on its way |
| Left-click the tray icon (Mac: the menu-bar icon's menu) | Starts/stops hands-free dictation with the mouse |

**Voice tools** (Windows; each needs a shortcut set in Settings first):

| Do this | And |
|---|---|
| Hold the translate shortcut and talk in any language | It is written in English (or `translateTo`) |
| Select text, hold the edit shortcut, say "shorter" / "more formal" / "fix the grammar" | The selection is replaced by the edited text; with nothing selected it writes what you ask for |
| Tap the paste-again shortcut | Pastes your last dictation again, where you are now |
| Tap the undo shortcut | Takes your last dictation back out (within 10 minutes, only in the window it went to) |
| **Paste** next to a recent dictation in the window | Pastes it into the window you were in before shutupandtype's |
| Say "new line" / "new paragraph" (Turkish: "yeni satır" / "yeni paragraf") | A line break instead of the words |
| End with "send" or "gönder" as its own sentence | Presses Enter after the text: sends a prompt in Claude Code or a chat |
| Say only "delete that" (or "sil") | Takes the last dictation back out |

**Modes** (Windows and Mac): how your words are written. Each mode is an instruction in your own words that a
chat model applies to the transcript, never answering it. Five come built in and can be edited, deleted or added to:

| Mode | Writes |
|---|---|
| As spoken | The words as heard, with no chat model (the default) |
| Clean up | Your wording, tidied: no "um"s, "no wait" corrections applied |
| Prompt | A clear prompt for Claude Code or another AI assistant: a short request stays a sentence, a long ramble is put in order |
| List | A bullet list, one point per line |
| Commit message | A git commit message in English |
| Email | A short email in the language you spoke |

Which one is used: a mode's own hold shortcut wins, then the app in front (Prompt is used in Windows Terminal, VS Code,
Cursor, the Claude app, Terminal, iTerm2 and other terminals out of the box), then the active mode, picked on the
window's Home page, from the tray or menu-bar menu, with the next-mode shortcut. Each mode can use its own chat model; the default `gpt-4.1-mini` answers in under a second.

**Meeting notes** (Windows 11): shutupandtype listens to a call and writes it down. Discord works out of the box; any other
call app can be added in Settings by its process name (`Zoom`, `ms-teams`, `slack`).

| Do this | And |
|---|---|
| Join a call in Discord | A notification offers to take notes: click it. Nothing is recorded until you do |
| Or start them from the Meetings tab, the tray menu or the meeting shortcut | With no call app open, only your microphone listens: a meeting in the room |
| Hang up, or **Stop and write notes** | A few seconds later the notes open: a short summary, decisions, action items with who does them, key points and open questions, with the whole transcript under them |

Windows records the call app's own sound apart from everything else (process loopback, so music or a video playing
elsewhere stays out), and your microphone on its own: the microphone is you, the app is everyone else, so the
transcript says who said what. Type who is on the call while it runs and the other side gets their name. Each stream is
cut at its pauses and transcribed while the meeting goes on, silence is never sent, and a line your microphone only
picked up from the speakers is dropped. The notes are written by a chat model (`gpt-6-luna`, under a cent for an hour)
in the language the meeting was in. Each meeting is one Markdown file in `Documents\shutupandtype meetings` (or any folder,
a synced one too), and the Meetings tab lists them, shows the notes and can write them again.

Both shortcuts are picked in Settings by pressing them: any key, key combination, or the middle and side mouse
buttons (`Mouse 4` / `Mouse 5`, which then stop doing "back" and "forward"). A short hold that turns into a shortcut (`Ctrl + Win + →`, `Fn + F1`...) is cancelled silently and the shortcut
works as usual. Mixing languages is fine: pick the ones you speak in Settings and the model is told to write each word
in the language it was spoken, never translating (measured: it keeps "refactor" English in a Turkish sentence).

While you talk, music and videos are turned down (to 15% by default, or muted) and come back when you let go.
Windows turns down each app; macOS has no per-app volume, so there the output device itself is turned down.
If the network fails the recording is kept: **Retry last recording** is in the tray menu.

## Settings

Everything is in the window's Settings tab; it is stored in `settings.json`, which can also be edited by hand (changes
apply at once): `%APPDATA%\shutupandtype\` on Windows, `~/Library/Application Support/shutupandtype/` on a Mac.

| Key | Default | |
|---|---|---|
| `hotkey` | `ctrl+win`, Mac `fn` | Hold to talk. Any combination: `rctrl`, `f8`, `mouse4`, `ctrl+shift+space`; on a Mac also `rcmd`, `ctrl+opt`... `""` = none (Remove in Settings) |
| `toggleHotkey` | `""` | Tap to start hands-free, tap again to send; `mouse5`, `f9`... |
| `handsFreeKey` | `space` | Pressed while holding the hotkey |
| `translateHotkey` | `""` | Windows: hold to talk in any language, written in `translateTo` |
| `translateTo` | `English` | |
| `editHotkey` | `""` | Windows: hold to say what to do with the selected text |
| `repasteHotkey` | `""` | Windows: tap to paste the last dictation again |
| `undoHotkey` | `""` | Windows: tap to take the last dictation back out |
| `liveText` | `true` | Windows: transcribe at each pause while you talk and show the words as they come |
| `autoClean` | `true` | When no mode is in effect, tidy the words: fillers, stutters, repeats and false starts go |
| `voiceCommands` | `true` | Windows: "new line", "send" at the end, "delete that" alone act instead of being written |
| `model` | `gpt-transcribe` | Also `gpt-4o-transcribe`, `gpt-4o-mini-transcribe`, `whisper-1` |
| `languages` | `[]` | Codes of the languages you speak: none = detect, one = pinned, several = mixed freely |
| `vocabulary` | `Claude Code, ...` | Names and terms to spell your way, sent as the model's prompt |
| `apiBase` | `https://api.openai.com/v1` | Any OpenAI-compatible server, e.g. `https://api.groq.com/openai/v1` with `whisper-large-v3-turbo` |
| `insertMode` | `paste` | `paste` (clipboard + shortcut, the clipboard is restored) or `type` (key by key, leaves the clipboard alone) |
| `pasteShortcut` | `ctrl+v` | Windows: `ctrl+shift+v` or `shift+insert` for terminals that want them (a Mac always uses `⌘V`) |
| `modes` | Prompt, List, Commit message, Email | How your words are written: `name`, `instruction` (your own words), `model` (empty = `cleanupModel`), `apps` it is always used in, its own hold `hotkey` |
| `activeMode` | `plain` | The mode used when no shortcut or app picks one; `plain` writes the words as heard |
| `nextModeHotkey` | `""` | Tap to switch the active mode |
| `cleanupModel` | `gpt-4.1-mini` | Chat model for clean-up, modes, translate and edit |
| `autoUpdate` | `true` | Windows: install new versions from this repo's latest release on their own, while you are not dictating |
| `appendSpace` | `true` | So two dictations in a row do not run together |
| `microphone` | `""` | Empty = the system default |
| `sounds` | `true` | |
| `quietOtherAudio` | `true` | Turn other sounds down while recording (put back afterwards) |
| `quietLevel` | `0.15` | What they are turned down to: `0` mutes |
| `maxMinutes` | `10` | A recording stops and sends itself at this length |
| `meetingApps` | `["Discord"]` | Windows: call apps meeting notes listen to, by process name; `Discord` also covers `DiscordPTB` and `DiscordCanary` |
| `meetingOffer` | `true` | Windows: offer to take notes when one of them starts a call |
| `meetingHotkey` | `""` | Windows: tap to start meeting notes, tap again to stop and write them |
| `meetingsFolder` | `""` | Windows: where the notes go; empty is `Documents\shutupandtype meetings`, `%VARIABLES%` work |
| `meetingModel` | `gpt-6-luna` | Chat model that writes the notes |
| `yourName` | `""` | Your name in meeting transcripts; empty is `Me` |

## Privacy

Audio is recorded only while you hold the key (or in hands-free mode), kept in memory, and sent only to the
`apiBase` you set. Pasted text is marked so it stays out of Windows clipboard history and cloud clipboard.
The log (`%APPDATA%\shutupandtype\shutupandtype.log`) holds timings and errors, never what you said; the recent list
(`history.json`) is on your disk only and can be cleared from the menu.

Meeting notes record the other people on the call too: tell them before you start. Their audio, like yours, stays in
memory and goes to `apiBase` piece by piece while the meeting runs; only pieces the API refused are written to disk
(`%APPDATA%\shutupandtype\pending`), until the notes are written again. Transcripts and notes are files on your disk only.

## Good to know

- On a Mac, the API key lives in the login keychain; after an update macOS may ask once whether shutupandtype may read it.

- Windows does not let a normal app type into a window running **as administrator**. Run shutupandtype as administrator too
  if your terminal is elevated.
- Claude Code in Windows Terminal: `Ctrl+V` is the terminal's paste, so the text arrives as a paste (a long one shows
  as `[Pasted text]` until you send it).

## Build

**Windows** needs the .NET 10 SDK; it builds on Linux and macOS as well (`EnableWindowsTargeting`).

```sh
dotnet test tests/ShutUpAndType.Tests                 # the core tests, any OS
dotnet publish src/ShutUpAndType -c Release -o dist   # dist/shutupandtype.exe, self-contained, one file
```

`tests/ui/preview.html?state=idle|nokey|listening|settings|...` shows the window's page with made-up states in a
browser (serve the repo root over http). `shutupandtype.exe --fake-mic speech.wav` plays a 16 kHz mono WAV as the
microphone, for machines with none.

`src/ShutUpAndType/Core` is plain .NET (no Windows APIs) and is what the tests cover; the rest is the Windows shell
around it: a low-level keyboard hook, `waveIn` recording at 16 kHz mono through NAudio, per-app volume through WASAPI,
`SendInput` for pasting, a WinForms overlay that never takes focus, Core Audio process loopback for a call app's sound,
and the window: one HTML page (`src/ShutUpAndType/ui`) in WebView2, which Windows 11 already has. The icons are drawn
by `tools/make-icon.py mono` (standard library only).

**macOS** is a Swift package in `mac/`: `ShutUpAndTypeCore` is the same core in Swift (plain Foundation, tested on any
OS), `shutupandtype` the menu-bar app around it (a CGEvent tap, AVAudioEngine, the same `ui/index.html` in WKWebView).

```sh
swift test --package-path mac        # the core: runs on Linux too
mac/build-app.sh                     # on a Mac with Xcode: dist/shutupandtype.app and dist/shutupandtype-mac.zip, universal
```

**Releases:** raise `<Version>` in `src/ShutUpAndType/ShutUpAndType.csproj`, write `.github/release-notes.md` and
merge to `main`. CI builds both apps, tests them and makes the GitHub release; installed Windows copies pick it up.

## Made at 3am

shutupandtype is one of the small, slightly unhinged tools at [madeat3am.dev](https://madeat3am.dev): things built at
hours when nobody should be building things. It works anyway. Issues and pull requests are welcome, preferably during
daylight.

## License

MIT © 2026 Bayram Akan
