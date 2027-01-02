# Manual testing per epic

What the owner can check by hand after each epic, on the Mac (and for E10 on Windows), beyond what `dotnet test` and CI already prove. Run everything from the repo root. Use headphones for every check that plays sound.

Before any epic, the automatic checks should pass:

```bash
dotnet format SolidBackup.sln --verify-no-changes && dotnet build -warnaserror && dotnet test
```

## E1 Foundation

1. `dotnet run -- --help` prints the help in Swedish, and `-- --version` prints the version.
2. `dotnet run` shows the menu titled `solid-backup`; choosing `Avsluta` quits with no error.
3. In the menu, press `Ctrl+C`: the app ends without a stack trace.
4. Write an invalid value in `~/Library/Application Support/solid-backup/usersettings.json` (e.g. `{ "BufferSize": -1 }`) and start the app: it says in Swedish that the file is ignored and starts with the defaults. Delete the file afterwards.
5. On GitHub, the CI run on the latest PR is green.

## E2 Audio

1. `dotnet run -- --devices` lists your inputs and outputs, marks the system defaults and flags the built-in speakers.
2. `-- --passthrough` with headphones: you hear your own voice with no audible delay or crackle. Stop with `q`, `Esc` or `Ctrl+C`; the dropout counts printed at the end should be 0 (or very close) after a minute of talking.
3. `-- --passthrough --input "<exact name>" --output "<exact name>"` with an external microphone or headphones uses those devices; a wrong name gives a Swedish error and the device list.
4. With the built-in speakers as output, the app warns about feedback.
5. Remove the terminal's microphone access (System Settings → Privacy & Security → Microphone) and run `--passthrough`: the app stops with instructions instead of starting. Give the access back afterwards.
6. On Apple Silicon (if you have one): repeat 1–2; E2-1 only verified an Intel Mac.

## E3 Analysis

1. `dotnet run --project tools/SolidBackup.CorpusTool -c Release -- report` prints pitch accuracy ≥ 95 %, octave errors ≤ 1 %, false notes ≤ 2 % and onsets within 20 ms ≥ 90 %, and no notes in silence and breath with the gate on.
2. Record a new clip of your own (follow `corpus/script.md`), label it with `-- label <clip>`, and check that the medians it prints are within ±50 cents of the notes you sang. Run the report again: the targets still hold.
3. Try a whistled clip up to about C7 and a low sung note near E2: both are found.

## E4 Harmony

1. `dotnet run -- --harmonize corpus/recordings/singing.wav` prints the time, note and chord at every change, and the key when `auto` finds it.
2. Run the same file with each style: `--style Church`, `Campfire`, `Drone`, `Pop`, `Modal`, `Blues`, `Free` (and `--key G` or `--mode Dorian` where it makes sense). Read the chords against `docs/harmony.md`: do they make musical sense to you, and does each style feel different?
3. Record a melody in a known key and check that `auto` finds that key, and that it follows when you modulate.
4. Known open points from the E4 release: how long `auto` takes before the first chord (16 s on the singing recording), Modal after a short silence, and Locrian's character note.

## E5 Sound

Live mode comes in E6; until then everything in E5 can be heard by rendering to a file, playing in the headphones, or running a recording through the whole chain. Open the files in QuickTime.

1. **Synthesizer (E5-1):** `dotnet run -- --play --sound Pad`, then `--sound Organ` and `--sound Pluck` (or `--render chords.wav --sound Organ` to a file). Each sounds like its name, the chords are in tune, and there are no clicks when the chord changes. With `--chord-ms 150` the fast changes should still not click.
2. **Level features (E5-2):** `-- --accompany corpus/recordings/singing.wav --render sung.wav`, then the same with `--features none`, `--features gate` and `--features dynamics,character`. With the gate the chords stop in the pauses; with dynamics they follow your loudness; with character soft notes give root and fifth and loud ones a bass note below; with onsets a clearly sung new note changes the chord at once. Record yourself (`--passthrough --record`) and try that file too.
3. **Recording (E5-3):** `-- --passthrough --record` for a few minutes in headphones: every count in the summary is 0, and the file in `recordings/` plays with your voice on the left and the output on the right, in sync, without gaps.
4. **Rhythm patterns (E5-5):** `-- --play --pattern Arpeggio --bpm 90` and `-- --play --pattern Strum --time-signature 3/4`. Arpeggio plays even eighths and Strum one strike per beat with the tones 10 ms apart, beat 1 a little stronger; 3/4 gives three beats per bar. Check against a metronome for a minute: no drift. A chord change comes on the pattern's next step.
5. **Jazz (E5-6):** `-- --harmonize corpus/recordings/singing.wav --style Jazz --key C` prints the changes; `-- --accompany corpus/recordings/singing.wav --render jazz.wav --style Jazz --pattern Arpeggio` lets you hear them. On the tonic the chords loop Imaj7–VIm7–IIm7–V7, two beats each, also in the pauses; a foreign note gives a secondary dominant, and a second one moves the key through IIm7–V7–Imaj7.

## E6 Live mode

This is where the whole experiment is judged; the demo in `Constitution/Requirements-and-goal.md` is the script.

