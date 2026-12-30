using UnityEngine;
using UnityEngine.Rendering;

namespace Mumbai.Core
{
    [System.Serializable]
    public struct QualityProfile
    {
        public GraphicsPreset preset;
        public int targetFps;
        public float renderScale;
        public float shadowDistance;
        public float lodBias;
        public int reflectionResolution;
        public float reflectionUpdateHz;
        public float trafficDensity;
        public float pedestrianDensity;
        public float worldChunkRadius;
        public int clothSubsteps;
        public float fogMaxDistance;
        public int maxRainParticles;
    }

    public class QualitySettingsManager : MonoBehaviour
    {
        public static QualitySettingsManager Instance { get; private set; }

        public GraphicsPreset CurrentPreset { get; private set; } = GraphicsPreset.Medium;
        public QualityProfile ActiveProfile { get; private set; }
        public float SmoothedFps { get; private set; } = 60f;
        public float CurrentDynamicScale { get; private set; } = 1f;

        private float _adaptiveTimer;
        private float _fpsAccum;
        private int _fpsFrames;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            var preset = (GraphicsPreset)Mathf.Clamp(SaveSystem.Current.settings.graphicsPreset, 0, 3);
            ApplyPreset(preset, false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f && dt < 1f)
            {
                _fpsAccum += 1f / dt;
                _fpsFrames++;
            }

            _adaptiveTimer += dt;
            if (_adaptiveTimer >= 1.5f && _fpsFrames > 0)
            {
                SmoothedFps = _fpsAccum / _fpsFrames;
                _fpsAccum = 0f;
                _fpsFrames = 0;
                _adaptiveTimer = 0f;
                UpdateDynamicResolution();
            }
        }

        public static GraphicsPreset RecommendPreset()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int vramMb = SystemInfo.graphicsMemorySize;
            int cores = SystemInfo.processorCount;

            if (Application.isEditor)
                return GraphicsPreset.High;

            if (ramMb >= 7500 && vramMb >= 3000 && cores >= 8)
                return GraphicsPreset.Ultra;
            if (ramMb >= 5500 && vramMb >= 2000 && cores >= 6)
                return GraphicsPreset.High;
            if (ramMb >= 3500 && cores >= 4)
                return GraphicsPreset.Medium;
            return GraphicsPreset.Low;
        }

        public static QualityProfile GetProfile(GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    return new QualityProfile
                    {
                        preset = GraphicsPreset.Low,
                        targetFps = 30,
                        renderScale = 0.72f,
                        shadowDistance = 32f,
                        lodBias = 0.7f,
                        reflectionResolution = 0,
                        reflectionUpdateHz = 0f,
                        trafficDensity = 0.45f,
                        pedestrianDensity = 0.35f,
                        worldChunkRadius = 320f,
                        clothSubsteps = 1,
                        fogMaxDistance = 240f,
                        maxRainParticles = 350
                    };
                case GraphicsPreset.Medium:
                    return new QualityProfile
                    {
                        preset = GraphicsPreset.Medium,
                        targetFps = 45,
                        renderScale = 0.85f,
                        shadowDistance = 68f,
                        lodBias = 1.0f,
                        reflectionResolution = 256,
                        reflectionUpdateHz = 15f,
                        trafficDensity = 0.75f,
                        pedestrianDensity = 0.65f,
                        worldChunkRadius = 460f,
                        clothSubsteps = 2,
                        fogMaxDistance = 360f,
                        maxRainParticles = 750
                    };
                case GraphicsPreset.High:
                    return new QualityProfile
                    {
                        preset = GraphicsPreset.High,
                        targetFps = 60,
                        renderScale = 1.0f,
                        shadowDistance = 115f,
                        lodBias = 1.5f,
                        reflectionResolution = 512,
                        reflectionUpdateHz = 30f,
                        trafficDensity = 1.0f,
                        pedestrianDensity = 1.0f,
                        worldChunkRadius = 620f,
                        clothSubsteps = 3,
                        fogMaxDistance = 520f,
                        maxRainParticles = 1400
                    };
                default:
                    return new QualityProfile
                    {
                        preset = GraphicsPreset.Ultra,
                        targetFps = 60,
                        renderScale = 1.0f,
                        shadowDistance = 175f,
                        lodBias = 2.0f,
                        reflectionResolution = 768,
                        reflectionUpdateHz = 60f,
                        trafficDensity = 1.25f,
                        pedestrianDensity = 1.25f,
                        worldChunkRadius = 820f,
                        clothSubsteps = 4,
                        fogMaxDistance = 720f,
                        maxRainParticles = 2200
                    };
            }
        }

        public void ApplyPreset(GraphicsPreset preset, bool persist = true)
        {
            CurrentPreset = preset;
            ActiveProfile = GetProfile(preset);

            int level = Mathf.Clamp((int)preset, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.shadowDistance = ActiveProfile.shadowDistance;
            QualitySettings.lodBias = ActiveProfile.lodBias;
            QualitySettings.vSyncCount = 0;

            Application.targetFrameRate = ActiveProfile.targetFps;

            CurrentDynamicScale = Mathf.Clamp(SaveSystem.Current.settings.dynamicResScale * ActiveProfile.renderScale, 0.55f, 1.0f);
            ScalableBufferManager.ResizeBuffers(CurrentDynamicScale, CurrentDynamicScale);

            Shader.SetGlobalFloat("_MumbaiReflectionStrength",
                SaveSystem.Current.settings.enablePlanarReflections && ActiveProfile.reflectionResolution > 0 ? 1f : 0.15f);

            // Configure URP asset render scale if active via reflection (safe across URP 17 patches)
            TryApplyUrpRenderScale(CurrentDynamicScale, ActiveProfile.shadowDistance);

            if (persist)
            {
                SaveSystem.Current.settings.graphicsPreset = (int)preset;
                SaveSystem.Save();
            }

            GameEvents.RaiseQualityChanged(preset);
        }

        private void UpdateDynamicResolution()
        {
            if (Application.isEditor) return;
            float target = Mathf.Max(28f, ActiveProfile.targetFps * 0.85f);
            float baseScale = Mathf.Clamp(SaveSystem.Current.settings.dynamicResScale * ActiveProfile.renderScale, 0.55f, 1.0f);
            if (SmoothedFps < target && CurrentDynamicScale > 0.58f)
            {
                CurrentDynamicScale = Mathf.Max(0.58f, CurrentDynamicScale - 0.05f);
                ScalableBufferManager.ResizeBuffers(CurrentDynamicScale, CurrentDynamicScale);
            }
            else if (SmoothedFps > ActiveProfile.targetFps * 0.96f && CurrentDynamicScale < baseScale)
            {
                CurrentDynamicScale = Mathf.Min(baseScale, CurrentDynamicScale + 0.04f);
                ScalableBufferManager.ResizeBuffers(CurrentDynamicScale, CurrentDynamicScale);
            }
        }

        private static void TryApplyUrpRenderScale(float scale, float shadowDist)
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return;
            var t = rp.GetType();
            var renderScaleProp = t.GetProperty("renderScale");
            if (renderScaleProp != null && renderScaleProp.CanWrite)
                renderScaleProp.SetValue(rp, Mathf.Clamp(scale, 0.5f, 1.0f));
            var shadowDistProp = t.GetProperty("shadowDistance");
            if (shadowDistProp != null && shadowDistProp.CanWrite)
                shadowDistProp.SetValue(rp, shadowDist);
        }
    }
}
