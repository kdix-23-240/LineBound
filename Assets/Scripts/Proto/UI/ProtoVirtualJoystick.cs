using System;
using Proto.Core;
using ProtoInput.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
// UnityEngine.Input の名前衝突対策
using UniInput = UnityEngine.Input;

namespace Proto.Input
{
    /// <summary>
    /// バーチャルジョイスティック（フローティング、グローバル入力対応、待機中は非表示）
    /// </summary>
    public class ProtoVirtualJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [Header("Joystick Components")]
        [SerializeField] public RectTransform joystickBase;
        [SerializeField] public RectTransform joystickHandle;

        [Header("Joystick Settings")]
        [SerializeField] public float maxDistance = ProtoConstants.UI.DefaultJoystickMaxDistance;
        [SerializeField] public float deadZone = ProtoConstants.UI.DefaultJoystickDeadZone;
        [SerializeField] public bool snapToCenter = true;
        [SerializeField] public bool enableVisualFeedback = true;

        [Header("Capture Mode")]
        [SerializeField] public bool globalCapture = true;     // 画面全域を監視
        [SerializeField] public bool blockWhenOverUI = false;  // UI上では開始しない

        [Header("Visibility")]
        [SerializeField] public bool hideWhenReleased = true;  // 指を離したら非表示

        [Header("Input Manager")]
        [SerializeField] private ProtoInputManager inputManager;

        [Header("Events")]
        [SerializeField] private UnityEvent<Vector2> onJoystickValueChanged;
        [SerializeField] private UnityEvent onJoystickPressed;
        [SerializeField] private UnityEvent onJoystickReleased;

        // 内部状態
        private int currentPointerId = -1;
        private Vector2 joystickValue;
        private bool hasInitialized = false;

        // グローバル入力状態
        private int activeFingerId = -1;
        private bool mouseActive = false;
        private const int MouseFingerId = -999;

        // 位置・参照
        private Vector2 initialBaseAnchoredPos;
        public Vector2 JoystickCenter { get; private set; }
        private RectTransform baseParent;
        private Canvas rootCanvas;

        // 表示状態
        private bool visualsActive = true;

        // プロパティ
        public Vector2 JoystickValue => joystickValue;
        public bool IsPressed { get; private set; }

        // イベント
        public event Action<Vector2> JoystickValueChanged;
        public event Action JoystickPressed;
        public event Action JoystickReleased;

        private void Start()
        {
            InitializeJoystick();

            if (inputManager == null)
            {
                inputManager = FindObjectOfType<ProtoInputManager>();
                if (inputManager == null)
                {
                    ProtoLogger.LogWarning("InputManager not found! Joystick input will not be sent to InputManager.", this);
                }
                else
                {
                    ProtoLogger.LogUI("InputManager found and connected to joystick", this);
                }
            }
        }

