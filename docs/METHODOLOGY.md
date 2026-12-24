# Methodology

## The problem

Most booth games at esports events test one thing: click the target, or react to a flash. Players who
lose rounds because they never looked at the minimap learn nothing new from another aim trainer.

Coaches describe the missing skill as map awareness, and its failure as tunnel vision: aim stays
perfect while information at the edge of the screen goes unseen. It is hard to feel your own tunnel
vision, because by definition you did not see what you missed.

Glanceline makes that moment visible in one short run.

## The idea: two tasks at once

| Task | Input | What it stands for |
|---|---|---|
| Keep the ring on a drifting core | Mouse | Crosshair discipline |
| Call threats that flash on an edge | `W A S D` or arrow keys | Reading the edges of the screen |
| Do not call allies | No input | Holding a reaction when the information says so |

Either task alone is easy. Doing both is the test, so the scoring rewards both at once: a call made
while the ring is on the core earns 50% more. A threat that expires while the ring was on the core for
at least 80% of its lifetime is counted as **tunnel vision**, separately from an ordinary miss.

The structure borrows from dual-task and useful-field-of-view exercises. Glanceline is a game, not a
validated cognitive or medical test, and the report says nothing about a player beyond the run itself.

## From numbers to something a player remembers

The Awareness Report is computed from the run only:

- **Archetype.** Two targets, 75% aim and 80% calls. Meeting both makes a Hawk Eye. Otherwise the report
  names the skill that is further along (Laser Focus or Scanner), or Warming Up when both are far off.
- **Blind side.** The share of calls made on each of the four sides. A side is named only if it had at
  least four threats, trails the other three together by 25 points or more, and the gap is larger than
  chance would usually produce (2.4 standard errors).
- **Second-by-second strip.** One cell per second shows how long the ring was on the core. A marker
  above it shows each call, miss, tunnel-vision miss and false alarm, so players can point at the
  second where they lost the plot.
- **Coach note.** Fixed rules pick one or two sentences. No language model runs in the booth build.

## Designing for a queue

- One run is 75 seconds plus a 3-second countdown, and the report and initials close by themselves.
- The idle screen plays a live round behind three short rules, so people in line learn by watching.
- Every run builds a new simulation object. Nothing carries over between players.
- Everything works offline. The leaderboard is written to a temporary file and then swapped in.

## Choosing the numbers

No crowd was available, so `tools/balance` plays hundreds of rounds with simulated players: a first-timer, a
regular, a strong player, and a regular who often misses the left edge. Their limits (aim delay, hand noise,
reaction time, attention under load) are our assumptions, not measurements of people. The tool still exposed
two design errors:

| Standard difficulty | First version | Now |
|---|---|---|
| Regular player named Hawk Eye | 90% | 45% |
| Blind side named when the player has none | 50 to 74% | 5% |
| Real left-side weakness found | not measured | 67% |

The first blind-side rule compared the worst side with the best one. With about eight threats per side, that
finds a "weakness" in most players by luck alone.

## Engineering approach

- **Rules separate from rendering.** `Scripts/Core` is plain C# with no Unity references. The same
  seed and inputs replay the same round, which is why the rules can be tested without a scene.
- **Tests on behaviour.** Scripted players (perfect, aim only, eyes only, idle, trigger-happy) play
  whole rounds, and the tests check that each gets the right archetype and counters.
- **Unattended runs.** `-glanceline-shots` plays a round with a bot and saves every screen.
  `-glanceline-soak N` plays N rounds back to back and logs memory after each one.
- **No imported art or sound.** Sprites and effects are generated in code. The only third-party asset
  is the Barlow font (SIL OFL 1.1).

## Known limits

- Difficulty is based on simulated players with assumed limits. It has not been checked with real players.
- Scores depend on screen size and mouse settings, so compare them on one machine.
- Threats and allies differ in shape as well as colour, but there is no audio-only or one-handed mode.
