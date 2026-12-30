using Mumbai.Audio;
using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Gameplay;
using Mumbai.World;
using UnityEngine;
using UnityEngine.UI;

namespace Mumbai.UI
{
    public static class CityPanelsUI
    {
        public static void PopulateMinimapGraphic(RectTransform container, out RectTransform playerArrow)
        {
            // Arabian Sea band on West
            UITheme.CreatePanel(container, "SeaBand", new Color(0.06f, 0.24f, 0.36f, 0.9f),
                new Vector2(0, 0), new Vector2(0.28f, 1f), Vector2.zero, Vector2.zero, false);
            // District dots
            foreach (var d in WorldLayout.Districts)
            {
                float nx = Mathf.InverseLerp(-260f, 290f, d.center.x);
                float ny = Mathf.InverseLerp(-390f, 860f, d.center.z);
                var dot = UITheme.CreatePanel(container, $"Dot_{d.id}", UITheme.AmberGlow,
                    new Vector2(nx, ny), new Vector2(nx, ny), new Vector2(-4, -4), new Vector2(4, 4), false);
                dot.GetComponent<Image>().sprite = UITheme.CircleSprite;
            }
            var arrow = UITheme.CreatePanel(container, "PlayerArrow", UITheme.OrangeAccent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-7, -7), new Vector2(7, 7), false);
            arrow.GetComponent<Image>().sprite = UITheme.CircleSprite;
            playerArrow = arrow;
        }

        public static GameObject BuildPausePanel(Transform parent, UnityEngine.Events.UnityAction onResume,
            UnityEngine.Events.UnityAction onSettings, UnityEngine.Events.UnityAction onGarage, UnityEngine.Events.UnityAction onChar)
        {
            var dim = UITheme.CreatePanel(parent, "PausePanel", new Color(0.03f, 0.04f, 0.06f, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            var card = UITheme.CreatePanel(dim, "Card", UITheme.CharcoalBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280, -310), new Vector2(280, 310));
            card.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            UITheme.CreateText(card, "Header", "PAUSED", 38, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold)
                .rectTransform.offsetMax = new Vector2(0, -28);

            string[] names = { "RESUME", "GARAGE", "CHARACTER", "SETTINGS", "RESET VEHICLE", "MAIN MENU" };
            UnityEngine.Events.UnityAction[] acts = {
                onResume,
                () => { dim.gameObject.SetActive(false); onGarage?.Invoke(); },
                () => { dim.gameObject.SetActive(false); onChar?.Invoke(); },
                onSettings,
                () => { VehicleInteraction.Instance?.ActiveVehicle?.ResetUpright(); onResume?.Invoke(); },
                () => GameManager.Instance?.ReturnToMainMenu()
            };
            for (int i = 0; i < names.Length; i++)
            {
                UITheme.CreateStyledButton(card, $"Btn_{names[i]}", names[i], i == 0 ? UITheme.OrangeAccent : UITheme.GlassButton,
                    UITheme.AmberGlow, new Vector2(400, 62), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0, -96 - i * 76), acts[i], 22);
            }
            return dim.gameObject;
        }

        public static GameObject BuildSettingsPanel(Transform parent, UnityEngine.Events.UnityAction onClose)
        {
            var dim = UITheme.CreatePanel(parent, "SettingsPanel", new Color(0.03f, 0.04f, 0.06f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            var card = UITheme.CreatePanel(dim, "SettingsCard", UITheme.CharcoalBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -340), new Vector2(460, 340));
            card.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            UITheme.CreateText(card, "Header", "SETTINGS & GRAPHICS", 34, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold)
                .rectTransform.offsetMax = new Vector2(0, -22);

            // Graphics preset row (LOW / MEDIUM / HIGH / ULTRA)
            UITheme.CreateText(card, "GfxLbl", "Graphics Preset", 22, UITheme.TextMuted, TextAnchor.UpperLeft)
                .rectTransform.offsetMin = new Vector2(48, 0);
            string[] presets = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                UITheme.CreateStyledButton(card, $"Preset_{presets[i]}", presets[i], UITheme.GlassButton, UITheme.OrangeAccent,
                    new Vector2(180, 56), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-290 + i * 194, -108),
                    () => {
                        QualitySettingsManager.Instance?.ApplyPreset((GraphicsPreset)idx);
                        GameEvents.RaiseToast("Graphics", $"Preset set to {presets[idx]}", 1.8f);
                    }, 20);
            }

