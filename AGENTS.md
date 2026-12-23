# Cat Project

A lightweight Windows desktop pet: Kito, the user's real white cat, lives on the screen and reacts to what is happening. Kito is female (she/her).

## Status

Updated 2026-12-23. Version 1.0.0; repository: https://github.com/Irshak10/Kito-Cat.

- Phases 1-6 are done. Phase 7 is done except for the open checks below.
- `KitoSetup.exe` is built locally into `artifacts/`, which is not in the repository. No GitHub release has been published yet.

Open checks before sharing version 1.0:
- The 1-hour memory test has not been completed. Run it only when the user agrees: Kito rolls on screen for over an hour and must not be closed.
- Installing on a clean PC or Windows account. So far it was tested only on the development PC, where the installed app used no files from the installed .NET.
- Real use of: full-screen apps, chasing the cursor, falling asleep after 20 minutes and the greeting, display scaling other than 100%, a second monitor, a taskbar that hides or moves, a photo wallpaper, and signing out of Windows. These are covered only by unit tests, simulation or code review.

## Business Requirements

### Kito on screen
- Kito appears as a cute pixel art cat with no window frame or background. At 100% display scaling she is 40 (small), 80 (medium, default) or 120 (large) pixels wide and high.
- She walks along the top edge of the taskbar, stopping at random to sit, look around or groom.
- The user can drag her anywhere. When released, she falls back to the taskbar and continues.
- She never steals keyboard focus, and clicks on the transparent area around her reach the app underneath.

### Situations and animations

| Situation | Trigger | Animation |
|---|---|---|
| Idle | Nothing else is happening | Sit, breathe, blink, look around, twitch an ear, sway tail |
| Groom | Random, now and then while idle | Licks her paw and wipes it over her cheek, eye and ear |
| Walk | Random interval | Walk left or right, turn at screen edges |
| Roll | Random, now and then while idle | Her signature habit: lies down on a small patch of sand and rolls from side to side, scratching her sides |
| Petted | Click on Kito | Happy face, purring (a tiny tremble, no sound), small hearts |
| Dragged | Mouse drag | Dangles, then falls and lands |
| Curious | Cursor moves near her | Eyes and head follow the cursor |
| Chase | Cursor moves quickly near her (at most once every 30-90 seconds) | Crouch, then run after it along the taskbar |
| Typing | User types continuously for a few seconds | Taps her paws along with the typing |
| Sleep | No user input for 20 minutes, or night time (23:00-07:00 by default) | Yawn, curl up, sleep with "Zzz" |
| Welcome back | Input returns after 20+ minutes away | Wakes, stretches, greets the user |
| Hungry | Fullness is below 25%: 15 seconds of begging every 5 minutes, normal life in between | Sits by an empty bowl and meows (speech bubble) |
| Eat | User chooses Feed | Eats from the bowl |
| Play | User chooses Play | Plays with a yarn ball |
| Reminder | Break or water reminder is due | Holds up a speech bubble with the message |

When several triggers apply, the higher one wins: Dragged > Petted > Eat / Play > Reminder > Welcome back > Sleep > Hungry > Typing > Chase > Curious > Walk > Roll > Groom > Idle.

At night, she wakes when the user interacts with her and goes back to sleep after 1 minute without interaction. Reminders still work at night.

### Care and reminders
- Kito has two needs, fullness and happiness, which fall slowly: fullness over 6 hours, happiness over 8. Feeding and playing restore them. The menu shows both as percentages.
- Care is gentle: she never gets ill, dies or punishes the user. Needs do not fall while the app is closed or she is hidden.
- Clicking Feed or Play always works, even when she is not hungry or bored. Low happiness is only shown in the menu.
- Reminders: take a break (default every 60 minutes) and drink water (default every 90 minutes). Each can be switched on separately; both are off by default.
- A reminder stays until dismissed by a click, or for 30 seconds.
- Reminders wait while the user is away for 5 minutes or more, and being away counts as a break.
- Time while she is hidden, also during full-screen apps, counts as being away, because she notices nothing then.

### Controls and settings
- Right-clicking Kito or the tray icon opens the same menu: Feed, Play, Always on top, Hide / Show Kito, Settings, Exit.
- **Always on top** is an option, on by default. It keeps Kito above all other normal windows.
- Settings: always on top, size (small / medium / large), start with Windows (off by default), night hours, reminder switches and intervals, hide during full-screen apps (on by default).
- Settings, needs and position survive a restart.
- Only one copy of the app runs at a time. Performance tests are the exception.

### Delivery
- The final product is a single installer, `KitoSetup.exe`, that works on a clean Windows PC with no other downloads and no administrator rights. It adds a Start menu shortcut and an uninstaller.
- Installing a newer version keeps the settings. Uninstalling removes everything, including saved data. Setup asks the user to exit Kito first if she is running.

### Lightweight
- The app must not noticeably load the system. The performance budgets below are release requirements, not suggestions.

