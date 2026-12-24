using System;
using UnityEngine;

namespace Glanceline
{
    /// <summary>
    /// All sound effects are synthesised at start-up from simple oscillators and noise, so the game
    /// contains no recorded or licensed audio. A small pool of AudioSources plays them with stereo pan.
    /// </summary>
    public sealed class SfxSynth : MonoBehaviour
    {
        private const int Rate = 44100;
        private const int PoolSize = 10;

        private AudioSource[] _pool;
        private int _next;
        private AudioSource _hum;
        private float _humTarget;
        private System.Random _noise;

        public AudioClip Tick { get; private set; }
        public AudioClip Go { get; private set; }
        public AudioClip Spawn { get; private set; }
        public AudioClip Hit { get; private set; }
        public AudioClip Miss { get; private set; }
        public AudioClip Wrong { get; private set; }
        public AudioClip AllyBad { get; private set; }
        public AudioClip Steady { get; private set; }
        public AudioClip PhaseSweep { get; private set; }
        public AudioClip LockOn { get; private set; }
        public AudioClip Result { get; private set; }
        public AudioClip Click { get; private set; }
        public AudioClip Tunnel { get; private set; }

        public bool Muted
        {
            get => AudioListener.volume <= 0f;
            set => AudioListener.volume = value ? 0f : 1f;
        }

        private void Awake()
        {
            _noise = new System.Random(12345);
            Tick = Make("tick", 0.08f, t => Sine(1046f, t) * Decay(t, 0.002f, 30f) * 0.5f);
            Go = Make("go", 0.32f, t =>
            {
                float f = t < 0.12f ? 784f : 1568f;
                return Sine(f, t) * Decay(t < 0.12f ? t : t - 0.12f, 0.003f, 9f) * 0.5f;
            });
            Spawn = Make("spawn", 0.11f, t => (Sine(1320f, t) + 0.3f * Sine(2640f, t)) * Decay(t, 0.004f, 38f) * 0.32f);
            Hit = Make("hit", 0.2f, t =>
            {
                float f = t < 0.06f ? 1318.5f : 1975.5f;
                float local = t < 0.06f ? t : t - 0.06f;
                return Triangle(f, t) * Decay(local, 0.002f, 22f) * 0.42f;
            });
            Miss = Make("miss", 0.3f, t =>
            {
                float f = Mathf.Lerp(150f, 85f, t / 0.3f);
                return (Sine(f, t) * 0.8f + NoiseSample() * 0.12f) * Decay(t, 0.004f, 10f) * 0.6f;
            });
            Wrong = Make("wrong", 0.22f, t => (Square(220f, t) + Square(233f, t)) * Decay(t, 0.003f, 12f) * 0.16f);
            AllyBad = Make("allybad", 0.22f, t => (Square(185f, t) + Square(196f, t)) * Decay(t, 0.003f, 12f) * 0.16f);
            Steady = Make("steady", 0.12f, t => Sine(660f, t) * Decay(t, 0.01f, 25f) * 0.16f);
            LockOn = Make("lockon", 0.05f, t => Sine(1760f, t) * Decay(t, 0.001f, 70f) * 0.14f);
            Click = Make("click", 0.03f, t => NoiseSample() * Decay(t, 0.0005f, 160f) * 0.3f);
            PhaseSweep = MakePhaseSweep();
            Result = Make("result", 0.5f, t =>
            {
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                int i = Mathf.Min(3, (int)(t / 0.09f));
                float local = t - i * 0.09f;
                return Triangle(notes[i], t) * Decay(local, 0.002f, i == 3 ? 6f : 18f) * 0.38f;
            });
            Tunnel = Make("tunnel", 0.45f, t =>
            {
                float f = Mathf.Lerp(520f, 260f, t / 0.45f);
                return (Square(f, t) * 0.25f + Sine(f * 0.5f, t) * 0.5f) * Decay(t, 0.004f, 6f) * 0.32f;
            });

            _pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                _pool[i] = NewSource("sfx" + i);
            }

            _hum = NewSource("hum");
            _hum.clip = Make("hum", 1f, t => (Sine(110f, t) * 0.7f + Sine(220f, t) * 0.25f + Sine(330f, t) * 0.08f) * 0.16f);
            _hum.loop = true;
            _hum.volume = 0f;
            _hum.Play();
        }

        private void Update()
        {
            _hum.volume = Mathf.MoveTowards(_hum.volume, _humTarget, Time.unscaledDeltaTime * 2.5f);
        }

        /// <summary>Low drone that swells while the reticle is locked on the core.</summary>
        public void SetHum(bool on) => _humTarget = on ? 0.55f : 0f;

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f, float pan = 0f)
        {
            if (clip == null)
            {
                return;
            }

            var src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            src.pitch = pitch;
            src.panStereo = Mathf.Clamp(pan, -1f, 1f);
            src.volume = volume;
            src.clip = clip;
            src.Play();
        }

        private AudioSource NewSource(string sourceName)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            return src;
        }

        private AudioClip MakePhaseSweep()
        {
            const float dur = 0.7f;
            float lp = 0f;
            return Make("phase", dur, t =>
            {
                float cutoff = Mathf.Lerp(0.02f, 0.35f, t / dur);
                lp += (NoiseSample() - lp) * cutoff;
                float boom = Sine(Mathf.Lerp(90f, 55f, t / dur), t) * Decay(t, 0.01f, 5f);
                return (lp * 0.9f * Decay(dur - t, 0.25f, 0f) + boom * 0.5f) * 0.5f;
            });
        }

        private static AudioClip Make(string name, float seconds, Func<float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            }

            // Short fade at both ends avoids clicks.
            int fade = Mathf.Min(64, n / 4);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[n - 1 - i] *= k;
            }

            var clip = AudioClip.Create("gl_" + name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private float NoiseSample() => (float)(_noise.NextDouble() * 2.0 - 1.0);

        private static float Sine(float f, float t) => Mathf.Sin(2f * Mathf.PI * f * t);

        private static float Square(float f, float t) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t));

        private static float Triangle(float f, float t)
        {
            float p = f * t - Mathf.Floor(f * t);
            return 4f * Mathf.Abs(p - 0.5f) - 1f;
        }

        /// <summary>Linear attack then exponential decay. With rate 0 it is a pure attack ramp.</summary>
        private static float Decay(float t, float attack, float rate)
        {
            if (t < 0f)
            {
                return 0f;
            }

            float a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
            return rate <= 0f ? a : a * Mathf.Exp(-rate * t);
        }
    }
}