        private void Update()
        {
            if (!globalCapture)
            {
                return;
            }

            if (!IsPressed)
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                if (UniInput.GetMouseButtonDown(0))
                {
                    if (blockWhenOverUI && EventSystem.current != null)
                    {
                        if (EventSystem.current.IsPointerOverGameObject() == true)
                        {
                            return;
                        }
                    }

                    BeginAtScreenPosition(UniInput.mousePosition, MouseFingerId);
                    mouseActive = true;
                    return;
                }
#endif
                if (UniInput.touchCount > 0)
                {
                    for (int i = 0; i < UniInput.touchCount; i++)
                    {
                        Touch t = UniInput.GetTouch(i);
                        if (t.phase == TouchPhase.Began)
                        {
                            if (blockWhenOverUI && EventSystem.current != null)
                            {
                                if (EventSystem.current.IsPointerOverGameObject(t.fingerId) == true)
                                {
                                    continue;
                                }
                            }

                            BeginAtScreenPosition(t.position, t.fingerId);
                            return;
                        }
                    }
                }
            }
            else
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                if (mouseActive)
                {
                    if (UniInput.GetMouseButton(0))
                    {
                        UpdateAtScreenPosition(UniInput.mousePosition);
                    }
                    else
                    {
                        EndInteraction();
                    }
                    return;
                }
#endif
                if (activeFingerId != -1)
                {
                    bool found = false;
                    for (int i = 0; i < UniInput.touchCount; i++)
                    {
                        Touch t = UniInput.GetTouch(i);
                        if (t.fingerId == activeFingerId)
                        {
                            found = true;
                            if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                            {
                                UpdateAtScreenPosition(t.position);
                            }
                            else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                            {
                                EndInteraction();
                            }
                            break;
                        }
                    }
                    if (!found)
                    {
                        EndInteraction();
                    }
                }
            }
        }

        //==================== 共通ロジック ====================

        private Camera GetUICamera()
        {
            if (rootCanvas == null)
            {
                return null;
            }
            if (rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                return null;
            }
            return rootCanvas.worldCamera;
        }

        private bool ScreenToLocal(RectTransform target, Vector2 screenPos, out Vector2 local)
        {
            Camera cam = GetUICamera();
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(target, screenPos, cam, out local);
        }

        private void BeginAtScreenPosition(Vector2 screenPos, int id)
        {
            if (!hasInitialized)
            {
                InitializeJoystick();
            }

            Vector2 localOnParent;
            if (!ScreenToLocal(baseParent, screenPos, out localOnParent))
            {
                return;
            }

            // 非表示中でも位置を先に更新してから表示する
            joystickBase.anchoredPosition = localOnParent;
            RecomputeCenterFromBaseRect();
            ResetJoystickHandle();

            if (hideWhenReleased)
            {
                SetVisualsActive(true);
            }

            IsPressed = true;
            activeFingerId = id;
            mouseActive = (id == MouseFingerId);

            ProtoLogger.LogUI($"BeginAtScreenPosition id={id}, localOnParent={localOnParent}", this);

            JoystickPressed?.Invoke();
            onJoystickPressed?.Invoke();
        }

        private void UpdateAtScreenPosition(Vector2 screenPos)
        {
            Vector2 localOnBase;
            if (!ScreenToLocal(joystickBase, screenPos, out localOnBase))
            {
                return;
            }

            Vector2 direction = localOnBase - JoystickCenter;
            float distance = direction.magnitude;

            if (distance > maxDistance)
            {
                direction = direction.normalized * maxDistance;
                distance = maxDistance;
            }

            float normalizedDistance = (maxDistance > 0.0f) ? (distance / maxDistance) : 0.0f;

            if (normalizedDistance < deadZone)
            {
                joystickValue = Vector2.zero;
                ResetJoystickHandle();
            }
            else
            {
                joystickValue = direction / maxDistance;
                if (enableVisualFeedback)
                {
                    joystickHandle.anchoredPosition = JoystickCenter + direction;
                }
            }

            JoystickValueChanged?.Invoke(joystickValue);
            onJoystickValueChanged?.Invoke(joystickValue);

            if (inputManager != null)
            {
                inputManager.SetJoystickInput(joystickValue);
            }
        }

        private void EndInteraction()
        {
            IsPressed = false;

            joystickValue = Vector2.zero;

            if (snapToCenter)
            {
                joystickBase.anchoredPosition = initialBaseAnchoredPos;
                RecomputeCenterFromBaseRect();
            }

            ResetJoystickHandle();

            if (inputManager != null)
            {
                inputManager.SetJoystickInput(Vector2.zero);
            }

            JoystickReleased?.Invoke();
            onJoystickReleased?.Invoke();

            if (hideWhenReleased)
            {
                SetVisualsActive(false);
            }

            activeFingerId = -1;
            mouseActive = false;
        }

        //==================== 初期化・ユーティリティ ====================

        public void InitializeJoystick()
        {
            if (joystickBase == null)
            {
                ProtoLogger.LogError("JoystickBase not assigned!", this);
                return;
            }
            if (joystickHandle == null)
            {
                ProtoLogger.LogError("JoystickHandle not assigned!", this);
                return;
            }

            baseParent = joystickBase.parent as RectTransform;
            if (baseParent == null)
            {
                ProtoLogger.LogError("joystickBase requires a RectTransform parent.", this);
                return;
            }

            rootCanvas = joystickBase.GetComponentInParent<Canvas>();
            if (rootCanvas == null)
            {
                ProtoLogger.LogError("Root Canvas not found.", this);
                return;
            }

            initialBaseAnchoredPos = joystickBase.anchoredPosition;
            RecomputeCenterFromBaseRect();
            ResetJoystickHandle();

            joystickValue = Vector2.zero;
            IsPressed = false;
            currentPointerId = -1;
            activeFingerId = -1;
            mouseActive = false;

            hasInitialized = true;

            // 初期表示状態
            if (hideWhenReleased)
            {
                SetVisualsActive(false);
            }
            else
            {
                SetVisualsActive(true);
            }

            ProtoLogger.LogUI(
                $"Initialized. maxDistance={maxDistance}, deadZone={deadZone}, center(Local)={JoystickCenter}, initialBasePos={initialBaseAnchoredPos}, hideWhenReleased={hideWhenReleased}",
                this
            );
        }

        private void RecomputeCenterFromBaseRect()
        {
            Rect r = joystickBase.rect;
            JoystickCenter = new Vector2(
                (0.5f - joystickBase.pivot.x) * r.width,
                (0.5f - joystickBase.pivot.y) * r.height
            );
        }

        private void ResetJoystickHandle()
        {
            if (joystickHandle != null)
            {
                joystickHandle.anchoredPosition = JoystickCenter;
            }
        }

        private void SetVisualsActive(bool active)
        {
            if (joystickBase != null && joystickBase.gameObject.activeSelf != active)
            {
                joystickBase.gameObject.SetActive(active);
            }
            if (joystickHandle != null && joystickHandle.gameObject.activeSelf != active)
            {
                joystickHandle.gameObject.SetActive(active);
            }
            visualsActive = active;
        }

        //==================== 従来の UI イベント ====================

        public void OnPointerDown(PointerEventData eventData)
        {
            if (globalCapture)
            {
                return;
            }

            if (currentPointerId != -1)
            {
                return;
            }

            currentPointerId = eventData.pointerId;
            IsPressed = true;

            Vector2 localOnParent;
            Camera uiCam = eventData.pressEventCamera != null ? eventData.pressEventCamera : GetUICamera();

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(baseParent, eventData.position, uiCam, out localOnParent))
            {
                joystickBase.anchoredPosition = localOnParent;
                RecomputeCenterFromBaseRect();
                ResetJoystickHandle();

                if (hideWhenReleased)
                {
                    SetVisualsActive(true);
                }
            }

            JoystickPressed?.Invoke();
            onJoystickPressed?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (globalCapture)
            {
                return;
            }

            if (!IsPressed || eventData.pointerId != currentPointerId)
            {
                return;
            }

            Vector2 localPoint;
            Camera uiCam = eventData.pressEventCamera != null ? eventData.pressEventCamera : GetUICamera();

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickBase, eventData.position, uiCam, out localPoint))
            {
                Vector2 direction = localPoint - JoystickCenter;
                float distance = direction.magnitude;

                if (distance > maxDistance)
                {
                    direction = direction.normalized * maxDistance;
                    distance = maxDistance;
                }

                float normalizedDistance = (maxDistance > 0.0f) ? (distance / maxDistance) : 0.0f;

                if (normalizedDistance < deadZone)
                {
                    joystickValue = Vector2.zero;
                    ResetJoystickHandle();
                }
                else
                {
                    joystickValue = direction / maxDistance;
                    if (enableVisualFeedback)
                    {
                        joystickHandle.anchoredPosition = JoystickCenter + direction;
                    }
                }

                JoystickValueChanged?.Invoke(joystickValue);
                onJoystickValueChanged?.Invoke(joystickValue);

                if (inputManager != null)
                {
                    inputManager.SetJoystickInput(joystickValue);
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (globalCapture)
            {
                return;
            }

            if (eventData.pointerId != currentPointerId)
            {
                return;
            }

            currentPointerId = -1;
            EndInteraction();
        }

        //==================== 公開ユーティリティ ====================

        public void UpdateSettings(float newMaxDistance, float newDeadZone, bool newSnapToCenter)
        {
            maxDistance = newMaxDistance;
            deadZone = newDeadZone;
            snapToCenter = newSnapToCenter;
        }

        public void ResetJoystick()
        {
            EndInteraction();
        }

        public void SetJoystickEnabled(bool enabled)
        {
            this.enabled = enabled;
            if (!enabled)
            {
                EndInteraction();
            }
        }

        public Vector2 GetJoystickDirection()
        {
            return joystickValue.sqrMagnitude > 0.0f ? joystickValue.normalized : Vector2.zero;
        }

        public Vector2 GetJoystickValue()
        {
            return joystickValue;
        }

        public float GetJoystickMagnitude()
        {
            return joystickValue.magnitude;
        }

        public bool IsJoystickActive()
        {
            return joystickValue.magnitude > deadZone;
        }
    }
}