### Privacy
- The app works fully offline: no network access, accounts or telemetry.
- For typing, it records only that a key was pressed and when. It must never read, store or log which key.

### Out of scope for the first version
- Sounds, multiple cats, climbing on app windows, reactions to battery or CPU, moving between monitors by herself (she stays on the primary monitor unless dragged), macOS / Linux, auto-update, AI chat.

## Technical Details

### Stack
- C# on .NET 10 (LTS) with WPF, for Windows 10 22H2 and Windows 11, x64. Do not target .NET 8: its support ended in November 2026.
- Tests: xUnit.
- Installer: Inno Setup, per-user install, wrapping a self-contained publish. WPF does not support trimming, so do not enable it.
- Prefer built-in .NET and Win32 APIs. Add a NuGet package only when it clearly saves significant work.

### Development machine
- Installed: .NET 10 SDK, pinned in `global.json`, and Inno Setup 6 (`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`).
- The project path contains spaces, `&` and Cyrillic letters. Always quote paths in scripts, and prefer PowerShell to `.bat` files.

### Structure

```
src/Kito.Core/          Behaviour, needs, reminders, settings. No WPF or Win32.
src/Kito.App/           WPF windows, Kito's artwork and animations, tray icon, Win32 calls.
tests/Kito.Core.Tests/  Unit tests.
tests/Kito.Performance/ Performance tests against the Release build.
installer/              Inno Setup script, and build.ps1, which builds everything into artifacts/KitoSetup.exe.
tools/                  Script that draws the sprites. Needs Node.js, only for changing the artwork.
assets/photos/          Reference photos of Kito, supplied by the user. Not shipped.
```

### Key design decisions
- **Behaviour:** one state machine in `Kito.Core` receives inputs (time, cursor, typing activity, idle time, user actions) and outputs the current state. Time and randomness are injected so tests are repeatable.
- **Artwork:** pixel art on a 40 x 40 grid, shown at 2x with nearest-neighbor scaling (user decision: smooth pixel art, not vector or 3D). Text files in `src/Kito.App/Sprites/` hold the frames; they are generated by `node tools/draw-sprites.js`, so change the script, not the text files. They use one character per pixel; `Sprite.cs` lists the characters. Pixels must stay sharp and even: every size option and display scaling must use a whole number of screen pixels per sprite pixel.
- **Lifelike movement:** when she sits, tail, body and head are separate layers with independent, irregular timing (`SittingAnimator`). Other actions, such as rolling, use full-body frames. Animation runs at 10 frames per second and stops while she is hidden. Every new action must move smoothly, without skipping frames.
- **Window:** a small transparent, borderless window just large enough for Kito. Her speech bubble is a second small window above her, shown only when she speaks. To move Kito, move her window; never use a full-screen transparent overlay, which is expensive to draw. Use `WS_EX_NOACTIVATE` and `WS_EX_TOOLWINDOW` so she takes no focus and stays out of Alt+Tab.
- **Always on top:** WPF `Topmost`. It cannot cover exclusive full-screen games; that is accepted.
- **Typing detection:** Raw Input in the background. Only the arrival of a key event is counted; its details, including the key, are never requested from Windows. Do not use a global keyboard hook, because it can delay input for the whole system.
- **Idle time:** `GetLastInputInfo`.
- **Cursor:** poll `GetCursorPos` at no more than 10 times per second, and stop while she sleeps or is hidden.
- **Screen layout:** handle display scaling, a taskbar that moves or auto-hides, and monitors being connected or removed. Kito must never be stranded off-screen.
- **Storage:** one JSON file at `%LOCALAPPDATA%\Kito\settings.json`. If it is missing or damaged, start with defaults. It is saved after a settings change, feeding or playing, every 5 minutes and on exit.
- **Start with Windows:** the current user's `Run` registry key, removed on uninstall. Windows holds this choice, so it is not in `settings.json`.
- **Full-screen apps:** `SHQueryUserNotificationState`, checked every 2 seconds.

### Performance budgets

Measured on the Release build, after a 30-second warm-up, over 60 seconds per scenario. CPU is a percentage of total capacity across all cores. These are starting targets: if a real measurement shows one is unrealistic, show the user the numbers and ask before changing it.

| Measure | Budget |
|---|---|
| CPU, sleeping or hidden | 0.5% average or less |
| CPU, idle on screen | 1% average or less |
| CPU, walking or playing | 3% average or less |
| Memory (private working set) | 150 MB or less |
| Memory growth over a 1-hour run | 10 MB or less |
| Animation rate | Capped at 30 fps |
| Start to visible | 3 seconds or less |
| Installer size | 100 MB or less |

