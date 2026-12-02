# Wolf Trails

An offline Windows typing game for a 10-year-old. A friendly storybook wolf
travels through a forest as your child completes lessons, earns badges, and
unlocks new regions.

## Requirements

- Windows 10 or 11 x64
- US English QWERTY keyboard
- No internet connection or .NET installation required (self-contained)

## Quick Start (End User)

1. Run WolfTrailsSetup-1.2.7.exe
2. Click through the installer (installs per-user, no admin needed)
3. Launch Wolf Trails from the desktop shortcut

Learning progress is saved automatically to %LocalAppData%\WolfTrails and is
preserved when the app is upgraded or uninstalled.

## Building From Source

### Prerequisites

- .NET SDK 10.0 or later
- Inno Setup 6 (for the installer)

### Build

Recommended: run `powershell -File C:\WolfTrails\scripts\build.ps1`.
This builds the solution, runs the core and WPF smoke tests using isolated
test progress folders, publishes the self-contained application, and compiles
the installer. Close the game before rebuilding.

For core tests run separately, set `WOLFTRAILS_DATA_DIR` to a disposable test
directory first. The original progress tests intentionally write save data.

    dotnet build WolfTrails.sln -c Release
    dotnet test tests/WolfTrails.Core.Tests/WolfTrails.Core.Tests.csproj -c Release
    dotnet publish src/WolfTrails.App -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false -o C:\WolfTrails\Release

### Build Installer

    cd installer
    iscc.exe WolfTrails.iss

The installer is written to installer/output/WolfTrailsSetup-1.2.7.exe.

## Adventure and practice (1.1)

- The landscape world map fills the window and connects all eight regions.
  The wolf marks the current region; completed lessons remain replayable.
- Free Practice accepts arbitrary writing, numbers, spaces, capitals, and
  symbols. Writing is not graded or saved. The optional random challenge
  supplies a fresh full-keyboard exercise and measures accuracy.
- Region Challenge buttons use cumulative keys introduced through that
  region. Grand Finale, below Symbol Summit, tests mixed US QWERTY input,
  including capitals, numbers, punctuation, and shifted symbols.
- Quests opens all eight region adventures. Forest, Frozen Mountain,
  Desert Crossing, and Forgotten Kingdom scenes include typing bubbles,
  rival wolves, orbs, and named themed encounters. The gold character marks
  the next input. Correct typing triggers a leap, dodge, or howl. There are
  no lost lives or frightening failure states. Quest speed increases each
  completed level. In 1.2.5, encounters approach from the right with a typing deadline.
- Quests record points, accuracy, live WPM, and consecutive correct
  characters. Completion saves best results and a themed accessory reward.
  Quest totals appear in My Progress. Goal scenes show the pack, oasis,
  or moonstone. The soft synthesized howl is bundled locally and obeys mute.
- The full-width keyboard shows the pending physical key, visible space
  indicator, both Shift keys, shifted symbols, and a filled successful key.
  Capital exercises require the opposite-hand physical Shift key.
- Exercises scroll their current character into view. Timing starts at the
  first attempt and excludes explicit pauses and inactive windows. Pasting
  and held-key repetition are blocked in scored exercises.

## Verification

Core tests cover scoring, timing, pauses, curriculum restrictions, rewards,
save round trips, quest JSON keys, backup recovery, and prompt generation.
The WPF smoke executable clears every encounter in all four themes, checks
wrong/paused input, verifies result persistence and return to map, preserves
custom challenge text, and checks Space, Shift, and plus-key hints. It writes
layout renders at 100% and 150% DPI into `scratch/verification`.

    $env:WOLFTRAILS_DATA_DIR = 'C:\WolfTrails\scratch\smoke-progress'
    dotnet run --project C:\WolfTrails\tests\WolfTrails.App.Smoke -c Release

The runnable folder is `C:\WolfTrails\Release`; launch `WolfTrails.exe`.
All artwork, sounds, curriculum, and runtime files are local. The installer
adds desktop and Start menu shortcuts and preserves the separate learning
progress folder during upgrade and uninstall.

## Project Structure

    WolfTrails/
    +-- src/
    |   +-- WolfTrails.Core/        # Learning engine, scoring, curriculum, progress
    |   |   +-- Curriculum/         # Lesson data, key-restriction validation
    |   |   +-- Scoring/            # LessonScorer, FingerMap, WPM/accuracy
    |   |   +-- Progress/           # ProgressStore (atomic JSON save/backup)
    |   +-- WolfTrails.App/         # WPF UI (net10.0-windows)
    |       +-- Views/              # MapView, LessonView, ProgressWindow, SettingsWindow
    +-- tests/
    |   +-- WolfTrails.Core.Tests/  # xUnit tests
    +-- tools/
    |   +-- GenCurriculum/          # Regenerates curriculum.json from Curriculum.cs
    +-- installer/
    |   +-- WolfTrails.iss          # Inno Setup script
    +-- WolfTrails.sln

## Curriculum

40 lessons across 8 regions (5 each):

1. First Pawprints - posture, F/J bumps, home position, F/J, D/K, S/L, A
2. Home Clearing - G/H, full home row
3. Upper Forest - E/I, R/U, T/Y, Q/W/O/P
4. Lower Trails - C/comma, V/M, B/N, Z/X/period/slash
5. Word Woodland - mixed lowercase words and short sentences
6. Capital Peaks - left/right Shift, capitals, sentence beginnings
7. Number Ridge - number-row finger placement, digits 0-9
8. Symbol Summit - remaining punctuation and shifted symbols, mixed practice

