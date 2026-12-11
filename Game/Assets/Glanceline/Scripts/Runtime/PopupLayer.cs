using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Glanceline
{
    /// <summary>Floating score and callout text, pooled, positioned from world space.</summary>
    public sealed class PopupLayer : MonoBehaviour
    {
        private sealed class Popup
        {
            public Text Text;
            public float Age;
            public float Life;
            public Vector2 Start;
            public float Rise;
            public float Scale;
        }

        private readonly List<Popup> _live = new List<Popup>();
        private readonly Stack<Popup> _free = new Stack<Popup>();
        private RectTransform _root;
        private Camera _cam;

        public void Init(Camera cam, Transform canvas)
        {
            _cam = cam;
            _root = UiKit.Node("Popups", canvas).Stretch();
        }

        public void Spawn(Vector3 world, string text, Color color, int size, float life = 0.9f, float rise = 60f,
            float scale = 1f)
        {
            Vector2 screen = _cam.WorldToScreenPoint(world);
            var canvas = _root.GetComponentInParent<Canvas>();
            var uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, uiCam, out var local);
            SpawnLocal(local, text, color, size, life, rise, scale);
        }

        /// <summary>Spawns at a point relative to the screen centre (canvas units).</summary>
        public void SpawnLocal(Vector2 local, string text, Color color, int size, float life = 0.9f, float rise = 60f,
            float scale = 1f)
        {
            var p = _free.Count > 0 ? _free.Pop() : Create();
            p.Text.gameObject.SetActive(true);
            p.Text.text = text;
            p.Text.color = color;
            p.Text.fontSize = size;
            p.Age = 0f;
            p.Life = life;
            p.Start = local;
            p.Rise = rise;
            p.Scale = scale;
            p.Text.rectTransform.anchoredPosition = local;
            _live.Add(p);
        }

        public void Clear()
        {
            foreach (var p in _live)
            {
                p.Text.gameObject.SetActive(false);
                _free.Push(p);
            }

            _live.Clear();
        }

        private Popup Create()
        {
            var t = UiKit.Label(_root, "Popup", "", 32, Color.white).Shadowed(3f);
            t.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            return new Popup { Text = t };
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Age += dt;
                float k = p.Age / p.Life;
                if (k >= 1f)
                {
                    p.Text.gameObject.SetActive(false);
                    _live.RemoveAt(i);
                    _free.Push(p);
                    continue;
                }

                float ease = 1f - (1f - k) * (1f - k);
                p.Text.rectTransform.anchoredPosition = p.Start + new Vector2(0f, p.Rise * ease);
                float pop = k < 0.12f ? Mathf.Lerp(1.5f, 1f, k / 0.12f) : 1f;
                p.Text.rectTransform.localScale = Vector3.one * (pop * p.Scale);
                var c = p.Text.color;
                c.a = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                p.Text.color = c;
            }
        }
    }
}
