using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>Tiny helpers to build uGUI in code (the whole UI is code-built, no prefabs).</summary>
    public static class UiKit
    {
        private static Font _bold;
        private static Font _regular;
        private static Font _italic;

        /// <summary>
        /// Barlow (SIL Open Font License 1.1, see Resources/Fonts/Barlow-OFL.txt), bundled so text looks the
        /// same on every machine. Each style is its own font file, so no synthetic bold or italic is used.
        /// </summary>
        public static Font FontFor(FontStyle style)
        {
            switch (style)
            {
                case FontStyle.Bold:
                case FontStyle.BoldAndItalic:
                    return _bold != null ? _bold : (_bold = LoadFont("Fonts/Barlow-Bold"));
                case FontStyle.Italic:
                    return _italic != null ? _italic : (_italic = LoadFont("Fonts/Barlow-MediumItalic"));
                default:
                    return _regular != null ? _regular : (_regular = LoadFont("Fonts/Barlow-Medium"));
            }
        }

        private static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f == null)
            {
                Debug.LogWarning("Font missing: " + path + ". Using the engine default.");
                f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            return f;
        }

        public static Canvas Canvas(string name, int sortingOrder, int targetDisplay = 0)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            canvas.targetDisplay = targetDisplay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Fills the parent completely.</summary>
        public static RectTransform Stretch(this RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Anchors at a normalised point of the parent with a fixed size and offset.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
        {
            var rt = Node(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = FontFor(style);
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Text Shadowed(this Text t, float distance = 2f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.6f);
            s.effectDistance = new Vector2(distance, -distance);
            return t;
        }

        public static Image Box(Transform parent, string name, Color color, bool rounded = false)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (rounded)
            {
                img.sprite = ProceduralArt.RoundedPanel;
                img.type = Image.Type.Sliced;
            }
            else
            {
                img.sprite = ProceduralArt.White;
            }

            return img;
        }

        /// <summary>Rounded panel with a thin coloured outline.</summary>
        public static Image Panel(Transform parent, string name, Color fill, Color edge)
        {
            var outer = Box(parent, name, edge, true);
            var inner = Box(outer.transform, "Fill", fill, true);
            inner.rectTransform.Stretch();
            inner.rectTransform.offsetMin = new Vector2(2f, 2f);
            inner.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return outer;
        }

        public static CanvasGroup Group(this Component c)
        {
            var g = c.GetComponent<CanvasGroup>();
            return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
        }

        public static string Thousands(int value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
