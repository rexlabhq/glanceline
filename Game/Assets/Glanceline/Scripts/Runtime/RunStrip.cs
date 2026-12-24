using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>
    /// The run at a glance: one cell per second (brighter = more time on the core) with a marker above it for
    /// every call made, missed, or lost to tunnel vision. Shapes differ as well as colours.
    /// </summary>
    public sealed class RunStrip
    {
        private const float CellHeight = 24f;
        private const float MarkRowY = -42f;
        private const float CellTopY = -58f;
        private const float SweepSeconds = 1.6f;

        private readonly RectTransform _root;
        private readonly float _width;
        private readonly List<Image> _cells = new List<Image>(96);
        private readonly List<Image> _marks = new List<Image>(64);
        private readonly List<Image> _dividers = new List<Image>(4);
        private readonly List<float> _markTimes = new List<float>(64);
        private float _seconds = 1f;

        public RunStrip(Transform parent, Vector2 topLeft, float width)
        {
            _width = width;
            _root = UiKit.Node("RunStrip", parent);
            _root.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), topLeft, new Vector2(width, 90f));
            var caption = UiKit.Label(_root, "Caption", "YOUR RUN, SECOND BY SECOND", 24, Palette.TextDim, TextAnchor.MiddleLeft);
            caption.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(500f, 28f));

            Legend(width - 640f, RunMarkKind.Hit, "CALL");
            Legend(width - 530f, RunMarkKind.Miss, "MISS");
            Legend(width - 420f, RunMarkKind.TunnelVision, "TUNNEL VISION");
            Legend(width - 200f, RunMarkKind.FalseAlarm, "FALSE ALARM");
        }

        public void Present(RoundStats stats, GameConfig cfg)
        {
            _seconds = Mathf.Max(1f, cfg.roundSeconds);
            int count = Mathf.CeilToInt(_seconds);
            float step = _width / _seconds;
            for (int i = 0; i < Mathf.Max(count, _cells.Count); i++)
            {
                var cell = Get(_cells, i, "Second");
                cell.enabled = i < count;
                if (i >= count)
                {
                    continue;
                }

                float w = Mathf.Min(1f, _seconds - i) * step - 2f;
                cell.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * step, CellTopY), new Vector2(w, CellHeight));
                cell.color = Color.Lerp(Color.white.WithAlpha(0.06f), Palette.Lock.WithAlpha(0.9f), stats.TrackingInSecond(i));
            }

            for (int i = 0; i < Mathf.Max(cfg.phases.Length - 1, _dividers.Count); i++)
            {
                var line = Get(_dividers, i, "Phase");
                line.enabled = i < cfg.phases.Length - 1;
                if (line.enabled)
                {
                    line.color = Palette.Gold.WithAlpha(0.7f);
                    line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(cfg.phases[i + 1].startSeconds * step - 1f, CellTopY + 4f), new Vector2(2f, CellHeight + 8f));
                }
            }

            _markTimes.Clear();
            for (int i = 0; i < Mathf.Max(stats.Marks.Count, _marks.Count); i++)
            {
                var mark = Get(_marks, i, "Mark");
                mark.enabled = false;
                if (i >= stats.Marks.Count)
                {
                    continue;
                }

                var m = stats.Marks[i];
                _markTimes.Add(m.Time);
                Style(mark, m.Kind);
                mark.rectTransform.anchorMin = mark.rectTransform.anchorMax = new Vector2(0f, 1f);
                mark.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                mark.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(m.Time, 0f, _seconds) * step, MarkRowY);
            }
        }

        /// <summary>Markers appear from left to right, like a replay of the run.</summary>
        public void Tick(float age)
        {
            float shownUntil = Mathf.Clamp01(age / SweepSeconds) * _seconds;
            for (int i = 0; i < _markTimes.Count; i++)
            {
                _marks[i].enabled = age > 0f && _markTimes[i] <= shownUntil;
            }
        }

        private Image Get(List<Image> pool, int index, string name)
        {
            while (pool.Count <= index)
            {
                pool.Add(UiKit.Box(_root, name + pool.Count, Color.clear));
            }

            return pool[index];
        }

        private void Legend(float x, RunMarkKind kind, string text)
        {
            var icon = UiKit.Box(_root, "LegendIcon" + kind, Color.white);
            Style(icon, kind);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            icon.rectTransform.anchoredPosition = new Vector2(x, -14f);
            var label = UiKit.Label(_root, "Legend" + kind, text, 20, Palette.TextDim, TextAnchor.MiddleLeft);
            label.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x + 16f, 0f), new Vector2(200f, 28f));
        }

        private static void Style(Image img, RunMarkKind kind)
        {
            img.type = Image.Type.Simple;
            img.preserveAspect = kind != RunMarkKind.Miss;
            img.rectTransform.localRotation = Quaternion.identity;
            switch (kind)
            {
                case RunMarkKind.Hit:
                    img.sprite = ProceduralArt.Disc;
                    img.color = Palette.Good;
                    img.rectTransform.sizeDelta = new Vector2(13f, 13f);
                    break;
                case RunMarkKind.Miss:
                    img.sprite = ProceduralArt.White;
                    img.color = Palette.Threat;
                    img.rectTransform.sizeDelta = new Vector2(14f, 4f);
                    break;
                case RunMarkKind.TunnelVision:
                    img.sprite = ProceduralArt.Spike;
                    img.color = Palette.Bad;
                    img.rectTransform.sizeDelta = new Vector2(24f, 24f);
                    img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                    break;
                default:
                    img.sprite = ProceduralArt.White;
                    img.color = Palette.Gold;
                    img.rectTransform.sizeDelta = new Vector2(11f, 11f);
                    img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
            }
        }
    }
}
