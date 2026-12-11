using System;
using System.Collections.Generic;
using System.Text;
using Glanceline.Core;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// Booth state machine: Attract (demo + rules) -> Countdown -> Playing -> Results -> Initials -> Board -> Attract.
    /// Owns the simulation, routes input, saves scores, and resets everything between players.
    /// </summary>
    public sealed class GameFlow : MonoBehaviour
    {
        public enum State
        {
            Attract,
            Countdown,
            Playing,
            Results,
            Initials,
            Board
        }

        private static readonly string[] DifficultyNames = { "EASY", "STANDARD", "PRO" };
        private const string DifficultyPref = "glanceline.difficulty";
        private const float ResultsMinSeconds = 1.5f;

        private GameConfig _baseCfg;
        private GameConfig _cfg;
        private int _difficulty = 1;

        private ArenaView _arena;
        private SfxSynth _sfx;
        private HudView _hud;
        private AttractView _attract;
        private ResultsView _results;
        private InitialsView _initials;
        private OperatorPanel _operator;
        private SecondScreen _second;
        private BoothStorage _storage;
        private Leaderboard _board;
        private LiveStateWriter _live;
        private AutoPilot _auto;

        private RoundSimulation _sim;
        private RoundSimulation _demo;
        private IPlayer _player;
        private HumanPlayer _human;
        private BotPlayer _demoBot;
        private readonly List<RoundEvent> _events = new List<RoundEvent>(32);

        private State _state;
        private float _stateTime;
        private float _lastInput;
        private Vector3 _lastMouse;
        private int _lastCountdown;
        private Vec2 _reticle;
        private AwarenessReport _report;
        private LeaderboardEntry _savedEntry;
        private float _confirmClearAt = -99f;
        private float _confirmQuitAt = -99f;
        private float _secondRefresh;
        private int _seedCounter;

        public State Current => _state;

        public void Init(GameConfig cfg, BoothStorage storage, ArenaView arena, SfxSynth sfx, Transform uiCanvas,
            Transform overlayCanvas, AutoPilot auto)
        {
            _baseCfg = cfg;
            _storage = storage;
            _arena = arena;
            _sfx = sfx;
            _auto = auto;
            _difficulty = Mathf.Clamp(PlayerPrefs.GetInt(DifficultyPref, 1), 0, 2);
            _cfg = ApplyDifficulty(_baseCfg, _difficulty);
            _board = new Leaderboard(_storage.LoadLeaderboard());
            _live = new LiveStateWriter(_storage.Root);
            _human = new HumanPlayer(arena);
            _demoBot = new BotPlayer(Environment.TickCount, 0.7f);
            _seedCounter = Environment.TickCount;

            _hud = new HudView(uiCanvas);
            _attract = new AttractView(uiCanvas);
            _results = new ResultsView(uiCanvas);
            _initials = new InitialsView(uiCanvas);
            _operator = new OperatorPanel(overlayCanvas);
            _second = auto == null ? SecondScreen.Create(1) : null;

            _lastMouse = Input.mousePosition;
            _lastInput = Time.unscaledTime;
            if (_auto != null && _auto.IsSoak)
            {
                Time.timeScale = 4f;
                _sfx.Muted = true;
            }

            EnterAttract();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;
            bool anyInput = DetectInput();
            HandleOperatorKeys();
            _operator.Tick(udt);
            _hud.Tick(udt);
            if (_operator.IsOpen)
            {
                RefreshOperator();
                UpdateSecondScreen(udt);
                return;
            }

            _stateTime += dt;
            switch (_state)
            {
                case State.Attract:
                    TickAttract(dt, anyInput);
                    break;
                case State.Countdown:
                    TickCountdown(dt);
                    break;
                case State.Playing:
                    TickPlaying(dt);
                    break;
                case State.Results:
                    TickResults(dt);
                    break;
                case State.Initials:
                    TickInitials(dt);
                    break;
                case State.Board:
                    TickBoard();
                    break;
            }

            _auto?.Tick(_state, _stateTime);
            _live.Update(_state == State.Playing || _state == State.Countdown, _sim?.Score ?? 0,
                _sim?.Remaining ?? _cfg.roundSeconds);
            UpdateSecondScreen(udt);
        }

        // ---------- Attract ----------

        private void EnterAttract()
        {
            SetState(State.Attract);
            _sim = null;
            _hud.Show(false);
            _results.Show(false);
            _initials.Show(false);
            _sfx.SetHum(false);
            _arena.ResetVisuals();
            _arena.SetActorsVisible(true);
            _attract.Show(true, _cfg.eventName);
            RefreshAttractBoards();
            StartDemo();
            SetCursorForPlay(false);
        }

        private void StartDemo()
        {
            _demo = new RoundSimulation(_cfg, NextSeed(), Mathf.Max(1f, _arena.Aspect));
            _demoBot.Begin(_demo);
        }

        private void TickAttract(float dt, bool anyInput)
        {
            if (_demo == null || _demo.IsFinished)
            {
                _arena.ResetVisuals();
                StartDemo();
            }

            _demoBot.Sample(_demo, dt, out var reticle, out var pressed);
            _demo.Step(dt, reticle, pressed);
            _events.Clear();
            _demo.DrainEvents(_events);
            _arena.Render(_demo, reticle, true);
            _arena.React(_events, _demo, false);
            _attract.Tick(Time.unscaledDeltaTime);

            bool start = _auto != null
                ? _stateTime >= _auto.AttractWait
                : Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            if (start)
            {
                _sfx.Play(_sfx.Click);
                EnterCountdown();
            }
        }

        // ---------- Countdown ----------

        private void EnterCountdown()
        {
            SetState(State.Countdown);
            _attract.Show(false, _cfg.eventName);
            _arena.ResetVisuals();
            _arena.SetActorsVisible(true);
            _sim = new RoundSimulation(_cfg, NextSeed(), Mathf.Max(1f, _arena.Aspect));
            _player = _auto != null ? new BotPlayer(NextSeed(), _auto.BotSkill) : (IPlayer)_human;
            _player.Begin(_sim);
            _hud.Show(true);
            _lastCountdown = -1;
            _lastInput = Time.unscaledTime;
            SetCursorForPlay(true);
        }

        private void TickCountdown(float dt)
        {
            // The core waits at its start point so the player can line up before the clock runs.
            _player.Sample(_sim, dt, out _reticle, out _);
            _arena.Render(_sim, _reticle, true);
            _hud.Refresh(_sim, _cfg);
            float left = _cfg.countdownSeconds - _stateTime;
            int n = Mathf.CeilToInt(left);
            if (n != _lastCountdown && n > 0)
            {
                _lastCountdown = n;
                _hud.SetCountdown(n.ToString(), true);
                _sfx.Play(_sfx.Tick);
            }

            if (left <= 0f)
            {
                _hud.SetCountdown("", false);
                _hud.Banner("GO!", Palette.Gold);
                _sfx.Play(_sfx.Go);
                SetState(State.Playing);
            }
        }

        // ---------- Playing ----------

        private void TickPlaying(float dt)
        {
            _player.Sample(_sim, dt, out _reticle, out var pressed);
            _sim.Step(dt, _reticle, pressed);
            _events.Clear();
            _sim.DrainEvents(_events);
            foreach (var e in _events)
            {
                if (e.Type == RoundEventType.PhaseChanged && e.PhaseIndex > 0)
                {
                    _hud.Banner(_sim.Config.phases[e.PhaseIndex].name, e.PhaseIndex == 1 ? Palette.Gold : Palette.Bad);
                    _sfx.Play(_sfx.PhaseSweep, 0.9f);
                }
            }

            _arena.Render(_sim, _reticle, true);
            _arena.React(_events, _sim, true);
            _hud.Refresh(_sim, _cfg);
            _sfx.SetHum(_sim.OnTarget);

            if (_sim.IsFinished)
            {
                EnterResults();
                return;
            }

            if (_auto == null && Time.unscaledTime - _lastInput > _cfg.idleResetSeconds)
            {
                // Player walked away: log the unfinished run and reset for the next person.
                _storage.AppendRun(new BoothRun
                {
                    LocalTime = DateTime.Now, Score = _sim.Score, Tracking = _sim.Stats.TrackingRatio,
                    Callouts = _sim.Stats.CalloutRatio, Completed = false
                });
                EnterAttract();
            }
        }

        // ---------- Results ----------

        private void EnterResults()
        {
            SetState(State.Results);
            _sfx.SetHum(false);
            _sfx.Play(_sfx.Result);
            _hud.Show(false);
            _arena.SetActorsVisible(false);
            SetCursorForPlay(false);
            _report = AwarenessReport.Build(_sim.Stats, _sim.Score, _cfg);
            _results.Present(_report, _board.RankForScore(_report.Score, BoothStorage.Today));
        }

        private void TickResults(float dt)
        {
            bool canContinue = _stateTime >= ResultsMinSeconds;
            _results.Tick(Time.unscaledDeltaTime, canContinue);
            bool next = _auto != null
                ? _stateTime >= _auto.ResultsWait
                : canContinue && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space));
            if (next || _stateTime >= _cfg.resultsSeconds)
            {
                _sfx.Play(_sfx.Click);
                EnterInitials();
            }
        }

        // ---------- Initials ----------

        private void EnterInitials()
        {
            SetState(State.Initials);
            _results.Show(false);
            _initials.Present(_report.Score, _board.RankForScore(_report.Score, BoothStorage.Today), "AAA");
        }

        private void TickInitials(float dt)
        {
            float left01 = 1f - _stateTime / _cfg.initialsSeconds;
            _initials.Tick(Time.unscaledDeltaTime, left01);
            bool confirm;
            if (_auto != null)
            {
                _initials.SetValue(_auto.Initials);
                confirm = _stateTime >= _auto.InitialsWait;
            }
            else
            {
                confirm = _initials.HandleInput();
            }

            if (_stateTime >= _cfg.initialsSeconds)
            {
                confirm = true;
            }

            if (!confirm)
            {
                return;
            }

            string ini = _initials.Value;
            if (!InitialsFilter.IsAllowed(ini, _cfg.extraBlockedInitials))
            {
                _sfx.Play(_sfx.Wrong);
                _initials.Reject();
                if (_stateTime < _cfg.initialsSeconds)
                {
                    return;
                }

                ini = "AAA";
            }

            SaveRun(ini);
            _sfx.Play(_sfx.Go, 0.8f);
            EnterBoard();
        }

        private void SaveRun(string initials)
        {
            _savedEntry = new LeaderboardEntry
            {
                initials = initials,
                score = _report.Score,
                unixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                localDate = BoothStorage.Today,
                tracking = _report.TrackingRatio,
                callouts = _report.CalloutRatio,
                archetype = _report.Archetype.ArchetypeTitle()
            };
            _board.Add(_savedEntry);
            _storage.SaveLeaderboard(_board.Data);
            _storage.AppendRun(new BoothRun
            {
                LocalTime = DateTime.Now,
                Initials = initials,
                Score = _report.Score,
                Tracking = _report.TrackingRatio,
                Callouts = _report.CalloutRatio,
                AverageReactionMs = _report.AverageReactionMs,
                FalseAlarms = _report.FalseAlarms,
                TunnelVision = _report.TunnelVisionMisses,
                Archetype = _report.Archetype.ArchetypeTitle(),
                BlindSide = _report.BlindSide.HasValue ? _report.BlindSide.Value.SideName() : "",
                Completed = true
            });
        }

        // ---------- Board ----------

        private void EnterBoard()
        {
            SetState(State.Board);
            _initials.Show(false);
            var top = _board.TopForDay(BoothStorage.Today, 10);
            int rank = top.IndexOf(_savedEntry) + 1;
            string title = rank > 0 ? "YOU PLACED #" + rank + " TODAY" : "TODAY'S TOP 10";
            _attract.ShowBoardNow(top, _savedEntry, title);
        }

        private void TickBoard()
        {
            float wait = _auto != null ? _auto.BoardWait : _cfg.leaderboardHoldSeconds;
            bool skip = _auto == null && _stateTime > 1f && Input.GetMouseButtonDown(0);
            if (_stateTime < wait && !skip)
            {
                return;
            }

            int score = _savedEntry?.score ?? 0;
            if (_auto != null && _auto.OnRoundComplete(score))
            {
                Quit();
                return;
            }

            if (_auto != null)
            {
                // Soak: go straight into the next round to exercise the full reset path.
                EnterAttract();
                return;
            }

            EnterAttract();
        }

        // ---------- Operator ----------

        private void HandleOperatorKeys()
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (ctrl && shift && Input.GetKeyDown(KeyCode.O))
            {
                _operator.SetOpen(!_operator.IsOpen);
                SetCursorForPlay(!_operator.IsOpen && (_state == State.Playing || _state == State.Countdown));
                return;
            }

            if (!_operator.IsOpen)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _operator.SetOpen(false);
                SetCursorForPlay(_state == State.Playing || _state == State.Countdown);
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                if (now - _confirmClearAt < 3f)
                {
                    int n = _board.ClearDay(BoothStorage.Today);
                    _storage.SaveLeaderboard(_board.Data);
                    RefreshAttractBoards();
                    _operator.Status("Cleared " + n + " scores from today's board.");
                    _confirmClearAt = -99f;
                }
                else
                {
                    _confirmClearAt = now;
                    _operator.Status("Press R again within 3 seconds to clear TODAY's board.", false);
                }
            }
            else if (Input.GetKeyDown(KeyCode.E))
            {
                try
                {
                    _operator.Status("Exported to " + _storage.Export(_board.Data));
                }
                catch (Exception ex)
                {
                    _operator.Status("Export failed: " + ex.Message, false);
                }
            }
            else if (Input.GetKeyDown(KeyCode.M))
            {
                _sfx.Muted = !_sfx.Muted;
                _operator.Status(_sfx.Muted ? "Sound muted." : "Sound on.");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Alpha3))
            {
                _difficulty = Input.GetKeyDown(KeyCode.Alpha1) ? 0 : Input.GetKeyDown(KeyCode.Alpha2) ? 1 : 2;
                PlayerPrefs.SetInt(DifficultyPref, _difficulty);
                PlayerPrefs.Save();
                _cfg = ApplyDifficulty(_baseCfg, _difficulty);
                _operator.Status("Difficulty " + DifficultyNames[_difficulty] + " (applies from the next run).");
            }
            else if (Input.GetKeyDown(KeyCode.F))
            {
                Screen.fullScreen = !Screen.fullScreen;
            }
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                if (now - _confirmQuitAt < 3f)
                {
                    Quit();
                }
                else
                {
                    _confirmQuitAt = now;
                    _operator.Status("Press Q again within 3 seconds to quit.", false);
                }
            }
        }

        private void RefreshOperator()
        {
            string today = BoothStorage.Today;
            var best = _board.TopForDay(today, 1);
            var sb = new StringBuilder();
            sb.Append("Data folder:  ").Append(_storage.Root).Append('\n');
            sb.Append("Runs on today's board:  ").Append(_board.PlaysOnDay(today)).Append("     Best today:  ")
                .Append(best.Count > 0 ? best[0].initials + " " + UiKit.Thousands(best[0].score) : "-").Append('\n');
            sb.Append("Difficulty:  ").Append(DifficultyNames[_difficulty]).Append("     Sound:  ").Append(_sfx.Muted ? "OFF" : "ON")
                .Append("     Second screen:  ").Append(_second != null ? "ON" : "not detected").Append("\n\n");
            sb.Append("[R] x2   Clear today's board\n");
            sb.Append("[E]        Export runs.csv + summary.csv for the event team\n");
            sb.Append("[M]        Mute / unmute\n");
            sb.Append("[1][2][3]  Difficulty: Easy / Standard / Pro\n");
            sb.Append("[F]        Toggle fullscreen\n");
            sb.Append("[Q] x2   Quit\n");
            sb.Append("[Esc]      Close this panel (the game is paused while it is open)");
            _operator.SetBody(sb.ToString());
        }

        // ---------- Helpers ----------

        private void SetState(State s)
        {
            _state = s;
            _stateTime = 0f;
        }

        private bool DetectInput()
        {
            bool any = Input.anyKeyDown || Input.GetMouseButton(0) || Input.GetMouseButton(1);
            var m = Input.mousePosition;
            if ((m - _lastMouse).sqrMagnitude > 4f)
            {
                any = true;
            }

            _lastMouse = m;
            if (any)
            {
                _lastInput = Time.unscaledTime;
            }

            return any;
        }

        private void RefreshAttractBoards()
        {
            string today = BoothStorage.Today;
            _attract.Refresh(_board.TopForDay(today, 5), _board.TopForDay(today, 10));
        }

        private void UpdateSecondScreen(float udt)
        {
            if (_second == null)
            {
                return;
            }

            _secondRefresh -= udt;
            if (_secondRefresh > 0f)
            {
                return;
            }

            _secondRefresh = 0.2f;
            string today = BoothStorage.Today;
            bool playing = _state == State.Playing || _state == State.Countdown;
            var top = _board.TopForDay(today, 10);
            string toBeat = top.Count > 0
                ? "TODAY'S BEST: " + top[0].initials + " " + UiKit.Thousands(top[0].score)
                : _cfg.benchmarkScore > 0 ? "TO BEAT: " + _cfg.benchmarkLabel + " " + UiKit.Thousands(_cfg.benchmarkScore) : "";
            _second.Refresh(top, _state == State.Board ? _savedEntry : null, playing, _sim?.Score ?? 0,
                _sim?.Remaining ?? _cfg.roundSeconds, _cfg.eventName, toBeat, _board.PlaysOnDay(today));
        }

        private void SetCursorForPlay(bool playing)
        {
            if (_auto != null)
            {
                return;
            }

            Cursor.visible = !playing;
#if !UNITY_EDITOR && !UNITY_WEBGL
            Cursor.lockState = CursorLockMode.Confined;
#endif
        }

        private int NextSeed() => unchecked(_seedCounter += 7919);

        private static GameConfig ApplyDifficulty(GameConfig source, int level)
        {
            var c = JsonUtility.FromJson<GameConfig>(JsonUtility.ToJson(source));
            float window = level == 0 ? 1.3f : level == 2 ? 0.85f : 1f;
            float speed = level == 0 ? 0.8f : level == 2 ? 1.15f : 1f;
            foreach (var p in c.phases)
            {
                p.signalWindow *= window;
                p.coreSpeed *= speed;
            }

            return c.Sanitize();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