- `Kito.Performance` starts one copy of the real app per scenario through the test-only `--scenario <name>` argument, measures them side by side, prints a results table and fails if a budget is exceeded. Commands are in `README.md`.
- Current scenarios: `hidden`, `sleep`, `idle`, `roll`, `walk`, `play`. When a phase adds a new kind of movement or activity, add its scenario and budget.
- Animation rate is limited in code (10 frames per second for sprites, 30 for falling), not measured. `installer/build.ps1` checks the installer size.
- The 1-hour memory test runs separately, before a release. It fails at once if Kito is closed.
- Also check GPU use before a release and record it with the results.
- Tests that show extra cats on screen: tell the user before starting them.

Results for the packaged version 1.0.0, 2026-12-23:

| Scenario | CPU | Memory | Start |
|---|---|---|---|
| hidden | 0.000% | 58 MB | 1.01 s |
| sleep | 0.015% | 79 MB | 0.75 s |
| idle | 0.019% | 81 MB | 0.45 s |
| roll | 0.019% | 81 MB | 0.48 s |
| walk | 0.174% | 96 MB | 0.46 s |
| play | 0.037% | 84 MB | 0.49 s |

Installer: 49.2 MB. GPU while rolling: 0% (below what Windows reports). Memory growth over 1 hour: not measured yet.

## Color Scheme

Kito's colors are taken from her photos: pure white fur without markings, yellow-green eyes, pink nose and ears.

| Use | Color |
|---|---|
| Fur | `#FFFFFF` |
| Fur shading | `#ECE6E2` |
| Outline | `#5B6070` |
| Inner ears, paw pads, hearts | `#F2B3B1` |
| Nose, tongue | `#E88F95` |
| Whiskers | `#B4B7C2` |
| Eyes | `#AEB84E`, light part `#D9DE8C` |
| Pupils, main text | `#2B2D38` |
| Sand | `#E8CF9C` |
| Sand grains | `#C9A66B` |
| Accent: buttons, yarn | `#E8788A` |
| Bubble and settings background | `#FFF9F5` |

- White fur disappears on light backgrounds, so Kito always has the outline. Check her on white, black and photo wallpapers.
- Define colors once in a shared resource dictionary and never repeat hex values elsewhere.

## Strategy

Work through the phases in order. At the end of each one, run the tests, show the user the result, and wait for approval before continuing.

1. **Setup.** Install the tools, create the solution and a `.gitignore`.
   *Done when:* the solution builds and an empty test run passes.
2. **Kito on screen.** Simple placeholder cat, transparent window, dragging, always on top, tray menu, single copy.
   *Done when:* she sits on the taskbar, never takes focus, and the always-on-top option works.
3. **Performance tests.** Build the test project now, so every later phase is measured.
   *Done when:* it reports all short-run measures and phase 2 is within budget.
4. **Behaviour.** State machine, walking, mouse, typing and inactivity reactions, using the placeholder art.
   *Done when:* every trigger and priority rule has a unit test and works on screen.
5. **Real Kito.** Refine the pixel art character with the user's photos, get the user's approval on a still picture, then draw all animation frames. The user chose the look closest to the photos: large pink ears, small two-tone eyes, whiskers, no pink cheeks.
   *Done when:* the user agrees it looks like Kito and every animation in the table is present, except Hungry, Eat, Play and Reminder, which are drawn in phase 6.
6. **Care, reminders and settings.** Needs, feeding, playing, reminders, settings window, saved data.
   *Done when:* everything survives a restart and is unit tested where it is logic.
7. **Installer and release check.** Build `KitoSetup.exe`; run every performance test, including the 1-hour run.
   *Done when:* install, run and uninstall work on a clean Windows account and all budgets pass.

### Kito facts from the user
- Photos of Kito: received (`assets/photos/`). They are private: never commit them, because the repository is public.
- She loves lying on the ground, especially on sand, and rolling from side to side as if scratching her sides.
- She wears no harness or collar in the app.

### Known limitation
- The app will be shared with other people, but the installer will not be code-signed (user decision). Windows SmartScreen may show a warning; explain in `README.md` how to continue past it.

## Coding standards

- Keep it simple. Build only what this document asks for; no speculative features or abstractions.
- Use current, stable APIs and idiomatic C#. Enable nullable reference types and treat warnings as errors.
- Keep behaviour in `Kito.Core` and testable; keep `Kito.App` thin. Put all Win32 calls in one place.
- Small classes and methods with clear names. Comment only to explain why, not what.
- Handle errors where they can really happen (files, registry, Win32). Do not hide exceptions with empty `catch` blocks.
- Performance: no busy loops, stop timers and animations that are not visible, unsubscribe from events, and avoid allocations in per-frame code.
- Write unit tests for every behaviour rule. Run unit tests after each change and performance tests at the end of each phase.
- When fixing a bug, find and prove the root cause first, then fix it. Do not guess.
- All UI text, code and documentation are in English. No emojis in code or documentation.
- Keep `README.md` short: what it is, how to install it, and how to build, test and create the installer.
- Keep the Status section and the performance results in this document up to date.
- The repository is public: before each commit, check that it contains no photos, email addresses or local user paths. Commit or push only when the user asks.
- Ask before adding a dependency or changing a requirement in this document.
