using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>
    /// Spectator board for a second monitor (or a second window in board-only mode): today's top 10,
    /// the live score of the current player, and the score to beat. Works fully offline.
    /// </summary>
    public sealed class SecondScreen
    {
        private readonly LeaderboardList _list;
        private readonly Text _event;
        private readonly Text _nowLabel;
        private readonly Text _nowScore;
        private readonly Text _nowTime;
        private readonly Text _toBeat;
        private readonly Text _plays;

        /// <summary>Creates the board on a display. Returns null if that display does not exist.</summary>
        public static SecondScreen Create(int display)
        {
            if (display > 0)
            {
                if (Display.displays.Length <= display)
                {
                    return null;
                }

                Display.displays[display].Activate();
                var camGo = new GameObject("SecondDisplayCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.targetDisplay = display;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.SkyBottom;
                cam.cullingMask = 0;
                cam.orthographic = true;
            }

            return new SecondScreen(display);
        }

        /// <summary>Today's best score, or the configured benchmark until someone has played.</summary>
        public static string ScoreToBeat(List<LeaderboardEntry> top, GameConfig cfg)
        {
            if (top.Count > 0)
            {
                return "TODAY'S BEST: " + top[0].initials + " " + UiKit.Thousands(top[0].score);
            }

            return cfg.benchmarkScore > 0 ? "TO BEAT: " + cfg.benchmarkLabel + " " + UiKit.Thousands(cfg.benchmarkScore) : "";
        }

        private SecondScreen(int display)
        {
            var canvas = UiKit.Canvas("SecondScreen", 50, display);
            var root = UiKit.Node("Root", canvas.transform).Stretch();
            if (display == 0)
            {
                var bg = UiKit.Box(root, "Bg", Palette.SkyBottom);
                bg.rectTransform.Stretch();
            }

            var title = UiKit.Label(root, "Title", "GLANCELINE", 96, Palette.Text).Shadowed(4f);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1600f, 110f));
            _event = UiKit.Label(root, "Event", "", 30, Palette.Lock);
            _event.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1600f, 40f));

            var panel = UiKit.Panel(root, "BoardPanel", Palette.Panel, Palette.PanelEdge);
            panel.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(80f, -60f), new Vector2(1060f, 820f));
            var boardTitle = UiKit.Label(panel.transform, "BoardTitle", "TODAY'S TOP 10", 48, Palette.Gold);
            boardTitle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1000f, 60f));
            _list = new LeaderboardList(panel.transform, 10, 980f, 66f, 40, true);
            _list.Root.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), _list.Root.sizeDelta);

            var now = UiKit.Panel(root, "NowPanel", Palette.Panel, Palette.PanelEdge);
            now.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-80f, 120f), new Vector2(640f, 460f));
            _nowLabel = UiKit.Label(now.transform, "NowLabel", "NOW PLAYING", 40, Palette.Lock);
            _nowLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(600f, 50f));
            _nowScore = UiKit.Label(now.transform, "NowScore", "", 110, Palette.Text).Shadowed(4f);
            _nowScore.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(620f, 130f));
            _nowTime = UiKit.Label(now.transform, "NowTime", "", 40, Palette.TextDim);
            _nowTime.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(600f, 50f));

            _toBeat = UiKit.Label(root, "ToBeat", "", 34, Palette.Gold);
            _toBeat.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-80f, -170f), new Vector2(640f, 50f));
            _plays = UiKit.Label(root, "Plays", "", 28, Palette.TextDim);
            _plays.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-80f, -230f), new Vector2(640f, 40f));
        }

        public void Refresh(List<LeaderboardEntry> top10, LeaderboardEntry highlight, bool playing, int score,
            float remaining, string eventName, string toBeat, int playsToday)
        {
            _list.Show(top10, highlight);
            _event.text = string.IsNullOrEmpty(eventName) ? "THE 90-SECOND MAP AWARENESS TEST" : "LIVE AT " + eventName.ToUpperInvariant();
            _nowLabel.text = playing ? "NOW PLAYING" : "NEXT PLAYER";
            _nowScore.text = playing ? UiKit.Thousands(score) : "YOU?";
            _nowScore.color = playing ? Palette.Text : Palette.Gold;
            int secs = Mathf.CeilToInt(remaining);
            _nowTime.text = playing ? (secs / 60) + ":" + (secs % 60).ToString("00") + " LEFT" : "STEP UP AND CLICK TO PLAY";
            _toBeat.text = toBeat;
            _plays.text = playsToday > 0 ? playsToday + " RUNS TODAY" : "";
        }
    }
}
