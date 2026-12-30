using Mumbai.CameraRig;
using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Physics;
using UnityEngine;

namespace Mumbai.Gameplay
{
    public class GarageManager : MonoBehaviour
    {
        public static GarageManager Instance { get; private set; }

        public VehicleType[] ShowcaseVehicles { get; } = new[]
        {
            VehicleType.KaaliPeeliTaxi,
            VehicleType.AutoRickshaw,
            VehicleType.IndianHatchback,
            VehicleType.ModernSedan,
            VehicleType.UrbanSUV,
            VehicleType.SportsCoupe,
            VehicleType.BestBus
        };

        public Color[] PaintSwatches { get; } = new[]
        {
            new Color(0.97f, 0.76f, 0.08f), // Mumbai Taxi Yellow
            new Color(0.98f, 0.42f, 0.08f), // Sunset Orange
            new Color(0.82f, 0.12f, 0.10f), // BEST Crimson
            new Color(0.10f, 0.38f, 0.78f), // Arabian Blue
            new Color(0.12f, 0.52f, 0.36f), // Monsoon Emerald
            new Color(0.92f, 0.92f, 0.94f), // Pearl White
            new Color(0.14f, 0.15f, 0.18f), // Charcoal Matte
        };

        private VehicleController _active;
        private int _currentIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void BindActiveVehicle(VehicleController vc)
        {
            _active = vc;
            for (int i = 0; i < ShowcaseVehicles.Length; i++)
                if (vc != null && ShowcaseVehicles[i] == vc.VehicleType) _currentIndex = i;
        }

        public VehicleController ActiveVehicle => _active;

        public void OpenGarage()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Garage);
            if (_active != null && CameraController.Instance != null)
            {
                float d = _active.VehicleType == VehicleType.BestBus ? 12.5f : 6.4f;
                CameraController.Instance.SetTurntable(true, _active.transform, d);
            }
        }

        public void CloseGarage()
        {
            if (CameraController.Instance != null) CameraController.Instance.SetTurntable(false, null);
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.FreeRoam);
            SaveSystem.Save();
        }

        public VehicleType SelectVehicleByOffset(int delta)
        {
            _currentIndex = (_currentIndex + delta + ShowcaseVehicles.Length) % ShowcaseVehicles.Length;
            return SelectVehicle(ShowcaseVehicles[_currentIndex]);
        }

        public VehicleType SelectVehicle(VehicleType type)
        {
            var entry = SaveSystem.Current.GetOrCreateVehicle(type);
            Vector3 pos = _active != null ? _active.transform.position + Vector3.up * 0.4f : new Vector3(-92f, 1.4f, -150f);
            float yaw = _active != null ? _active.transform.eulerAngles.y : 4f;

            bool wasInVehicle = VehicleInteraction.Instance != null && VehicleInteraction.Instance.IsInVehicle;
            if (wasInVehicle) VehicleInteraction.Instance.ExitCurrent();

            if (_active != null) Destroy(_active.gameObject);
            _active = VehicleController.SpawnVehicle(type, pos, yaw, entry);
            SaveSystem.Current.selectedVehicle = type;
            SaveSystem.Save();

            if (wasInVehicle && VehicleInteraction.Instance != null)
                VehicleInteraction.Instance.EnterVehicle(_active);
            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetTargets(_active.transform, _active);
                if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Garage)
                    CameraController.Instance.SetTurntable(true, _active.transform, type == VehicleType.BestBus ? 12.5f : 6.4f);
            }
            GameEvents.RaisePlayerVehicleChanged(type);
            return type;
        }

        public void ApplyPaintColor(Color col)
        {
            if (_active == null) return;
            var entry = SaveSystem.Current.GetOrCreateVehicle(_active.VehicleType);
            entry.BodyColor = col;
            _active.ApplyCustomization(entry);
            SaveSystem.Save();
        }

        public void ToggleRimStyle()
        {
            if (_active == null) return;
            var entry = SaveSystem.Current.GetOrCreateVehicle(_active.VehicleType);
            entry.rimStyle = (entry.rimStyle + 1) % 2;
            _active.ApplyCustomization(entry);
            SaveSystem.Save();
        }

        public void CycleTint()
        {
            if (_active == null) return;
            var entry = SaveSystem.Current.GetOrCreateVehicle(_active.VehicleType);
            entry.windowTint = entry.windowTint > 0.7f ? 0.25f : entry.windowTint + 0.25f;
            _active.ApplyCustomization(entry);
            SaveSystem.Save();
        }

        public bool TryUpgradeEngine()
        {
            if (_active == null) return false;
            var entry = SaveSystem.Current.GetOrCreateVehicle(_active.VehicleType);
            if (entry.engineLevel >= 5) { GameEvents.RaiseToast("Max Level", "Engine already maxed out.", 2f); return false; }
            int cost = 2500 * entry.engineLevel;
            if (GameManager.Instance == null || !GameManager.Instance.SpendCredits(cost))
            {
                GameEvents.RaiseToast("Insufficient ₹", $"Need ₹{cost:N0} for Engine Upgrade.", 2f);
                return false;
            }
            entry.engineLevel++;
            SelectVehicle(_active.VehicleType);
            GameEvents.RaiseToast("Engine Upgraded!", $"Level {entry.engineLevel}/5", 2f);
            return true;
        }

        public bool TryUnlockOrDriveSelected()
        {
            if (_active == null) return false;
            var entry = SaveSystem.Current.GetOrCreateVehicle(_active.VehicleType);
            if (!entry.unlocked)
            {
                int price = VehicleSpec.GetDefault(_active.VehicleType).priceCredits;
                if (GameManager.Instance == null || !GameManager.Instance.SpendCredits(price))
                {
                    GameEvents.RaiseToast("Locked Vehicle", $"Need ₹{price:N0} to unlock!", 2.4f);
                    return false;
                }
                entry.unlocked = true;
                SaveSystem.Save();
                GameEvents.RaiseToast("Unlocked!", $"{GameConstants.GetVehicleDisplayName(_active.VehicleType)}", 2.6f);
            }
            CloseGarage();
            if (VehicleInteraction.Instance != null && !VehicleInteraction.Instance.IsInVehicle)
                VehicleInteraction.Instance.EnterVehicle(_active);
            return true;
        }
    }
}
