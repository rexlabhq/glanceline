using Glanceline.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>
    /// Arcade initials entry. Type letters directly, or use the mouse wheel / up-down arrows to cycle;
    /// left-right moves between slots; Enter or a click saves. No free text, so no moderation needed.
    /// </summary>
    public sealed class InitialsView
    {
        private readonly RectTransform _root;
        private readonly Text _headline;
        private readonly Text[] _letters = new Text[InitialsFilter.Length];
        private readonly Image[] _boxes = new Image[InitialsFilter.Length];
        private readonly Image _up;
        private readonly Image _down;
        private readonly Text _error;
        private readonly Text _help;
        private readonly Image _timer;
        private readonly char[] _value = new char[InitialsFilter.Length];
        private int _slot;
        private float _errorAge = 99f;

        public InitialsView(Transform canvas)
        {
            _root = UiKit.Node("Initials", canvas).Stretch();
            var dim = UiKit.Box(_root, "Dim", new Color(0.01f, 0.02f, 0.06f, 0.6f));
            dim.rectTransform.Stretch();
            var panel = UiKit.Panel(_root, "Panel", Palette.Panel, Palette.PanelEdge);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 660f));
            var p = panel.transform;

            _headline = UiKit.Label(p, "Headline", "", 40, Palette.Gold);
            _headline.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 50f));
            var ask = UiKit.Label(p, "Ask", "ENTER YOUR INITIALS", 54, Palette.Text).Shadowed();
            ask.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(900f, 70f));

            for (int i = 0; i < InitialsFilter.Length; i++)
            {
                var box = UiKit.Panel(p, "Slot" + i, new Color(0.05f, 0.1f, 0.22f, 1f), Palette.PanelEdge);
                box.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 190f, -20f), new Vector2(160f, 190f));
                _boxes[i] = box;
                _letters[i] = UiKit.Label(box.transform, "Letter", "A", 130, Palette.Text).Shadowed(3f);
                _letters[i].rectTransform.Stretch();
            }

            _up = Arrow(p, 0f);
            _down = Arrow(p, 180f);

            _help = UiKit.Label(p, "Help", "TYPE A LETTER  \u00B7  SCROLL OR UP/DOWN TO CHANGE  \u00B7  LEFT/RIGHT TO MOVE  \u00B7  ENTER OR CLICK TO SAVE",
                21, Palette.TextDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            _help.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1040f, 30f));
            _error = UiKit.Label(p, "Error", "PLEASE PICK DIFFERENT INITIALS", 30, Palette.Bad);
            _error.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1040f, 40f));
            _error.enabled = false;

            var track = UiKit.Box(p, "TimerTrack", Color.white.WithAlpha(0.08f), true);
            track.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(700f, 10f));
            _timer = UiKit.Box(track.transform, "Timer", Palette.Lock.WithAlpha(0.7f), true);
            _timer.rectTransform.anchorMin = Vector2.zero;
            _timer.rectTransform.anchorMax = new Vector2(1f, 1f);
            _timer.rectTransform.offsetMin = Vector2.zero;
            _timer.rectTransform.offsetMax = Vector2.zero;
            Show(false);
        }

        public string Value => new string(_value);

        public void Show(bool on) => _root.gameObject.SetActive(on);

        public void Present(int score, int rankToday, string start)
        {
            Show(true);
            string s = InitialsFilter.Normalize(start);
            for (int i = 0; i < _value.Length; i++)
            {
                _value[i] = s[i];
            }

            _slot = 0;
            _errorAge = 99f;
            _headline.text = UiKit.Thousands(score) + "  \u00B7  #" + rankToday + " TODAY";
            Redraw();
        }

        /// <summary>Applies this frame's keyboard and mouse input. Returns true when the player confirms.</summary>
        public bool HandleInput()
        {
            bool changed = false;
            foreach (char ch in Input.inputString)
            {
                char up = char.ToUpperInvariant(ch);
                if (up >= 'A' && up <= 'Z')
                {
                    _value[_slot] = up;
                    _slot = Mathf.Min(_slot + 1, _value.Length - 1);
                    changed = true;
                }
                else if (ch == '\b')
                {
                    _slot = Mathf.Max(0, _slot - 1);
                    changed = true;
                }
            }

            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0.01f || Input.GetKeyDown(KeyCode.UpArrow))
            {
                _value[_slot] = InitialsFilter.Step(_value[_slot], 1);
                changed = true;
            }
            else if (wheel < -0.01f || Input.GetKeyDown(KeyCode.DownArrow))
            {
                _value[_slot] = InitialsFilter.Step(_value[_slot], -1);
                changed = true;
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                _slot = Mathf.Max(0, _slot - 1);
                changed = true;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.Tab))
            {
                _slot = Mathf.Min(_value.Length - 1, _slot + 1);
                changed = true;
            }

            if (changed)
            {
                Redraw();
            }

            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0);
        }

        /// <summary>Sets letters programmatically (autopilot and tests).</summary>
        public void SetValue(string initials)
        {
            string s = InitialsFilter.Normalize(initials);
            for (int i = 0; i < _value.Length; i++)
            {
                _value[i] = s[i];
            }

            Redraw();
        }

        public void Reject()
        {
            _errorAge = 0f;
            for (int i = 0; i < _value.Length; i++)
            {
                _value[i] = 'A';
            }

            _slot = 0;
            Redraw();
        }

        public void Tick(float dt, float timeLeft01)
        {
            _errorAge += dt;
            _error.enabled = _errorAge < 2f;
            _help.enabled = !_error.enabled;
            _timer.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(timeLeft01), 1f);
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 4f;
            float x = (_slot - 1) * 190f;
            _up.rectTransform.anchoredPosition = new Vector2(x, 110f + bob);
            _down.rectTransform.anchoredPosition = new Vector2(x, -150f - bob);
        }

        private void Redraw()
        {
            for (int i = 0; i < _value.Length; i++)
            {
                _letters[i].text = _value[i].ToString();
                bool sel = i == _slot;
                _boxes[i].color = sel ? Palette.Lock : Palette.PanelEdge;
                _letters[i].color = sel ? Palette.CoreLocked : Palette.TextDim;
            }
        }

        private static Image Arrow(Transform parent, float angle)
        {
            var img = UiKit.Box(parent, "Arrow", Palette.Lock);
            img.sprite = ProceduralArt.Spike;
            img.preserveAspect = true;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
            return img;
        }
    }
}
