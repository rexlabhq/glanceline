using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>A fixed number of score rows; reused on the attract screen, the board and the second monitor.</summary>
    public sealed class LeaderboardList
    {
        private readonly Text[] _rank;
        private readonly Text[] _name;
        private readonly Text[] _score;
        private readonly Text[] _tag;
        private readonly Image[] _bar;
        private readonly Text _empty;

        public LeaderboardList(Transform parent, int rows, float width, float rowHeight, int fontSize, bool showTag)
        {
            Root = UiKit.Node("Leaderboard", parent);
            Root.sizeDelta = new Vector2(width, rows * rowHeight);
            _rank = new Text[rows];
            _name = new Text[rows];
            _score = new Text[rows];
            _tag = new Text[rows];
            _bar = new Image[rows];
            for (int i = 0; i < rows; i++)
            {
                var row = UiKit.Node("Row" + i, Root);
                row.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * rowHeight), new Vector2(width, rowHeight - 6f));
                _bar[i] = UiKit.Box(row, "Bar", Palette.Lock.WithAlpha(0f), true);
                _bar[i].rectTransform.Stretch();
                _rank[i] = UiKit.Label(row, "Rank", "", fontSize, Palette.TextDim, TextAnchor.MiddleLeft);
                _rank[i].rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(80f, rowHeight));
                _name[i] = UiKit.Label(row, "Name", "", fontSize, Palette.Text, TextAnchor.MiddleLeft);
                _name[i].rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100f, 0f), new Vector2(140f, rowHeight));
                _score[i] = UiKit.Label(row, "Score", "", fontSize, Palette.Gold, TextAnchor.MiddleRight);
                float scoreRight = showTag ? -width * 0.36f : -18f;
                _score[i].rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(scoreRight, 0f), new Vector2(220f, rowHeight));
                _tag[i] = UiKit.Label(row, "Tag", "", Mathf.RoundToInt(fontSize * 0.6f), Palette.TextDim, TextAnchor.MiddleRight);
                _tag[i].rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(width * 0.33f, rowHeight));
                _tag[i].enabled = showTag;
            }

            _empty = UiKit.Label(Root, "Empty", "NO SCORES YET.\nBE THE FIRST!", fontSize, Palette.TextDim);
            _empty.horizontalOverflow = HorizontalWrapMode.Wrap;
            _empty.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -rowHeight * 0.5f), new Vector2(width - 20f, rowHeight * 2f));
        }

        public RectTransform Root { get; }

        public void Show(List<LeaderboardEntry> entries, LeaderboardEntry highlight = null)
        {
            int n = entries?.Count ?? 0;
            _empty.enabled = n == 0;
            for (int i = 0; i < _rank.Length; i++)
            {
                bool has = i < n;
                bool open = !has && n > 0;
                _rank[i].text = has || open ? (i + 1) + "." : "";
                _name[i].text = has ? entries[i].initials : open ? "---" : "";
                _score[i].text = has ? UiKit.Thousands(entries[i].score) : "";
                _tag[i].text = has ? entries[i].archetype : "";
                bool hi = has && highlight != null && ReferenceEquals(entries[i], highlight);
                _bar[i].color = hi ? Palette.Lock.WithAlpha(0.28f) : (has && i % 2 == 0 ? Color.white.WithAlpha(0.035f) : Color.clear);
                _name[i].color = hi ? Palette.CoreLocked : has ? Palette.Text : Palette.TextDim.WithAlpha(0.25f);
            }
        }
    }
}