Each lesson unlocks at 90% accuracy. No minimum speed. No lives, no failure scenes.

## Regenerating curriculum.json

After any change to Curriculum.cs:

    cd tools/GenCurriculum
    dotnet build -c Debug --no-incremental
    dotnet run -c Debug --no-build -- C:\WolfTrails\src\WolfTrails.Core\Curriculum\curriculum.json

## Settings

- Optional sound on/off
- Reduced motion on/off
- All controls are keyboard-accessible

## License

All artwork and code are original. No external assets, ads, or online services.

## Local adventurers (1.2.0)

At startup, choose an existing adventurer or enter a name to create one. Use
**Switch player** on the map to change profiles. Each profile has independent
lessons, scores, quests, rewards and settings, saved under
`%LocalAppData%\WolfTrails\Profiles\<id>`. Existing single-child progress is
copied once into a local profile; its original files remain untouched.

**Settings → Reset this adventurer’s progress** asks for confirmation and clears
only that adventurer’s results and rewards, including their recovery copy.
Names and preferences remain. There are no online accounts or passwords.

The map begins at the top. A normal, keyboard-accessible Start lesson button
opens the next lesson. Quest prompts use only keys introduced through their
region. All modes keep the full target text visible and mark completed characters green. Quest bubbles disappear as a whole when their challenge is completed. Pressed keys flash green or red
for 0.4 seconds, then return to their normal next-key guidance. The keyboard
preserves key proportions and footer controls stay visible; short windows can
scroll the lesson content without losing Back to Map or Pause.

## Typing-driven quests (1.2.1)

Every correct character advances the wolf along the trail. Waiting or incorrect
input never advances distance. First-level quests contain about 102–158 correct
characters across encounters plus a final 18-character home stretch. Repeat
levels gradually lengthen each encounter (14–26 characters). All prompts retain
the region’s learned-key restrictions. The last home-stretch character reaches
the destination and opens the rewards immediately, with no timed walk afterward.

Grand Finale is locked until every one of the 40 lessons has a saved completion
of at least 90% accuracy. Both the map control and the launch handler enforce it.

## Badge lesson text correction (1.2.2)

Regular badge-earning lessons retain their full exercise text as you type.
Completed characters stay visible in green; the next character is highlighted.
Wolf quest bubbles also keep their full prompt visible, with completed characters green. The entire bubble disappears only when its challenge is completed. The 0.4-second keyboard
feedback remains unchanged in both modes.

## Completion cards and wolf portrait (1.2.3)

Lesson and quest completion cards now use matching rounded forest-themed frames,
without standard title bars, minimize/maximize buttons, or resize handles. The
Back to the forest button receives keyboard focus as the card opens; Enter
activates it and Escape closes the card. The body scrolls on smaller displays
while the primary action remains visible. The application header and cards use
an original, locally bundled vector wolf portrait instead of the placeholder
bitmap. Normal game-window resizing is retained.

## Retry controls (1.2.4)

- Below 90% accuracy, Try again is focused and Enter restarts the exact lesson with fresh scoring.
- Back to the forest (or Escape) returns to the map. Successful lessons and quest results are unchanged.


## Scrolling quest encounters (1.2.5)

- The camera holds your wolf on the left while scenery and trail details scroll.
- Obstacles, rivals, and orbs enter from the right with their full typing bubble.
  Complete the bubble before it reaches your wolf to leap, dodge, or howl.
- The countdown starts on the first character attempt. Higher levels approach
  faster; longer prompts receive more time. Pause and inactive windows freeze it.
- A missed deadline is a gentle close call: the encounter returns to the right,
  the streak resets, and already-correct text remains. No lives or earned progress
  are lost, and waiting never earns distance, points, rewards, or a completion.
- Correct characters still earn journey distance. The final home-stretch character
  completes the quest immediately. Reduced motion disables decorative scrolling
  while keeping essential obstacle approach and the countdown.
- This supersedes the stationary encounter presentation described in 1.2.1.

## Storybook magical orbs (1.2.6)

- Quest orbs and named magical-orb obstacles share original, resolution-independent
  vector artwork: luminous glass cores, spiral runes, orbiting rings, and sparkles.
- Forest jade, frozen blue, desert gold, and ruins violet match each environment.
- Glow and orbit motion follow the quest clock, respecting pause and focus changes.
  Reduced motion keeps the artwork static and clears orbs without animation.
- Correctly clearing an orb dissolves it in a gentle expanding shimmer. Existing
  typing prompts, encounter timing, scoring, and saved progress are unchanged.

## Local ADMIN test profile (1.2.7)

Choose Switch player and create an adventurer named ADMIN (case-insensitive).
Existing profiles named ADMIN gain the same test access automatically.

- All 40 lessons, eight regional quests, region challenges, and Grand Finale are
  available immediately without fabricated completions, badges, or scores.
- The yellow ADMIN TEST MODE strip on the map and quest picker lets you select
  levels 1–10 or enter any quest level from 1–999 for speed/difficulty testing.
- Invalid level input does not launch a quest. Grand Finale does not need a level.
- Actual test results save only to ADMIN's own profile. Other adventurers keep
  their normal 90%-accuracy progression and quest/finale locks, including the
  quest-picker screen and direct launch handlers.
- Resetting ADMIN clears its actual scores without removing test access. This
  is an offline game-testing convenience, not a Windows/security administrator.
