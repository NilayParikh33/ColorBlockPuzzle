using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.Feedback
{
    /// <summary>
    /// Lightweight particle bursts drawn as pooled UI Images, so they render correctly on a Screen Space
    /// Overlay canvas (a world-space ParticleSystem would be hidden behind it). Fixed pool: zero allocations
    /// during play. Supports delayed bursts so particles can follow the line-clear wave.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIParticleBurst : MonoBehaviour
    {
        [SerializeField] private int poolSize = 160;
        [SerializeField] private float gravity = -2600f;
        [SerializeField] private Vector2 speedRange = new Vector2(380f, 900f);
        [SerializeField] private Vector2 sizeRange = new Vector2(16f, 34f);
        [SerializeField] private Vector2 lifeRange = new Vector2(0.45f, 0.8f);

        private struct Particle
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public float Rotation;
            public float Spin;
            public float Size;
            public Color Color;
        }

        private struct Pending
        {
            public Vector2 Local;
            public Color Color;
            public int Count;
            public float Delay;
        }

        // Runtime-only state. [NonSerialized] keeps these consistent across an Editor script reload during
        // Play mode: Unity would otherwise restore _images (serializable) but not _particles (custom struct),
        // leaving one null and the other not.
        [System.NonSerialized] private RectTransform _rect;
        [System.NonSerialized] private Image[] _images;
        [System.NonSerialized] private Particle[] _particles;
        private readonly List<Pending> _pending = new List<Pending>(64);
        private int _cursor;
        private int _seed = 12345;

        public void Init(Sprite sprite)
        {
            _rect = (RectTransform)transform;
            _images = new Image[poolSize];
            _particles = new Particle[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("P", typeof(RectTransform), typeof(Image));
                var r = (RectTransform)go.transform;
                r.SetParent(_rect, false);
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                Image img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.raycastTarget = false;
                img.enabled = false;
                _images[i] = img;
            }
        }

        /// <summary>Spawns <paramref name="count"/> particles at a world position after <paramref name="delay"/> seconds.</summary>
        public void Burst(Vector3 worldPosition, Color color, int count, float delay = 0f)
        {
            if (_images == null) return;
            Vector2 local = _rect.InverseTransformPoint(worldPosition);
            if (delay <= 0f) Spawn(local, color, count);
            else _pending.Add(new Pending { Local = local, Color = color, Count = count, Delay = delay });
        }

        public void ClearAll()
        {
            _pending.Clear();
            if (_images == null) return;
            for (int i = 0; i < _images.Length; i++)
            {
                _particles[i].Life = 0f;
                _images[i].enabled = false;
            }
        }

        private void Spawn(Vector2 local, Color color, int count)
        {
            for (int n = 0; n < count; n++)
            {
                int i = _cursor;
                _cursor = (_cursor + 1) % _particles.Length;
                float angle = Mathf.Lerp(20f, 160f, Rand()) * Mathf.Deg2Rad;
                float speed = Mathf.Lerp(speedRange.x, speedRange.y, Rand());
                _particles[i] = new Particle
                {
                    Position = local,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                    MaxLife = Mathf.Lerp(lifeRange.x, lifeRange.y, Rand()),
                    Rotation = Rand() * 360f,
                    Spin = Mathf.Lerp(-540f, 540f, Rand()),
                    Size = Mathf.Lerp(sizeRange.x, sizeRange.y, Rand()),
                    Color = Color.Lerp(color, Color.white, Rand() * 0.35f),
                };
                _particles[i].Life = _particles[i].MaxLife;
                _images[i].enabled = true;
            }
        }

        private void Update()
        {
            if (_images == null || _particles == null) return; // not initialized (or reset by an Editor script reload)
            float dt = Time.deltaTime;

            for (int k = _pending.Count - 1; k >= 0; k--)
            {
                Pending p = _pending[k];
                p.Delay -= dt;
                if (p.Delay <= 0f)
                {
                    Spawn(p.Local, p.Color, p.Count);
                    _pending.RemoveAt(k);
                }
                else
                {
                    _pending[k] = p;
                }
            }

            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i].Life <= 0f) continue;
                ref Particle q = ref _particles[i];
                q.Life -= dt;
                Image img = _images[i];
                if (q.Life <= 0f)
                {
                    img.enabled = false;
                    continue;
                }
                q.Velocity.y += gravity * dt;
                q.Position += q.Velocity * dt;
                q.Rotation += q.Spin * dt;
                float k01 = q.Life / q.MaxLife;
                RectTransform r = img.rectTransform;
                r.anchoredPosition = q.Position;
                r.localRotation = Quaternion.Euler(0f, 0f, q.Rotation);
                float s = q.Size * (0.4f + 0.6f * k01);
                r.sizeDelta = new Vector2(s, s);
                Color c = q.Color;
                c.a = Mathf.Clamp01(k01 * 1.6f);
                img.color = c;
            }
        }

        // Tiny LCG: deterministic, allocation-free, good enough for visuals.
        private float Rand()
        {
            _seed = _seed * 1103515245 + 12345;
            return ((_seed >> 8) & 0xFFFF) / 65535f;
        }
    }
}
