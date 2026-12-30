using Mumbai.Core;
using UnityEngine;

namespace Mumbai.World
{
    /// <summary>
    /// Golden-hour, daylight, sunset, and neon monsoon night lighting cycle.
    /// Drives directional sunlight/moonlight, ambient lighting, mobile-friendly atmospheric
    /// coastal fog, emissive window/neon intensity, and Queen's Necklace streetlamps.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Range(0f, 24f)] public float Hour = 17.6f; // Default: iconic golden-hour sunset
        public float HoursPerRealMinute = 0.35f;
        public bool AutoCycle = true;

        private Light _sun;
        private float _nightIntensity;
        private Camera _mainCam;

        public float NightIntensity => _nightIntensity;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Hour = SaveSystem.Current.settings.savedTimeOfDay;
            AutoCycle = SaveSystem.Current.settings.autoCycleTime;
        }

        private void Start()
        {
            FindOrCreateSun();
            ApplyLighting();
        }

        private void FindOrCreateSun()
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional) { _sun = l; break; }
            }
            if (_sun == null)
            {
                var go = new GameObject("SunLight");
                _sun = go.AddComponent<Light>();
                _sun.type = LightType.Directional;
                _sun.shadows = LightShadows.Soft;
                _sun.shadowStrength = 0.78f;
            }
            _mainCam = Camera.main;
        }

        public void SetHour(float hour)
        {
            Hour = Mathf.Repeat(hour, 24f);
            SaveSystem.Current.settings.savedTimeOfDay = Hour;
            ApplyLighting();
            GameEvents.RaiseTimeOfDayChanged(Hour);
        }

        private void Update()
        {
            if (AutoCycle && GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Paused)
                Hour = Mathf.Repeat(Hour + (Time.deltaTime / 60f) * HoursPerRealMinute, 24f);
            ApplyLighting();
        }

        private void ApplyLighting()
        {
            if (_sun == null) FindOrCreateSun();
            if (_mainCam == null) _mainCam = Camera.main;

            // Sun elevation curve: peaks at 12:30, sets around 18:30 over the Arabian Sea (West)
            float sunAngle = (Hour - 6f) / 12f * 180f;
            float pitch = Mathf.Sin(sunAngle * Mathf.Deg2Rad) * 62f;
            float yaw = Mathf.Lerp(-85f, -265f, Mathf.InverseLerp(6f, 18f, Hour));
            bool isDay = pitch > -4f;

            if (_sun != null)
            {
                _sun.transform.rotation = isDay
                    ? Quaternion.Euler(Mathf.Max(6f, pitch), yaw, 0f)
                    : Quaternion.Euler(38f, 45f, 0f);

                float goldenFactor = Mathf.Clamp01(1f - Mathf.Abs(pitch - 11f) / 22f);
                if (isDay)
                {
                    Color dayCol = new Color(1.0f, 0.96f, 0.88f);
                    Color sunsetCol = new Color(1.0f, 0.56f, 0.24f);
                    _sun.color = Color.Lerp(dayCol, sunsetCol, goldenFactor);
                    _sun.intensity = Mathf.Lerp(0.45f, 1.85f, Mathf.Clamp01((pitch + 4f) / 28f));
                }
                else
                {
                    _sun.color = new Color(0.32f, 0.44f, 0.68f); // Cool monsoon moonlight
                    _sun.intensity = 0.36f;
                }
            }

            _nightIntensity = Mathf.Clamp01(1f - (pitch + 5f) / 20f);
            Shader.SetGlobalFloat("_MumbaiNightIntensity", _nightIntensity);

            // Fog / coastal atmospheric mist color blending
            Color skyDay = new Color(0.62f, 0.74f, 0.86f);
            Color skyGolden = new Color(0.84f, 0.48f, 0.28f);
            Color skyNight = new Color(0.05f, 0.07f, 0.13f);
            float gMix = Mathf.Clamp01(1f - Mathf.Abs(Hour - 17.8f) / 1.8f) + Mathf.Clamp01(1f - Mathf.Abs(Hour - 6.5f) / 1.5f);
            Color horizonCol = Color.Lerp(Color.Lerp(skyDay, skyGolden, Mathf.Clamp01(gMix)), skyNight, _nightIntensity);

            float fogMax = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile.fogMaxDistance
                : 360f;
            float weatherFogBoost = WeatherSystem.Instance != null ? WeatherSystem.Instance.FogDensityMultiplier : 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = horizonCol;
            RenderSettings.fogDensity = (0.0022f + (1f - fogMax / 900f) * 0.0018f) * weatherFogBoost;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.55f, 0.62f, 0.72f), new Color(0.11f, 0.14f, 0.24f), _nightIntensity);
            RenderSettings.ambientEquatorColor = horizonCol * 0.8f;
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.28f, 0.25f, 0.22f), new Color(0.07f, 0.06f, 0.08f), _nightIntensity);

            if (_mainCam != null)
            {
                _mainCam.clearFlags = CameraClearFlags.SolidColor;
                _mainCam.backgroundColor = horizonCol * 0.92f;
            }

            // Toggle Queen's Necklace street lamp point lights smoothly
            if (RoadNetwork.Instance != null)
            {
                float lampI = Mathf.Lerp(0.0f, 2.4f, _nightIntensity);
                var list = RoadNetwork.Instance.StreetLampLights;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null) list[i].intensity = lampI;
                }
            }
        }
    }
}
