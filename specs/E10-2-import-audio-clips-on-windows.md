# E10-2 · Import audio clips on Windows

- **Issue:** [#96](https://github.com/bjornpetersson1/solid-backup/issues/96)
- **Labels:** `E10 Windows`
- **Phase:** 10. Windows
- **Depends on:** E10-1 (#95)
- **Status:** Implemented — all criteria verified by tests (format, build with 0 warnings, 1363 tests passed on Windows, 2 skipped as they need macOS or a system without Media Foundation); Esc and Ctrl+C in a real terminal, dragging a file in, and the Mac are manual checks for the owner

## Summary
`Importera klipp` converts M4A, AAC, MP3 and WAV at other rates on Windows, with Windows's own decoder. AIFF and CAF give a clear Swedish error there.

## Goals
- The same import on Windows as on macOS for the common formats, with no new dependency.
- Windows paths work, typed or dragged into the terminal.

## Non-goals
- New formats on either system, also those Windows could read (FLAC, WMA, …).
- AIFF and CAF on Windows.
- Changes to the import's run menu or its result.
- Converting through a network service, or a bundled converter program.

## Acceptance Criteria
1. **The right converter is used on each system without the user choosing it; a test shows which one is chosen.**
   - It is chosen where E10-1 chooses the other parts: `afconvert` on macOS, Media Foundation on Windows.
2. **On Windows, a WAV at another rate, an M4A/AAC and an MP3 are imported and give a result with the clip on the left and the chords on the right.**
   - The converter writes 16-bit mono WAV at the app's rate, 44.1 or 48 kHz; stereo is averaged to mono.
   - Tests convert a WAV at another rate, an M4A, a raw AAC and an MP3, each with a tone of known pitch and length. The result has the right rate, one channel, the tone's pitch, and the clip's length within 0.1 s.
   - A test runs one converted clip through the import to a saved stereo recording.
3. **Each format that E8-4 supports either works on Windows or gives a Swedish error that names the format; the README lists which.**
   - `.wav`, `.m4a`, `.aac` and `.mp3` work. `.aif`, `.aiff` and `.caf` give an error that names the format, says it cannot be imported on Windows and lists those that can.
   - The message for an unknown file type lists only the formats that work on the system in use.
4. **A broken or unsupported file gives a Swedish error, not a crash.**
   - Tests: a file with random content and the extension `.mp3` or `.m4a`, an empty file, and a file without audio.
   - Where Media Foundation is missing (the N editions of Windows), a Swedish error says so; WAV at 44.1 or 48 kHz still works.
5. **Esc and Ctrl+C during a conversion cancel it and leave no files behind.**
   - A test cancels during a conversion: it stops, and neither the temporary file nor a result is left. The two-minute limit and its message are the same as on macOS.
   - Esc and Ctrl+C in a real terminal are a manual check.
6. **A path with spaces, quotes and Swedish letters works, typed and dragged in.**
   - On Windows a backslash separates folders and is never an escape; surrounding double quotes, as Windows Terminal and PowerShell add them, are removed, also with PowerShell's leading `&`. Single quotes around the path are removed, and `''` inside them is a quote.
   - A leading `~` is the home folder, with `/` or `\` after it.
   - On macOS paths are read as before, and the existing tests pass unchanged. Tests cover both systems' rules on any machine.
7. **The converter has tests that run in the Windows CI job; on macOS the import works as before.**
   - The Windows CI log shows the converter's tests as run, not skipped. Elsewhere they are skipped with the reason.
   - The import on the Mac, and dragging a file into the terminal on Windows, are manual checks in `docs/manual-testing.md`, E10.

## Tasks
- [x] A Media Foundation converter behind `IAudioConverter`, with cancellation and the time limit.
- [x] The formats that can be imported depend on the system; the messages follow.
- [x] Windows path rules.
- [x] Small generated test clips (a tone) in M4A, AAC and MP3.
- [x] Tests as above; README and `docs/manual-testing.md`.

## Decisions
- **Media Foundation called directly** (owner's choice): it is part of Windows, so there is no new dependency. NAudio would decode M4A and MP3 with the same Media Foundation.
- **A Swedish error for AIFF and CAF on Windows** (owner's choice): Media Foundation has no handler for either on the owner's Windows 11 machine, and both are mainly Mac formats.
- **The converter is chosen with E10-1's other parts,** replacing the error E10-1 gives in the meantime.
- **Test clips are generated tones,** small and free of rights, committed to the test project, as the tests use no network.

- **The file is opened as a file, not by address,** so that `%` and `#` in a name are not read as parts of a URL.
- **Opening a file can block,** e.g. on a network share that does not answer, and Media Foundation cannot be interrupted there. So the conversion runs on a thread of its own, which is left behind when it does not end within a second of Esc, Ctrl+C or the time limit.
- **Paths over 259 characters** are marked as long ones for Media Foundation, as .NET does for its own calls.
- **A file whose audio changes sampling rate midway** (e.g. two AAC files joined) gives a Swedish error, as Media Foundation would otherwise hand over a part of it at the wrong pitch.
- **Each converter says which formats it takes,** and the path rules are chosen with the converter in `Platform`.
- **A recorder test that failed now and then on Windows** (`ASideOnAFasterClock_…`, E8-2) now runs the writer itself instead of sleeping. Its sleeps and the writer's ended on the same system ticks, so the writer could run between the two sides every time. What it asserts is unchanged.

## Open Questions
- None.
