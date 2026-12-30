using Mumbai.Core;
using UnityEngine;

namespace Mumbai.World
{
    public class LandmarkDiscovery : MonoBehaviour
    {
        private DistrictId _lastDistrict = DistrictId.MarineDrive;
        private Transform _playerFocus;
        private float _timer;

        public DistrictId CurrentDistrict => _lastDistrict;

        public void SetFocus(Transform t) => _playerFocus = t;

        private void Update()
        {
            if (_playerFocus == null) return;
            _timer += Time.deltaTime;
            if (_timer < 0.6f) return;
            _timer = 0f;

            var d = WorldLayout.GetNearestDistrict(_playerFocus.position);
            if (d != _lastDistrict)
            {
                _lastDistrict = d;
                GameEvents.RaiseDistrictEntered(d);
                var info = WorldLayout.GetInfo(d);
                GameEvents.RaiseToast(info.displayName, info.tagline, 3.0f);
            }

            int idx = (int)d;
            if (!SaveSystem.Current.discoveredDistricts.Contains(idx))
            {
                SaveSystem.Current.discoveredDistricts.Add(idx);
                GameEvents.RaiseLandmarkDiscovered(d);
                if (GameManager.Instance != null)
                    GameManager.Instance.AddCredits(1500, $"Discovered {WorldLayout.GetInfo(d).displayName}");
            }
        }
    }
}
