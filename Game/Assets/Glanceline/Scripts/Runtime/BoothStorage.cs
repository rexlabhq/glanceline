using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Glanceline.Core;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// Offline persistence for the booth: leaderboard JSON and a CSV line per run, in one folder.
    /// Writes go to a temp file first and then replace the real file, so a power cut mid-write
    /// cannot leave a half-written leaderboard. A corrupt file is set aside, never deleted.
    /// </summary>
    public sealed class BoothStorage
    {
        public BoothStorage(string root)
        {
            Root = root;
            Directory.CreateDirectory(Root);
        }

        public string Root { get; }
        public string LeaderboardPath => Path.Combine(Root, "leaderboard.json");
        public string RunLogPath => Path.Combine(Root, "runs.csv");
        public string ExportRoot => Path.Combine(Root, "exports");

        public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public LeaderboardData LoadLeaderboard()
        {
            try
            {
                if (!File.Exists(LeaderboardPath))
                {
                    return new LeaderboardData();
                }

                var data = JsonUtility.FromJson<LeaderboardData>(File.ReadAllText(LeaderboardPath));
                return data ?? new LeaderboardData();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Leaderboard unreadable, starting fresh: " + ex.Message);
                SetAside(LeaderboardPath);
                return new LeaderboardData();
            }
        }

        public void SaveLeaderboard(LeaderboardData data)
        {
            WriteAtomic(LeaderboardPath, JsonUtility.ToJson(data, true));
        }

        public void AppendRun(BoothRun run)
        {
            try
            {
                bool fresh = !File.Exists(RunLogPath);
                using (var w = new StreamWriter(RunLogPath, true))
                {
                    w.NewLine = "\n";
                    if (fresh)
                    {
                        w.WriteLine(BoothLog.Header);
                    }

                    w.WriteLine(BoothLog.ToCsvRow(run));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Could not append run log: " + ex.Message);
            }
        }

        public List<BoothRun> ReadRuns()
        {
            try
            {
                return File.Exists(RunLogPath) ? BoothLog.Parse(File.ReadAllLines(RunLogPath)) : new List<BoothRun>();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Could not read run log: " + ex.Message);
                return new List<BoothRun>();
            }
        }

        /// <summary>Copies the run log and writes a summary into a time-stamped export folder.</summary>
        public string Export(LeaderboardData board)
        {
            string dir = Path.Combine(ExportRoot, DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            if (File.Exists(RunLogPath))
            {
                File.Copy(RunLogPath, Path.Combine(dir, "runs.csv"), true);
            }

            File.WriteAllText(Path.Combine(dir, "summary.csv"), BoothLog.Summary(ReadRuns()));
            File.WriteAllText(Path.Combine(dir, "leaderboard.json"), JsonUtility.ToJson(board, true));
            return dir;
        }

        private static void WriteAtomic(string path, string text)
        {
            string tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, text);
                if (File.Exists(path))
                {
                    File.Replace(tmp, path, null);
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Atomic replace failed (" + ex.Message + "), writing directly.");
                try
                {
                    File.WriteAllText(path, text);
                }
                catch (Exception inner)
                {
                    Debug.LogError("Could not save " + path + ": " + inner.Message);
                }
            }
        }

        private static void SetAside(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Move(path, path + ".bad-" + DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Could not move corrupt file aside: " + ex.Message);
            }
        }
    }

    public static class ConfigLoader
    {
        public const string FileName = "glanceline.json";

        /// <summary>Defaults, overwritten by StreamingAssets/glanceline.json when it exists and parses.</summary>
        public static GameConfig Load()
        {
            var cfg = GameConfig.CreateDefault();
#if !UNITY_WEBGL || UNITY_EDITOR
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, FileName);
                if (File.Exists(path))
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(path), cfg);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Config unreadable, using defaults: " + ex.Message);
                cfg = GameConfig.CreateDefault();
            }
#endif
            return cfg.Sanitize();
        }
    }
}
