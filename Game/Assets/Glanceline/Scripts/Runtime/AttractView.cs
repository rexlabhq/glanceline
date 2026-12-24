using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>
    /// The idle screen a booth shows between players: a live demo round in the background, the title,
    /// three one-line rules with their icons (no tutorial needed), today's best, and "click to play".
    /// Every so often it swaps to the full top-10 board.
    /// </summary>
    public sealed class AttractView
    {
        private const float TitleSeconds = 20f;
        private const float BoardSeconds = 7f;
        private const float ContentX = -160f;

        private readonly RectTransform _root;
        private readonly RectTransform _titleGroup;
        private readonly RectTransform _boardGroup;
        private readonly Text _cta;
        private readonly Text _event;
        private readonly Text _boardTitle;
        private readonly Text _demoTag;
        private readonly LeaderboardList _top5;
        private readonly LeaderboardList _top10;
        private float _t;
        private bool _showingBoard;

        public AttractView(Transform canvas)
        {
            _root = UiKit.Node("Attract", canvas).Stretch();
            var dim = UiKit.Box(_root, "Dim", new Color(0.01f, 0.02f, 0.06f, 0.35f));
            dim.rectTransform.Stretch();

            _demoTag = UiKit.Label(_root, "Demo", "DEMO", 22, Palette.TextDim, TextAnchor.UpperLeft);
            _demoTag.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(200f, 30f));
            _event = UiKit.Label(_root, "Event", "", 26, Palette.Lock, TextAnchor.UpperRight);
            _event.rectTransform.Place(new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(900f, 30f));
            var credit = UiKit.Label(_root, "Credit", "A REX LAB GAME", 20, Palette.TextDim, TextAnchor.LowerLeft, FontStyle.Normal);
            credit.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 26f), new Vector2(600f, 30f));

            _titleGroup = UiKit.Node("TitleGroup", _root).Stretch();
            // The centre of the screen stays clear so the live demo round is visible behind the text.
            var title = UiKit.Label(_titleGroup, "Title", "GLANCELINE", 130, Palette.Text).Shadowed(5f);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ContentX, 395f), new Vector2(1300f, 150f));
            var sub = UiKit.Label(_titleGroup, "Subtitle", "THE 90-SECOND MAP AWARENESS TEST", 34, Palette.Lock).Shadowed();
            sub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ContentX, 305f), new Vector2(1300f, 50f));

            Rule(_titleGroup, 0, ProceduralArt.ThinRing, Palette.Lock, 0f, "AIM", "KEEP YOUR RING\nON THE CORE");
            Rule(_titleGroup, 1, ProceduralArt.Spike, Palette.Threat, 180f, "CALL", "RED SPIKE? PRESS ITS SIDE\nW A S D  OR  ARROWS");
            Rule(_titleGroup, 2, ProceduralArt.AllyIcon, Palette.Ally, 0f, "HOLD", "ROUND ALLY?\nDON'T PRESS");

            _cta = UiKit.Label(_titleGroup, "Cta", "CLICK TO PLAY", 56, Palette.Gold).Shadowed(4f);
            _cta.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ContentX, -488f), new Vector2(1200f, 80f));

            var side = UiKit.Panel(_titleGroup, "TodayPanel", Palette.Panel, Palette.PanelEdge);
            side.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 40f), new Vector2(420f, 470f));
            var sideTitle = UiKit.Label(side.transform, "TodayTitle", "TODAY'S BEST", 30, Palette.Lock);
            sideTitle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(380f, 40f));
            _top5 = new LeaderboardList(side.transform, 5, 380f, 70f, 32, false);
            _top5.Root.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), _top5.Root.sizeDelta);

            _boardGroup = UiKit.Node("BoardGroup", _root).Stretch();
            var panel = UiKit.Panel(_boardGroup, "BoardPanel", Palette.Panel, Palette.PanelEdge);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 900f));
            _boardTitle = UiKit.Label(panel.transform, "BoardTitle", "TODAY'S TOP 10", 56, Palette.Gold).Shadowed();
            _boardTitle.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 70f));
            _top10 = new LeaderboardList(panel.transform, 10, 1000f, 68f, 40, true);
            _top10.Root.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), _top10.Root.sizeDelta);
            var boardCta = UiKit.Label(panel.transform, "BoardCta", "CLICK TO PLAY", 36, Palette.Gold);
            boardCta.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(900f, 50f));
            _boardGroup.gameObject.SetActive(false);
        }

        public void Show(bool on, string eventName)
        {
            _root.gameObject.SetActive(on);
            _event.text = string.IsNullOrEmpty(eventName) ? "" : "LIVE AT " + eventName.ToUpperInvariant();
            if (on)
            {
                _t = 0f;
                _demoTag.enabled = true;
                SetBoard(false);
            }
        }

        /// <summary>Shows the full board right away (used after a player saves a score).</summary>
        public void ShowBoardNow(List<LeaderboardEntry> top10, LeaderboardEntry highlight, string title)
        {
            _root.gameObject.SetActive(true);
            _demoTag.enabled = false;
            _boardTitle.text = title;
            _top10.Show(top10, highlight);
            SetBoard(true);
            _t = TitleSeconds;
        }

        public void Refresh(List<LeaderboardEntry> top5, List<LeaderboardEntry> top10)
        {
            _top5.Show(top5);
            if (!_showingBoard)
            {
                _boardTitle.text = "TODAY'S TOP 10";
                _top10.Show(top10);
            }
        }

        public void Tick(float dt)
        {
            _t += dt;
            float cycle = TitleSeconds + BoardSeconds;
            if (_t >= cycle)
            {
                _t -= cycle;
            }

            SetBoard(_t >= TitleSeconds);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            _cta.color = Palette.Gold.WithAlpha(0.55f + 0.45f * pulse);
            _cta.rectTransform.localScale = Vector3.one * (1f + 0.03f * pulse);
        }

        private void SetBoard(bool board)
        {
            _showingBoard = board;
            _titleGroup.gameObject.SetActive(!board);
            _boardGroup.gameObject.SetActive(board);
        }

        private static void Rule(Transform parent, int index, Sprite icon, Color color, float iconAngle, string head, string body)
        {
            var card = UiKit.Panel(parent, "Rule" + index, Palette.Panel, color.WithAlpha(0.45f));
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(ContentX + (index - 1) * 410f, -330f),
                new Vector2(380f, 214f));
            var img = UiKit.Box(card.transform, "Icon", color);
            img.sprite = icon;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(52f, 52f));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, iconAngle);
            var h = UiKit.Label(card.transform, "Head", head, 34, color);
            h.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(360f, 44f));
            var b = UiKit.Label(card.transform, "Body", body, 23, Palette.Text);
            b.lineSpacing = 1.1f;
            b.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(370f, 70f));
        }
    }
}
