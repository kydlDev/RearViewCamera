# Changelog

## 2.0.3

### New
- **Play it in your language:** every text, the settings page included, can be translated. Copy `config/RearViewCamera/translation/English.json` to `German.json`, `French.json` and so on and translate the right-hand side of each line.

### Changed
- Needs KydlCore 1.3.0 or newer. It now does the start-up, the F6 page and the settings for every KydlDev mod; nothing changes while you play.
- The two keys work only while you play, can have a second key such as Shift+N, and a clash with another mod or the game is reported. Your `N` and `J` keep working, and Home and End still take over when a key is taken.
- README: shorter.

### Testing
- Unit tests: 103 (4 of them check a rule with random values, FsCheck)
- Integration tests: 62
- Coverage of the testable code: 100%. Mutation testing (Stryker): 96.9% of the changes to the code are noticed by the tests, in every file at least 85%
- Benchmarks: 5, all inside their time limits
- TestLab tests: 10 in the suite, run 3 times in a row in the game on this build, all passed
- Visual tests: 1 (the F6 pages)

## 2.0.2

### New
- Gamepad support
  - Hold LT + LB and press X for the small rear view (same Toggle / Hold mode as the key) or B for the full-screen rear view while held (`[Controls] SmallCameraPad`, `FullScreenPad`, changeable, `None` = off).
  - Controller support is offered, but it has not been tested with a real controller yet (only with simulated button presses in the test lab).

### Changed
- Needs KydlCore 1.2.0 or newer; the version check with a server that also has the mod goes through KydlCore.
- Debug log (`[DebugLog] Enable`): shows the values behind every step, and every error names its exception; per-frame lines are throttled, so the game does not slow down.

### Docs
- FAQ files (how-to, troubleshooting, bug reports, gamepad); the README is shorter and lists the gamepad settings.

### Testing
- Unit tests: 98 passed.
- Integration tests: 43 passed.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 97.6% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 6 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).

## 2.0.1

- Changed: the menus of this mod take their text sizes, text colours and font from KydlCore. Needs KydlCore 1.1.1 or newer.
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`). The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).

### Testing
- Unit tests: 103 passed. Integration tests: 33 passed.
- Property-based tests (FsCheck, included in the unit tests above): 5 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 98.3% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 5.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 5 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 2.0.0
- Tested in game with the full TestLab suite (5 tests): 3 green runs in a row on 2026-11-05, plus the ecosystem run with all 12 KydlDev mods loaded together.
- Version check with servers: you can still join any server without RearViewCamera; when the server has it too, both must have exactly the same version.
- KydlCore hub (F6): the mod shows as "Rear View Camera" with its Settings tab.
- Internal rebuild on the KydlDev standard (no change to the keys, settings or the picture). Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
- Breaking: RearViewCamera now needs the KydlCore mod (hard dependency). Install KydlCore as well.
- The rear-view window and its notices are drawn on KydlCore's one UI panel; the mod has no panel, log hook or input lock of its own any more.
- All settings are on the automatic Settings tab of RearViewCamera in the KY hub window (F6).
- `[General] EnableAll` and `[DebugLog] Enable` as before.

## 1.0.0
- First release.
- Small rear-view window under the minimap (16:9, 640x360 to 960x540, default 800x450): key N, toggle or hold.
- Full-screen rear view while J is held, rendered at up to 1080p; your character keeps facing forward.
- Status-effect icons: the window goes under them, behind them or on top of them, following where they really are.
- Hidden while the inventory, the menu, a loading screen or the hidden HUD is up, back afterwards; on the large map it can only be closed.
- Keys do nothing while chat, the console or a text field is open.
- The rear camera uses the game camera's settings and colour grading.
- The camera rises over a creature standing right behind you.
- Key check against the game and other mods, with Home / End as backup keys and messages about the conflict.
- Settings apply at once while playing; nothing is rendered while the rear view is hidden.
- Safety net: after errors the rear view steps down to simpler rendering and finally switches off until restart, with a note.
