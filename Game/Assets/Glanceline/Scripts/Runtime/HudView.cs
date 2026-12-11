using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>In-round overlay: score, multiplier, clock, phase, progress, key hints, countdown, banners.</summary>
    public sealed class HudView
    {
        private readonly RectTransform _root;
        private readonly Text _score;
        private readonly Text _multiplier;
        private readonly Text _clock;
        private readonly Text _phase;
        private readonly Image _progressFill;
        private readonly RectTransform _progressRoot;
        private readonly Text _countdown;
        private readonly Text _countdownHint;
        private readonly Text _banner;
        private readonly Text _benchmark;
        private readonly Text[] _keyHints = new Text[DirectionUtil.Count];
        private float _bannerAge = 99f;
        private int _shownScore = -1;

        public HudView(Transform canvas)
        {
            _root = UiKit.Node("Hud", canvas).Stretch();

            var scoreCaption = UiKit.Label(_root, "ScoreCaption", "SCORE", 22, Palette.TextDim, TextAnchor.UpperLeft);
            scoreCaption.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -36f), new Vector2(300f, 30f));
            _score = UiKit.Label(_root, "Score", "0", 64, Palette.Text, TextAnchor.UpperLeft).Shadowed();
            _score.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -62f), new Vector2(500f, 70f));
            _multiplier = UiKit.Label(_root, "Multiplier", "x1.00", 30, Palette.Gold, TextAnchor.UpperLeft).Shadowed();
            _multiplier.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -136f), new Vector2(400f, 40f));

            var clockCaption = UiKit.Label(_root, "ClockCaption", "TIME", 22, Palette.TextDim, TextAnchor.UpperRight);
            clockCaption.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -36f), new Vector2(300f, 30f));
            _clock = UiKit.Label(_root, "Clock", "1:15", 64, Palette.Text, TextAnchor.UpperRight).Shadowed();
            _clock.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-46f, -62f), new Vector2(400f, 70f));
            _phase = UiKit.Label(_root, "Phase", "WARMUP", 26, Palette.Lock, TextAnchor.UpperRight).Shadowed();
            _phase.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -136f), new Vector2(400f, 40f));

            _progressRoot = UiKit.Node("Progress", _root);
            _progressRoot.anchorMin = new Vector2(0f, 1f);
            _progressRoot.anchorMax = new Vector2(1f, 1f);
            _progressRoot.pivot = new Vector2(0.5f, 1f);
            _progressRoot.sizeDelta = new Vector2(0f, 6f);
            _progressRoot.anchoredPosition = Vector2.zero;
            var track = UiKit.Box(_progressRoot, "Track", Color.white.WithAlpha(0.08f));
            track.rectTransform.Stretch();
            _progressFill = UiKit.Box(_progressRoot, "Fill", Palette.Lock.WithAlpha(0.8f));
            _progressFill.rectTransform.anchorMin = Vector2.zero;
            _progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            _progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _progressFill.rectTransform.offsetMin = Vector2.zero;
            _progressFill.rectTransform.offsetMax = Vector2.zero;

            _benchmark = UiKit.Label(_root, "Benchmark", "", 22, Palette.TextDim, TextAnchor.UpperLeft);
            _benchmark.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -180f), new Vector2(500f, 30f));

            string[] keys = { "W  \u00B7  UP", "D  \u00B7  RIGHT", "S  \u00B7  DOWN", "A  \u00B7  LEFT" };
            var anchors = new[] { new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 0.5f) };
            var offsets = new[] { new Vector2(0f, -24f), new Vector2(-28f, -60f), new Vector2(0f, 24f), new Vector2(28f, -60f) };
            var aligns = new[] { TextAnchor.UpperCenter, TextAnchor.MiddleRight, TextAnchor.LowerCenter, TextAnchor.MiddleLeft };
            for (int i = 0; i < 4; i++)
            {
                _keyHints[i] = UiKit.Label(_root, "Key" + i, keys[i], 24, Palette.TextDim, aligns[i]);
                _keyHints[i].rectTransform.Place(anchors[i], anchors[i], offsets[i], new Vector2(220f, 40f));
            }

            _countdown = UiKit.Label(_root, "Countdown", "", 200, Palette.Text).Shadowed(4f);
            _countdown.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(800f, 240f));
            _countdownHint = UiKit.Label(_root, "CountdownHint", "PUT YOUR RING ON THE CORE", 34, Palette.Lock).Shadowed();
            _countdownHint.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1400f, 60f));

            _banner = UiKit.Label(_root, "Banner", "", 110, Palette.Gold).Shadowed(4f);
            _banner.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1600f, 160f));
            _banner.enabled = false;
            Show(false);
        }

        public void Show(bool on)
        {
            _root.gameObject.SetActive(on);
            if (!on)
            {
                _countdown.text = "";
                _countdownHint.enabled = false;
                _banner.enabled = false;
                _bannerAge = 99f;
            }
        }

        public void SetCountdown(string text, bool hint)
        {
            _countdown.text = text;
            _countdownHint.enabled = hint;
        }

        public void Banner(string text, Color color)
        {
            _banner.text = text;
            _banner.color = color;
            _banner.enabled = true;
            _bannerAge = 0f;
        }

        public void Refresh(RoundSimulation sim, GameConfig cfg)
        {
            if (sim.Score != _shownScore)
            {
                _shownScore = sim.Score;
                _score.text = UiKit.Thousands(sim.Score);
            }

            _multiplier.text = "x" + sim.Multiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                               (sim.ComboSteps > 0 ? "   COMBO " + sim.ComboSteps : "");
            int secs = Mathf.CeilToInt(sim.Remaining);
            _clock.text = (secs / 60) + ":" + (secs % 60).ToString("00");
            _clock.color = sim.Remaining <= 10f ? Palette.Bad : Palette.Text;
            _phase.text = sim.Phase.name;
            float k = sim.Elapsed / cfg.roundSeconds;
            _progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(k), 1f);

            _benchmark.text = cfg.benchmarkScore > 0
                ? (sim.Score >= cfg.benchmarkScore ? "BEAT " : "TO BEAT: ") + cfg.benchmarkLabel + " " + UiKit.Thousands(cfg.benchmarkScore)
                : "";
            _benchmark.color = sim.Score >= cfg.benchmarkScore ? Palette.Good : Palette.TextDim;

            // Key hints fade out after the warmup phase.
            float hintAlpha = sim.PhaseIndex == 0 ? 0.75f : 0f;
            foreach (var t in _keyHints)
            {
                t.color = Palette.TextDim.WithAlpha(Mathf.MoveTowards(t.color.a, hintAlpha, Time.unscaledDeltaTime));
            }
        }

        public void Tick(float dt)
        {
            if (!_banner.enabled)
            {
                return;
            }

            _bannerAge += dt;
            const float life = 1.4f;
            if (_bannerAge >= life)
            {
                _banner.enabled = false;
                return;
            }

            float scale = _bannerAge < 0.15f ? Mathf.Lerp(1.6f, 1f, _bannerAge / 0.15f) : 1f;
            _banner.rectTransform.localScale = Vector3.one * scale;
            var c = _banner.color;
            c.a = _bannerAge < life - 0.4f ? 1f : (life - _bannerAge) / 0.4f;
            _banner.color = c;
        }
    }
}
