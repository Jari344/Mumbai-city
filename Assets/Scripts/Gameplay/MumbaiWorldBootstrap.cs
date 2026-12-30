using Mumbai.AI;
using Mumbai.Audio;
using Mumbai.CameraRig;
using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Physics;
using Mumbai.UI;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.Gameplay
{
    /// <summary>
    /// Master runtime bootstrapper for MumbaiCity.unity. Guarantees that pressing Play
    /// inside Unity Editor OR launching the Android APK constructs the full playable world,
    /// vehicle physics, traffic, pedestrians, rigged character with cloth, lighting, reflections,
    /// audio, missions, garage, and mobile HUD with zero missing inspector references.
    /// </summary>
    public class MumbaiWorldBootstrap : MonoBehaviour
    {
        private void Start()
        {
            if (GameManager.Instance == null)
                new GameObject("GameManager").AddComponent<GameManager>();

            // Audio & environment systems
            if (AudioManager.Instance == null)
                new GameObject("AudioManager").AddComponent<AudioManager>();
            if (RoadNetwork.Instance == null)
                new GameObject("RoadNetwork").AddComponent<RoadNetwork>();
            RoadNetwork.Instance.BuildNetwork();

            var dayNight = new GameObject("DayNightCycle").AddComponent<DayNightCycle>();
            var weather = new GameObject("WeatherSystem").AddComponent<WeatherSystem>();
            var refl = new GameObject("PlanarReflection").AddComponent<PlanarReflection>();
            refl.PlaneY = 0.0f;

            // Spawn player + hero vehicles right on Marine Drive golden-hour coastal curve!
            Vector3 spawnPos = new Vector3(-99f, 1.3f, -155f);
            float spawnYaw = 4f;
            if (SaveSystem.Current.hasSavedPosition && !GameManager.Instance.LaunchIntoGarage && !GameManager.Instance.LaunchIntoCharacter)
            {
                spawnPos = new Vector3(SaveSystem.Current.posX, Mathf.Max(0.8f, SaveSystem.Current.posY), SaveSystem.Current.posZ);
                spawnYaw = SaveSystem.Current.rotY;
            }

            var player = PlayerController.SpawnPlayer(spawnPos + new Vector3(3.2f, 0f, 0f), spawnYaw);
            var interaction = new GameObject("VehicleInteraction").AddComponent<VehicleInteraction>();
            interaction.Bind(player);

            var mainVehicle = VehicleController.SpawnVehicle(SaveSystem.Current.selectedVehicle, spawnPos, spawnYaw);
            // Park iconic companion vehicles along Marine Drive so players can walk up & swap immediately!
            VehicleController.SpawnVehicle(VehicleType.AutoRickshaw, spawnPos + new Vector3(5.2f, 0f, 10f), spawnYaw + 5f);
            VehicleController.SpawnVehicle(VehicleType.BestBus, spawnPos + new Vector3(5.8f, 0f, -18f), spawnYaw);

            // Spawn elevated Western-Line EMU Local Train
            LocalTrainController.SpawnLocalTrain();

            // World chunk streaming centered on the player/vehicle
            var streamer = new GameObject("WorldStreamer").AddComponent<WorldStreamer>();
            streamer.Initialize(mainVehicle.transform);

            // Camera rig
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            var camRig = cam.gameObject.GetComponent<CameraController>() ?? cam.gameObject.AddComponent<CameraController>();
            camRig.Bind(player, mainVehicle);

            // AI traffic & sidewalk pedestrians
            var traffic = new GameObject("TrafficManager").AddComponent<TrafficManager>();
            traffic.Initialize(mainVehicle.transform);
            new GameObject("PedestrianManager").AddComponent<PedestrianManager>().Initialize();

            // Gameplay managers
            var discovery = new GameObject("LandmarkDiscovery").AddComponent<LandmarkDiscovery>();
            discovery.SetFocus(mainVehicle.transform);

            var missions = new GameObject("MissionSystem").AddComponent<MissionSystem>();
            missions.SetFocus(mainVehicle.transform);

            var garage = new GameObject("GarageManager").AddComponent<GarageManager>();
            garage.BindActiveVehicle(mainVehicle);

            // Build complete mobile HUD & panels
            new GameObject("MobileHUD").AddComponent<MobileHUDController>();

            // Start player seated inside selected vehicle on Marine Drive
            interaction.SetInitialVehicle(mainVehicle);

            GameEvents.OnEnteredVehicle += t => { streamer.SetFocusTarget(t); discovery.SetFocus(t); missions.SetFocus(t); camRig.SetTargets(t, interaction.ActiveVehicle); };
            GameEvents.OnExitedVehicle += () => { streamer.SetFocusTarget(player.transform); discovery.SetFocus(player.transform); missions.SetFocus(player.transform); camRig.SetTargets(player.transform, null); };

            if (GameManager.Instance.LaunchIntoGarage)
            {
                GameManager.Instance.LaunchIntoGarage = false;
                garage.OpenGarage();
            }
            else if (GameManager.Instance.LaunchIntoCharacter)
            {
                GameManager.Instance.LaunchIntoCharacter = false;
                interaction.ExitCurrent();
                GameManager.Instance.SetState(GameState.CharacterCustomize);
                camRig.SetTurntable(true, player.transform, 3.6f);
            }
            else if (GameManager.Instance.LaunchIntoMission)
            {
                GameManager.Instance.LaunchIntoMission = false;
                missions.StartMission("race_queens_necklace");
            }
            else
            {
                GameManager.Instance.SetState(GameState.FreeRoam);
                GameEvents.RaiseToast("Marine Drive", "Explore Mumbai! Use E / Enter-Exit to walk or swap vehicles.", 4.2f);
            }

            // Suppress unused local warnings
            _ = dayNight; _ = weather;
        }
    }
}
