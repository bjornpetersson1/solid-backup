# E10-1 · Live mode on Windows

- **Issue:** [#95](https://github.com/bjornpetersson1/solid-backup/issues/95)
- **Labels:** `E10 Windows`
- **Phase:** 10. Windows
- **Depends on:** E9-1 (#93)
- **Status:** Implemented — criteria 1–11 verified (format, build with 0 warnings, 1320 tests passed on Windows, 1 skipped as it needs macOS's `afconvert`); 12 and 13 are manual checks for the owner

## Summary
Live mode works on Windows as well as on macOS: the right devices with low latency, the speaker check and monitoring, a test suite that is green on both, and one short start command.

## Goals
- The app detects the operating system at start and uses the right parts for it, with nothing for the user to choose.
- On Windows, WASAPI only: each device once, and latency low enough for the 50 ms target.
- `dotnet run` in the repo root starts the app.
- Format, build and tests run on Windows, locally and in CI.

## Non-goals
- Converting clips on Windows (E10-2, #96). Until then a file that needs converting gives a Swedish error there.
- Linux as a supported platform, ASIO, an installer, or a native ARM64 library for Windows.
- A setting, flag or menu item for the WASAPI mode.
- Lower latency in the analysis chain itself.
- Following a device plugged in or out during a run, beyond the existing monitoring check.
- Changed behaviour on macOS.

## Acceptance Criteria
1. **The same start command works on macOS and Windows: the app detects the system and chooses the right parts, with nothing for the user to set. A test shows which parts are chosen for each system.**
   - The parts are the audio system, the output route source, the microphone permission source, the permission texts, the settings path and the clip converter. They are chosen in one place.
   - Tests ask that place for macOS, Windows and another system, on any machine, and check each part.
2. **`dotnet run` in the repo root, with nothing added, shows the menu on macOS and Windows; `dotnet run -- --help` passes flags on.**
   - `dotnet run -- --version` prints the version; `-c Release` runs the Release build; the exit code is the app's own.
   - Relative paths, such as `recordings/`, still start from the directory the command was run in.
   - It also works where only a newer SDK than .NET 8 is installed, as long as the .NET 8 runtime is there.
   - CI runs `dotnet run -- --version` on both of its systems. The menu in a real terminal is a manual check.
3. **`dotnet format`, `dotnet build` and `dotnet test` still cover the whole solution from the repo root, locally and in CI.**
   - `dotnet build` and `dotnet test` work without a name and cover the app, the tests and the corpus tool.
   - `dotnet format` needs the solution's name: `dotnet format SolidBackup.sln`. CI, `CLAUDE.md`, the README, the manual tests, the requirements and the skills in `.claude` say so.
4. **On any other system, the app says in Swedish that only macOS and Windows are supported, instead of crashing. `--help`, `--version` and the tests still work there, as CI runs on Ubuntu.**
   - It applies to everything that uses audio devices: the menu, `--live`, `--passthrough`, `--devices` and `--play`. The exit code is 1.
   - `--harmonize`, `--accompany` and `--render` only read and write files and work as before.
   - Proved by tests with the system given as "other".
5. **On Windows, `--devices` and the menu list each device once, with the system defaults marked.**
   - Only WASAPI devices are listed, with their full names, and the defaults are WASAPI's own.
   - If PortAudio has no WASAPI, a Swedish error says so.
   - The choice of devices is a pure function with tests: a list with the same device in several audio systems gives each device once, with the right default. On macOS every device is kept as today.
6. **On Windows, the built-in speakers give the speaker warning and keep monitoring off; headphones allow monitoring; an output that cannot be read counts as unsafe.**
   - The route comes from Windows's own description of the endpoint: its form factor and how it is connected. Speakers on the computer's internal audio are the built-in speakers. Headphones and headsets, and outputs over USB, Bluetooth or HDMI/DisplayPort, are not.
   - Where the jack and the speakers are one and the same Windows device, it counts as the built-in speakers.
   - The route is read anew on every check, so the twice-a-second monitoring check stops monitoring when the headphones are pulled out.
   - Tests cover the classification, and that an unreadable route allows no monitoring.
7. **When Windows blocks the microphone, the app says so in Swedish and how to allow it.**
   - Windows's three switches are read: access for the computer, for apps, and for desktop apps. Any of them off stops the run before anything opens.
   - The message gives the path Inställningar → Sekretess och säkerhet → Mikrofon and the switches to turn on. It does not mention macOS or the terminal app.
   - A status that cannot be read does not stop the run, as on macOS. Tests cover all combinations; blocking it for real is a manual check.
8. **On Windows, the settings are saved in the usual folder for application data and are remembered; on macOS the path is unchanged.**
   - Windows: `%APPDATA%\solid-backup\usersettings.json`. macOS: `~/Library/Application Support/solid-backup/usersettings.json`. Tests check both.
9. **`dotnet test` passes on Windows and in the existing CI job. No test is removed or weakened; a test that can only run on one system says why.**
   - The 37 tests that fail on Windows today pass there, or are skipped with a stated reason when the thing tested does not exist on Windows. A skipped one still runs on Ubuntu, and where Windows has its own way to the same situation (e.g. a locked file) a test covers that.
   - The tests still need no audio hardware and no network.
10. **CI runs format, build and tests on Windows too.**
    - The existing job on Ubuntu is kept, with the same name; a Windows job runs the same steps.
11. **Live mode on Windows uses WASAPI in exclusive mode, and shared mode when exclusive cannot be opened.**
    - The choice is made for the input and the output separately. When shared mode is used, live mode starts anyway and a Swedish message says which device it is and that the latency is higher.
    - Shared mode accepts both of the app's sample rates, also when the device runs at another one.
    - `--passthrough` opens its devices the same way. Listening to recordings and `--play` always use shared mode.
    - If neither mode opens, the existing Swedish error is shown.
    - The order and the fallback have tests without audio hardware. Opening both modes is checked on the owner's Windows machine.
12. **Manual check (owner, Windows): with Held and headphones, live mode shows under 50 ms latency and 0 dropouts, or the measured values and the cause are written down.**
13. **Manual check (owner, Mac): live mode, the speaker warning and monitoring work as before.**
    - Both are listed in `docs/manual-testing.md`, E10.

## Tasks
- [x] One place that chooses the parts for the system, and the message on unsupported systems.
- [x] WASAPI devices only on Windows; exclusive mode with a fallback to shared.
- [x] Output route and microphone permission from Windows; permission texts per system.
- [x] Settings path per system.
- [x] A run project in the repo root, and `global.json` that accepts newer SDKs.
- [x] The failing tests made to work on Windows; new tests for the above.
- [x] A Windows job in CI.
- [x] README, `docs/manual-testing.md`, the requirements, `CLAUDE.md` and the skills: both systems, the short command, the format command and the measured latencies.

## Decisions
- **Exclusive mode, falling back to shared** (owner's choice): measured on the owner's Windows 11 machine at 48 kHz and 64 frames, PortAudio reports 22 ms in + 22 ms out in shared mode and 3.3 + 4.3 ms in exclusive. With the chain's delay of about 34 ms, only exclusive can meet 50 ms. Other programs are silent on the device meanwhile.
- **No setting for the mode** (owner's choice).
- **Shared mode for playback:** latency does not matter there, so other programs need not be silenced.
- **44.1 kHz:** in both modes the machine refused 44.1 kHz on its 48 kHz devices; shared mode with Windows's own rate conversion accepted it. A device that refuses the rate in exclusive mode therefore falls back to shared.
- **Newer SDKs allowed** (owner's choice): `global.json` rolls forward to a later major version when no 8.0.4xx SDK is installed (`major` rather than `latestMajor`, which would have moved CI off SDK 8 too). The app still targets .NET 8, and CI still installs the SDK named in the file. Building with SDK 11 gave 0 warnings.
- **Run project in the root, named as the solution:** MSBuild picks the solution when a project beside it has the same name, so `dotnet build` and `dotnet test` need no name, while `dotnet run` finds the project. Tried with SDK 8. `dotnet format` lacks that rule, so it gets the solution's name. Moving the solution would have made all three commands longer.
- **Headphones in a built-in jack:** on the owner's machine Windows shows them as an endpoint of their own, with the form factor headphones. Where a driver shows one shared device, the app cannot be sure, so it fails closed as E7-3 requires.
- **Outputs over USB, Bluetooth or HDMI are not built-in speakers:** the same rule as on macOS.
- **Windows versions:** Windows 10 and 11 on x64, as the PortAudio package only has an x64 library. Elsewhere the existing Swedish error about PortAudio is shown.
- **No move of old settings:** there is no settings file in the old folder on the owner's Windows machine, and Windows was not supported before.
- **The other-system message only where audio is used:** the file-based commands need no system-specific part.
- **The app counts dropouts itself on Windows** (found while implementing): PortAudio never reports an overflow or underflow for WASAPI, tried with a callback stalled for 150 ms, so the dashboard would always have shown 0 and criterion 12 would have said nothing. `StallCounter` counts them from the callbacks' times; macOS keeps PortAudio's own counts.
- **Room for bursts in monitoring** (found while implementing): in shared mode the sound comes 10 ms at a time, and E8-1's jitter buffer, made for CoreAudio, left about 100 gaps a second. On Windows it keeps one to two periods more waiting (a period is 10 ms in shared mode; in exclusive it is the device's own, taken from the latency the streams report, about 3 to 4 ms on the owner's machine), since the two sides' periods slide past each other as the clocks drift. On macOS it is unchanged.
- **Room for bursts in pass-through too** (found in the release check): its hand-over buffer lost a buffer about every fourth second in exclusive mode, so on Windows it keeps 10 to 20 ms more waiting. On macOS it is unchanged.
- **The converter on Windows is still `afconvert` in this issue:** it is missing there, which gives the existing Swedish error. Superseded by E10-2, which replaced it.
- **The microphone message describes Windows's switches instead of quoting them,** as their exact Swedish labels could not be confirmed.
- **Folders that cannot be read or written are made with access rules in the tests on Windows,** so none of the 37 tests had to be skipped there.
- **A stream that goes quiet counts as a dropout:** when the callbacks stop for half a second, e.g. as the device is unplugged, the dashboard shows it instead of 0.
- **Outputs with the same name:** they count as the built-in speakers if any of them is, as the name does not tell which one plays.
- **No background garbage collection in the test project:** such a collection counts the unused rest of a thread's allocation block as allocated (shown with a loop that allocates nothing), which now and then failed the tests for 0 bytes per callback. The tests themselves are unchanged.
- **`dotnet format` is tried again in the Windows job** (found in the release check) when it says that it cannot find the dotnet CLI: its own version check has a race, which failed two of seven runs. Anything else it finds fails the job at once.
- **UTF-8 output on Windows:** its terminals start in an older code page that lacks characters such as → in the app's texts.

## Open Questions
- None.
