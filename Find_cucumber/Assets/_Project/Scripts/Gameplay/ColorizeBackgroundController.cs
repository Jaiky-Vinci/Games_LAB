using System.Collections;
using UnityEngine;

namespace FindCucumber.Gameplay
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class ColorizeBackgroundController : MonoBehaviour
    {
        private const int MaskWidth = 192;
        private const int MaskHeight = 256;

        private SpriteRenderer _renderer;
        private Material _runtimeMat;
        private Texture2D _maskTex;
        private Color32[] _pixels;
        private bool _dirty;

        private static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        private static readonly int GlobalRevealId = Shader.PropertyToID("_GlobalReveal");

        public Bounds WorldBounds => _renderer != null ? _renderer.bounds : new Bounds(Vector3.zero, Vector3.one * 10f);

        public void Initialize(Sprite backgroundSprite, Material baseMaterial)
        {
            _renderer = GetComponent<SpriteRenderer>();
            _renderer.sprite = backgroundSprite;
            _renderer.sortingOrder = 0;

            if (baseMaterial != null)
            {
                _runtimeMat = new Material(baseMaterial);
                _renderer.material = _runtimeMat;
            }

            _maskTex = new Texture2D(MaskWidth, MaskHeight, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            _pixels = new Color32[MaskWidth * MaskHeight];
            ClearMask();

            if (_runtimeMat != null)
            {
                _runtimeMat.SetTexture(MaskTexId, _maskTex);
                _runtimeMat.SetFloat(GlobalRevealId, 0f);
            }
        }

        public void ClearMask()
        {
            if (_pixels == null) return;
            var black = new Color32(0, 0, 0, 255);
            for (int i = 0; i < _pixels.Length; i++)
            {
                _pixels[i] = black;
            }
            _maskTex.SetPixels32(_pixels);
            _maskTex.Apply(false);
            if (_runtimeMat != null)
            {
                _runtimeMat.SetFloat(GlobalRevealId, 0f);
            }
        }

        public Vector2 WorldToNormalizedUV(Vector3 worldPos)
        {
            Bounds b = WorldBounds;
            float u = Mathf.InverseLerp(b.min.x, b.max.x, worldPos.x);
            float v = Mathf.InverseLerp(b.min.y, b.max.y, worldPos.y);
            return new Vector2(u, v);
        }

        public Vector3 NormalizedToWorld(Vector2 uv)
        {
            Bounds b = WorldBounds;
            float x = Mathf.Lerp(b.min.x, b.max.x, uv.x);
            float y = Mathf.Lerp(b.min.y, b.max.y, uv.y);
            return new Vector3(x, y, transform.position.z);
        }

        public void RevealAtNormalizedPoint(Vector2 uv, float radiusNormalized = 0.13f, bool animate = true)
        {
            if (_pixels == null) return;
            if (!animate)
            {
                PaintSoftCircle(uv, radiusNormalized);
                _dirty = true;
                return;
            }
            StartCoroutine(AnimateRevealCircle(uv, radiusNormalized, 0.55f));
        }

        public void FlushMaskNow()
        {
            if (_dirty && _maskTex != null)
            {
                _maskTex.SetPixels32(_pixels);
                _maskTex.Apply(false);
                _dirty = false;
            }
        }

        private void LateUpdate()
        {
            FlushMaskNow();
        }

        private IEnumerator AnimateRevealCircle(Vector2 uv, float targetRadius, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                PaintSoftCircle(uv, Mathf.Max(0.02f, targetRadius * eased));
                _dirty = true;
                yield return null;
            }
            PaintSoftCircle(uv, targetRadius);
            _dirty = true;
        }

        private void PaintSoftCircle(Vector2 uv, float radiusNormalized)
        {
            float aspect = (float)MaskHeight / MaskWidth;
            int cx = Mathf.RoundToInt(uv.x * (MaskWidth - 1));
            int cy = Mathf.RoundToInt(uv.y * (MaskHeight - 1));
            float rx = radiusNormalized * MaskWidth;
            float ry = radiusNormalized * MaskWidth; // keep circular in world aspect

            if (_renderer != null && _renderer.sprite != null)
            {
                float worldAspect = WorldBounds.size.y / Mathf.Max(0.001f, WorldBounds.size.x);
                ry = (radiusNormalized / worldAspect) * MaskHeight;
            }
            else
            {
                ry = (radiusNormalized / aspect) * MaskHeight;
            }

            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1));
            int maxX = Mathf.Min(MaskWidth - 1, Mathf.CeilToInt(cx + rx + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1));
            int maxY = Mathf.Min(MaskHeight - 1, Mathf.CeilToInt(cy + ry + 1));

            for (int y = minY; y <= maxY; y++)
            {
                float dy = (y - cy) / Mathf.Max(1f, ry);
                float dy2 = dy * dy;
                int rowOffset = y * MaskWidth;
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = (x - cx) / Mathf.Max(1f, rx);
                    float dist = Mathf.Sqrt(dx * dx + dy2);
                    if (dist >= 1f) continue;

                    // Soft feathered edge
                    float strength = Mathf.Clamp01(1f - Mathf.SmoothStep(0.55f, 1.0f, dist));
                    byte val = (byte)Mathf.RoundToInt(strength * 255f);
                    int idx = rowOffset + x;
                    if (val > _pixels[idx].r)
                    {
                        _pixels[idx] = new Color32(val, val, val, 255);
                    }
                }
            }
        }

        public void PlayFullColorWave(float duration = 1.6f)
        {
            StartCoroutine(AnimateFullWave(duration));
        }

        private IEnumerator AnimateFullWave(float duration)
        {
            if (_runtimeMat == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);
                _runtimeMat.SetFloat(GlobalRevealId, eased);
                yield return null;
            }
            _runtimeMat.SetFloat(GlobalRevealId, 1f);
        }

        private void OnDestroy()
        {
            if (_runtimeMat != null) Destroy(_runtimeMat);
            if (_maskTex != null) Destroy(_maskTex);
        }
    }
}
