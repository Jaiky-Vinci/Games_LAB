using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FindCucumber.Gameplay
{
    [RequireComponent(typeof(Camera))]
    public class CameraController2D : MonoBehaviour
    {
        public Func<Vector2, bool> OnSceneTapped;
        public event Action OnUserZoomedOrPanned;

        public bool InputBlocked { get; set; }

        [Header("Zoom Settings")]
        public float maxZoomMultiplier = 3.2f;
        public float doubleTapZoomMultiplier = 2.2f;
        public float mouseWheelZoomSpeed = 1.6f;

        [Header("Pan & Tap Thresholds")]
        public float tapMaxDuration = 0.28f;
        public float tapMaxMoveInches = 0.14f;
        public float inertiaDamping = 6.5f;
        [Tooltip("Extra bottom padding in world units so bottom UI panel never hides bottom of scene")]
        public float bottomHudWorldMargin = 2.0f;
        public float topHudWorldMargin = 1.1f;

        private Camera _cam;
        private Bounds _sceneBounds;
        private float _baseOrthoSize = 6f;
        private float _minOrthoSize = 2f;
        private float _maxOrthoSize = 6f;

        // Drag / tap state
        private bool _isDragging;
        private bool _isPinching;
        private bool _pointerStartedOverUi;
        private Vector2 _pointerDownScreenPos;
        private Vector2 _lastPointerScreenPos;
        private float _pointerDownTime;
        private Vector3 _panVelocity;
        private float _lastTapTime = -10f;
        private Vector2 _lastTapPos;
        private Coroutine _focusCoroutine;

        public Camera Camera => _cam;
        public float CurrentZoomFactor => _baseOrthoSize / Mathf.Max(0.01f, _cam.orthographicSize);

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
        }

        public void ConfigureBounds(Bounds sceneBounds, float maxZoom)
        {
            _sceneBounds = sceneBounds;
            maxZoomMultiplier = Mathf.Max(1.5f, maxZoom);

            float aspect = Mathf.Max(0.25f, (float)Screen.width / Mathf.Max(1, Screen.height));
            // Fit entire scene width on portrait screen at zoom x1
            float fitWidthOrtho = (sceneBounds.size.x * 0.5f) / aspect;
            float fitHeightOrtho = sceneBounds.size.y * 0.5f;
            _baseOrthoSize = Mathf.Min(fitWidthOrtho, fitHeightOrtho);
            _maxOrthoSize = fitWidthOrtho;
            _minOrthoSize = _maxOrthoSize / maxZoomMultiplier;

            _cam.orthographicSize = _maxOrthoSize;
            transform.position = new Vector3(sceneBounds.center.x, sceneBounds.center.y, -10f);
            ClampCameraPosition();
        }

        private void Update()
        {
            if (_cam == null || _sceneBounds.size.sqrMagnitude < 0.001f) return;

            if (InputBlocked)
            {
                _isDragging = false;
                _isPinching = false;
                _panVelocity = Vector3.zero;
                return;
            }

            if (Input.touchCount > 0)
            {
                HandleTouchInput();
            }
            else
            {
                HandleMouseInput();
            }

            // Apply smooth inertia when not actively dragging
            if (!_isDragging && !_isPinching && _panVelocity.sqrMagnitude > 0.0001f)
            {
                transform.position += _panVelocity * Time.deltaTime;
                _panVelocity = Vector3.Lerp(_panVelocity, Vector3.zero, Time.deltaTime * inertiaDamping);
                ClampCameraPosition();
            }
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount >= 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                if (IsOverUI(t0.fingerId) || IsOverUI(t1.fingerId)) return;

                if (!_isPinching)
                {
                    StopFocusAnimation();
                    _isPinching = true;
                    _isDragging = false;
                    _panVelocity = Vector3.zero;
                }

                Vector2 prevPos0 = t0.position - t0.deltaPosition;
                Vector2 prevPos1 = t1.position - t1.deltaPosition;
                float prevDist = Vector2.Distance(prevPos0, prevPos1);
                float currDist = Vector2.Distance(t0.position, t1.position);

                if (prevDist > 1f && currDist > 1f)
                {
                    float scaleFactor = prevDist / currDist;
                    Vector2 mid = (t0.position + t1.position) * 0.5f;
                    ZoomAroundScreenPoint(mid, _cam.orthographicSize * scaleFactor);
                    OnUserZoomedOrPanned?.Invoke();
                }
                return;
            }

            _isPinching = false;
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                _pointerStartedOverUi = IsOverUI(touch.fingerId);
                if (_pointerStartedOverUi) return;

                StopFocusAnimation();
                _isDragging = true;
                _pointerDownScreenPos = touch.position;
                _lastPointerScreenPos = touch.position;
                _pointerDownTime = Time.unscaledTime;
                _panVelocity = Vector3.zero;
            }
            else if (touch.phase == TouchPhase.Moved && _isDragging && !_pointerStartedOverUi)
            {
                PanByScreenDelta(_lastPointerScreenPos, touch.position);
                _lastPointerScreenPos = touch.position;
            }
            else if ((touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) && _isDragging)
            {
                _isDragging = false;
                if (!_pointerStartedOverUi && touch.phase == TouchPhase.Ended)
                {
                    EvaluateTapOrDoubleTap(touch.position);
                }
            }
        }

        private void HandleMouseInput()
        {
            // Scroll wheel zoom in Unity Editor / Desktop testing
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f && !IsOverUI(-1))
            {
                StopFocusAnimation();
                float factor = 1f - scroll * 0.12f * mouseWheelZoomSpeed;
                ZoomAroundScreenPoint(Input.mousePosition, _cam.orthographicSize * factor);
                OnUserZoomedOrPanned?.Invoke();
            }

            if (Input.GetMouseButtonDown(0))
            {
                _pointerStartedOverUi = IsOverUI(-1);
                if (_pointerStartedOverUi) return;

                StopFocusAnimation();
                _isDragging = true;
                _pointerDownScreenPos = Input.mousePosition;
                _lastPointerScreenPos = Input.mousePosition;
                _pointerDownTime = Time.unscaledTime;
                _panVelocity = Vector3.zero;
            }
            else if (Input.GetMouseButton(0) && _isDragging && !_pointerStartedOverUi)
            {
                Vector2 curr = Input.mousePosition;
                if ((curr - _lastPointerScreenPos).sqrMagnitude > 0.5f)
                {
                    PanByScreenDelta(_lastPointerScreenPos, curr);
                    _lastPointerScreenPos = curr;
                }
            }
            else if (Input.GetMouseButtonUp(0) && _isDragging)
            {
                _isDragging = false;
                if (!_pointerStartedOverUi)
                {
                    EvaluateTapOrDoubleTap(Input.mousePosition);
                }
            }
        }

        private void PanByScreenDelta(Vector2 prevScreen, Vector2 currScreen)
        {
            Vector3 prevWorld = _cam.ScreenToWorldPoint(new Vector3(prevScreen.x, prevScreen.y, 10f));
            Vector3 currWorld = _cam.ScreenToWorldPoint(new Vector3(currScreen.x, currScreen.y, 10f));
            Vector3 delta = prevWorld - currWorld;
            delta.z = 0f;

            transform.position += delta;
            if (Time.deltaTime > 0.0001f)
            {
                _panVelocity = delta / Time.deltaTime;
            }
            ClampCameraPosition();

            float movePx = Vector2.Distance(_pointerDownScreenPos, currScreen);
            if (movePx > GetTapMoveThresholdPx())
            {
                OnUserZoomedOrPanned?.Invoke();
            }
        }

        private void EvaluateTapOrDoubleTap(Vector2 releasePos)
        {
            float duration = Time.unscaledTime - _pointerDownTime;
            float movePx = Vector2.Distance(_pointerDownScreenPos, releasePos);

            if (duration <= tapMaxDuration && movePx <= GetTapMoveThresholdPx())
            {
                _panVelocity = Vector3.zero;

                // Check double-tap for quick zoom toggle (only if it didn't hit a tap earlier — fire tap first,
                // and allow double-tap on empty background to zoom)
                float sinceLast = Time.unscaledTime - _lastTapTime;
                bool isDoubleTap = sinceLast < 0.30f && Vector2.Distance(_lastTapPos, releasePos) < GetTapMoveThresholdPx() * 2.5f;

                _lastTapTime = Time.unscaledTime;
                _lastTapPos = releasePos;

                // Fire scene tap first so tapping an item ALWAYS registers immediately
                bool hitItem = OnSceneTapped != null && OnSceneTapped.Invoke(releasePos);

                if (isDoubleTap && !hitItem)
                {
                    _lastTapTime = -10f;
                    Vector3 targetWorld = _cam.ScreenToWorldPoint(new Vector3(releasePos.x, releasePos.y, 10f));
                    targetWorld.z = -10f;
                    bool zoomedIn = _cam.orthographicSize < _maxOrthoSize * 0.72f;
                    float targetSize = zoomedIn ? _maxOrthoSize : Mathf.Max(_minOrthoSize, _maxOrthoSize / doubleTapZoomMultiplier);
                    StartFocusAnimation(targetWorld, targetSize, 0.32f);
                    OnUserZoomedOrPanned?.Invoke();
                }
            }
        }

        private float GetTapMoveThresholdPx()
        {
            float dpi = Screen.dpi > 40f ? Screen.dpi : 160f;
            return Mathf.Max(14f, tapMaxMoveInches * dpi);
        }

        private void ZoomAroundScreenPoint(Vector2 screenPoint, float targetOrthoSize)
        {
            Vector3 worldBefore = _cam.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10f));
            _cam.orthographicSize = Mathf.Clamp(targetOrthoSize, _minOrthoSize, _maxOrthoSize);
            Vector3 worldAfter = _cam.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10f));

            Vector3 shift = worldBefore - worldAfter;
            shift.z = 0f;
            transform.position += shift;
            ClampCameraPosition();
        }

        public void FocusOnWorldPoint(Vector3 worldPos, float zoomMultiplier = 2.0f, float duration = 0.55f)
        {
            float targetSize = Mathf.Clamp(_maxOrthoSize / Mathf.Max(1f, zoomMultiplier), _minOrthoSize, _maxOrthoSize);
            StartFocusAnimation(new Vector3(worldPos.x, worldPos.y, -10f), targetSize, duration);
        }

        public void ZoomOutToOverview(float duration = 0.7f)
        {
            StartFocusAnimation(new Vector3(_sceneBounds.center.x, _sceneBounds.center.y, -10f), _maxOrthoSize, duration);
        }

        private void StartFocusAnimation(Vector3 targetPos, float targetSize, float duration)
        {
            StopFocusAnimation();
            _panVelocity = Vector3.zero;
            _focusCoroutine = StartCoroutine(FocusRoutine(targetPos, targetSize, duration));
        }

        private void StopFocusAnimation()
        {
            if (_focusCoroutine != null)
            {
                StopCoroutine(_focusCoroutine);
                _focusCoroutine = null;
            }
        }

        private IEnumerator FocusRoutine(Vector3 targetPos, float targetSize, float duration)
        {
            Vector3 startPos = transform.position;
            float startSize = _cam.orthographicSize;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                _cam.orthographicSize = Mathf.Lerp(startSize, targetSize, eased);
                transform.position = Vector3.Lerp(startPos, targetPos, eased);
                ClampCameraPosition();
                yield return null;
            }

            _cam.orthographicSize = targetSize;
            transform.position = targetPos;
            ClampCameraPosition();
            _focusCoroutine = null;
        }

        private void ClampCameraPosition()
        {
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float minX = _sceneBounds.min.x + halfW;
            float maxX = _sceneBounds.max.x - halfW;
            float minY = _sceneBounds.min.y - bottomHudWorldMargin + halfH;
            float maxY = _sceneBounds.max.y + topHudWorldMargin - halfH;

            Vector3 pos = transform.position;
            pos.x = minX > maxX ? _sceneBounds.center.x : Mathf.Clamp(pos.x, minX, maxX);
            pos.y = minY > maxY ? _sceneBounds.center.y : Mathf.Clamp(pos.y, minY, maxY);
            pos.z = -10f;
            transform.position = pos;
        }

        private bool IsOverUI(int fingerId)
        {
            if (EventSystem.current == null) return false;
            return fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
        }
    }
}
