using System;
using System.Collections.Generic;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// Every sprite and material in the game is generated here at start-up, so the repository
    /// ships no third-party art. Sprites are white; colour comes from the renderer tint.
    /// Each sprite is one world unit wide at scale 1.
    /// </summary>
    public static class ProceduralArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Material _additive;
        private static Material _alpha;

        public static Material Additive => _additive != null ? _additive : (_additive = MakeMaterial("Glanceline/Additive"));
        public static Material Alpha => _alpha != null ? _alpha : (_alpha = MakeMaterial("Glanceline/Alpha"));

        /// <summary>Soft radial glow, bright centre fading to nothing.</summary>
        public static Sprite Glow => Get("glow", () => Radial(128, r =>
        {
            float t = Mathf.Clamp01(1f - r);
            return t * t * t;
        }));

        /// <summary>Solid disc with an anti-aliased edge.</summary>
        public static Sprite Disc => Get("disc", () => Radial(128, r => Edge(0.96f - r, 128)));

        /// <summary>Ring with a medium stroke.</summary>
        public static Sprite Ring => Get("ring", () => Radial(256, r => Band(r, 0.86f, 0.98f, 256)));

        /// <summary>Ring with a thin stroke.</summary>
        public static Sprite ThinRing => Get("thinring", () => Radial(256, r => Band(r, 0.93f, 0.985f, 256)));

        /// <summary>Friendly marker: ring plus centre dot. Round on purpose (shape differs from threats).</summary>
        public static Sprite AllyIcon => Get("ally", () => Radial(128, r =>
            Mathf.Max(Band(r, 0.62f, 0.9f, 128), Edge(0.3f - r, 128))));

        /// <summary>Threat marker: arrowhead pointing up (+y). Rotated so it points at the centre.</summary>
        public static Sprite Spike => Get("spike", () => Polygon(128, new[]
        {
            new Vector2(0.5f, 0.97f), new Vector2(0.93f, 0.08f), new Vector2(0.5f, 0.32f), new Vector2(0.07f, 0.08f)
        }));

        /// <summary>Plain white square for bars and fills.</summary>
        public static Sprite White => Get("white", () =>
        {
            var tex = NewTexture(4, 4);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = new Color32(255, 255, 255, 255);
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        });

        /// <summary>Square that is opaque at the bottom and fades out upward; pivot at the bottom. Used for edge hints.</summary>
        public static Sprite EdgeFade => Get("edgefade", () =>
        {
            const int n = 64;
            var tex = NewTexture(n, n);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                byte a = (byte)(Mathf.Pow(1f - y / (n - 1f), 2.2f) * 255f);
                for (int x = 0; x < n; x++)
                {
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0f), n);
        });

        /// <summary>9-sliced rounded rectangle for UI panels.</summary>
        public static Sprite RoundedPanel => Get("panel", () =>
        {
            const int size = 64;
            const float radius = 18f;
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - (x + 0.5f), 0f, (x + 0.5f) - (size - radius));
                    float dy = Mathf.Max(radius - (y + 0.5f), 0f, (y + 0.5f) - (size - radius));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        });

        /// <summary>Vertical two-colour gradient used as the sky backdrop.</summary>
        public static Sprite SkyGradient(Color top, Color bottom)
        {
            const int n = 128;
            var tex = NewTexture(n, n);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            {
                float t = y / (n - 1f);
                var c = Color.Lerp(bottom, top, t * t * (3f - 2f * t));
                for (int x = 0; x < n; x++)
                {
                    px[y * n + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        }

        public static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color,
            int order, bool additive)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            var mat = additive ? Additive : Alpha;
            if (mat != null)
            {
                sr.sharedMaterial = mat;
            }
            return sr;
        }

        private static Sprite Get(string key, Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null)
            {
                s = make();
                s.name = "gl_" + key;
                Cache[key] = s;
            }

            return s;
        }

        private static Material MakeMaterial(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                Debug.LogWarning("Shader missing: " + shaderName + ". Falling back to Sprites/Default.");
                shader = Shader.Find("Sprites/Default");
            }

            return shader == null ? null : new Material(shader) { name = shaderName };
        }

        private static Texture2D NewTexture(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
        }

        /// <summary>Builds a square sprite from a function of normalised radius (0 centre, 1 edge).</summary>
        private static Sprite Radial(int size, Func<float, float> alphaOfRadius)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float a = Mathf.Clamp01(alphaOfRadius(Mathf.Sqrt(dx * dx + dy * dy)));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>Filled polygon (normalised 0..1 coordinates) with 4x4 supersampling.</summary>
        private static Sprite Polygon(int size, Vector2[] poly)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            const int ss = 4;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < ss; sy++)
                    {
                        for (int sx = 0; sx < ss; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / ss) / size, (y + (sy + 0.5f) / ss) / size);
                            if (Inside(poly, p))
                            {
                                inside++;
                            }
                        }
                    }

                    px[y * size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (ss * ss)));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                {
                    c = !c;
                }
            }

            return c;
        }

        /// <summary>Anti-aliased step: 1 inside (d &gt; 0), 0 outside, about one pixel of blend.</summary>
        private static float Edge(float d, int size) => Mathf.Clamp01(d * size * 0.5f + 0.5f);

        private static float Band(float r, float inner, float outer, int size) =>
            Mathf.Min(Edge(r - inner, size), Edge(outer - r, size));
    }
}
