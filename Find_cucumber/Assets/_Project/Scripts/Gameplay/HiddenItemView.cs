using System.Collections;
using UnityEngine;
using FindCucumber.Data;

namespace FindCucumber.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class HiddenItemView : MonoBehaviour
    {
        public ItemPlacement Placement { get; private set; }
        public ItemDefinition Definition => Placement != null ? Placement.item : null;
        public string InstanceId => Placement != null ? Placement.instanceId : string.Empty;
        public string ItemId => Definition != null ? Definition.id : string.Empty;
        public bool IsCucumberKey => Definition != null && Definition.isCucumberKey;
        public bool IsFound { get; private set; }
        public int SortingOrder => _renderer != null ? _renderer.sortingOrder : 5;

        private SpriteRenderer _renderer;
        private CircleCollider2D _collider;
        private MaterialPropertyBlock _mpb;
        private Vector3 _baseScale;

        private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        private static readonly int GlowAmountId = Shader.PropertyToID("_GlowAmount");

        public void Initialize(ItemPlacement placement, Vector3 worldPos, Material itemMaterial)
        {
            Placement = placement;
            IsFound = false;

            _renderer = GetComponent<SpriteRenderer>();
            _collider = GetComponent<CircleCollider2D>();
            _mpb = new MaterialPropertyBlock();

            transform.position = worldPos;
            transform.rotation = Quaternion.Euler(0f, 0f, placement.rotationZ);
            float s = Mathf.Max(0.25f, placement.scale);
            _baseScale = new Vector3(s, s, 1f);
            transform.localScale = _baseScale;

            if (placement.item != null)
            {
                _renderer.sprite = placement.item.sprite;
            }
            if (itemMaterial != null)
            {
                _renderer.sharedMaterial = itemMaterial;
            }
            _renderer.sortingOrder = placement.sortingOrder;

            // Generous hitbox radius based on sprite bounds
            if (_renderer.sprite != null)
            {
                var ext = _renderer.sprite.bounds.extents;
                _collider.radius = Mathf.Max(ext.x, ext.y) * 1.15f;
            }
            else
            {
                _collider.radius = 0.6f;
            }

            SetShaderValues(0f, 0f);
        }

        public void MarkFound(bool animate, Sprite sparkleSprite = null)
        {
            if (IsFound) return;
            IsFound = true;
            _renderer.sortingOrder += 2;

            if (!animate)
            {
                SetShaderValues(1f, 0f);
                return;
            }

            StartCoroutine(AnimateFoundRoutine(sparkleSprite));
        }

        private void SetShaderValues(float saturation, float glow)
        {
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(SaturationId, saturation);
            _mpb.SetFloat(GlowAmountId, glow);
            _renderer.SetPropertyBlock(_mpb);
        }

        private IEnumerator AnimateFoundRoutine(Sprite sparkleSprite)
        {
            if (sparkleSprite != null)
            {
                SpawnSparkles(sparkleSprite);
            }

            float duration = 0.52f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Saturation ramps quickly into vivid color
                float sat = Mathf.Clamp01(t * 2.2f);
                float glow = Mathf.Sin(t * Mathf.PI);
                SetShaderValues(sat, glow);

                // Cozy spring bounce
                float bounce;
                if (t < 0.35f)
                {
                    float u = t / 0.35f;
                    bounce = Mathf.Lerp(1f, 1.38f, 1f - (1f - u) * (1f - u));
                }
                else
                {
                    float u = (t - 0.35f) / 0.65f;
                    bounce = 1f + Mathf.Sin(u * Mathf.PI * 1.5f) * 0.14f * (1f - u);
                }

                transform.localScale = _baseScale * bounce;
                yield return null;
            }

            transform.localScale = _baseScale;
            SetShaderValues(1f, 0f);
        }

        private void SpawnSparkles(Sprite sparkleSprite)
        {
            int count = IsCucumberKey ? 10 : 6;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Sparkle");
                go.transform.position = transform.position;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sparkleSprite;
                sr.sortingOrder = 50;
                sr.color = IsCucumberKey
                    ? new Color(1f, 0.88f, 0.28f, 1f)
                    : new Color(1f, 0.96f, 0.62f, 1f);
                var sp = go.AddComponent<SparkleParticle>();
                float angle = (360f / count) * i + Random.Range(-15f, 15f);
                float speed = Random.Range(1.2f, IsCucumberKey ? 2.8f : 2.0f);
                sp.Launch(angle, speed, Random.Range(0.22f, 0.38f));
            }
        }
    }

    public class SparkleParticle : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _life;
        private float _maxLife = 0.55f;
        private SpriteRenderer _sr;
        private float _startScale;

        public void Launch(float angleDeg, float speed, float scale)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            _velocity = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * speed;
            _sr = GetComponent<SpriteRenderer>();
            _startScale = scale;
            transform.localScale = Vector3.one * scale;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            float t = Mathf.Clamp01(_life / _maxLife);
            transform.position += _velocity * Time.deltaTime;
            _velocity *= 0.92f;
            transform.Rotate(0f, 0f, 180f * Time.deltaTime);
            transform.localScale = Vector3.one * Mathf.Lerp(_startScale, 0f, t * t);
            if (_sr != null)
            {
                var c = _sr.color;
                c.a = 1f - t;
                _sr.color = c;
            }
            if (_life >= _maxLife)
            {
                Destroy(gameObject);
            }
        }
    }
}
