using Mumbai.Core;
using UnityEngine;

namespace Mumbai.World
{
    /// <summary>
    /// Monsoon weather system controlling road wetness (drives wet asphalt planar reflections
    /// and tire friction curves), camera-attached rain particles, coastal wind gusts, and fog density.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance { get; private set; }

        public WeatherType CurrentWeather { get; private set; } = WeatherType.CoastalMist;
        public float RoadWetness { get; private set; } = 0.45f;
        public float FogDensityMultiplier { get; private set; } = 1.15f;
        public Vector3 WindVector { get; private set; } = new Vector3(3.2f, 0f, 1.4f);

        private float _targetWetness = 0.45f;
        private float _targetFogMul = 1.15f;
        private ParticleSystem _rainPS;
        private ParticleSystem.EmissionModule _rainEmission;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CreateRainParticles();
            SetWeather((WeatherType)Mathf.Clamp(SaveSystem.Current.settings.savedWeather, 0, 3), false);
        }

        private void CreateRainParticles()
        {
            var go = new GameObject("MonsoonRainDome");
            go.transform.SetParent(transform, false);
            _rainPS = go.AddComponent<ParticleSystem>();
            var main = _rainPS.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.85f;
            main.startSpeed = 24f;
            main.startSize = 0.08f;
            main.maxParticles = 1600;
            main.startColor = new Color(0.76f, 0.84f, 0.94f, 0.42f);

            var shape = _rainPS.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 44f);
            go.transform.rotation = Quaternion.Euler(90f, 12f, 0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.14f;
            renderer.lengthScale = 3.2f;
            renderer.material = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_RainStreak", new Color(0.72f, 0.82f, 0.96f), 1.0f);

            _rainEmission = _rainPS.emission;
            _rainEmission.rateOverTime = 0f;
            _rainPS.Play();
        }

        public void SetWeather(WeatherType weather, bool persist = true)
        {
            CurrentWeather = weather;
            switch (weather)
            {
                case WeatherType.GoldenClear:
                    _targetWetness = 0.12f;
                    _targetFogMul = 0.85f;
                    _rainEmission.rateOverTime = 0f;
                    break;
                case WeatherType.CoastalMist:
                    _targetWetness = 0.48f;
                    _targetFogMul = 1.25f;
                    _rainEmission.rateOverTime = 45f;
                    break;
                case WeatherType.MonsoonRain:
                    _targetWetness = 0.88f;
                    _targetFogMul = 1.48f;
                    _rainEmission.rateOverTime = GetScaledRainRate(650f);
                    break;
                case WeatherType.HeavyStorm:
                    _targetWetness = 1.0f;
                    _targetFogMul = 1.85f;
                    _rainEmission.rateOverTime = GetScaledRainRate(1150f);
                    break;
            }
            if (persist)
            {
                SaveSystem.Current.settings.savedWeather = (int)weather;
                SaveSystem.Save();
            }
            GameEvents.RaiseWeatherChanged(weather);
        }

        private float GetScaledRainRate(float baseRate)
        {
            if (QualitySettingsManager.Instance == null) return baseRate * 0.65f;
            float maxP = QualitySettingsManager.Instance.ActiveProfile.maxRainParticles;
            return Mathf.Min(baseRate, maxP);
        }

        private void Update()
        {
            RoadWetness = Mathf.Lerp(RoadWetness, _targetWetness, Time.deltaTime * 0.4f);
            FogDensityMultiplier = Mathf.Lerp(FogDensityMultiplier, _targetFogMul, Time.deltaTime * 0.4f);
            Shader.SetGlobalFloat("_MumbaiWetness", RoadWetness);

            float t = Time.time;
            float windBoost = CurrentWeather == WeatherType.HeavyStorm ? 2.4f : (CurrentWeather == WeatherType.MonsoonRain ? 1.5f : 0.85f);
            WindVector = new Vector3(
                (3.2f + Mathf.Sin(t * 0.7f) * 1.6f) * windBoost,
                0f,
                (1.1f + Mathf.Cos(t * 0.55f) * 1.1f) * windBoost);

            var cam = Camera.main;
            if (cam != null && _rainPS != null)
                _rainPS.transform.position = cam.transform.position + Vector3.up * 16f + cam.transform.forward * 10f;
        }
    }
}
