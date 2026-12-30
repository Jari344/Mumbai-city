using Mumbai.Core;
using UnityEngine;

namespace Mumbai.World
{
    /// <summary>
    /// Mobile-optimized planar reflection renderer for wet monsoon roads and Arabian Sea water.
    /// Respects graphics preset resolution & update frequency (Low=disabled, Medium=256px@15Hz,
    /// High=512px@30Hz, Ultra=768px@60Hz) and exposes _MumbaiPlanarReflectionTex globally.
    /// </summary>
    public class PlanarReflection : MonoBehaviour
    {
        private Camera _reflCam;
        private RenderTexture _rt;
        private float _updateAccum;
        private int _currentRes;

        public float PlaneY { get; set; } = 0.0f;

        private void Awake()
        {
            GameEvents.OnQualityChanged += OnQualityChanged;
            GameEvents.OnSettingsChanged += RebuildTarget;
        }

        private void Start() => RebuildTarget();

        private void OnDestroy()
        {
            GameEvents.OnQualityChanged -= OnQualityChanged;
            GameEvents.OnSettingsChanged -= RebuildTarget;
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }

        private void OnQualityChanged(GraphicsPreset p) => RebuildTarget();

        private void RebuildTarget()
        {
            var profile = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile
                : QualitySettingsManager.GetProfile(GraphicsPreset.Medium);

            bool enabled = SaveSystem.Current.settings.enablePlanarReflections && profile.reflectionResolution > 0;
            if (!enabled)
            {
                if (_reflCam != null) _reflCam.enabled = false;
                Shader.SetGlobalFloat("_MumbaiReflectionStrength", 0.08f);
                return;
            }

            Shader.SetGlobalFloat("_MumbaiReflectionStrength", 1.0f);
            if (_rt == null || _currentRes != profile.reflectionResolution)
            {
                if (_rt != null) { _rt.Release(); Destroy(_rt); }
                _currentRes = profile.reflectionResolution;
                _rt = new RenderTexture(_currentRes, _currentRes, 16, RenderTextureFormat.ARGBHalf)
                {
                    name = "MumbaiPlanarReflectionRT",
                    useMipMap = false,
                    filterMode = FilterMode.Bilinear
                };
                Shader.SetGlobalTexture("_MumbaiPlanarReflectionTex", _rt);
            }

            if (_reflCam == null)
            {
                var go = new GameObject("PlanarReflectionCamera");
                go.transform.SetParent(transform, false);
                _reflCam = go.AddComponent<Camera>();
                _reflCam.enabled = false;
                _reflCam.allowHDR = false;
                _reflCam.allowMSAA = false;
            }
            _reflCam.targetTexture = _rt;
        }

        private void LateUpdate()
        {
            var mainCam = Camera.main;
            if (mainCam == null || _reflCam == null || _rt == null) return;
            var profile = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile
                : QualitySettingsManager.GetProfile(GraphicsPreset.Medium);
            if (!SaveSystem.Current.settings.enablePlanarReflections || profile.reflectionResolution <= 0) return;

            float interval = profile.reflectionUpdateHz > 0f ? 1f / profile.reflectionUpdateHz : 1f;
            _updateAccum += Time.unscaledDeltaTime;
            if (_updateAccum < interval) return;
            _updateAccum = 0f;

            _reflCam.CopyFrom(mainCam);
            _reflCam.targetTexture = _rt;
            _reflCam.enabled = false;

            int ignoreMask = ~(1 << 5);
            int wl = LayerMask.NameToLayer(GameConstants.LayerWater);
            if (wl >= 0) ignoreMask &= ~(1 << wl);
            int rl = LayerMask.NameToLayer(GameConstants.LayerReflectionIgnore);
            if (rl >= 0) ignoreMask &= ~(1 << rl);
            _reflCam.cullingMask = mainCam.cullingMask & ignoreMask;

            Vector3 camPos = mainCam.transform.position;
            Vector3 reflPos = new Vector3(camPos.x, 2f * PlaneY - camPos.y, camPos.z);
            Vector3 fwd = mainCam.transform.forward;
            Vector3 reflFwd = new Vector3(fwd.x, -fwd.y, fwd.z);
            Vector3 up = mainCam.transform.up;
            Vector3 reflUp = new Vector3(up.x, -up.y, up.z);

            _reflCam.transform.position = reflPos;
            _reflCam.transform.rotation = Quaternion.LookRotation(reflFwd, reflUp);
            _reflCam.Render();
        }
    }
}
