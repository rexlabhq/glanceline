using System;
using System.IO;
using UnityEngine;

namespace Glanceline
{
    /// <summary>Tiny file the game writes so a board-only window (another process) can show the live score.</summary>
    [Serializable]
    public sealed class LiveState
    {
        public bool playing;
        public int score;
        public float remaining;
        public long updatedUnix;

        public const string FileName = "live.json";

        public static LiveState Read(string root)
        {
            try
            {
                string path = Path.Combine(root, FileName);
                return File.Exists(path) ? JsonUtility.FromJson<LiveState>(File.ReadAllText(path)) : null;
            }
            catch (Exception)
            {
                // The writer may be mid-write; the next poll will succeed.
                return null;
            }
        }
    }

    public sealed class LiveStateWriter
    {
        private readonly string _path;
        private readonly LiveState _state = new LiveState();
        private float _lastWrite = -10f;
        private int _lastScore = -1;
        private int _lastSecond = -1;
        private bool _lastPlaying;

        public LiveStateWriter(string root)
        {
            _path = Path.Combine(root, LiveState.FileName);
        }

        /// <summary>Writes at most twice a second and only when something visible changed.</summary>
        public void Update(bool playing, int score, float remaining)
        {
            int second = Mathf.CeilToInt(remaining);
            bool changed = playing != _lastPlaying || score != _lastScore || second != _lastSecond;
            if (!changed || Time.unscaledTime - _lastWrite < 0.5f)
            {
                return;
            }

            _lastWrite = Time.unscaledTime;
            _lastPlaying = playing;
            _lastScore = score;
            _lastSecond = second;
            _state.playing = playing;
            _state.score = score;
            _state.remaining = remaining;
            _state.updatedUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            try
            {
                File.WriteAllText(_path, JsonUtility.ToJson(_state));
            }
            catch (Exception)
            {
                // Non-critical: the board window just shows stale data.
            }
        }
    }
}
