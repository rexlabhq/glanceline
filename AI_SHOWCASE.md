# How this was built: an AI agent that has to answer to Rider

This file is a log of what actually happened, including what did not work. It is updated as we go.

## Who did what

- **Person:** approved the concept and the name, decides what ships.
- **Claude Code (AI agent):** wrote the design, the code, the tests and the documents.
- **JetBrains Rider 2026.3:** independent check on the agent's code, reached through Rider's built-in MCP server.

The first prototype (12 December 2026) and the second-by-second run strip were written with Claude Code on
the command line, **before** Rider was set up. Rider entered the project on 25 December 2026.

## The loop

1. The agent changes code.
2. It asks Rider to inspect the C# files (`lint_files`) and to build the solution (`build_solution_start`).
3. It reads each finding, then fixes it or records why the rule does not fit this project.
4. Tests run in Unity. Only then is the change committed.

## First pass, 25 December 2026

Rider inspected all 36 C# files of a project that already compiled and passed its tests.

| | Before | After |
|---|---|---|
| Errors | 0 | 0 |
| Warnings | 49 | 0 |
| Weak warnings | 404 | 157 |

**Fixed in code:** duplicated statements after a round ends, three unused parameters, a field that was written
but never read, a field that should have been a local variable, a redundant cast, a redundant qualifier, a
parameter hiding a Unity property, an argument equal to its default, and missing parameter documentation.

**Turned off, with the reason written in `Game/.editorconfig`:**

- 36 of the 49 warnings were one rule: namespaces should match folders. Unity assembly definitions set ours.
- "Use `var` for built-in types": we write `float` and `int` out in simulation code.
- "Convert loop to LINQ": these loops run every frame, and LINQ would allocate memory.

So most of the drop comes from rules we chose to switch off, not from fixes. The remaining weak warnings are
style suggestions that we left alone.

## What did not work

Running the EditMode tests from Rider without the Unity Editor open failed 29 out of 29 with
`BadImageFormatException`: outside Unity, the test process loads reference assemblies that cannot be
executed. The same tests pass 29 out of 29 in Unity's own runner, so that is where they run.

## Second pass, 25 December 2026: testing the report itself

No crowd was available, so the agent wrote `tools/balance`, which plays rounds with simulated players whose
weaknesses are known in advance. It showed that the report named a "blind side" for 50 to 74% of players who
had none, and called 90% of regular players Hawk Eye. Both rules were rewritten (see `docs/METHODOLOGY.md`).

Rider then inspected the changed code again: 0 errors, 0 warnings.
