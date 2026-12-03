using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ApexCab.Core;
using ApexCab.Gameplay;
using ApexCab.Vehicle;
using ApexCab.World;

namespace ApexCab.UI
{
    /// <summary>
    /// Builds a sleek, zero-dependency UGUI HUD with live orthographic Minimap, Speedometer/Nitro cluster,
    /// Active Fare Dispatch card, Toast Banner, interactive 5-Car Fleet Garage (G), and Pause Menu (Esc).
    /// </summary>
    public class TaxiHudController : MonoBehaviour
    {
        private ApexCabGameManager _game;
        private Font _uiFont;

        // Top-Left Career Pill
        private Text _cashText;
        private Text _metaText;

        // Top-Center Fare Card
        private Text _fareTitleText;
        private Text _fareBodyText;
        private Text _fareTimerText;
        private Image _smoothBarFill;

        // Toast Notification
        private Text _toastText;
        private float _toastTimer;

        // Bottom-Right Telemetry
        private Text _speedText;
        private Text _gearText;
        private Text _carNameText;
        private Image _rpmFill;
        private Image _nitroFill;

        // Minimap Camera
        private Camera _minimapCam;
        private RenderTexture _minimapRt;
        private RawImage _minimapDisplay;

        // Modals
        private GameObject _garagePanel;
        private GameObject _pausePanel;
        private Text _garageHeaderCash;
        private Text _freeRoamBtnLabel;
        private readonly Text[] _carStatusLabels = new Text[5];
        private readonly Text[] _carActionLabels = new Text[5];
        private readonly Text[] _carUpgradeLabels = new Text[5];

        public bool IsModalOpen => (_garagePanel != null && _garagePanel.activeSelf) || (_pausePanel != null && _pausePanel.activeSelf);

        public void Initialize(ApexCabGameManager game)
        {
            _game = game;
            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null) _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

            EnsureEventSystem();
            BuildCanvas();
            BuildMinimapCamera();
        }

