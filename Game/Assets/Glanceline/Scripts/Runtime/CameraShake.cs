using UnityEngine;

namespace Glanceline
{
    /// <summary>Small, decaying camera offset. Kept subtle on purpose (booth screens are large).</summary>
    public sealed class CameraShake : MonoBehaviour
    {
        private Vector3 _home;
        private float _strength;
        private float _seed;

        private void Awake()
        {
            _home = transform.localPosition;
            _seed = Random.value * 100f;
        }

        public void Kick(float strength) => _strength = Mathf.Max(_strength, strength);

        private void LateUpdate()
        {
            if (_strength <= 0.0001f)
            {
                transform.localPosition = _home;
                return;
            }

            float t = Time.unscaledTime * 40f;
            var off = new Vector3(Mathf.PerlinNoise(_seed, t) - 0.5f, Mathf.PerlinNoise(t, _seed) - 0.5f, 0f);
            transform.localPosition = _home + off * (_strength * 2f);
            _strength = Mathf.MoveTowards(_strength, 0f, Time.unscaledDeltaTime * 0.6f);
        }
    }
}
