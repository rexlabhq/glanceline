using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>Hidden staff menu (Ctrl+Shift+O). Pure view; the actions live in <see cref="GameFlow"/>.</summary>
    public sealed class OperatorPanel
    {
        private readonly RectTransform _root;
        private readonly Text _body;
        private readonly Text _status;
        private float _statusAge = 99f;

        public OperatorPanel(Transform canvas)
        {
            _root = UiKit.Node("Operator", canvas).Stretch();
            var dim = UiKit.Box(_root, "Dim", new Color(0f, 0f, 0f, 0.75f));
            dim.rectTransform.Stretch();
            var panel = UiKit.Panel(_root, "Panel", Palette.Panel, Palette.Gold.WithAlpha(0.6f));
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 820f));
            var title = UiKit.Label(panel.transform, "Title", "OPERATOR PANEL", 48, Palette.Gold);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1100f, 60f));
            _body = UiKit.Label(panel.transform, "Body", "", 28, Palette.Text, TextAnchor.UpperLeft, FontStyle.Normal);
            _body.lineSpacing = 1.3f;
            _body.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -130f), new Vector2(1060f, 560f));
            _status = UiKit.Label(panel.transform, "Status", "", 26, Palette.Good);
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _status.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1100f, 70f));
            _root.gameObject.SetActive(false);
        }

        public bool IsOpen => _root.gameObject.activeSelf;

        public void SetOpen(bool open)
        {
            _root.gameObject.SetActive(open);
            _statusAge = 99f;
        }

        public void SetBody(string text) => _body.text = text;

        public void Status(string text, bool good = true)
        {
            _status.text = text;
            _status.color = good ? Palette.Good : Palette.Bad;
            _statusAge = 0f;
        }

        public void Tick(float dt)
        {
            _statusAge += dt;
            _status.enabled = _statusAge < 6f;
        }
    }
}
