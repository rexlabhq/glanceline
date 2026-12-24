using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>The "Awareness Report" card: archetype, score, skill bars, blind-side radar and a coach note.</summary>
    public sealed class ResultsView
    {
        private readonly RectTransform _root;
        private readonly Text _archetype;
        private readonly Text _descriptor;
        private readonly Text _score;
        private readonly Text _rank;
        private readonly Text _stats;
        private readonly Image _aimFill;
        private readonly Image _callFill;
        private readonly Text _aimValue;
        private readonly Text _callValue;
        private readonly Image[] _radarBars = new Image[DirectionUtil.Count];
        private readonly Text[] _radarLabels = new Text[DirectionUtil.Count];
        private readonly Text _blindSide;
        private readonly RunStrip _strip;
        private readonly Text _note;
        private readonly Text _continue;
        private float _age;
        private float _aimTarget;
        private float _callTarget;
        private readonly float[] _radarTarget = new float[DirectionUtil.Count];

        private const float BarWidth = 360f;
        private const float RadarLength = 150f;

        public ResultsView(Transform canvas)
        {
            _root = UiKit.Node("Results", canvas).Stretch();
            var dim = UiKit.Box(_root, "Dim", new Color(0.01f, 0.02f, 0.06f, 0.6f));
            dim.rectTransform.Stretch();
            var panel = UiKit.Panel(_root, "Panel", Palette.Panel, Palette.PanelEdge);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300f, 1000f));
            var p = panel.transform;

            var head = UiKit.Label(p, "Head", "AWARENESS REPORT", 28, Palette.TextDim);
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(1000f, 40f));
            _archetype = UiKit.Label(p, "Archetype", "", 96, Palette.Gold).Shadowed(4f);
            _archetype.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1200f, 110f));
            _descriptor = UiKit.Label(p, "Descriptor", "", 32, Palette.Text, TextAnchor.MiddleCenter, FontStyle.Normal);
            _descriptor.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -195f), new Vector2(1200f, 44f));

            // Left column: score and skill bars.
            _score = UiKit.Label(p, "Score", "0", 80, Palette.Text, TextAnchor.MiddleLeft).Shadowed(3f);
            _score.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -270f), new Vector2(560f, 90f));
            _rank = UiKit.Label(p, "Rank", "", 30, Palette.Gold, TextAnchor.MiddleLeft);
            _rank.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -360f), new Vector2(560f, 40f));

            Bar(p, "AIM ON CORE", -430f, Palette.Lock, out _aimFill, out _aimValue);
            Bar(p, "CALLS MADE", -510f, Palette.Threat, out _callFill, out _callValue);

            _stats = UiKit.Label(p, "Stats", "", 26, Palette.Text, TextAnchor.UpperLeft, FontStyle.Normal);
            _stats.lineSpacing = 1.25f;
            _stats.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -588f), new Vector2(560f, 130f));

            // Right column: radar of the four sides.
            var radar = UiKit.Node("Radar", p);
            radar.Place(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -470f), new Vector2(10f, 10f));
            var ring = UiKit.Box(radar, "Ring", Palette.Grid.WithAlpha(0.35f));
            ring.sprite = ProceduralArt.ThinRing;
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(RadarLength * 2f, RadarLength * 2f));
            var hub = UiKit.Box(radar, "Hub", Palette.Core);
            hub.sprite = ProceduralArt.Disc;
            hub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            for (int i = 0; i < DirectionUtil.Count; i++)
            {
                var d = (Direction)i;
                var o = d.Outward();
                var bar = UiKit.Box(radar, "Side" + i, Palette.Good);
                bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                bar.rectTransform.pivot = new Vector2(0.5f, 0f);
                bar.rectTransform.anchoredPosition = Vector2.zero;
                bar.rectTransform.sizeDelta = new Vector2(34f, 0f);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 90f);
                _radarBars[i] = bar;
                var label = UiKit.Label(radar, "SideLabel" + i, "", 24, Palette.Text);
                label.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(o.x * (RadarLength + 62f), o.y * (RadarLength + 30f)), new Vector2(200f, 60f));
                _radarLabels[i] = label;
            }

            _blindSide = UiKit.Label(p, "BlindSide", "", 30, Palette.Bad);
            _blindSide.rectTransform.Place(new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-330f, -705f), new Vector2(520f, 40f));

            _strip = new RunStrip(p, new Vector2(94f, -742f), 1112f);

            _note = UiKit.Label(p, "Note", "", 30, Palette.Text, TextAnchor.MiddleCenter, FontStyle.Italic);
            _note.horizontalOverflow = HorizontalWrapMode.Wrap;
            _note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(1150f, 80f));
            _continue = UiKit.Label(p, "Continue", "CLICK TO CONTINUE", 26, Palette.Gold);
            _continue.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(800f, 40f));
            Show(false);
        }

        public void Show(bool on) => _root.gameObject.SetActive(on);

        public void Present(AwarenessReport r, RoundStats stats, GameConfig cfg, int rankToday)
        {
            Show(true);
            _age = 0f;
            _archetype.text = r.Archetype.ArchetypeTitle();
            _archetype.color = ArchetypeColor(r.Archetype);
            _descriptor.text = Descriptor(r.Archetype);
            _score.text = UiKit.Thousands(r.Score);
            _rank.text = "#" + rankToday + " TODAY";
            _aimTarget = r.TrackingRatio;
            _callTarget = r.ThreatsResolved == 0 ? 0f : r.CalloutRatio;
            _aimValue.text = Mathf.RoundToInt(r.TrackingRatio * 100f) + "%";
            _callValue.text = r.Hits + " / " + r.ThreatsResolved;
            _stats.text =
                "AVG CALL  <b>" + (r.Hits > 0 ? r.AverageReactionMs + " ms" : "-") + "</b>     BEST  <b>" +
                (r.Hits > 0 ? r.BestReactionMs + " ms" : "-") + "</b>\n" +
                "LOCKED CALLS  <b>" + r.LockedCalls + "</b>     MAX COMBO  <b>" + r.MaxCombo + "</b>\n" +
                "FALSE ALARMS  <b>" + r.FalseAlarms + "</b>     TUNNEL VISION  <b>" + r.TunnelVisionMisses + "</b>";

            for (int i = 0; i < DirectionUtil.Count; i++)
            {
                float ratio = r.SideRatios[i];
                _radarTarget[i] = ratio < 0f ? 0f : ratio;
                bool blind = r.BlindSide.HasValue && (int)r.BlindSide.Value == i;
                _radarBars[i].color = ratio < 0f ? Palette.TextDim.WithAlpha(0.2f) : blind ? Palette.Bad : Palette.Good;
                _radarBars[i].rectTransform.sizeDelta = new Vector2(34f, 0f);
                _radarLabels[i].text = ((Direction)i).SideName() + "\n" + (ratio < 0f ? "-" : Mathf.RoundToInt(ratio * 100f) + "%");
                _radarLabels[i].color = blind ? Palette.Bad : Palette.Text;
            }

            _blindSide.text = r.BlindSide.HasValue ? "BLIND SIDE: " + r.BlindSide.Value.SideName() : "NO CLEAR BLIND SIDE";
            _blindSide.color = r.BlindSide.HasValue ? Palette.Bad : Palette.Good;
            _strip.Present(stats, cfg);
            _note.text = r.CoachNote;
            _aimFill.rectTransform.sizeDelta = new Vector2(0f, _aimFill.rectTransform.sizeDelta.y);
            _callFill.rectTransform.sizeDelta = new Vector2(0f, _callFill.rectTransform.sizeDelta.y);
        }

        public void Tick(float dt, bool canContinue)
        {
            _age += dt;
            float k = Mathf.Clamp01((_age - 0.2f) / 0.8f);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            SetFill(_aimFill, _aimTarget * ease);
            SetFill(_callFill, _callTarget * ease);
            for (int i = 0; i < DirectionUtil.Count; i++)
            {
                _radarBars[i].rectTransform.sizeDelta = new Vector2(34f, RadarLength * _radarTarget[i] * ease);
            }

            _strip.Tick(_age - 0.6f);
            _continue.enabled = canContinue;
            _continue.color = Palette.Gold.WithAlpha(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        public static Color ArchetypeColor(Archetype a)
        {
            switch (a)
            {
                case Archetype.HawkEye: return Palette.Gold;
                case Archetype.LaserFocus: return Palette.Lock;
                case Archetype.Scanner: return Palette.Ally;
                default: return Palette.Text;
            }
        }

        public static string Descriptor(Archetype a)
        {
            switch (a)
            {
                case Archetype.HawkEye: return "Aim steady. Eyes everywhere.";
                case Archetype.LaserFocus: return "Aim first, narrow view.";
                case Archetype.Scanner: return "Eyes first. Aim drifts.";
                default: return "Every pro started here.";
            }
        }

        private static void SetFill(Image fill, float k)
        {
            fill.rectTransform.sizeDelta = new Vector2(BarWidth * Mathf.Clamp01(k), fill.rectTransform.sizeDelta.y);
        }

        private static void Bar(Transform p, string caption, float y, Color color, out Image fill, out Text value)
        {
            var cap = UiKit.Label(p, caption, caption, 24, Palette.TextDim, TextAnchor.MiddleLeft);
            cap.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, y), new Vector2(300f, 30f));
            var track = UiKit.Box(p, caption + "Track", Color.white.WithAlpha(0.08f), true);
            track.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, y - 34f), new Vector2(BarWidth, 22f));
            fill = UiKit.Box(track.transform, "Fill", color, true);
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.rectTransform.sizeDelta = new Vector2(0f, 0f);
            value = UiKit.Label(p, caption + "Value", "", 30, Palette.Text, TextAnchor.MiddleLeft);
            value.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f + BarWidth + 20f, y - 22f), new Vector2(200f, 40f));
        }
    }
}
