using Mumbai.Core;
using Mumbai.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mumbai.Character
{
    public class VehicleInteraction : MonoBehaviour
    {
        public static VehicleInteraction Instance { get; private set; }

        public PlayerController Player { get; private set; }
        public VehicleController ActiveVehicle { get; private set; }
        public LocalTrainController ActiveTrain { get; private set; }
        public VehicleController NearbyVehicle { get; private set; }
        public LocalTrainController NearbyTrain { get; private set; }

        public bool IsInVehicle => ActiveVehicle != null || ActiveTrain != null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Bind(PlayerController player) => Player = player;

        public void SetInitialVehicle(VehicleController vehicle)
        {
            if (Player == null || vehicle == null) return;
            EnterVehicle(vehicle);
        }

        private void Update()
        {
            if (Player == null) return;
            if (!IsInVehicle)
            {
                NearbyVehicle = FindClosestVehicle(6.5f);
                NearbyTrain = FindClosestTrain(12.5f);
            }
            else
            {
                NearbyVehicle = null;
                NearbyTrain = null;
                if (ActiveVehicle != null && Player.Animator != null)
                    Player.Animator.UpdatePose(0f, false, true, ActiveVehicle.SteerInput);
            }

            var kb = Keyboard.current;
            if (kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
                ToggleEnterExit();
        }

        public void ToggleEnterExit()
        {
            if (IsInVehicle)
            {
                ExitCurrent();
                return;
            }
            if (NearbyVehicle != null) EnterVehicle(NearbyVehicle);
            else if (NearbyTrain != null) EnterTrain(NearbyTrain);
            else GameEvents.RaiseToast("No Vehicle Nearby", "Walk closer to a vehicle or train to enter.", 2.0f);
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (vehicle == null || Player == null) return;
            ActiveVehicle = vehicle;
            ActiveTrain = null;
            vehicle.SetPlayerDriven(true);
            Player.SetOnFootActive(false);
            Player.transform.SetParent(vehicle.transform, false);
            Player.transform.localPosition = vehicle.Visuals != null ? vehicle.Visuals.DriverSeatLocalPos - Vector3.up * 0.56f : new Vector3(0.35f, 0.2f, 0f);
            Player.transform.localRotation = Quaternion.identity;
            GameEvents.RaiseEnteredVehicle(vehicle.transform);
        }

        public void EnterTrain(LocalTrainController train)
        {
            if (train == null || Player == null) return;
            ActiveTrain = train;
            ActiveVehicle = null;
            train.SetPlayerDriven(true);
            Player.SetOnFootActive(false);
            Player.transform.position = train.CabWorldPos;
            Player.transform.SetParent(train.transform, true);
            GameEvents.RaiseEnteredVehicle(train.transform);
            GameEvents.RaiseToast("EMU Local Train", "Driving Western Line corridor!", 2.5f);
        }

        public void ExitCurrent()
        {
            if (Player == null) return;
            Vector3 exitPos = Player.transform.position;
            float exitYaw = Player.transform.eulerAngles.y;

            if (ActiveVehicle != null)
            {
                exitPos = ActiveVehicle.ExitWorldPos;
                exitYaw = ActiveVehicle.transform.eulerAngles.y;
                ActiveVehicle.SetPlayerDriven(false);
                ActiveVehicle = null;
            }
            if (ActiveTrain != null)
            {
                exitPos = ActiveTrain.CabWorldPos + Vector3.left * 3.8f;
                ActiveTrain.SetPlayerDriven(false);
                ActiveTrain = null;
            }

            Player.transform.SetParent(null, true);
            Player.transform.SetPositionAndRotation(exitPos, Quaternion.Euler(0f, exitYaw, 0f));
            Player.SetOnFootActive(true);
            GameEvents.RaiseExitedVehicle();
        }

        private VehicleController FindClosestVehicle(float maxDist)
        {
            var all = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            VehicleController best = null;
            float bestSq = maxDist * maxDist;
            foreach (var v in all)
            {
                float d = (v.transform.position - Player.transform.position).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = v; }
            }
            return best;
        }

        private LocalTrainController FindClosestTrain(float maxDist)
        {
            var all = FindObjectsByType<LocalTrainController>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (Vector3.Distance(t.CabWorldPos, Player.transform.position) <= maxDist) return t;
            }
            return null;
        }
    }
}
