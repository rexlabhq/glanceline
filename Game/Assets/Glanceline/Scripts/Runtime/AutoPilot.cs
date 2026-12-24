using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Profiling;

namespace Glanceline
{
    /// <summary>
    /// Unattended runs driven from the command line:
    /// <c>-glanceline-shots DIR</c> plays one round with the demo bot and saves screenshots of every screen;
    /// <c>-glanceline-video DIR</c> plays one round and saves every frame plus the sound for a demo video;
    /// <c>-glanceline-soak N</c> plays N rounds back to back at 4x speed and logs memory per round,
    /// to check that the booth build resets cleanly and does not leak over a long day.
    /// </summary>
    public sealed class AutoPilot
    {
        private readonly List<(GameFlow.State state, float at, string name)> _shots = new List<(GameFlow.State, float, string)>();
        private readonly HashSet<string> _taken = new HashSet<string>();
        private readonly string _soakLog;
        private Camera _cam;
        private RenderTexture _target;
        private Texture2D _readback;

        private const int VideoFps = 30;
        private readonly string _framesDir;
        private int _frame;
        private FileStream _audio;

        private AutoPilot(string shotsDir, int soakRounds, string dataRoot, string framesDir)
        {
            _framesDir = framesDir;
            if (framesDir != null)
            {
                Directory.CreateDirectory(framesDir);
                float skill = 0.55f;
                float.TryParse(Arg("-glanceline-skill") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out float s);
                BotSkill = s > 0f ? s : skill;
            }

            ShotsDir = shotsDir;
            SoakRounds = soakRounds;
            if (shotsDir != null)
            {
                Directory.CreateDirectory(shotsDir);
                _shots.Add((GameFlow.State.Attract, 3.0f, "01_attract"));
                _shots.Add((GameFlow.State.Countdown, 1.3f, "02_countdown"));
                _shots.Add((GameFlow.State.Playing, 12f, "03_warmup"));
                _shots.Add((GameFlow.State.Playing, 37f, "04_pressure"));
                _shots.Add((GameFlow.State.Playing, 63f, "05_overtime"));
                _shots.Add((GameFlow.State.Results, 2.5f, "06_results"));
                _shots.Add((GameFlow.State.Initials, 1.6f, "07_initials"));
                _shots.Add((GameFlow.State.Board, 1.5f, "08_board"));
            }

            if (soakRounds > 0)
            {
                _soakLog = Path.Combine(dataRoot, "soak.csv");
                File.WriteAllText(_soakLog, "round,score,mono_used_mb,total_allocated_mb,gameobjects,seconds_since_start\n");
            }
        }

        public string ShotsDir { get; }
        public int SoakRounds { get; }
        public int RoundsDone { get; private set; }
        public bool IsSoak => SoakRounds > 0;
        public bool IsOffscreen => ShotsDir != null || _framesDir != null;
        public float BotSkill { get; } = 0.8f;
        public float AttractWait => IsSoak ? 0.5f : _framesDir != null ? 8f : 4.5f;
        public float ResultsWait => IsSoak ? 0.3f : _framesDir != null ? 9f : 4f;
        public float InitialsWait => IsSoak ? 0.3f : 3f;
        public float BoardWait => IsSoak ? 0.3f : 3f;
        public string Initials => "REX";

        public static AutoPilot FromCommandLine(string dataRoot)
        {
            string shots = Arg("-glanceline-shots");
            string soak = Arg("-glanceline-soak");
            int rounds = 0;
            if (soak != null)
            {
                int.TryParse(soak, NumberStyles.Integer, CultureInfo.InvariantCulture, out rounds);
            }

            string frames = Arg("-glanceline-video");
            return shots == null && frames == null && rounds <= 0 ? null : new AutoPilot(shots, rounds, dataRoot, frames);
        }

        public static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : "";
                }
            }

            return null;
        }

        public static bool HasFlag(string name) => Arg(name) != null;

        /// <summary>Renders the game into a 1920x1080 texture instead of the window.</summary>
        public void UseOffscreen(Camera cam, params Canvas[] canvases)
        {
            _cam = cam;
            if (_framesDir != null)
            {
                // Fixed time step: every rendered frame is exactly one video frame, however slow the machine is.
                Time.captureFramerate = VideoFps;
                _audio = File.Create(Path.Combine(_framesDir, "audio.f32"));
                AudioRenderer.Start();
            }

            _target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { name = "AutoPilotTarget" };
            _target.Create();
            cam.targetTexture = _target;
            float plane = 5f;
            foreach (var c in canvases)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = plane;
                // Camera-space canvases sort together with sprites; keep the UI above the arena as in overlay mode.
                c.sortingOrder += 1000;
                plane -= 0.5f;
            }
        }

        public void Tick(GameFlow.State state, float stateTime)
        {
            if (_audio != null)
            {
                CaptureVideoFrame();
            }

            if (ShotsDir == null)
            {
                return;
            }

            foreach (var s in _shots)
            {
                if (s.state == state && stateTime >= s.at && _taken.Add(s.name))
                {
                    Capture(Path.Combine(ShotsDir, s.name + ".png"));
                }
            }
        }

        private void CaptureVideoFrame()
        {
            int samples = AudioRenderer.GetSampleCountForCaptureFrame() * (AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2);
            using (var buffer = new NativeArray<float>(samples, Allocator.Temp))
            {
                if (AudioRenderer.Render(buffer))
                {
                    _audio.Write(MemoryMarshal.AsBytes(buffer.AsReadOnlySpan()));
                }
            }

            Capture(Path.Combine(_framesDir, _frame.ToString("00000", CultureInfo.InvariantCulture) + ".jpg"));
            _frame++;
        }

        private void Capture(string path)
        {
            if (_target == null)
            {
                ScreenCapture.CaptureScreenshot(path);
                return;
            }

            Canvas.ForceUpdateCanvases();
            _cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = _target;
            if (_readback == null)
            {
                _readback = new Texture2D(_target.width, _target.height, TextureFormat.RGB24, false);
            }

            _readback.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
            _readback.Apply(false);
            RenderTexture.active = previous;
            File.WriteAllBytes(path, path.EndsWith(".jpg", StringComparison.Ordinal) ? _readback.EncodeToJPG(93) : _readback.EncodeToPNG());
        }

        /// <summary>Called when a round has gone all the way back to the attract screen. True = quit now.</summary>
        public bool OnRoundComplete(int score)
        {
            RoundsDone++;
            if (IsSoak)
            {
                GC.Collect();
                long mono = Profiler.GetMonoUsedSizeLong();
                int objects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None).Length;
                File.AppendAllText(_soakLog, string.Format(CultureInfo.InvariantCulture, "{0},{1},{2:0.00},{3:0.00},{4},{5:0}\n",
                    RoundsDone, score, mono / 1048576.0, Profiler.GetTotalAllocatedMemoryLong() / 1048576.0, objects,
                    Time.realtimeSinceStartup));
                return RoundsDone >= SoakRounds;
            }

            if (_framesDir != null)
            {
                AudioRenderer.Stop();
                _audio.Dispose();
                _audio = null;
                File.WriteAllText(Path.Combine(_framesDir, "audio.txt"), AudioSettings.outputSampleRate + " " + AudioSettings.speakerMode);
            }

            return ShotsDir != null || _framesDir != null;
        }
    }
}
