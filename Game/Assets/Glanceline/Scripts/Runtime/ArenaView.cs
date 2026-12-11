using System.Collections.Generic;
using Glanceline.Core;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// Draws a <see cref="RoundSimulation"/>: sky, radar rings, the core, the reticle, edge signals,
    /// particles. Also turns simulation events into sound, sparks and popup text.
    /// Arena units (half-height = 1) map to world units through the camera's orthographic size.
    /// </summary>
    public sealed class ArenaView : MonoBehaviour
    {
        private sealed class SignalView
        {
            public GameObject Root;
            public SpriteRenderer Glow;
            public SpriteRenderer Icon;
            public SpriteRenderer Closing;
            public int Id;
            public bool Used;
        }

        private sealed class CloudPuff
        {
            public SpriteRenderer Sr;
            public Vector2 Velocity;
        }

        private Camera _cam;
        private SfxSynth _sfx;
        private PopupLayer _popups;
        private CameraShake _shake;
        private ParticleSystem _sparks;

        private Transform _world;
        private SpriteRenderer _sky;
        private readonly List<SpriteRenderer> _radar = new List<SpriteRenderer>();
        private readonly List<CloudPuff> _clouds = new List<CloudPuff>();
        private readonly SpriteRenderer[] _edgeHints = new SpriteRenderer[DirectionUtil.Count];

        private SpriteRenderer _coreGlow;
        private SpriteRenderer _coreDisc;
        private SpriteRenderer _coreRing;
        private SpriteRenderer _reticleRing;
        private SpriteRenderer _reticleDot;

        private readonly Dictionary<int, SignalView> _signalById = new Dictionary<int, SignalView>();
        private readonly List<SignalView> _signalPool = new List<SignalView>();
        private readonly List<int> _releaseIds = new List<int>();

        private float _lockBlend;
        private float _coreFlash;
        private float _time;

        public float Scale => _cam.orthographicSize;

        public float Aspect => _cam.aspect;

        public void Init(Camera cam, SfxSynth sfx, PopupLayer popups, CameraShake shake)
        {
            _cam = cam;
            _sfx = sfx;
            _popups = popups;
            _shake = shake;
            _world = new GameObject("World").transform;
            _world.SetParent(transform, false);
            BuildBackdrop();
            BuildActors();
            BuildParticles();
        }

        public Vector3 ToWorld(Vec2 a) => new Vector3(a.x * Scale, a.y * Scale, 0f);

        public Vec2 ScreenToArena(Vector3 screen)
        {
            var w = _cam.ScreenToWorldPoint(screen);
            return new Vec2(w.x / Scale, w.y / Scale);
        }

        public void SetActorsVisible(bool visible)
        {
            _coreGlow.enabled = visible;
            _coreDisc.enabled = visible;
            _coreRing.enabled = visible;
            _reticleRing.enabled = visible;
            _reticleDot.enabled = visible;
            if (!visible)
            {
                ReleaseAllSignals();
                foreach (var e in _edgeHints)
                {
                    e.color = e.color.WithAlpha(0f);
                }
            }
        }

        /// <summary>Clears per-round visuals so the next player starts from a clean screen.</summary>
        public void ResetVisuals()
        {
            ReleaseAllSignals();
            _sparks.Clear();
            _popups.Clear();
            _lockBlend = 0f;
            _coreFlash = 0f;
        }

        private void Update()
        {
            _time += Time.unscaledDeltaTime;
            FitBackdrop();
            float dt = Time.unscaledDeltaTime;
            float halfW = Scale * _cam.aspect;
            foreach (var c in _clouds)
            {
                var p = c.Sr.transform.localPosition + (Vector3)(c.Velocity * dt);
                float span = halfW + 6f;
                if (p.x > span)
                {
                    p.x = -span;
                }
                else if (p.x < -span)
                {
                    p.x = span;
                }

                c.Sr.transform.localPosition = p;
            }

            for (int i = 0; i < _radar.Count; i++)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 0.8f - i * 0.9f);
                _radar[i].color = Palette.Grid.WithAlpha(Palette.Grid.a * (0.6f + 0.6f * pulse));
            }
        }

        /// <summary>Draws the current simulation state. Call once per frame after stepping.</summary>
        public void Render(RoundSimulation sim, Vec2 reticle, bool showReticle)
        {
            float dt = Time.unscaledDeltaTime;
            var corePos = ToWorld(sim.CorePosition);
            float coreR = sim.Config.coreRadius * Scale;
            _lockBlend = Mathf.MoveTowards(_lockBlend, sim.OnTarget ? 1f : 0f, dt * 8f);
            _coreFlash = Mathf.MoveTowards(_coreFlash, 0f, dt * 3f);

            _coreDisc.transform.localPosition = corePos;
            _coreDisc.transform.localScale = Vector3.one * (coreR * 2f * (1f + 0.15f * _coreFlash));
            _coreDisc.color = Color.Lerp(Palette.Core, Palette.CoreLocked, Mathf.Max(_lockBlend, _coreFlash));

            _coreGlow.transform.localPosition = corePos;
            float glowPulse = 1f + 0.06f * Mathf.Sin(_time * 6f);
            _coreGlow.transform.localScale = Vector3.one * (coreR * (6f + 3f * _lockBlend + 4f * _coreFlash) * glowPulse);
            _coreGlow.color = Palette.CoreGlow.WithAlpha(0.35f + 0.35f * _lockBlend + 0.3f * _coreFlash);

            float lockR = sim.Config.lockRadius * Scale;
            _coreRing.transform.localPosition = corePos;
            _coreRing.transform.localScale = Vector3.one * (lockR * 2f * Mathf.Lerp(1.25f, 1f, _lockBlend));
            _coreRing.transform.localRotation = Quaternion.Euler(0f, 0f, -_time * 90f);
            _coreRing.color = Palette.Lock.WithAlpha(0.15f + 0.65f * _lockBlend);

            _reticleRing.enabled = showReticle;
            _reticleDot.enabled = showReticle;
            if (showReticle)
            {
                var rp = ToWorld(reticle);
                _reticleRing.transform.localPosition = rp;
                _reticleDot.transform.localPosition = rp;
                float rr = lockR * Mathf.Lerp(1.35f, 1.1f, _lockBlend);
                _reticleRing.transform.localScale = Vector3.one * (rr * 2f);
                _reticleRing.color = Color.Lerp(Palette.Reticle, Palette.Lock, _lockBlend);
                _reticleDot.transform.localScale = Vector3.one * (coreR * 0.45f);
            }

            RenderSignals(sim);
        }

        private void RenderSignals(RoundSimulation sim)
        {
            foreach (var v in _signalById.Values)
            {
                v.Used = false;
            }

            var hintAlpha = new float[DirectionUtil.Count];
            var hintColor = new Color[DirectionUtil.Count];
            float unit = Scale;
            foreach (var s in sim.ActiveSignals)
            {
                if (!_signalById.TryGetValue(s.Id, out var v))
                {
                    v = Acquire(s);
                    _signalById[s.Id] = v;
                }

                v.Used = true;
                float k = Mathf.Clamp01(s.Progress);
                float appear = Mathf.Clamp01(s.Age / 0.08f);
                float pop = appear < 1f ? Mathf.Lerp(0.4f, 1.15f, appear) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((s.Age - 0.08f) / 0.1f));
                bool threat = s.Kind == SignalKind.Threat;
                float dim = s.Dim ? 0.38f : 1f;
                float size = (threat ? 0.16f : 0.13f) * unit;

                v.Root.transform.localPosition = ToWorld(s.Position);
                v.Icon.transform.localScale = Vector3.one * (size * pop);
                v.Icon.color = (threat ? Palette.Threat : Palette.Ally).WithAlpha(dim);
                v.Glow.transform.localScale = Vector3.one * (size * (threat ? 4.2f : 3.2f) * pop);
                v.Glow.color = (threat ? Palette.ThreatGlow : Palette.AllyGlow).WithAlpha((threat ? 0.6f : 0.35f) * dim);
                v.Closing.transform.localScale = Vector3.one * (size * Mathf.Lerp(3.2f, 1.25f, k));
                v.Closing.color = (threat ? Palette.Threat : Palette.Ally).WithAlpha(0.75f * dim * appear);

                if (s.EdgeHint)
                {
                    int d = (int)s.Direction;
                    float a = (threat ? 0.32f : 0.2f) * (1f - k) * dim;
                    if (a > hintAlpha[d])
                    {
                        hintAlpha[d] = a;
                        hintColor[d] = threat ? Palette.Threat : Palette.Ally;
                    }
                }
            }

            _releaseIds.Clear();
            foreach (var kv in _signalById)
            {
                if (!kv.Value.Used)
                {
                    _releaseIds.Add(kv.Key);
                }
            }

            foreach (int id in _releaseIds)
            {
                Release(_signalById[id]);
                _signalById.Remove(id);
            }

            for (int d = 0; d < DirectionUtil.Count; d++)
            {
                var target = hintAlpha[d] > 0f ? hintColor[d].WithAlpha(hintAlpha[d]) : _edgeHints[d].color.WithAlpha(0f);
                _edgeHints[d].color = Color.Lerp(_edgeHints[d].color, target, 0.35f);
            }
        }

        /// <summary>Sound, sparks and popups for this frame's events.</summary>
        public void React(List<RoundEvent> events, RoundSimulation sim, bool audible)
        {
            foreach (var e in events)
            {
                var pos = ToWorld(e.Position);
                float pan = Mathf.Clamp(e.Position.x / Mathf.Max(1f, sim.HalfWidth), -1f, 1f) * 0.8f;
                switch (e.Type)
                {
                    case RoundEventType.SignalSpawned:
                        if (audible)
                        {
                            _sfx.Play(_sfx.Spawn, e.Dim ? 0.5f : 0.8f, 1f, pan);
                        }

                        break;
                    case RoundEventType.CalloutHit:
                        Burst(pos, Palette.Threat, 26, 6f);
                        Burst(pos, Palette.Gold, 10, 3.5f);
                        _popups.Spawn(pos + DirInward(e.Direction) * 0.9f, "+" + e.Points, Palette.Gold, 40, 0.8f);
                        if (e.Locked)
                        {
                            _popups.Spawn(pos + DirInward(e.Direction) * 1.45f, "LOCKED CALL", Palette.Lock, 22, 0.8f, 40f);
                            _coreFlash = 1f;
                        }

                        if (audible)
                        {
                            _sfx.Play(_sfx.Hit, 0.9f, 1f + Mathf.Min(e.ComboSteps, 8) * 0.045f, pan);
                        }

                        break;
                    case RoundEventType.ThreatMissed:
                        Burst(pos, Palette.Bad, 8, 1.5f);
                        if (e.TunnelVision)
                        {
                            _popups.SpawnLocal(new Vector2(0f, 150f), "TUNNEL VISION!", Palette.Bad, 64, 1.1f, 40f);
                            _shake.Kick(0.12f);
                            if (audible)
                            {
                                _sfx.Play(_sfx.Tunnel, 0.8f, 1f, pan);
                            }
                        }
                        else
                        {
                            _popups.Spawn(pos + DirInward(e.Direction) * 0.9f, "MISSED", Palette.Bad, 30, 0.8f);
                            if (audible)
                            {
                                _sfx.Play(_sfx.Miss, 0.7f, 1f, pan);
                            }
                        }

                        break;
                    case RoundEventType.WrongSide:
                        _popups.Spawn(pos, "WRONG SIDE  " + e.Points, Palette.Bad, 30, 0.8f);
                        _shake.Kick(0.06f);
                        if (audible)
                        {
                            _sfx.Play(_sfx.Wrong, 0.8f, 1f, pan);
                        }

                        break;
                    case RoundEventType.AllyPressed:
                        Burst(pos, Palette.Ally, 12, 2.5f);
                        _popups.Spawn(pos + DirInward(e.Direction) * 0.9f, "ALLY!  " + e.Points, Palette.Bad, 34, 0.9f);
                        _shake.Kick(0.06f);
                        if (audible)
                        {
                            _sfx.Play(_sfx.AllyBad, 0.8f, 1f, pan);
                        }

                        break;
                    case RoundEventType.StrayPress:
                        _popups.Spawn(pos, e.Points.ToString(), Palette.TextDim, 24, 0.6f, 30f);
                        if (audible)
                        {
                            _sfx.Play(_sfx.Wrong, 0.35f, 1.3f, pan);
                        }

                        break;
                    case RoundEventType.AllyIgnored:
                        _popups.Spawn(pos + DirInward(e.Direction) * 0.8f, "STEADY +" + e.Points, Palette.Ally, 22, 0.7f, 30f);
                        if (audible)
                        {
                            _sfx.Play(_sfx.Steady, 0.6f, 1f, pan);
                        }

                        break;
                    case RoundEventType.LockGained:
                        if (audible)
                        {
                            _sfx.Play(_sfx.LockOn, 0.6f);
                        }

                        break;
                }
            }
        }

        private static Vector3 DirInward(Direction d)
        {
            var o = d.Outward();
            return new Vector3(-o.x, -o.y, 0f);
        }

        private void Burst(Vector3 pos, Color color, int count, float speed)
        {
            var ep = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var dir = Random.insideUnitCircle.normalized * (speed * Random.Range(0.4f, 1f));
                ep.velocity = new Vector3(dir.x, dir.y, 0f);
                ep.startColor = color;
                ep.startSize = Random.Range(0.06f, 0.16f);
                ep.startLifetime = Random.Range(0.25f, 0.55f);
                _sparks.Emit(ep, 1);
            }
        }

        private SignalView Acquire(ActiveSignal s)
        {
            SignalView v = null;
            if (_signalPool.Count > 0)
            {
                v = _signalPool[_signalPool.Count - 1];
                _signalPool.RemoveAt(_signalPool.Count - 1);
            }

            if (v == null)
            {
                v = new SignalView { Root = new GameObject("Signal") };
                v.Root.transform.SetParent(_world, false);
                v.Glow = ProceduralArt.MakeSprite("Glow", v.Root.transform, ProceduralArt.Glow, Color.white, 5, true);
                v.Icon = ProceduralArt.MakeSprite("Icon", v.Root.transform, ProceduralArt.Spike, Color.white, 7, false);
                v.Closing = ProceduralArt.MakeSprite("Closing", v.Root.transform, ProceduralArt.ThinRing, Color.white, 6, true);
            }

            v.Id = s.Id;
            bool threat = s.Kind == SignalKind.Threat;
            v.Icon.sprite = threat ? ProceduralArt.Spike : ProceduralArt.AllyIcon;
            // Arrowheads point at the centre of the screen.
            float angle;
            switch (s.Direction)
            {
                case Direction.North: angle = 180f; break;
                case Direction.East: angle = 90f; break;
                case Direction.West: angle = -90f; break;
                default: angle = 0f; break;
            }

            v.Icon.transform.localRotation = Quaternion.Euler(0f, 0f, threat ? angle : 0f);
            v.Root.SetActive(true);
            return v;
        }

        private void Release(SignalView v)
        {
            v.Root.SetActive(false);
            _signalPool.Add(v);
        }

        private void ReleaseAllSignals()
        {
            foreach (var v in _signalById.Values)
            {
                Release(v);
            }

            _signalById.Clear();
        }

        private void BuildBackdrop()
        {
            _sky = ProceduralArt.MakeSprite("Sky", _world, ProceduralArt.SkyGradient(Palette.SkyTop, Palette.SkyBottom),
                Color.white, -100, false);

            var rng = new System.Random(99);
            for (int i = 0; i < 9; i++)
            {
                var sr = ProceduralArt.MakeSprite("Cloud", _world, ProceduralArt.Glow, Palette.Cloud, -95, true);
                float w = 6f + (float)rng.NextDouble() * 8f;
                sr.transform.localScale = new Vector3(w, w * 0.45f, 1f);
                sr.transform.localPosition = new Vector3(((float)rng.NextDouble() * 2f - 1f) * 12f,
                    ((float)rng.NextDouble() * 2f - 1f) * 5f, 0f);
                _clouds.Add(new CloudPuff { Sr = sr, Velocity = new Vector2(0.15f + (float)rng.NextDouble() * 0.35f, 0f) });
            }

            float[] radii = { 0.28f, 0.55f, 0.82f };
            foreach (float r in radii)
            {
                var ring = ProceduralArt.MakeSprite("Radar", _world, ProceduralArt.ThinRing, Palette.Grid, -80, true);
                ring.transform.localScale = Vector3.one * (r * 2f * Scale);
                _radar.Add(ring);
            }

            var h = ProceduralArt.MakeSprite("RadarH", _world, ProceduralArt.White, Palette.Grid, -80, true);
            h.transform.localScale = new Vector3(40f, 0.012f, 1f);
            _radar.Add(h);
            var v = ProceduralArt.MakeSprite("RadarV", _world, ProceduralArt.White, Palette.Grid, -80, true);
            v.transform.localScale = new Vector3(0.012f, 40f, 1f);
            _radar.Add(v);

            for (int d = 0; d < DirectionUtil.Count; d++)
            {
                var e = ProceduralArt.MakeSprite("EdgeHint" + d, _world, ProceduralArt.EdgeFade, Color.clear, -50, true);
                _edgeHints[d] = e;
            }

            FitBackdrop();
        }

        private void FitBackdrop()
        {
            if (_cam == null)
            {
                return;
            }

            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            _sky.transform.localScale = new Vector3(halfW * 2.2f, halfH * 2.2f, 1f);

            const float depth = 1.6f;
            // Sprite pivot is at the bottom (opaque) end, fading upward; rotate so the opaque end hugs each edge.
            Place(_edgeHints[(int)Direction.North], new Vector3(0f, halfH, 0f), 180f, halfW * 2f, depth);
            Place(_edgeHints[(int)Direction.South], new Vector3(0f, -halfH, 0f), 0f, halfW * 2f, depth);
            Place(_edgeHints[(int)Direction.East], new Vector3(halfW, 0f, 0f), 90f, halfH * 2f, depth);
            Place(_edgeHints[(int)Direction.West], new Vector3(-halfW, 0f, 0f), -90f, halfH * 2f, depth);
        }

        private static void Place(SpriteRenderer sr, Vector3 pos, float angle, float length, float depth)
        {
            sr.transform.localPosition = pos;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            sr.transform.localScale = new Vector3(length, depth, 1f);
        }

        private void BuildActors()
        {
            _coreGlow = ProceduralArt.MakeSprite("CoreGlow", _world, ProceduralArt.Glow, Palette.CoreGlow, 18, true);
            _coreRing = ProceduralArt.MakeSprite("CoreLockRing", _world, ProceduralArt.Ring, Palette.Lock, 19, true);
            _coreDisc = ProceduralArt.MakeSprite("Core", _world, ProceduralArt.Disc, Palette.Core, 20, false);
            _reticleRing = ProceduralArt.MakeSprite("Reticle", _world, ProceduralArt.ThinRing, Palette.Reticle, 30, false);
            _reticleDot = ProceduralArt.MakeSprite("ReticleDot", _world, ProceduralArt.Disc, Palette.Reticle, 31, false);
        }

        private void BuildParticles()
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(_world, false);
            _sparks = go.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 600;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            var emission = _sparks.emission;
            emission.enabled = false;
            var shape = _sparks.shape;
            shape.enabled = false;
            var drag = _sparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 3f;
            var size = _sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (ProceduralArt.Additive != null)
            {
                r.sharedMaterial = new Material(ProceduralArt.Additive) { mainTexture = ProceduralArt.Glow.texture };
            }
            r.sortingOrder = 40;
            _sparks.Play();
        }
    }
}
