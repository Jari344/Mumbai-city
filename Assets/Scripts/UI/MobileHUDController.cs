using Mumbai.CameraRig;
using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Gameplay;
using Mumbai.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Mumbai.UI
{
    /// <summary>
    /// Complete landscape responsive Mobile HUD with dark charcoal transparent glass & orange accents.
    /// Zero overlapping controls, safe-area aware, multi-touch ready.
    /// LEFT: Switchable Virtual Steering Wheel OR Smooth Joystick (also moves player on foot).
    /// RIGHT: Accelerator, Brake, Reverse, Handbrake, Camera Switch, Horn, Headlights, Jump.
    /// TOP/CENTER: Enter/Exit, Pause, Map, Missions, Speedometer, Gear Indicator, District Banner.
    /// </summary>
    public class MobileHUDController : MonoBehaviour
    {
        private GameObject _hudGroup;
        private VirtualSteeringWheel _wheelCtrl;
        private VirtualJoystick _joystickCtrl;
        private GameObject _wheelGO, _joystickGO;
        private TouchPedalButton _gasBtn, _brakeBtn, _handbrakeBtn;
        private GameObject _drivingButtonsGO, _onFootButtonsGO;
        private Text _speedTxt, _gearTxt, _districtTxt, _missionTxt, _creditsTxt, _fpsTxt, _enterLabel, _toastTitle, _toastBody;
        private GameObject _toastBox;
        private float _toastTimer;
        private Image _rpmFill;

        private GameObject _pausePanel, _settingsPanel, _mapPanel, _garagePanel, _charPanel, _missionPanel;
        private RectTransform _minimapArrow;

        private void Start()
        {
            UITheme.EnsureEventSystem();
            BuildHUD();

            GameEvents.OnDistrictEntered += HandleDistrictEntered;
            GameEvents.OnToast += ShowToast;
            GameEvents.OnSettingsChanged += RefreshControlMode;
            GameEvents.OnCreditsChanged += HandleCreditsChanged;
            GameEvents.OnGameStateChanged += HandleGameState;

            RefreshControlMode();
            HandleGameState(GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.FreeRoam);
        }

        private void OnDestroy()
        {
            GameEvents.OnDistrictEntered -= HandleDistrictEntered;
            GameEvents.OnToast -= ShowToast;
            GameEvents.OnSettingsChanged -= RefreshControlMode;
            GameEvents.OnCreditsChanged -= HandleCreditsChanged;
            GameEvents.OnGameStateChanged -= HandleGameState;
        }

        private void HandleDistrictEntered(DistrictId d)
        {
            if (_districtTxt != null) _districtTxt.text = WorldLayout.GetInfo(d).displayName.ToUpperInvariant();
        }

        private void HandleCreditsChanged(int c)
        {
            if (_creditsTxt != null) _creditsTxt.text = $"₹ {c:N0}";
        }

        private void BuildHUD()
        {
            var canvas = UITheme.CreateOverlayCanvas("MobileHUDCanvas", 30);
            var safeGO = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGO.transform.SetParent(canvas.transform, false);
            var safeRT = safeGO.GetComponent<RectTransform>();
            safeRT.anchorMin = Vector2.zero; safeRT.anchorMax = Vector2.one;
            safeRT.offsetMin = Vector2.zero; safeRT.offsetMax = Vector2.zero;
            ApplySafeArea(safeRT);

            _hudGroup = new GameObject("HUDGroup", typeof(RectTransform));
            _hudGroup.transform.SetParent(safeRT, false);
            var hgRT = _hudGroup.GetComponent<RectTransform>();
            hgRT.anchorMin = Vector2.zero; hgRT.anchorMax = Vector2.one;
            hgRT.offsetMin = Vector2.zero; hgRT.offsetMax = Vector2.zero;

            // --- TOP BAR: District, Credits, Minimap, Pause/Map/Missions ---
            var distPill = UITheme.CreatePanel(_hudGroup.transform, "DistrictPill", UITheme.GlassPanel,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240, -76), new Vector2(240, -18));
            _districtTxt = UITheme.CreateText(distPill, "DistrictTxt", "MARINE DRIVE", 22, UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);

            var credPill = UITheme.CreatePanel(_hudGroup.transform, "CreditsPill", UITheme.GlassPanel,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220, -72), new Vector2(410, -20));
            _creditsTxt = UITheme.CreateText(credPill, "CreditsTxt", $"₹ {SaveSystem.Current.credits:N0}", 21, UITheme.AmberGlow, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Live Mini-map top-left clickable to open Full-Screen Map
            var mmRT = UITheme.CreatePanel(_hudGroup.transform, "MiniMapBox", new Color(0.05f, 0.08f, 0.11f, 0.86f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22, -202), new Vector2(202, -22));
            var mmBtn = mmRT.gameObject.AddComponent<Button>();
            mmBtn.onClick.AddListener(() => TogglePanel(_mapPanel));
            CityPanelsUI.PopulateMinimapGraphic(mmRT, out _minimapArrow);

            // FPS Counter pill (toggled in Settings)
            var fpsRT = UITheme.CreatePanel(_hudGroup.transform, "FpsBadge", UITheme.GlassPanel,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220, -118), new Vector2(360, -78));
            _fpsTxt = UITheme.CreateText(fpsRT, "FpsTxt", "60 FPS", 17, UITheme.OrangeAccent, TextAnchor.MiddleCenter, FontStyle.Bold);

            // Top-right Utility buttons
            UITheme.CreateStyledButton(_hudGroup.transform, "BtnPause", "PAUSE", UITheme.GlassButton, UITheme.OrangeAccent,
                new Vector2(118, 56), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -22), () => TogglePause(), 18);
            UITheme.CreateStyledButton(_hudGroup.transform, "BtnMap", "MAP", UITheme.GlassButton, new Color(1, 1, 1, 0.3f),
                new Vector2(96, 56), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-154, -22), () => TogglePanel(_mapPanel), 18);
            UITheme.CreateStyledButton(_hudGroup.transform, "BtnMissions", "MISSIONS", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(138, 56), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-262, -22), () => TogglePanel(_missionPanel), 18);
            UITheme.CreateStyledButton(_hudGroup.transform, "BtnGarage", "GARAGE", UITheme.GlassButton, UITheme.OrangeAccent,
                new Vector2(124, 56), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-412, -22), () => OpenGarage(), 18);

            // Active Mission Banner
            var mBanner = UITheme.CreatePanel(_hudGroup.transform, "MissionBanner", new Color(0.10f, 0.06f, 0.02f, 0.72f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-290, -124), new Vector2(290, -82));
            _missionTxt = UITheme.CreateText(mBanner, "MissionTxt", "", 19, UITheme.AmberGlow, TextAnchor.MiddleCenter, FontStyle.Bold);
            mBanner.gameObject.SetActive(false);

            // --- LEFT SIDE: Steering Wheel & Joystick ---
            _wheelGO = new GameObject("SteeringWheelTouch", typeof(RectTransform), typeof(Image), typeof(VirtualSteeringWheel));
            _wheelGO.transform.SetParent(_hudGroup.transform, false);
            var wRT = _wheelGO.GetComponent<RectTransform>();
            wRT.anchorMin = new Vector2(0, 0); wRT.anchorMax = new Vector2(0, 0);
            wRT.pivot = new Vector2(0.5f, 0.5f);
            wRT.sizeDelta = new Vector2(270, 270);
            wRT.anchoredPosition = new Vector2(190, 178);
            var wImg = _wheelGO.GetComponent<Image>();
            wImg.sprite = UITheme.SteeringWheelSprite;
            wImg.color = new Color(1, 1, 1, 0.85f);
            _wheelCtrl = _wheelGO.GetComponent<VirtualSteeringWheel>();
            _wheelCtrl.Bind(wRT);

            var joyBgRT = UITheme.CreatePanel(_hudGroup.transform, "JoystickBase", new Color(0.08f, 0.10f, 0.14f, 0.65f),
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 56), new Vector2(306, 306), false);
            joyBgRT.GetComponent<Image>().sprite = UITheme.CircleSprite;
            var joyKnobRT = UITheme.CreatePanel(joyBgRT, "Knob", UITheme.OrangeAccent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46, -46), new Vector2(46, 46), false);
            joyKnobRT.GetComponent<Image>().sprite = UITheme.CircleSprite;
            _joystickCtrl = joyBgRT.gameObject.AddComponent<VirtualJoystick>();
            _joystickCtrl.Bind(joyBgRT, joyKnobRT);
            _joystickGO = joyBgRT.gameObject;

            // --- CENTER-BOTTOM: Speedometer & Gear Indicator ---
            var speedo = UITheme.CreatePanel(_hudGroup.transform, "SpeedometerCard", UITheme.GlassPanel,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-132, 26), new Vector2(132, 134));
            _speedTxt = UITheme.CreateText(speedo, "SpeedTxt", "0", 56, UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            _speedTxt.rectTransform.offsetMin = new Vector2(-40, 16);
            _speedTxt.rectTransform.offsetMax = new Vector2(0, 0);
            UITheme.CreateText(speedo, "KmhLbl", "KM/H", 16, UITheme.TextMuted, TextAnchor.LowerCenter, FontStyle.Bold)
                .rectTransform.offsetMin = new Vector2(-40, 10);
            var gearPill = UITheme.CreatePanel(speedo, "GearBadge", UITheme.OrangeAccent,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-78, -32), new Vector2(-16, 32));
            _gearTxt = UITheme.CreateText(gearPill, "GearTxt", "N", 30, UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            var rpmTrack = UITheme.CreatePanel(speedo, "RpmTrack", new Color(0.2f, 0.22f, 0.26f, 0.8f),
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.11f), Vector2.zero, Vector2.zero);
            _rpmFill = UITheme.CreatePanel(rpmTrack, "RpmFill", UITheme.AmberGlow,
                new Vector2(0, 0), new Vector2(0.2f, 1), Vector2.zero, Vector2.zero).GetComponent<Image>();

            // Enter / Exit button (always accessible!)
            var enterBtn = UITheme.CreateStyledButton(_hudGroup.transform, "BtnEnterExit", "EXIT VEHICLE", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(168, 56), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 152),
                () => { if (VehicleInteraction.Instance != null) VehicleInteraction.Instance.ToggleEnterExit(); }, 18);
            _enterLabel = enterBtn.GetComponentInChildren<Text>();

            // --- RIGHT SIDE: Driving Controls ---
            _drivingButtonsGO = new GameObject("DrivingControls", typeof(RectTransform));
            _drivingButtonsGO.transform.SetParent(_hudGroup.transform, false);
            var dbRT = _drivingButtonsGO.GetComponent<RectTransform>();
            dbRT.anchorMin = Vector2.zero; dbRT.anchorMax = Vector2.one;
            dbRT.offsetMin = Vector2.zero; dbRT.offsetMax = Vector2.zero;

            _gasBtn = CreatePedal(_drivingButtonsGO.transform, "BtnGas", "GAS", new Color(0.14f, 0.56f, 0.24f, 0.78f), new Vector2(150, 210), new Vector2(-108, 134));
            _brakeBtn = CreatePedal(_drivingButtonsGO.transform, "BtnBrake", "BRAKE", new Color(0.76f, 0.16f, 0.12f, 0.78f), new Vector2(138, 148), new Vector2(-282, 108));
            _handbrakeBtn = CreatePedal(_drivingButtonsGO.transform, "BtnHandbrake", "DRIFT\nHB", UITheme.GlassButton, new Vector2(118, 92), new Vector2(-438, 86));

            UITheme.CreateStyledButton(_drivingButtonsGO.transform, "BtnReverse", "REV", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(118, 66), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-282, 276),
                () => { VehicleInteraction.Instance?.ActiveVehicle?.ToggleReverse(); }, 20);
            UITheme.CreateStyledButton(_drivingButtonsGO.transform, "BtnCam", "CAM", UITheme.GlassButton, new Color(1, 1, 1, 0.35f),
                new Vector2(106, 62), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-150, 366),
                () => { CameraController.Instance?.CycleCameraMode(); }, 18);
            UITheme.CreateStyledButton(_drivingButtonsGO.transform, "BtnHorn", "HORN", UITheme.GlassButton, UITheme.OrangeAccent,
                new Vector2(106, 62), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-276, 366),
                () => { VehicleInteraction.Instance?.ActiveVehicle?.HonkHorn(); VehicleInteraction.Instance?.ActiveTrain?.Honk(); }, 18);
            UITheme.CreateStyledButton(_drivingButtonsGO.transform, "BtnLights", "LIGHTS", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(112, 62), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-404, 366),
                () => { VehicleInteraction.Instance?.ActiveVehicle?.ToggleHeadlights(); }, 18);

            // On-Foot right-side buttons (Jump + Sprint toggle)
            _onFootButtonsGO = new GameObject("OnFootControls", typeof(RectTransform));
            _onFootButtonsGO.transform.SetParent(_hudGroup.transform, false);
            var obRT = _onFootButtonsGO.GetComponent<RectTransform>();
            obRT.anchorMin = Vector2.zero; obRT.anchorMax = Vector2.one;
            obRT.offsetMin = Vector2.zero; obRT.offsetMax = Vector2.zero;
            UITheme.CreateStyledButton(_onFootButtonsGO.transform, "BtnJump", "JUMP", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(148, 128), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-92, 92),
                () => { VehicleInteraction.Instance?.Player?.RequestJump(); }, 24);
            _onFootButtonsGO.SetActive(false);

            // Toast notification banner
            var toastRT = UITheme.CreatePanel(safeRT, "ToastBox", new Color(0.06f, 0.07f, 0.09f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260, -206), new Vector2(260, -132));
            toastRT.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            _toastTitle = UITheme.CreateText(toastRT, "ToastTitle", "", 22, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold);
            _toastTitle.rectTransform.offsetMax = new Vector2(0, -8);
            _toastBody = UITheme.CreateText(toastRT, "ToastBody", "", 18, UITheme.TextPrimary, TextAnchor.LowerCenter);
            _toastBody.rectTransform.offsetMin = new Vector2(10, 8);
            _toastBox = toastRT.gameObject;
            _toastBox.SetActive(false);

            // Overlay modal panels
            _pausePanel = CityPanelsUI.BuildPausePanel(safeRT, () => TogglePause(), () => TogglePanel(_settingsPanel), () => OpenGarage(), () => OpenCharacter());
            _settingsPanel = CityPanelsUI.BuildSettingsPanel(safeRT, () => _settingsPanel.SetActive(false));
            _mapPanel = CityPanelsUI.BuildFullMapPanel(safeRT, () => _mapPanel.SetActive(false));
            _garagePanel = CityPanelsUI.BuildGaragePanel(safeRT, () => GarageManager.Instance?.CloseGarage());
            _charPanel = CityPanelsUI.BuildCharacterPanel(safeRT, () => CloseCharacter());
            _missionPanel = CityPanelsUI.BuildMissionPanel(safeRT, () => _missionPanel.SetActive(false));

            _pausePanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _mapPanel.SetActive(false);
            _garagePanel.SetActive(false);
            _charPanel.SetActive(false);
            _missionPanel.SetActive(false);
        }

        private TouchPedalButton CreatePedal(Transform parent, string name, string label, Color col, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TouchPedalButton), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = UITheme.RoundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            go.GetComponent<Outline>().effectColor = new Color(1, 1, 1, 0.25f);
            UITheme.CreateText(go.transform, "Lbl", label, 24, UITheme.TextPrimary, TextAnchor.MiddleCenter, FontStyle.Bold);
            var p = go.GetComponent<TouchPedalButton>();
            p.Setup(img, col);
            return p;
        }

        private void ApplySafeArea(RectTransform rt)
        {
            var sa = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            rt.anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
        }

        private void RefreshControlMode()
        {
            var mode = (SteeringControlMode)SaveSystem.Current.settings.steeringMode;
            bool inVeh = VehicleInteraction.Instance == null || VehicleInteraction.Instance.IsInVehicle;
            if (_wheelGO != null) _wheelGO.SetActive(inVeh && mode == SteeringControlMode.VirtualWheel);
            if (_joystickGO != null) _joystickGO.SetActive(!inVeh || mode == SteeringControlMode.Joystick);
        }

        private void HandleGameState(GameState state)
        {
            bool hudVisible = state == GameState.FreeRoam || state == GameState.Mission;
            if (_hudGroup != null) _hudGroup.SetActive(hudVisible);
            if (_pausePanel != null) _pausePanel.SetActive(state == GameState.Paused);
            if (_garagePanel != null) _garagePanel.SetActive(state == GameState.Garage);
            if (_charPanel != null) _charPanel.SetActive(state == GameState.CharacterCustomize);
        }

        private void TogglePause()
        {
            if (GameManager.Instance == null) return;
            bool isPaused = GameManager.Instance.CurrentState == GameState.Paused;
            GameManager.Instance.SetState(isPaused ? GameState.FreeRoam : GameState.Paused);
        }

        private void TogglePanel(GameObject panel)
        {
            if (panel == null) return;
            panel.SetActive(!panel.activeSelf);
        }

        private void OpenGarage() => GarageManager.Instance?.OpenGarage();

        private void OpenCharacter()
        {
            if (VehicleInteraction.Instance != null && VehicleInteraction.Instance.IsInVehicle)
                VehicleInteraction.Instance.ExitCurrent();
            GameManager.Instance?.SetState(GameState.CharacterCustomize);
            CameraController.Instance?.SetTurntable(true, VehicleInteraction.Instance?.Player?.transform, 3.6f);
        }

        private void CloseCharacter()
        {
            CameraController.Instance?.SetTurntable(false, null);
            GameManager.Instance?.SetState(GameState.FreeRoam);
            SaveSystem.Save();
        }

        private void ShowToast(string title, string msg, float duration)
        {
            if (_toastBox == null) return;
            _toastTitle.text = title;
            _toastBody.text = msg;
            _toastTimer = duration;
            _toastBox.SetActive(true);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) TogglePause();
                if (kb.mKey.wasPressedThisFrame) TogglePanel(_mapPanel);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }

            var inter = VehicleInteraction.Instance;
            bool inVeh = inter != null && inter.IsInVehicle;
            if (_drivingButtonsGO != null) _drivingButtonsGO.SetActive(inVeh);
            if (_onFootButtonsGO != null) _onFootButtonsGO.SetActive(!inVeh);

            RefreshControlMode();

            if (_enterLabel != null)
                _enterLabel.text = inVeh ? "EXIT VEHICLE" : (inter != null && (inter.NearbyVehicle != null || inter.NearbyTrain != null) ? "ENTER" : "ON FOOT");

            if (inVeh && inter.ActiveVehicle != null)
            {
                var v = inter.ActiveVehicle;
                var mode = (SteeringControlMode)SaveSystem.Current.settings.steeringMode;
                v.TouchSteer = mode == SteeringControlMode.VirtualWheel && _wheelCtrl != null ? _wheelCtrl.Value
                             : (mode == SteeringControlMode.Joystick && _joystickCtrl != null ? _joystickCtrl.Value.x : 0f);
                v.TouchThrottle = _gasBtn != null ? _gasBtn.Value : 0f;
                v.TouchBrake = _brakeBtn != null ? _brakeBtn.Value : 0f;
                v.TouchHandbrake = _handbrakeBtn != null && _handbrakeBtn.IsPressed;

                if (_speedTxt != null) _speedTxt.text = Mathf.RoundToInt(v.SpeedKmh).ToString();
                if (_gearTxt != null) _gearTxt.text = v.CurrentGear == -1 ? "R" : (v.CurrentGear == 0 ? "N" : v.CurrentGear.ToString());
                if (_rpmFill != null) _rpmFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp(v.RpmNormalized, 0.08f, 1f), 1f);
            }
            else if (inVeh && inter.ActiveTrain != null)
            {
                inter.ActiveTrain.TouchThrottle = _gasBtn != null ? _gasBtn.Value : 0f;
                inter.ActiveTrain.TouchBrake = _brakeBtn != null ? _brakeBtn.Value : 0f;
                if (_speedTxt != null) _speedTxt.text = Mathf.RoundToInt(inter.ActiveTrain.SpeedMps * 3.6f).ToString();
                if (_gearTxt != null) _gearTxt.text = "EMU";
            }
            else if (inter != null && inter.Player != null)
            {
                inter.Player.TouchMoveInput = _joystickCtrl != null ? _joystickCtrl.Value : Vector2.zero;
                if (_speedTxt != null) _speedTxt.text = "0";
                if (_gearTxt != null) _gearTxt.text = "FT";
            }

            if (_missionTxt != null && MissionSystem.Instance != null)
            {
                bool active = MissionSystem.Instance.IsMissionActive;
                _missionTxt.transform.parent.gameObject.SetActive(active);
                if (active) _missionTxt.text = MissionSystem.Instance.GetHudStatusText();
            }

            if (_fpsTxt != null && QualitySettingsManager.Instance != null)
            {
                bool showFps = SaveSystem.Current.settings.showFpsCounter;
                _fpsTxt.transform.parent.gameObject.SetActive(showFps);
                if (showFps) _fpsTxt.text = $"{Mathf.RoundToInt(QualitySettingsManager.Instance.SmoothedFps)} FPS";
            }

            // Update mini-map player arrow
            if (_minimapArrow != null && inter != null)
            {
                Transform focus = inter.ActiveVehicle != null ? inter.ActiveVehicle.transform
                                : (inter.ActiveTrain != null ? inter.ActiveTrain.transform : inter.Player?.transform);
                if (focus != null)
                {
                    float nx = Mathf.InverseLerp(-260f, 290f, focus.position.x);
                    float ny = Mathf.InverseLerp(-390f, 860f, focus.position.z);
                    _minimapArrow.anchorMin = _minimapArrow.anchorMax = new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
                    _minimapArrow.localEulerAngles = new Vector3(0, 0, -focus.eulerAngles.y);
                }
            }
        }
    }
}