1. **Menu (E6-2):** start without arguments, choose under Inställningar devices, key, style, sound, pattern, tempo, level features and recording, and start live mode. Leave with `Esc` or `q`: the chord rings out and the menu comes back. Restart the app: your choices are the new defaults. Every choice changes what you hear. Ctrl+C in the menu quits at once; Ctrl+C in live mode with recording on quits after the recording is saved, and the file plays back.
2. **Latency (E6-1):** run `dotnet run -c Release -- --live --pattern Held`, or choose Held in the menu. With Held and a low-latency microphone, the latency shown on the dashboard is under 50 ms, and the chords feel immediate when you sing. With the built-in MacBook microphone the target is expected to be missed (it reports ~45 ms alone).
3. **Dropouts (E6-1):** run `--live` for an hour, once without and once with `--record`; the dropout count on the dashboard and in the summary stays at 0, and the recording plays back with the voice left and the chords right.
4. **Dashboard (E6-3):** in a terminal 120 characters wide (and once at 80), the note and cents, level meter, chord, key, features on, latency and dropouts are readable, redrawn in place a few times per second without scrolling or flicker; with recording on, its length counts up.
5. **The demo:** headphones, microphone, key `auto`, sound pad, pattern arpeggio, dynamics, gate and onsets on, recording on. Sing a simple melody: the key and chords follow you, louder and softer change loudness and character, silence plays nothing, and the recording plays back afterwards.
6. **How it sounds:** the final judgement — do the chords sound right, and does it feel like playing an instrument?

## E7 Playtest

The owner's feedback from the E6 playtest, checked live in headphones from the menu.

1. **Chord change rate (E7-1):** in the menu, Inställningar → Musik → Ackordbyten, try 1, 2 and Varje slag with each sensitivity, and sing a melody with Held and with Arpeggio. With 2 (the default) the chords no longer feel restless: they change on beats 1 and 3 at most; with 1 only on the downbeat; with Låg a short passing note does not move the chord, with Hög it does. The first chord after a pause still comes at once. The dashboard's Byten row shows the choice.
2. **Autoplay (E7-2):** in the menu, Inställningar → Musik → Autospel på, then sing a phrase, pause for ten seconds and sing again, with Held, Arpeggio and Strum, the gate on and off. The groove keeps going through the pause at the strength of your last note, and the next phrase takes over; with Autospel av, the chords stop in the pause as before. The dashboard's Autospel row shows the choice.
3. **Monitoring (E7-3):** with headphones, in the menu, Inställningar → In och ut → Medhörning på at 70 %, start live mode and sing. You hear your own voice with the chords without a disturbing delay; try 30 % and 100 %; Medhörning av gives the chords only. Play for an hour with monitoring on: the dashboard's dropout count stays at 0. With the built-in speakers as the output, the menu and live mode say that monitoring is off, and nothing howls. With wired headphones in the built-in jack, pull them out during live mode: within half a second the monitoring stops (the dashboard says "av (osäker utgång)"), and nothing howls.
4. **Free with three-tone chords (E7-4):** choose style Fri and sing freely, also chromatically. The chords are three-tone (triads, sus, shells, clusters) named on the dashboard, e.g. `Csus4`, `G7(no5)`, `Ebadd9(no5)`; they change root at least every other change and sound varied rather than circling one root.

## E9 Menu

1. **Finding your way (E9-1):** start without arguments. The main menu has five items and the table of your choices. Change something in each of In och ut, Musik and Klang och rytm. Is the menu easier to find your way in than before?
2. **The way back (E9-1):** in a real terminal, Esc leads from each submenu to Inställningar, and from there to the main menu, as `Tillbaka` does; Esc in the main menu does nothing. Ctrl+C quits at once, without a stack trace, from the main menu, Inställningar and each submenu.

## E10 Windows

1. **Starting (E10-1):** in the repo root, `dotnet run` shows the menu, on the Mac and on Windows; `dotnet run -- --help` prints the help.
2. **Devices, on Windows (E10-1):** `dotnet run -- --devices` lists each device once, marks the defaults and flags the built-in speakers. Plug in headphones and run it again: they are listed and not flagged. Choose a device in the menu, quit and start again: the choice is remembered.
3. **Live mode, on Windows (E10-1):** with headphones, run `dotnet run -c Release -- --live --pattern Held` for some minutes. The latency is under 50 ms and the dropouts stay at 0; otherwise write down the values and what the app says about the device. Turn on Medhörning: your own voice has no crackle.
4. **Speakers, on Windows (E10-1):** with the built-in speakers the warning is shown and monitoring is off. Start live mode with monitoring in the headphones and pull them out: the microphone is not heard in the speakers.
5. **The microphone, on Windows (E10-1):** turn off one of the three switches in Settings → Privacy & security → Microphone and start live mode: the app says so in Swedish and how to allow it. Turn it on again.
6. **On the Mac (E10-1):** live mode, the speaker warning and monitoring work as before, and your settings are still there.
7. **Import, on Windows (E10-2):** in the menu choose Importera klipp and drag an M4A, such as a voice memo with spaces or Swedish letters in its name, into the terminal. Run it and listen: the clip is on the left and the chords on the right. Try an MP3 too. Start a long clip and press Esc while it loads, then again with Ctrl+C: the import is cancelled and the app goes on.
8. **Import, on the Mac (E10-2):** import a voice memo by dragging it in from Finder: it works as before.
