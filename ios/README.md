# shutupandtype for iPhone

Not built or shipped yet: the code is here, the release is not. It will come when it comes (probably at 3am).

## How it works

iOS never gives a keyboard the microphone, so the work is split, the way other dictation keyboards do it:

- **The keyboard** is a full keyboard to use instead of the system one, so a dictation can be fixed on the spot:
  Turkish Q (every English letter too) or English, shift and caps lock, 123 and #+=, delete that speeds up to whole
  words, sentence capitals, two spaces for ". ", and the space bar dragged sideways moves the cursor. Suggestions
  come from iOS's own Turkish and English dictionaries; nothing is corrected by itself, since a mixed sentence
  would be "fixed" wrongly. The strip above the keys holds **Talk**: tap to start and tap to send, or hold and let go.
- **The app** keeps the microphone open (a *keyboard session*) in the background, for 60 minutes after the last
  dictation by default (15/30/60/120, or until ended). Music keeps playing; the iPhone's own microphone listens even
  with AirPods in, so they stay in their good playback mode.
- With no session running, **Talk** explains what is about to happen and offers **Open shutupandtype**. The app turns the
  microphone on and shows where to go back (◀ at the top left); the keyboard starts listening by itself once it is
  back on screen, so nothing is recorded on the way.
- The two meet in a shared keychain group (the state and the newest transcript) and Darwin notifications (the
  nudges), so no App Group has to be registered by hand. The OpenAI key sits in the app's private keychain group,
  where the keyboard cannot read it. The keyboard needs **Allow Full Access** for the shared group; it sends nothing
  anywhere itself.
- The big button in the app dictates there too; the text is copied.

The settings, API client, WAV, history and stats are `ShutUpAndTypeCore` from `../mac`, shared with the Mac app.

## Building

There is no iOS workflow yet. `project.yml` is an [XcodeGen](https://github.com/yonaskolb/XcodeGen) spec: run
`xcodegen` in this folder on a Mac and open the project. App IDs: `dev.madeat3am.shutupandtype.ios` and
`dev.madeat3am.shutupandtype.ios.keyboard`.
