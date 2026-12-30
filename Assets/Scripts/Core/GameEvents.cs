using System;
using UnityEngine;

namespace Mumbai.Core
{
    public static class GameEvents
    {
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<VehicleType> OnPlayerVehicleChanged;
        public static event Action<Transform> OnEnteredVehicle;
        public static event Action OnExitedVehicle;
        public static event Action<DistrictId> OnDistrictEntered;
        public static event Action<DistrictId> OnLandmarkDiscovered;
        public static event Action<string, string, float> OnToast;
        public static event Action<int> OnCreditsChanged;
        public static event Action<float> OnTimeOfDayChanged;
        public static event Action<WeatherType> OnWeatherChanged;
        public static event Action<GraphicsPreset> OnQualityChanged;
        public static event Action OnSettingsChanged;
        public static event Action<Vector3, float> OnHornHonked;
        public static event Action<CameraViewMode> OnCameraViewChanged;

        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void RaisePlayerVehicleChanged(VehicleType type) => OnPlayerVehicleChanged?.Invoke(type);
        public static void RaiseEnteredVehicle(Transform vehicle) => OnEnteredVehicle?.Invoke(vehicle);
        public static void RaiseExitedVehicle() => OnExitedVehicle?.Invoke();
        public static void RaiseDistrictEntered(DistrictId id) => OnDistrictEntered?.Invoke(id);
        public static void RaiseLandmarkDiscovered(DistrictId id) => OnLandmarkDiscovered?.Invoke(id);
        public static void RaiseToast(string title, string message, float duration = 3.2f) => OnToast?.Invoke(title, message, duration);
        public static void RaiseCreditsChanged(int total) => OnCreditsChanged?.Invoke(total);
        public static void RaiseTimeOfDayChanged(float hour) => OnTimeOfDayChanged?.Invoke(hour);
        public static void RaiseWeatherChanged(WeatherType weather) => OnWeatherChanged?.Invoke(weather);
        public static void RaiseQualityChanged(GraphicsPreset preset) => OnQualityChanged?.Invoke(preset);
        public static void RaiseSettingsChanged() => OnSettingsChanged?.Invoke();
        public static void RaiseHornHonked(Vector3 origin, float radius) => OnHornHonked?.Invoke(origin, radius);
        public static void RaiseCameraViewChanged(CameraViewMode mode) => OnCameraViewChanged?.Invoke(mode);

        public static void ClearAll()
        {
            OnGameStateChanged = null;
            OnPlayerVehicleChanged = null;
            OnEnteredVehicle = null;
            OnExitedVehicle = null;
            OnDistrictEntered = null;
            OnLandmarkDiscovered = null;
            OnToast = null;
            OnCreditsChanged = null;
            OnTimeOfDayChanged = null;
            OnWeatherChanged = null;
            OnQualityChanged = null;
            OnSettingsChanged = null;
            OnHornHonked = null;
            OnCameraViewChanged = null;
        }
    }
}
