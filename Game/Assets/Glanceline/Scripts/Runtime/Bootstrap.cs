using System.IO;
using Glanceline.Core;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// The only component in the scene. Builds the camera, canvases, renderer, audio and the game flow in code.
    /// Command-line options (Windows build):
    ///   -glanceline-data DIR    store leaderboard/runs in DIR instead of the user data folder
    ///   -glanceline-board       board-only window (put it on a second monitor; reads the game's data folder)
    ///   -glanceline-shots DIR   play one bot round and save 1920x1080 screenshots of every screen, then quit
    ///                           (renders offscreen, so it can run with -batchmode and no window)
    ///   -glanceline-soak N      play N bot rounds at 4x speed, log memory per round to soak.csv, then quit
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            string dataRoot = AutoPilot.Arg("-glanceline-data");
            if (string.IsNullOrEmpty(dataRoot))
            {
                dataRoot = Path.Combine(Application.persistentDataPath, "booth");
            }

            var storage = new BoothStorage(dataRoot);
            var cfg = ConfigLoader.Load();

            if (AutoPilot.HasFlag("-glanceline-board"))
            {
                var board = new GameObject("BoardOnly").AddComponent<BoardOnlyApp>();
                board.Init(storage, cfg);
                return;
            }

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyBottom;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            var shake = camGo.AddComponent<CameraShake>();
            camGo.AddComponent<AudioListener>();

            var sfx = new GameObject("Sfx").AddComponent<SfxSynth>();

            var auto = AutoPilot.FromCommandLine(dataRoot);
            var uiCanvas = UiKit.Canvas("UiCanvas", 10);
            var popupCanvas = UiKit.Canvas("PopupCanvas", 15);
            var overlayCanvas = UiKit.Canvas("OverlayCanvas", 100);
            if (auto != null && auto.ShotsDir != null)
            {
                // Screenshot runs render into a texture, so they also work in -batchmode with no window.
                auto.UseOffscreen(cam, uiCanvas, popupCanvas, overlayCanvas);
            }

            var popups = new GameObject("Popups").AddComponent<PopupLayer>();
            popups.Init(cam, popupCanvas.transform);

            var arena = new GameObject("Arena").AddComponent<ArenaView>();
            arena.Init(cam, sfx, popups, shake);

            var flow = new GameObject("GameFlow").AddComponent<GameFlow>();
            flow.Init(cfg, storage, arena, sfx, uiCanvas.transform, overlayCanvas.transform, auto);
        }
    }

    /// <summary>Second-window spectator board that polls the main game's data folder.</summary>
    public sealed class BoardOnlyApp : MonoBehaviour
    {
        private BoothStorage _storage;
        private GameConfig _cfg;
        private SecondScreen _screen;
        private float _poll;

        public void Init(BoothStorage storage, GameConfig cfg)
        {
            _storage = storage;
            _cfg = cfg;
            var cam = new GameObject("BoardCamera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.SkyBottom;
            cam.cullingMask = 0;
            _screen = SecondScreen.Create(0);
            Application.targetFrameRate = 30;
        }

        private void Update()
        {
            _poll -= Time.unscaledDeltaTime;
            if (_poll > 0f)
            {
                return;
            }

            _poll = 0.5f;
            var board = new Leaderboard(_storage.LoadLeaderboard());
            string today = BoothStorage.Today;
            var top = board.TopForDay(today, 10);
            var live = LiveState.Read(_storage.Root);
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool playing = live != null && live.playing && now - live.updatedUnix < 5;
            string toBeat = top.Count > 0 ? "TODAY'S BEST: " + top[0].initials + " " + UiKit.Thousands(top[0].score) : "";
            _screen.Refresh(top, null, playing, live?.score ?? 0, live?.remaining ?? 0f, _cfg.eventName, toBeat,
                board.PlaysOnDay(today));
        }
    }
}
