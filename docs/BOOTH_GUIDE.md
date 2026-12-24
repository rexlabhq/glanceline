# Booth guide

For the person running the stand. No internet connection is needed.

## Setup

1. Unzip the build and run `Glanceline.exe`. It opens fullscreen.
2. Connect a mouse and a keyboard. Players need `W A S D` or the arrow keys.
3. For a second monitor, connect it **before** starting the game. It shows today's top 10, the live
   score and the score to beat.
   Alternative: start a second copy with `Glanceline.exe -glanceline-board` and drag it to any screen.
4. Optional: open `Glanceline_Data/StreamingAssets/glanceline.json` and set `eventName`, then restart.
   To show a score to beat before anyone has played, set `benchmarkLabel` and `benchmarkScore`.
5. Play one run yourself, then clear the board (see below).

## During the event

| Situation | What to do |
|---|---|
| Next player | Nothing. They click to start. |
| Player walks away during a run | Nothing. The game returns to the idle screen after 20 seconds without input. |
| Someone asks how to play | "Keep the ring on the ball. Red spike on an edge: press that side. Round ally: don't press." |
| Too hard or too easy for the crowd | Operator panel, `1` Easy, `2` Standard, `3` Pro. Applies from the next run. |
| A name should not be on the board | Three letters only, with a block list. Add more to `extraBlockedInitials` in `glanceline.json`. |

## Operator panel

`Ctrl+Shift+O` opens and closes it. The game pauses while it is open.

| Key | Action |
|---|---|
| `R` twice | Clear today's board |
| `E` | Export for the event team |
| `M` | Mute or unmute |
| `1` `2` `3` | Difficulty |
| `F` | Fullscreen on or off |
| `Q` twice | Quit |
| `Esc` | Close the panel |

## End of the day

Press `E` in the operator panel. A time-stamped folder is created with `runs.csv` (every run),
`summary.csv` (runs per hour and averages) and `leaderboard.json`. The panel shows the folder path.
By default it is under `%USERPROFILE%\AppData\LocalLow\Rex Lab\Glanceline\booth\exports`.

The top 10 is per day, so the next morning starts with an empty board by itself. Only initials, scores
and run statistics are stored. No personal data is collected.
