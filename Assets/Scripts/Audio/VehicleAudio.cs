using Mumbai.Core;
using UnityEngine;

namespace Mumbai.Audio
{
    public class VehicleAudio : MonoBehaviour
    {
        private AudioSource _engineSrc;
        private AudioSource _screechSrc;
        private VehicleType _type;
        private int _lastGear = 1;

        public void Initialize(VehicleType type)
        {
            _type = type;
            _engineSrc = gameObject.AddComponent<AudioSource>();
            _engineSrc.loop = true;
            _engineSrc.spatialBlend = 0.85f;
            _engineSrc.minDistance = 6f;
            _engineSrc.maxDistance = 90f;
            _engineSrc.rolloffMode = AudioRolloffMode.Linear;

            switch (type)
            {
                case VehicleType.AutoRickshaw:
                    _engineSrc.clip = MumbaiAudioSynthesizer.CreateAutoRickshawLoop();
                    break;
                case VehicleType.BestBus:
                    _engineSrc.clip = MumbaiAudioSynthesizer.CreateBusDieselLoop();
                    break;
                case VehicleType.SportsCoupe:
                    _engineSrc.clip = MumbaiAudioSynthesizer.CreateEngineLoop(88f, 0.62f, "Engine_Sports");
                    break;
                case VehicleType.UrbanSUV:
                    _engineSrc.clip = MumbaiAudioSynthesizer.CreateEngineLoop(58f, 0.45f, "Engine_SUV");
                    break;
                default:
                    _engineSrc.clip = MumbaiAudioSynthesizer.CreateEngineLoop(66f, 0.35f, "Engine_Sedan");
                    break;
            }
            _engineSrc.volume = 0.12f;
            _engineSrc.Play();

            _screechSrc = gameObject.AddComponent<AudioSource>();
            _screechSrc.clip = AudioManager.Instance != null ? AudioManager.Instance.ScreechClip : MumbaiAudioSynthesizer.CreateTireScreechLoop();
            _screechSrc.loop = true;
            _screechSrc.spatialBlend = 0.85f;
            _screechSrc.minDistance = 4f;
            _screechSrc.maxDistance = 65f;
            _screechSrc.volume = 0f;
            _screechSrc.Play();
        }

        public void UpdateTelemetry(float rpmNormalized, float throttle, int gear, float slipIntensity, bool isPlayerDriven)
        {
            if (_engineSrc == null) return;
            float volScale = SaveSystem.Current.settings.engineVolume * (isPlayerDriven ? 1f : 0.35f);
            float targetPitch = Mathf.Lerp(0.75f, _type == VehicleType.SportsCoupe ? 2.15f : 1.78f, Mathf.Clamp01(rpmNormalized));
            float targetVol = Mathf.Lerp(0.16f, 0.58f, Mathf.Clamp01(throttle * 0.65f + rpmNormalized * 0.4f)) * volScale;

            _engineSrc.pitch = Mathf.Lerp(_engineSrc.pitch, targetPitch, Time.deltaTime * 8f);
            _engineSrc.volume = Mathf.Lerp(_engineSrc.volume, targetVol, Time.deltaTime * 6f);

            if (isPlayerDriven && gear != _lastGear && gear > 0 && _lastGear > 0 && AudioManager.Instance != null)
                AudioManager.Instance.Play3DOneShot(AudioManager.Instance.GearShiftClip, transform.position, 0.35f, 1.0f, 25f);
            _lastGear = gear;

            if (_screechSrc != null)
            {
                float targetScreech = Mathf.Clamp01((slipIntensity - 0.32f) * 1.4f) * 0.45f * SaveSystem.Current.settings.sfxVolume;
                _screechSrc.volume = Mathf.Lerp(_screechSrc.volume, targetScreech, Time.deltaTime * 10f);
            }
        }

        public void PlayHorn()
        {
            if (AudioManager.Instance == null) return;
            var clip = _type == VehicleType.AutoRickshaw ? AudioManager.Instance.HornAutoClip : AudioManager.Instance.HornDualClip;
            AudioManager.Instance.Play3DOneShot(clip, transform.position, 0.85f, _type == VehicleType.BestBus ? 0.72f : 1.0f, 95f);
        }

        public void PlayCrash(float impulse)
        {
            if (AudioManager.Instance == null || impulse < 1.8f) return;
            float vol = Mathf.Clamp01(impulse / 18f) * 0.85f;
            AudioManager.Instance.Play3DOneShot(AudioManager.Instance.CrashClip, transform.position, vol, Random.Range(0.85f, 1.12f), 80f);
        }
    }
}
