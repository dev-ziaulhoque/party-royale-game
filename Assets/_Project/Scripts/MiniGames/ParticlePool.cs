using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Fixed pool of circle sprites for bursts and trails (prototype spawn/trail/stepParts).
    /// Renderers are created once; when full, the oldest particle is reused. No allocations after Init.
    /// Quality: Low = no particles, Med = half bursts and fewer trail dots, High = full.
    /// </summary>
    public class ParticlePool : MonoBehaviour
    {
        struct Particle
        {
            public Vector3 Pos, Vel;
            public float Life;
            public bool Active;
        }

        [SerializeField] Sprite circleSprite;
        [SerializeField] Material spriteMaterial;
        [SerializeField] int sortingOrder = 20;

        SpriteRenderer[] renderers;
        Particle[] parts;
        int next;

        public QualityTier Quality { get; set; } = QualityTier.High;

        public void Init(int capacity)
        {
            if (renderers != null) return;
            renderers = new SpriteRenderer[capacity];
            parts = new Particle[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var go = new GameObject("p" + i);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = circleSprite;
                if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
                sr.sortingOrder = sortingOrder;
                go.SetActive(false);
                renderers[i] = sr;
            }
        }

        public void Clear()
        {
            if (parts == null) return;
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].Active = false;
                renderers[i].gameObject.SetActive(false);
            }
        }

        /// <summary>Burst of <paramref name="count"/> particles (before quality scaling); speed in world units/s.</summary>
        public void Burst(Vector3 pos, Color color, int count, float speed, float life)
        {
            if (Quality == QualityTier.Low || parts == null) return;
            int k = Quality == QualityTier.Med ? Mathf.CeilToInt(count * 0.5f) : count;
            for (int i = 0; i < k; i++)
            {
                float a = Random.value * 6.3f, v = Random.value * speed;
                float size = Random.Range(4f, 8f) / 50f;
                Spawn(pos, new Vector3(Mathf.Cos(a) * v, Mathf.Sin(a) * v, 0f), color, life, size);
            }
        }

        public void Dot(Vector3 pos, Color color, float life, float diameter)
        {
            if (Quality == QualityTier.Low || parts == null) return;
            Spawn(pos, Vector3.zero, color, life, diameter);
        }

        void Spawn(Vector3 pos, Vector3 vel, Color color, float life, float diameter)
        {
            int i = next;
            next = (next + 1) % parts.Length;
            parts[i] = new Particle { Pos = pos, Vel = vel, Life = life, Active = true };
            var sr = renderers[i];
            sr.color = color;
            sr.transform.localScale = new Vector3(diameter, diameter, 1f);
            sr.transform.position = pos;
            sr.gameObject.SetActive(true);
        }

        void Update()
        {
            if (parts == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < parts.Length; i++)
            {
                if (!parts[i].Active) continue;
                ref var p = ref parts[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Active = false;
                    renderers[i].gameObject.SetActive(false);
                    continue;
                }
                p.Pos += p.Vel * dt;
                var sr = renderers[i];
                sr.transform.position = p.Pos;
                var c = sr.color;
                c.a = Mathf.Clamp01(p.Life * 2f);
                sr.color = c;
            }
        }
    }
}
