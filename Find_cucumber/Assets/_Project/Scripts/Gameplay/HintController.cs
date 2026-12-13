using UnityEngine;

namespace FindCucumber.Gameplay
{
    public class HintController : MonoBehaviour
    {
        private SpriteRenderer _ringRenderer;
        private HiddenItemView _activeHintTarget;
        private float _ringTimer;
        private float _baseScale = 2.6f;

        public void Initialize(Sprite hintRingSprite)
        {
            var ringGo = new GameObject("HintRingVisual");
            ringGo.transform.SetParent(transform, false);
            _ringRenderer = ringGo.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = hintRingSprite;
            _ringRenderer.sortingOrder = 60;
            _ringRenderer.enabled = false;
        }

        public void ShowHintFor(HiddenItemView target, CameraController2D cameraController)
        {
            if (target == null || _ringRenderer == null) return;

            _activeHintTarget = target;
            _ringTimer = 7.5f;

            // Slight random offset so it highlights the area around the item without giving away exact center
            Vector2 offset = Random.insideUnitCircle * 0.45f;
            Vector3 ringPos = target.transform.position + new Vector3(offset.x, offset.y, 0f);
            _ringRenderer.transform.position = ringPos;
            _ringRenderer.enabled = true;

            if (cameraController != null)
            {
                cameraController.FocusOnWorldPoint(ringPos, 2.0f, 0.55f);
            }
        }

        public void ClearHint()
        {
            _activeHintTarget = null;
            _ringTimer = 0f;
            if (_ringRenderer != null)
            {
                _ringRenderer.enabled = false;
            }
        }

        public void NotifyItemFound(HiddenItemView item)
        {
            if (item != null && item == _activeHintTarget)
            {
                ClearHint();
            }
        }

        private void Update()
        {
            if (_ringRenderer == null || !_ringRenderer.enabled) return;

            _ringTimer -= Time.deltaTime;
            if (_ringTimer <= 0f || (_activeHintTarget != null && _activeHintTarget.IsFound))
            {
                ClearHint();
                return;
            }

            float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.12f;
            _ringRenderer.transform.localScale = Vector3.one * (_baseScale * pulse);
            _ringRenderer.transform.Rotate(0f, 0f, 22f * Time.deltaTime);

            float fade = Mathf.Clamp01(_ringTimer / 1.0f);
            _ringRenderer.color = new Color(1f, 0.96f, 0.72f, fade);
        }
    }
}
