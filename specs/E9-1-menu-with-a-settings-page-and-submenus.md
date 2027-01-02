# E9-1 · Menu with a settings page and submenus

- **Issue:** [#93](https://github.com/bjornpetersson1/solid-backup/issues/93)
- **Labels:** `enhancement`, `E9 Menu`
- **Phase:** 9. Menu
- **Depends on:** none (builds on E6-2 (#20) and E8)
- **Status:** Implemented — automated acceptance criteria verified on Windows (format, build with 0 warnings, 1221 of 1259 tests passed, 1 skipped as it needs macOS, and the same 37 failing as on an untouched `develop`); the whole suite is verified by CI on the PR. Criterion 6, and Esc and Ctrl+C in a real terminal, are manual checks for the owner

## Summary
The start menu becomes short: the actions, and one item that leads to a settings page. The settings page groups every setting into three submenus, so the actions are no longer lost among the settings.

## Goals
- A main menu with five items and an overview of the current choices.
- Every setting of today's menu in one of three groups, at most three steps from the main menu.
- The same way back everywhere: Esc or `Tillbaka`.

## Non-goals
- New settings, or new behaviour of existing ones, including a "reset to defaults" item.
- The live dashboard and the Inspelningar pages (their `Tillbaka` stays; Esc is not added there).
- The run menu in Importera klipp: it stays flat, with the same items and the same order.
- Esc inside a setting's own question (e.g. `Vilken stil?`): unchanged. The question starts on the current value, so Enter keeps it.
- Esc in the main menu: it does nothing, as today.

## Acceptance Criteria
1. **The main menu shows at most six items and the current choices; `Starta live` is preselected.**
   - The items are exactly, in this order: `Starta live`, `Inspelningar`, `Importera klipp`, `Inställningar`, `Avsluta`.
   - Above them is the table of all the current choices, with the same rows as today.
   - Enter in a newly shown main menu starts live mode. Esc in the main menu neither quits nor starts anything.
   - Proved by tests in `MainMenuTests`.
2. **Every setting that is in the menu today can be reached and changed from the settings page, and is saved as before.**
   - `Inställningar` shows `In och ut`, `Musik`, `Klang och rytm` and `Tillbaka`.
   - `In och ut`: Ingång, Utgång, Medhörning, Inspelning. `Musik`: Tonart, Stil, Ackordbyten, Autospel. `Klang och rytm`: Ljud, Rytm, Nivåfunktioner. Each ends with `Tillbaka`.
   - Each submenu shows a table with its own group's rows and current values; after a change the submenu is shown again with the new value.
   - A test changes every setting through the submenus and sees all the changed values in live mode's settings; another builds a new menu on the same settings file and sees them remembered. A test checks that the three groups together hold each of today's eleven settings exactly once.
   - A choice is saved before the submenu is shown again, and one that cannot be saved still gives the Swedish warning and applies for the session (tests).
3. **Every submenu can be left with Esc and with `Tillbaka`, back to the page above; Ctrl+C still quits.**
   - From each of the three submenus both lead to the settings page, and from the settings page both lead to the main menu (tests for every page and both ways).
   - Ctrl+C on the new pages is handled by the same handler as in the main menu and quits with exit code 0. A real Ctrl+C is a manual check for the owner.
4. **A missing saved device (`(saknas)`), the speaker warning and the monitoring note are still shown.**
   - All three are shown in the main menu, as today, and in `In och ut`, where they can be acted on (tests). They follow a change of output or monitoring made in the submenu at once.
5. **The menu fits 80 columns.**
   - A test renders the main menu, the settings page and every submenu at 80 columns with the longest values of the settings that have a fixed set of values: no line is longer than 80 characters, and every setting's name and every item is shown on one line. Long values, device names and warnings may wrap.
6. **Manual check (owner): the menu is easier to find your way in than before.**
   - Listed in `docs/manual-testing.md`, as are Esc and Ctrl+C on every page in a real terminal.

## Tasks
- [x] Main menu reduced to five items, with the table and the warnings.
- [x] Settings page and the three submenus, with a group table, Esc and `Tillbaka`.
- [x] Device list read again before a device choice, and the speaker check after a change, as today.
- [x] Importera klipp's run menu unchanged.
- [x] Tests: navigation, every setting, remembered choices, warnings, 80 columns.
- [x] README, `docs/manual-testing.md`, the requirements (phase 9 and the menu flow), and a "superseded in part" note in E6-2's spec.

## Decisions
- **Groups: In och ut / Musik / Klang och rytm** (owner's choice): the issue's grouping, but its first group `Ljud` is called `In och ut`, as `Ljud` is already the name of the sound setting (Pad, Organ, Pluck).
- **Table in the main menu and in the submenus** (owner's choice): the whole table in the main menu, as the criterion asks; each submenu shows only its own rows. The settings page itself shows only the groups.
- **Importera klipp's run menu stays flat** (owner's choice): it has only the seven music items plus Kör and Avbryt, and grouping them would add steps to every run.
- **No reset to defaults** (owner's choice): it would be new behaviour.
- **Esc in the main menu does nothing** (owner's choice): one Esc too many on the way back never quits the app.
- **Esc inside a setting's question is unchanged** (owner's choice): the issue asks for Esc in the submenus only.
- **The table's row order is unchanged** (default): the main menu keeps today's order.
- **Checks on Windows** (finding): this issue is built on a Windows machine, where 37 of the 1244 tests already fail on an untouched `develop` (Unix file modes, file locking and paths; the tests for recordings, import and unreadable files). The criterion there is that no other test fails; the whole suite must be green in CI (Ubuntu) on the PR. Since E10-1 they pass on Windows too.
- **Three classes** (implementation): `MainMenu` keeps the actions and Ctrl+C, `SettingsMenu` is the settings page with its submenus and saving, and `MenuDevices` holds the device list and the speaker check that both show. The values in the tables come from one place per setting (`SettingPrompts.MusicText`, `SettingsMenu`).
- **Esc is the prompts' own cancel result** (implementation): Spectre.Console's `AddCancelResult`, already in the installed version; no new dependency.

## Open Questions
None.