        public void ShowToast(string message, float duration = 4.2f)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            _toastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = duration;
        }

        public void ToggleGarage()
        {
            if (_garagePanel == null) return;
            bool next = !_garagePanel.activeSelf;
            if (_pausePanel != null) _pausePanel.SetActive(false);
            _garagePanel.SetActive(next);
            Time.timeScale = next ? 0f : 1f;
            if (next) RefreshGarageUi();
        }

        public void TogglePause()
        {
            if (_pausePanel == null) return;
            bool next = !_pausePanel.activeSelf;
            if (_garagePanel != null) _garagePanel.SetActive(false);
            _pausePanel.SetActive(next);
            Time.timeScale = next ? 0f : 1f;
        }

        private void Update()
        {
            if (_game == null) return;

            if (Input.GetKeyDown(KeyCode.G)) ToggleGarage();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_garagePanel != null && _garagePanel.activeSelf) ToggleGarage();
                else TogglePause();
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null)
                    _toastText.transform.parent.gameObject.SetActive(false);
            }

            UpdateLiveHud();
        }

        private void UpdateLiveHud()
        {
            var save = _game.SaveData;
            var car = _game.PlayerCar;
            var fareMgr = _game.FareManager;
            var city = _game.CityBuilder;
            var atmo = _game.Atmosphere;

            if (save != null && car != null)
            {
                _cashText.text = $"${save.cash:N0}";
                string district = city != null ? city.GetDistrictAt(car.transform.position) : "Metro City";
                string envTag = atmo != null ? $"{atmo.CurrentPreset}{(atmo.IsRaining ? " • RAIN" : "")}" : "";
                _metaText.text = $"★ {save.rating:F1}  •  Streak x{fareMgr.CurrentStreak}  •  {district}  •  {envTag}";
            }

            if (fareMgr != null && fareMgr.CurrentFare != null && car != null)
            {
                var f = fareMgr.CurrentFare;
                float dist = Vector3.Distance(car.transform.position, fareMgr.ActiveTargetPosition);
                bool pickingUp = fareMgr.State == FareState.SeekingPickup;
                _fareTitleText.text = pickingUp ? $"PICKUP • {f.ContractLabel}" : $"DROPOFF • {f.ContractLabel}";
                _fareTitleText.color = pickingUp ? new Color(0.28f, 1.0f, 0.56f) : new Color(0.24f, 0.88f, 1.0f);
                _fareBodyText.text = pickingUp
                    ? $"{f.PassengerName} waiting at {f.Pickup.Name} ({dist:F0}m)"
                    : $"Take {f.PassengerName} to {f.Dropoff.Name} ({dist:F0}m)  •  Base ${f.BasePayout}";
                _fareTimerText.text = pickingUp ? "DRIVE TO GREEN BEACON" : $"TIME {f.TimeRemaining:F1}s  |  RIDE {f.SmoothnessPercent:F0}%";
                _smoothBarFill.fillAmount = f.SmoothnessPercent / 100f;
                _smoothBarFill.color = f.SmoothnessPercent > 65f ? new Color(0.25f, 0.92f, 0.55f) : new Color(1.0f, 0.42f, 0.20f);
            }

            if (car != null && car.CurrentSpec != null)
            {
                _speedText.text = $"{Mathf.RoundToInt(car.SpeedKmh):000}";
                _gearText.text = car.CurrentGear == 0 ? "R" : $"G{car.CurrentGear}";
                _carNameText.text = $"{car.CurrentSpec.DisplayName}  ({car.CurrentSpec.FareMultiplier:F1}x)";
                _rpmFill.fillAmount = Mathf.Clamp01(car.NormalizedRpm);
                _nitroFill.fillAmount = Mathf.Clamp01(car.NitroAmount / 100f);
            }

            if (_minimapCam != null && car != null)
            {
                _minimapCam.transform.position = new Vector3(car.transform.position.x, 145f, car.transform.position.z);
                _minimapCam.transform.rotation = Quaternion.Euler(90f, car.transform.eulerAngles.y, 0f);
            }
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildMinimapCamera()
        {
            _minimapRt = new RenderTexture(256, 256, 16);
            var go = new GameObject("MinimapCamera");
            go.transform.SetParent(transform, false);
            _minimapCam = go.AddComponent<Camera>();
            _minimapCam.orthographic = true;
            _minimapCam.orthographicSize = 95f;
            _minimapCam.clearFlags = CameraClearFlags.SolidColor;
            _minimapCam.backgroundColor = new Color(0.06f, 0.08f, 0.13f);
            _minimapCam.targetTexture = _minimapRt;
            _minimapCam.depth = -10;
            if (_minimapDisplay != null) _minimapDisplay.texture = _minimapRt;
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("ApexCab_HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Color glassBg = new Color(0.05f, 0.07f, 0.12f, 0.80f);

            // Top-Left: Cash & District
            var tl = CreatePanel(canvasGo.transform, "TopLeftPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(460f, 92f), glassBg);
            _cashText = CreateText(tl.transform, "CashText", "$500", 34, TextAnchor.UpperLeft, new Color(1.0f, 0.82f, 0.22f), new Vector2(16f, -10f), new Vector2(420f, 42f));
            _metaText = CreateText(tl.transform, "MetaText", "★ 4.6  •  Metro City", 16, TextAnchor.LowerLeft, new Color(0.82f, 0.88f, 0.96f), new Vector2(16f, -54f), new Vector2(430f, 28f));

            // Top-Center: Active Fare Dispatch Card
            var tc = CreatePanel(canvasGo.transform, "FarePanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(560f, 106f), glassBg);
            _fareTitleText = CreateText(tc.transform, "FareTitle", "PICKUP • METRO EXPRESS", 17, TextAnchor.UpperCenter, new Color(0.28f, 1.0f, 0.56f), new Vector2(0f, -8f), new Vector2(540f, 26f));
            _fareBodyText = CreateText(tc.transform, "FareBody", "Seeking passenger...", 19, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, -36f), new Vector2(540f, 28f));
            _fareTimerText = CreateText(tc.transform, "FareTimer", "DRIVE TO GREEN BEACON", 15, TextAnchor.LowerCenter, new Color(1.0f, 0.86f, 0.35f), new Vector2(0f, -66f), new Vector2(540f, 22f));
            _smoothBarFill = CreateBar(tc.transform, "SmoothBar", new Vector2(20f, -94f), new Vector2(520f, 7f), new Color(0.25f, 0.92f, 0.55f));

            // Toast Banner
            var toast = CreatePanel(canvasGo.transform, "ToastPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(680f, 44f), new Color(0.08f, 0.26f, 0.22f, 0.92f));
            _toastText = CreateText(toast.transform, "ToastText", "", 19, TextAnchor.MiddleCenter, new Color(0.95f, 1.0f, 0.90f), new Vector2(0f, -4f), new Vector2(660f, 36f));
            toast.SetActive(false);

            // Top-Right: Live Minimap
            var tr = CreatePanel(canvasGo.transform, "MinimapFrame", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(216f, 216f), glassBg);
            var mapGo = new GameObject("MinimapRaw");
            mapGo.transform.SetParent(tr.transform, false);
            _minimapDisplay = mapGo.AddComponent<RawImage>();
            var mRect = mapGo.GetComponent<RectTransform>();
            mRect.anchorMin = Vector2.zero; mRect.anchorMax = Vector2.one;
            mRect.offsetMin = new Vector2(6f, 6f); mRect.offsetMax = new Vector2(-6f, -6f);

            // Player center marker on minimap
            var dot = new GameObject("MinimapPlayerDot");
            dot.transform.SetParent(tr.transform, false);
            var dotImg = dot.AddComponent<Image>();
            dotImg.color = new Color(1.0f, 0.82f, 0.12f);
            var dRect = dot.GetComponent<RectTransform>();
            dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0.5f);
            dRect.sizeDelta = new Vector2(10f, 10f);

            // Bottom-Right: Speedometer + RPM + Nitro
            var br = CreatePanel(canvasGo.transform, "SpeedoPanel", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(310f, 138f), glassBg);
            _speedText = CreateText(br.transform, "SpeedText", "000", 54, TextAnchor.UpperLeft, Color.white, new Vector2(18f, -10f), new Vector2(160f, 64f));
            CreateText(br.transform, "KmhLabel", "KM/H", 15, TextAnchor.UpperLeft, new Color(0.65f, 0.75f, 0.88f), new Vector2(142f, -44f), new Vector2(64f, 24f));
            _gearText = CreateText(br.transform, "GearText", "G1", 32, TextAnchor.UpperRight, new Color(1.0f, 0.80f, 0.18f), new Vector2(-18f, -16f), new Vector2(76f, 44f));
            _carNameText = CreateText(br.transform, "CarName", "Apex GT-S Coupe", 14, TextAnchor.UpperLeft, new Color(0.84f, 0.90f, 0.98f), new Vector2(18f, -74f), new Vector2(276f, 22f));
            _rpmFill = CreateBar(br.transform, "RpmBar", new Vector2(18f, -102f), new Vector2(274f, 9f), new Color(1.0f, 0.52f, 0.16f));
            _nitroFill = CreateBar(br.transform, "NitroBar", new Vector2(18f, -118f), new Vector2(274f, 9f), new Color(0.16f, 0.86f, 1.0f));

            // Bottom-Left: Compact Controls Bar
            var bl = CreatePanel(canvasGo.transform, "ControlsPanel", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(590f, 66f), glassBg);
            CreateText(bl.transform, "ControlsHint",
                "WASD Drive  •  SPACE Drift  •  SHIFT Nitro  •  G Garage (All 5 Cars)  •  1-5 Quick Swap\nC Camera  •  T Sunset/Night/Day  •  R Rain  •  L Lights  •  H Horn  •  F Unflip  •  ESC Pause",
                14, TextAnchor.MiddleLeft, new Color(0.84f, 0.90f, 0.96f), new Vector2(14f, -6f), new Vector2(564f, 54f));

            BuildGarageModal(canvasGo.transform);
            BuildPauseModal(canvasGo.transform);
        }

        private void BuildGarageModal(Transform canvasRoot)
        {
            _garagePanel = CreatePanel(canvasRoot, "GarageModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 620f), new Color(0.04f, 0.06f, 0.11f, 0.96f));
            CreateText(_garagePanel.transform, "Title", "APEX CAB FLEET GARAGE — ALL 5 CUSTOM GLB VEHICLES", 24, TextAnchor.UpperLeft, new Color(1.0f, 0.82f, 0.22f), new Vector2(28f, -20f), new Vector2(680f, 36f));
            _garageHeaderCash = CreateText(_garagePanel.transform, "HeaderCash", "$500", 22, TextAnchor.UpperRight, new Color(0.32f, 1.0f, 0.56f), new Vector2(-28f, -22f), new Vector2(200f, 34f));

            // Free-Roam All 5 Cars Toggle Button
            var frBtn = CreateButton(_garagePanel.transform, "FreeRoamToggle", "FREE-ROAM ALL 5 CARS: ON", new Vector2(28f, -66f), new Vector2(310f, 38f), new Color(0.14f, 0.44f, 0.36f), () =>
            {
                _game.ToggleFreeRoamAllCars();
                RefreshGarageUi();
            });
            _freeRoamBtnLabel = frBtn.GetComponentInChildren<Text>();

            CreateButton(_garagePanel.transform, "CloseGarageBtn", "RESUME DRIVING (G)", new Vector2(710f, -66f), new Vector2(222f, 38f), new Color(0.68f, 0.22f, 0.22f), ToggleGarage);

            for (int i = 0; i < VehicleCatalog.Fleet.Length; i++)
            {
                int idx = i;
                var spec = VehicleCatalog.Fleet[i];
                float y = -124f - i * 94f;
                var row = CreatePanel(_garagePanel.transform, "CarRow_" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(904f, 82f), new Color(0.10f, 0.14f, 0.22f, 0.92f));

                CreateText(row.transform, "Name", $"[{i + 1}] {spec.DisplayName}  —  {spec.Subtitle}", 18, TextAnchor.UpperLeft, spec.AccentColor, new Vector2(16f, -10f), new Vector2(540f, 28f));
                _carStatusLabels[i] = CreateText(row.transform, "Stats", "", 14, TextAnchor.LowerLeft, new Color(0.82f, 0.88f, 0.94f), new Vector2(16f, -44f), new Vector2(540f, 26f));

                var actBtn = CreateButton(row.transform, "ActionBtn", "DRIVE", new Vector2(575f, -20f), new Vector2(150f, 42f), new Color(0.18f, 0.56f, 0.88f), () =>
                {
                    _game.SelectOrBuyVehicle(idx);
                    RefreshGarageUi();
                });
                _carActionLabels[i] = actBtn.GetComponentInChildren<Text>();

                var upgBtn = CreateButton(row.transform, "UpgradeBtn", "TUNE +$400", new Vector2(738f, -20f), new Vector2(150f, 42f), new Color(0.76f, 0.52f, 0.12f), () =>
                {
                    _game.UpgradeVehicle(idx);
                    RefreshGarageUi();
                });
                _carUpgradeLabels[i] = upgBtn.GetComponentInChildren<Text>();
            }

            _garagePanel.SetActive(false);
        }

        private void RefreshGarageUi()
        {
            if (_game == null || _game.SaveData == null) return;
            var s = _game.SaveData;
            _garageHeaderCash.text = $"CASH: ${s.cash:N0}";
            _freeRoamBtnLabel.text = s.freeRoamAllCars ? "FREE-ROAM ALL 5 CARS: ON" : "CAREER UNLOCK MODE: ON";

            for (int i = 0; i < VehicleCatalog.Fleet.Length; i++)
            {
                var spec = VehicleCatalog.Fleet[i];
                bool unlocked = s.freeRoamAllCars || s.unlockedVehicles[i];
                bool active = s.activeVehicleIndex == i;
                int engLv = s.engineUpgrades[i];
                int upgCost = 400 + engLv * 350;

                _carStatusLabels[i].text = $"Top Speed: {spec.MaxSpeedKmh * (1f + engLv * 0.08f):F0} km/h  |  Fare Bonus: {spec.FareMultiplier:F2}x  |  Tune Lv.{engLv}/5";
                _carActionLabels[i].text = active ? "EQUIPPED" : (unlocked ? "DRIVE NOW" : $"BUY ${spec.UnlockCost:N0}");
                _carUpgradeLabels[i].text = engLv >= 5 ? "MAX TUNED" : $"TUNE ${upgCost}";
            }
        }

        private void BuildPauseModal(Transform canvasRoot)
        {
            _pausePanel = CreatePanel(canvasRoot, "PauseModal", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 380f), new Color(0.04f, 0.06f, 0.11f, 0.96f));
            CreateText(_pausePanel.transform, "PauseTitle", "APEX CAB: METRO FLEET", 24, TextAnchor.UpperCenter, new Color(1.0f, 0.82f, 0.22f), new Vector2(0f, -24f), new Vector2(400f, 36f));

            CreateButton(_pausePanel.transform, "ResumeBtn", "RESUME GAME", new Vector2(70f, -86f), new Vector2(300f, 44f), new Color(0.16f, 0.62f, 0.40f), TogglePause);
            CreateButton(_pausePanel.transform, "OpenGarageBtn", "OPEN 5-CAR FLEET GARAGE", new Vector2(70f, -142f), new Vector2(300f, 44f), new Color(0.18f, 0.50f, 0.84f), ToggleGarage);
            CreateButton(_pausePanel.transform, "CycleTimeBtn", "CYCLE TIME (SUNSET / NIGHT / DAY)", new Vector2(70f, -198f), new Vector2(300f, 44f), new Color(0.45f, 0.34f, 0.72f), () => _game.Atmosphere?.CycleTimePreset());
            CreateButton(_pausePanel.transform, "ToggleRainBtn", "TOGGLE NEON RAIN WEATHER", new Vector2(70f, -254f), new Vector2(300f, 44f), new Color(0.20f, 0.44f, 0.60f), () => _game.Atmosphere?.ToggleRain());
            CreateButton(_pausePanel.transform, "ResetSaveBtn", "RESET CAREER SAVE", new Vector2(70f, -310f), new Vector2(300f, 40f), new Color(0.68f, 0.20f, 0.20f), () =>
            {
                _game.ResetCareer();
                TogglePause();
            });

            _pausePanel.SetActive(false);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return go;
        }

        private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(align == TextAnchor.UpperRight || align == TextAnchor.MiddleRight ? 1f : (align == TextAnchor.UpperCenter || align == TextAnchor.MiddleCenter || align == TextAnchor.LowerCenter ? 0.5f : 0f), 1f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = rt.anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static Image CreateBar(Transform parent, string name, Vector2 pos, Vector2 size, Color fillCol)
        {
            var bg = CreatePanel(parent, name + "_BG", new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size, new Color(1f, 1f, 1f, 0.14f));
            var fillGo = new GameObject(name + "_Fill");
            fillGo.transform.SetParent(bg.transform, false);
            var img = fillGo.AddComponent<Image>();
            img.color = fillCol;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;
            var rt = fillGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return img;
        }

        private Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgCol, Action onClick)
        {
            var go = CreatePanel(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size, bgCol);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = label;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            var rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return btn;
        }
    }
}
