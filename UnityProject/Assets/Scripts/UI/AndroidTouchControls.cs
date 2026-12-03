using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using ApexCab.Vehicle;

namespace ApexCab.UI
{
    /// <summary>
    /// Runtime-generated, resolution-independent mobile driving controls.
    /// Desktop keyboard controls remain available and the scene/prefab assets are untouched.
    /// </summary>
    public sealed class AndroidTouchControls : MonoBehaviour
    {
        public static bool ControlsEnabled { get; private set; }
        public static float Throttle { get; private set; }
        public static float Steer { get; private set; }
        public static bool HandbrakeHeld { get; private set; }
        public static bool NitroHeld { get; private set; }
        private static bool _leftHeld, _rightHeld, _accelerateHeld, _brakeHeld;

        public static void ClearInput()
        {
            _leftHeld = _rightHeld = _accelerateHeld = _brakeHeld = false;
            HandbrakeHeld = NitroHeld = false;
            RecalculateAxes();
        }

        private static void RecalculateAxes()
        {
            Steer = _leftHeld == _rightHeld ? 0f : (_leftHeld ? -1f : 1f);
            Throttle = _accelerateHeld == _brakeHeld ? 0f : (_accelerateHeld ? 1f : -1f);
        }

        private TaxiVehicleController _car;
        private TaxiCameraRig _camera;
        private TaxiHudController _hud;
        private Font _font;
        private Canvas _canvas;

        public void Initialize(TaxiVehicleController car, TaxiCameraRig cameraRig, TaxiHudController hud)
        {
            _car = car;
            _camera = cameraRig;
            _hud = hud;
        }

        private void Start()
        {
            if (!Application.isMobilePlatform && !Application.isEditor) return;
            ControlsEnabled = true;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            BuildDrivingControls();
            BuildUtilityControls();
        }

        private void OnDestroy()
        {
            ControlsEnabled = false;
            Throttle = Steer = 0f;
            HandbrakeHeld = NitroHeld = false;
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("ApexCab_TouchEventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }

        private void BuildCanvas()
        {
            var go = new GameObject("ApexCab_AndroidTouchHUD");
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 120;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        private void Update()
        {
            if (_canvas == null) return;
            var group = _canvas.GetComponent<CanvasGroup>();
            bool canDrive = _hud == null || !_hud.IsModalOpen;
            group.alpha = canDrive ? 1f : 0.22f;
            group.interactable = canDrive;
            group.blocksRaycasts = canDrive;
            if (!canDrive) ClearInput();
        }

        private void BuildDrivingControls()
        {
            // Steering cluster — lower left.
            CreateHoldButton("◀", new Vector2(0.075f, 0.16f), new Vector2(150f, 145f), HoldAction.Left, new Color(0.08f, 0.15f, 0.23f, 0.72f));
            CreateHoldButton("▶", new Vector2(0.205f, 0.16f), new Vector2(150f, 145f), HoldAction.Right, new Color(0.08f, 0.15f, 0.23f, 0.72f));

            // Pedals and boost — lower right.
            CreateHoldButton("BRAKE", new Vector2(0.715f, 0.16f), new Vector2(155f, 145f), HoldAction.Brake, new Color(0.55f, 0.16f, 0.12f, 0.78f));
            CreateHoldButton("ACCEL", new Vector2(0.885f, 0.16f), new Vector2(175f, 165f), HoldAction.Accelerate, new Color(0.10f, 0.43f, 0.24f, 0.82f));
            CreateHoldButton("DRIFT", new Vector2(0.735f, 0.355f), new Vector2(125f, 105f), HoldAction.Handbrake, new Color(0.30f, 0.22f, 0.48f, 0.78f));
            CreateHoldButton("NITRO", new Vector2(0.885f, 0.375f), new Vector2(135f, 110f), HoldAction.Nitro, new Color(0.10f, 0.34f, 0.58f, 0.82f));
        }

        private void BuildUtilityControls()
        {
            CreateActionButton("CAM", new Vector2(0.89f, 0.88f), new Vector2(112f, 72f), () => _camera?.CycleMode());
            CreateActionButton("HORN", new Vector2(0.755f, 0.88f), new Vector2(112f, 72f), () => _car?.PressHorn());
            CreateActionButton("GARAGE", new Vector2(0.62f, 0.88f), new Vector2(130f, 72f), () => _hud?.ToggleGarage());
            CreateActionButton("RECOVER", new Vector2(0.485f, 0.88f), new Vector2(130f, 72f), () => _car?.RecoverOrientation());
        }

        private enum HoldAction { Left, Right, Accelerate, Brake, Handbrake, Nitro }

        private sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public HoldAction Action;
            public void OnPointerDown(PointerEventData eventData) { Set(true); }
            public void OnPointerUp(PointerEventData eventData) { Set(false); }
            public void OnPointerExit(PointerEventData eventData) { Set(false); }

            private void Set(bool pressed)
            {
                switch (Action)
                {
                    case HoldAction.Left: _leftHeld = pressed; RecalculateAxes(); break;
                    case HoldAction.Right: _rightHeld = pressed; RecalculateAxes(); break;
                    case HoldAction.Accelerate: _accelerateHeld = pressed; RecalculateAxes(); break;
                    case HoldAction.Brake: _brakeHeld = pressed; RecalculateAxes(); break;
                    case HoldAction.Handbrake: HandbrakeHeld = pressed; break;
                    case HoldAction.Nitro: NitroHeld = pressed; break;
                }
            }
        }

        private void CreateHoldButton(string label, Vector2 anchor, Vector2 size, HoldAction action, Color color)
        {
            var button = CreateButtonBase(label, anchor, size, color);
            var hold = button.gameObject.AddComponent<HoldButton>();
            hold.Action = action;
        }

        private void CreateActionButton(string label, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var button = CreateButtonBase(label, anchor, size, new Color(0.08f, 0.12f, 0.18f, 0.72f));
            button.onClick.AddListener(action);
        }

        private Button CreateButtonBase(string label, Vector2 anchor, Vector2 size, Color color)
        {
            var go = new GameObject("Touch_" + label);
            go.transform.SetParent(_canvas.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;

            var image = go.AddComponent<Image>();
            image.color = color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.75f, 0.85f, 1f, 0.9f);
            colors.pressedColor = new Color(0.55f, 0.68f, 0.82f, 0.95f);
            button.colors = colors;

            var textGo = new GameObject("Label");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = _font;
            text.text = label;
            text.fontSize = label.Length > 4 ? 20 : 34;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(5f, 5f);
            textRt.offsetMax = new Vector2(-5f, -5f);
            return button;
        }
    }
}
