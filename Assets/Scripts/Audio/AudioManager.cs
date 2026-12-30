using Mumbai.Core;
using UnityEngine;

namespace Mumbai.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioClip HornDualClip { get; private set; }
        public AudioClip HornAutoClip { get; private set; }
        public AudioClip ScreechClip { get; private set; }
        public AudioClip GearShiftClip { get; private set; }
        public AudioClip CrashClip { get; private set; }
        public AudioClip FootstepClip { get; private set; }

        private AudioSource _oceanSrc;
        private AudioSource _rainSrc;
        private AudioSource _citySrc;
        private AudioSource _sfx2DSrc;
        private float _rainTarget;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            HornDualClip = MumbaiAudioSynthesizer.CreateHornClip(true);
            HornAutoClip = MumbaiAudioSynthesizer.CreateHornClip(false);
            ScreechClip = MumbaiAudioSynthesizer.CreateTireScreechLoop();
            GearShiftClip = MumbaiAudioSynthesizer.CreateGearShiftClip();
            CrashClip = MumbaiAudioSynthesizer.CreateCrashClip();
            FootstepClip = MumbaiAudioSynthesizer.CreateFootstepClip();

            _oceanSrc = MakeLoopSource("OceanWaves", MumbaiAudioSynthesizer.CreateOceanWavesLoop(), 0.2f);
            _rainSrc = MakeLoopSource("MonsoonRain", MumbaiAudioSynthesizer.CreateRainLoop(), 0f);
            _citySrc = MakeLoopSource("MumbaiCityAmbience", MumbaiAudioSynthesizer.CreateCityAmbienceLoop(), 0.25f);
            _sfx2DSrc = gameObject.AddComponent<AudioSource>();
            _sfx2DSrc.spatialBlend = 0f;
            _sfx2DSrc.playOnAwake = false;

            GameEvents.OnWeatherChanged += HandleWeather;
            ApplyVolumes();
        }

        private void OnDestroy()
        {
            GameEvents.OnWeatherChanged -= HandleWeather;
            if (Instance == this) Instance = null;
        }

        private AudioSource MakeLoopSource(string label, AudioClip clip, float initialVol)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = initialVol;
            src.Play();
            return src;
        }

        private void HandleWeather(WeatherType w)
        {
            switch (w)
            {
                case WeatherType.GoldenClear: _rainTarget = 0f; break;
                case WeatherType.CoastalMist: _rainTarget = 0.08f; break;
                case WeatherType.MonsoonRain: _rainTarget = 0.55f; break;
                case WeatherType.HeavyStorm: _rainTarget = 0.85f; break;
            }
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = SaveSystem.Current.settings.masterVolume;
        }

        private void Update()
        {
            float ambVol = SaveSystem.Current.settings.ambienceVolume;
            var cam = Camera.main;
            float coastFactor = 0.2f;
            if (cam != null)
            {
                // Western coastline runs roughly around X <= -120 in MumbaiCity world layout
                float distToSea = Mathf.Max(0f, cam.transform.position.x - (-145f));
                coastFactor = Mathf.Clamp01(1f - distToSea / 280f);
            }
            if (_oceanSrc != null) _oceanSrc.volume = Mathf.Lerp(_oceanSrc.volume, ambVol * (0.08f + coastFactor * 0.65f), Time.unscaledDeltaTime * 2f);
            if (_rainSrc != null) _rainSrc.volume = Mathf.Lerp(_rainSrc.volume, ambVol * _rainTarget, Time.unscaledDeltaTime * 1.5f);
            if (_citySrc != null) _citySrc.volume = ambVol * 0.34f;
        }

        public void Play3DOneShot(AudioClip clip, Vector3 position, float volume = 0.8f, float pitch = 1f, float maxDist = 70f)
        {
            if (clip == null) return;
            var go = new GameObject("SFX_3D");
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume * SaveSystem.Current.settings.sfxVolume;
            src.pitch = pitch;
            src.spatialBlend = 1f;
            src.minDistance = 4f;
            src.maxDistance = maxDist;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.Play();
            Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        public void PlayFootstep(Vector3 position)
        {
            Play3DOneShot(FootstepClip, position, 0.28f, Random.Range(0.92f, 1.1f), 18f);
        }

        public void PlayUiClick()
        {
            if (GearShiftClip != null && _sfx2DSrc != null)
            {
                _sfx2DSrc.pitch = 1.65f;
                _sfx2DSrc.PlayOneShot(GearShiftClip, 0.18f * SaveSystem.Current.settings.sfxVolume);
            }
        }
    }
}
