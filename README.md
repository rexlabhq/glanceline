# Glanceline — the 90-second map awareness test

Glanceline is a booth mini game that measures a real competitive skill: keeping your aim steady
while your eyes read the edges of the screen. Coaches call it map awareness; players call the
opposite "tunnel vision".

![A threat on the bottom edge during the Pressure phase](docs/img/play.jpg)

- **Aim:** keep your ring on the drifting core (mouse).
- **Call:** when a red spike flashes on an edge, press that side: `W A S D` or the arrow keys.
- **Hold:** round teal allies also appear. Do not press for them.

One run is 75 seconds in three phases (Warmup, Pressure, Overtime). With the countdown and the report it takes
about 90 seconds, hence the subtitle. Calls made while your ring is
locked on the core score extra, so you have to do both at once. At the end you get an
**Awareness Report**: your archetype (Hawk Eye, Laser Focus, Scanner, Warming Up), aim percentage,
calls made, reaction time, tunnel-vision misses, a four-side radar that shows your blind side,
a strip that replays the run second by second (where your aim held, which calls you made, where tunnel
vision cost you one), and one line of advice.

- **Video (2:11, played by the demo bot):** https://youtu.be/UgJ98ArS0N0
- **Windows build:** [Glanceline-1.0-rc1-windows.zip](https://github.com/rexlabhq/glanceline/raw/downloads/Glanceline-1.0-rc1-windows.zip) (32 MB)

Built for the Cloud9 x JetBrains "Sky's The Limit" Hackathon 2026, Category 3 (Event Mini Game).
Not affiliated with or endorsed by Cloud9 or JetBrains.

![The Awareness Report after a run](docs/img/report.jpg)

## Booth features

- **No tutorial needed:** the idle screen runs a live demo round behind three one-line rules.
- **Fast line:** about 100 seconds per player including the report and initials.
- **Clean reset:** every run starts from a fresh state. If a player walks away mid-run, the game
  returns to the idle screen after 20 seconds (the unfinished run is logged, not ranked).
- **Offline leaderboard:** today's top 10 and all-time scores in a local JSON file, saved atomically
  (temp file, then replace). No network needed.
- **Second monitor:** with two displays connected, display 2 shows today's top 10, the live score
  of the current player and the score to beat. Alternatively run a second copy with
  `-glanceline-board` and drag that window to any screen.
- **Arcade initials:** three letters, typed or scrolled, with a block list. No free text to moderate.
- **Operator panel** (`Ctrl+Shift+O`, pauses the game): clear today's board, export
  `runs.csv` + `summary.csv` (runs per hour, average score) for the event team, mute, difficulty
  (Easy / Standard / Pro), fullscreen, quit.
- **Configurable without rebuilding:** `Glanceline_Data/StreamingAssets/glanceline.json` holds
  every tunable value: round length, phases, scoring, event name shown on screen, a benchmark
  score ("to beat"), extra blocked initials.
- **Accessible:** threats and allies differ by shape as well as colour; no full-screen flashing.

## Run

Windows build (link above): unzip and run `Glanceline.exe` (fullscreen by default; `Alt+Enter` toggles).
Data (leaderboard, run log, exports) is stored in
`%USERPROFILE%\AppData\LocalLow\Rex Lab\Glanceline\booth`.

Command-line options:

| Option | Effect |
|---|---|
| `-glanceline-data DIR` | Store leaderboard and logs in `DIR` |
| `-glanceline-board` | Board-only window that reads the game's data folder |
| `-glanceline-shots DIR` | Play one round with the demo bot and save 1920x1080 screenshots of every screen (renders offscreen, works with `-batchmode`) |
| `-glanceline-video DIR` | Play one round with the demo bot and save every frame (30 fps) and the sound to `DIR`; `-glanceline-skill 0..1` sets how good the bot is |
| `-glanceline-soak N` | Play N bot rounds back to back at 4x speed and log memory per round to `soak.csv` |

## Build from source

Requirements: Unity 6000.3.15f1 with Windows Build Support.

```
Unity -batchmode -projectPath Game -executeMethod Glanceline.EditorTools.ProjectSetup.Run -quit
Unity -batchmode -projectPath Game -executeMethod Glanceline.EditorTools.BuildScript.BuildWindows -quit
Unity -batchmode -projectPath Game -runTests -testPlatform EditMode -testResults results.xml
```

The build goes to `Builds/Windows/`.

## Code layout

| Folder | Contents |
|---|---|
| `Game/Assets/Glanceline/Scripts/Core` | Pure C# rules with no engine references: round simulation, scoring, awareness report, leaderboard, initials filter, CSV log. Deterministic for a given seed. |
| `Game/Assets/Glanceline/Scripts/Runtime` | Unity layer: rendering, procedural sprites, synthesized audio, UI screens, booth state machine, storage, autopilot. |
| `Game/Assets/Glanceline/Scripts/Editor` | Reproducible project setup and batch build. |
| `tools/balance` | Plays rounds with simulated players to choose difficulty and check the report. |
| `Game/Assets/Glanceline/Tests/EditMode` | NUnit tests for the core rules and data. |

Everything you see and hear is generated in code; see `THIRD_PARTY_NOTICES.md` for the one bundled
third-party asset (the Barlow font, SIL OFL 1.1).

## More

- [Methodology](docs/METHODOLOGY.md): the problem, the scoring and the known limits
- [Booth guide](docs/BOOTH_GUIDE.md): one page for the person running the stand
- [AI showcase](AI_SHOWCASE.md): how an AI agent and JetBrains Rider worked together

## License

MIT, see `LICENSE`. The Barlow font keeps its own license (SIL OFL 1.1).