            // Auto-Recommend button
            UITheme.CreateStyledButton(card, "AutoPreset", "AUTO-RECOMMEND", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(280, 50), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -178),
                () => {
                    var rec = QualitySettingsManager.RecommendPreset();
                    QualitySettingsManager.Instance?.ApplyPreset(rec);
                    GameEvents.RaiseToast("Auto Quality", $"Recommended: {rec}", 2.2f);
                }, 18);

            // Weather controls
            WeatherType[] weathers = { WeatherType.GoldenClear, WeatherType.CoastalMist, WeatherType.MonsoonRain, WeatherType.HeavyStorm };
            string[] wLabels = { "CLEAR", "MIST", "RAIN", "STORM" };
            for (int i = 0; i < 4; i++)
            {
                var w = weathers[i];
                UITheme.CreateStyledButton(card, $"Weather_{wLabels[i]}", wLabels[i], UITheme.GlassButton, new Color(0.5f, 0.78f, 1f, 0.55f),
                    new Vector2(180, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-290 + i * 194, -264),
                    () => WeatherSystem.Instance?.SetWeather(w), 18);
            }

            // Time-of-day quick jumps
            float[] hours = { 6.5f, 12.5f, 17.6f, 21.5f };
            string[] hLabels = { "DAWN", "NOON", "GOLDEN HR", "NEON NIGHT" };
            for (int i = 0; i < 4; i++)
            {
                float h = hours[i];
                UITheme.CreateStyledButton(card, $"Time_{hLabels[i]}", hLabels[i], UITheme.GlassButton, UITheme.AmberGlow,
                    new Vector2(180, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-290 + i * 194, -334),
                    () => DayNightCycle.Instance?.SetHour(h), 17);
            }

            // Control mode toggle (Wheel / Joystick / Tilt)
            SteeringControlMode[] cModes = { SteeringControlMode.VirtualWheel, SteeringControlMode.Joystick, SteeringControlMode.Tilt };
            string[] cLabels = { "WHEEL", "JOYSTICK", "TILT" };
            for (int i = 0; i < 3; i++)
            {
                var cm = cModes[i];
                UITheme.CreateStyledButton(card, $"Ctrl_{cLabels[i]}", cLabels[i], UITheme.GlassButton, UITheme.OrangeAccent,
                    new Vector2(210, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-230 + i * 230, -408),
                    () => {
                        SaveSystem.Current.settings.steeringMode = (int)cm;
                        SaveSystem.Save();
                        GameEvents.RaiseSettingsChanged();
                        GameEvents.RaiseToast("Controls", $"Steering: {cm}", 1.8f);
                    }, 18);
            }

            // Toggles: Reflections, FPS counter, Audio mute
            UITheme.CreateStyledButton(card, "ToggleRefl", "REFLECTIONS", UITheme.GlassButton, new Color(1, 1, 1, 0.35f),
                new Vector2(220, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-240, -482),
                () => {
                    var s = SaveSystem.Current.settings;
                    s.enablePlanarReflections = !s.enablePlanarReflections;
                    SaveSystem.Save();
                    GameEvents.RaiseSettingsChanged();
                    GameEvents.RaiseToast("Reflections", s.enablePlanarReflections ? "Planar Reflections ON" : "Planar Reflections OFF", 1.8f);
                }, 17);
            UITheme.CreateStyledButton(card, "ToggleFPS", "FPS COUNTER", UITheme.GlassButton, new Color(1, 1, 1, 0.35f),
                new Vector2(220, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -482),
                () => {
                    SaveSystem.Current.settings.showFpsCounter = !SaveSystem.Current.settings.showFpsCounter;
                    SaveSystem.Save();
                }, 17);
            UITheme.CreateStyledButton(card, "ToggleAudio", "AUDIO VOL", UITheme.GlassButton, new Color(1, 1, 1, 0.35f),
                new Vector2(220, 52), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(240, -482),
                () => {
                    var s = SaveSystem.Current.settings;
                    s.masterVolume = s.masterVolume > 0.2f ? (s.masterVolume > 0.6f ? 0.5f : 0f) : 0.9f;
                    AudioManager.Instance?.ApplyVolumes();
                    SaveSystem.Save();
                    GameEvents.RaiseToast("Master Volume", $"{Mathf.RoundToInt(s.masterVolume * 100)}%", 1.4f);
                }, 17);

            UITheme.CreateStyledButton(card, "CloseBtn", "DONE", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(240, 60), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 32), onClose, 22);
            return dim.gameObject;
        }

        public static GameObject BuildFullMapPanel(Transform parent, UnityEngine.Events.UnityAction onClose)
        {
            var dim = UITheme.CreatePanel(parent, "FullMapPanel", new Color(0.03f, 0.04f, 0.06f, 0.88f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            var card = UITheme.CreatePanel(dim, "MapCard", UITheme.CharcoalBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-560, -340), new Vector2(560, 340));
            card.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            UITheme.CreateText(card, "Header", "MUMBAI-INSPIRED CITY MAP (TAP TO FAST TRAVEL)", 26, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold)
                .rectTransform.offsetMax = new Vector2(0, -18);

            // Stylized interactive district fast-travel grid
            for (int i = 0; i < WorldLayout.Districts.Length; i++)
            {
                var d = WorldLayout.Districts[i];
                int col = i % 2;
                int row = i / 2;
                UITheme.CreateStyledButton(card, $"FT_{d.id}", $"{d.displayName}\n<size=14>{d.tagline}</size>",
                    UITheme.GlassButton, UITheme.AmberGlow, new Vector2(490, 76),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(col == 0 ? -262 : 262, -92 - row * 94),
                    () => {
                        var v = VehicleInteraction.Instance?.ActiveVehicle;
                        var p = VehicleInteraction.Instance?.Player;
                        if (v != null)
                        {
                            v.transform.SetPositionAndRotation(d.fastTravelSpawn, Quaternion.Euler(0, d.fastTravelYaw, 0));
                            v.Body.linearVelocity = Vector3.zero;
                        }
                        else if (p != null)
                        {
                            p.transform.SetPositionAndRotation(d.fastTravelSpawn, Quaternion.Euler(0, d.fastTravelYaw, 0));
                        }
                        dim.gameObject.SetActive(false);
                        GameEvents.RaiseToast(d.displayName, "Arrived via Fast Travel", 2.2f);
                    }, 18);
            }

            UITheme.CreateStyledButton(card, "CloseBtn", "CLOSE MAP", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(240, 56), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), onClose, 20);
            return dim.gameObject;
        }

        public static GameObject BuildGaragePanel(Transform parent, UnityEngine.Events.UnityAction onDrive)
        {
            var dock = UITheme.CreatePanel(parent, "GaragePanel", UITheme.CharcoalBg,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(60, 24), new Vector2(-60, 250));
            dock.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;

            var nameTxt = UITheme.CreateText(dock, "VehName", "KAALI-PEELI CLASSIC TAXI", 28, UITheme.TextPrimary, TextAnchor.UpperCenter, FontStyle.Bold);
            nameTxt.rectTransform.offsetMax = new Vector2(0, -14);

            UITheme.CreateStyledButton(dock, "PrevVeh", "◀ PREV", UITheme.GlassButton, UITheme.OrangeAccent,
                new Vector2(150, 62), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28, 12),
                () => {
                    if (GarageManager.Instance != null)
                    {
                        var t = GarageManager.Instance.SelectVehicleByOffset(-1);
                        nameTxt.text = GameConstants.GetVehicleDisplayName(t).ToUpperInvariant();
                    }
                }, 20);
            UITheme.CreateStyledButton(dock, "NextVeh", "NEXT ▶", UITheme.GlassButton, UITheme.OrangeAccent,
                new Vector2(150, 62), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28, 12),
                () => {
                    if (GarageManager.Instance != null)
                    {
                        var t = GarageManager.Instance.SelectVehicleByOffset(1);
                        nameTxt.text = GameConstants.GetVehicleDisplayName(t).ToUpperInvariant();
                    }
                }, 20);

            // Paint swatches
            var swatches = new[] {
                new Color(0.97f, 0.76f, 0.08f), new Color(0.98f, 0.42f, 0.08f), new Color(0.82f, 0.12f, 0.10f),
                new Color(0.10f, 0.38f, 0.78f), new Color(0.12f, 0.52f, 0.36f), new Color(0.92f, 0.92f, 0.94f), new Color(0.14f, 0.15f, 0.18f)
            };
            for (int i = 0; i < swatches.Length; i++)
            {
                Color c = swatches[i];
                UITheme.CreateStyledButton(dock, $"Swatch_{i}", "", c, Color.white,
                    new Vector2(54, 44), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-220 + i * 74, 24), () => GarageManager.Instance?.ApplyPaintColor(c), 14);
            }

            // Upgrades & action row
            UITheme.CreateStyledButton(dock, "BtnRims", "RIMS", UITheme.GlassButton, new Color(1, 1, 1, 0.3f),
                new Vector2(150, 52), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-330, 18),
                () => GarageManager.Instance?.ToggleRimStyle(), 18);
            UITheme.CreateStyledButton(dock, "BtnTint", "TINT", UITheme.GlassButton, new Color(1, 1, 1, 0.3f),
                new Vector2(150, 52), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-166, 18),
                () => GarageManager.Instance?.CycleTint(), 18);
            UITheme.CreateStyledButton(dock, "BtnEngine", "UPGRADE ENG", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(180, 52), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(18, 18),
                () => GarageManager.Instance?.TryUpgradeEngine(), 18);
            UITheme.CreateStyledButton(dock, "BtnDrive", "DRIVE!", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(210, 58), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(236, 16),
                () => { if (GarageManager.Instance != null && GarageManager.Instance.TryUnlockOrDriveSelected()) onDrive?.Invoke(); }, 22);

            return dock.gameObject;
        }

        public static GameObject BuildCharacterPanel(Transform parent, UnityEngine.Events.UnityAction onDone)
        {
            var dock = UITheme.CreatePanel(parent, "CharacterPanel", UITheme.CharcoalBg,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(140, 24), new Vector2(-140, 210));
            dock.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            UITheme.CreateText(dock, "Header", "CHARACTER CUSTOMIZATION (REAL-TIME CLOTH)", 24, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold)
                .rectTransform.offsetMax = new Vector2(0, -14);

            Color[] outfitCols = { new Color(0.94f, 0.42f, 0.12f), new Color(0.14f, 0.48f, 0.78f), new Color(0.86f, 0.16f, 0.24f), new Color(0.18f, 0.56f, 0.34f), new Color(0.90f, 0.88f, 0.84f) };
            for (int i = 0; i < outfitCols.Length; i++)
            {
                Color c = outfitCols[i];
                UITheme.CreateStyledButton(dock, $"Top_{i}", "", c, Color.white,
                    new Vector2(54, 42), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-280 + i * 68, 12), () => {
                        SaveSystem.Current.character.TopColor = c;
                        VehicleInteraction.Instance?.Player?.ApplyLookCustomization(SaveSystem.Current.character);
                        SaveSystem.Save();
                    }, 12);
            }

            UITheme.CreateStyledButton(dock, "BtnScarf", "SCARF COLOR", UITheme.GlassButton, UITheme.AmberGlow,
                new Vector2(190, 50), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-120, 18), () => {
                    var ch = SaveSystem.Current.character;
                    ch.ClothColor = Random.ColorHSV(0f, 1f, 0.55f, 0.9f, 0.45f, 0.95f);
                    VehicleInteraction.Instance?.Player?.ApplyLookCustomization(ch);
                    SaveSystem.Save();
                }, 17);
            UITheme.CreateStyledButton(dock, "BtnShades", "SUNGLASSES", UITheme.GlassButton, new Color(1, 1, 1, 0.35f),
                new Vector2(180, 50), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(82, 18), () => {
                    var ch = SaveSystem.Current.character;
                    ch.sunglasses = !ch.sunglasses;
                    VehicleInteraction.Instance?.Player?.ApplyLookCustomization(ch);
                    SaveSystem.Save();
                }, 17);
            UITheme.CreateStyledButton(dock, "BtnDone", "SAVE & EXIT", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(190, 54), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(288, 16), onDone, 20);
            return dock.gameObject;
        }

        public static GameObject BuildMissionPanel(Transform parent, UnityEngine.Events.UnityAction onClose)
        {
            var dim = UITheme.CreatePanel(parent, "MissionPanel", new Color(0.03f, 0.04f, 0.06f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            var card = UITheme.CreatePanel(dim, "MissionCard", UITheme.CharcoalBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-460, -320), new Vector2(460, 320));
            card.gameObject.AddComponent<Outline>().effectColor = UITheme.OrangeAccent;
            UITheme.CreateText(card, "Header", "MUMBAI MISSIONS & CHALLENGES", 30, UITheme.OrangeAccent, TextAnchor.UpperCenter, FontStyle.Bold)
                .rectTransform.offsetMax = new Vector2(0, -18);

            if (MissionSystem.Instance != null)
            {
                var list = MissionSystem.Instance.Missions;
                for (int i = 0; i < list.Count; i++)
                {
                    var m = list[i];
                    string id = m.id;
                    bool done = SaveSystem.Current.completedMissions.Contains(id);
                    UITheme.CreateStyledButton(card, $"Mission_{id}",
                        $"{m.title}  •  ₹{m.rewardCredits:N0}{(done ? "  ✓" : "")}\n<size=14>{m.description}</size>",
                        UITheme.GlassButton, done ? Color.green : UITheme.AmberGlow,
                        new Vector2(820, 76), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0, -86 - i * 88),
                        () => { MissionSystem.Instance.StartMission(id); dim.gameObject.SetActive(false); }, 18);
                }
            }

            UITheme.CreateStyledButton(card, "CloseBtn", "CLOSE", UITheme.OrangeAccent, UITheme.AmberGlow,
                new Vector2(220, 54), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 26), onClose, 20);
            return dim.gameObject;
        }
    }
}
