using System.Collections.Generic;
using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Geometry;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.Gameplay
{
    [System.Serializable]
    public class MissionDefinition
    {
        public string id;
        public string title;
        public string description;
        public MissionType type;
        public int rewardCredits;
        public float timeLimitSec;
        public Vector3[] targets;
        public float triggerRadius = 9f;
    }

    public class MissionSystem : MonoBehaviour
    {
        public static MissionSystem Instance { get; private set; }

        public List<MissionDefinition> Missions { get; } = new List<MissionDefinition>();
        public MissionDefinition ActiveMission { get; private set; }
        public int CurrentTargetIndex { get; private set; }
        public float RemainingTime { get; private set; }
        public bool IsMissionActive => ActiveMission != null;

        private GameObject _markerGO;
        private Transform _playerFocus;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            PopulateDefaultMissions();
        }

        public void SetFocus(Transform t) => _playerFocus = t;

        private void PopulateDefaultMissions()
        {
            Missions.Clear();
            Missions.Add(new MissionDefinition {
                id = "race_queens_necklace",
                title = "Queen's Necklace Sprint",
                description = "Race north along wet Marine Drive before the clock hits zero.",
                type = MissionType.CheckpointRace,
                rewardCredits = 8000,
                timeLimitSec = 85f,
                triggerRadius = 11f,
                targets = new[] {
                    new Vector3(-115f, 0.5f, -65f),
                    new Vector3(-112f, 0.5f, 35f),
                    new Vector3(-92f, 0.5f, 130f),
                    new Vector3(-65f, 0.5f, 215f)
                }
            });
            Missions.Add(new MissionDefinition {
                id = "race_sea_link",
                title = "Sea Link Monsoon Express",
                description = "Cross the cable-stayed Bandra–Worli Sea Link to Bandra West.",
                type = MissionType.CheckpointRace,
                rewardCredits = 12000,
                timeLimitSec = 90f,
                triggerRadius = 12f,
                targets = new[] {
                    new Vector3(-110f, 3.0f, 240f),
                    new Vector3(-200f, 12.5f, 360f),
                    new Vector3(-135f, 6.5f, 505f),
                    new Vector3(-35f, 0.5f, 585f)
                }
            });
            Missions.Add(new MissionDefinition {
                id = "park_gateway",
                title = "Gateway Harbour Valet",
                description = "Drive to Gateway of India plaza and come to a smooth stop in the bay.",
                type = MissionType.ParkingChallenge,
                rewardCredits = 5500,
                timeLimitSec = 110f,
                triggerRadius = 7.5f,
                targets = new[] { new Vector3(12f, 0.5f, -315f) }
            });
            Missions.Add(new MissionDefinition {
                id = "park_bandra",
                title = "Bandra Cafe Curb Park",
                description = "Park smoothly along Bandra West café row.",
                type = MissionType.ParkingChallenge,
                rewardCredits = 6500,
                timeLimitSec = 130f,
                triggerRadius = 7.5f,
                targets = new[] { new Vector3(-15f, 0.5f, 535f) }
            });
            Missions.Add(new MissionDefinition {
                id = "explore_mumbai_icons",
                title = "City of Dreams Tour",
                description = "Visit Gateway, CSMT, Worli, Bandra, and Juhu Beach.",
                type = MissionType.Exploration,
                rewardCredits = 15000,
                timeLimitSec = 320f,
                triggerRadius = 22f,
                targets = new[] {
                    new Vector3(10f, 0.5f, -310f),
                    new Vector3(95f, 0.5f, -145f),
                    new Vector3(60f, 0.5f, 210f),
                    new Vector3(-35f, 0.5f, 585f),
                    new Vector3(-100f, 0.5f, 775f)
                }
            });
        }

        public void StartMission(string missionId)
        {
            var m = Missions.Find(x => x.id == missionId);
            if (m == null) return;
            ActiveMission = m;
            CurrentTargetIndex = 0;
            RemainingTime = m.timeLimitSec;
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Mission);
            SpawnMarkerAt(m.targets[0], m.triggerRadius);
            GameEvents.RaiseToast(m.title, m.description, 3.8f);
        }

        public void CancelMission()
        {
            ActiveMission = null;
            if (_markerGO != null) Destroy(_markerGO);
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.FreeRoam);
        }

        private void SpawnMarkerAt(Vector3 pos, float radius)
        {
            if (_markerGO != null) Destroy(_markerGO);
            _markerGO = new GameObject("MissionMarker");
            _markerGO.transform.position = pos;

            var mb = new MeshBuilder();
            mb.AddCylinder(Vector3.zero, Vector3.up * 26f, radius * 0.45f, radius * 0.45f, 20, false);
            _markerGO.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("MarkerBeam");
            var mr = _markerGO.AddComponent<MeshRenderer>();
            var mat = MumbaiMaterialLibrary.GetGlassMaterial("Mat_MissionOrangeBeam", 0.1f);
            mat.SetColor("_BaseColor", new Color(1.0f, 0.42f, 0.08f, 0.34f));
            mr.sharedMaterial = mat;
        }

        public string GetHudStatusText()
        {
            if (ActiveMission == null) return "";
            int secs = Mathf.Max(0, Mathf.CeilToInt(RemainingTime));
            float dist = _playerFocus != null && CurrentTargetIndex < ActiveMission.targets.Length
                ? Vector3.Distance(_playerFocus.position, ActiveMission.targets[CurrentTargetIndex]) : 0f;
            return $"{ActiveMission.title}  •  {CurrentTargetIndex + 1}/{ActiveMission.targets.Length}  •  {dist:0}m  •  {secs}s";
        }

        private void Update()
        {
            if (ActiveMission == null || _playerFocus == null) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused) return;

            RemainingTime -= Time.deltaTime;
            if (RemainingTime <= 0f)
            {
                GameEvents.RaiseToast("Mission Failed", $"{ActiveMission.title} — Time expired!", 3.2f);
                CancelMission();
                return;
            }

            Vector3 target = ActiveMission.targets[CurrentTargetIndex];
            float dist = Vector3.Distance(new Vector3(_playerFocus.position.x, 0, _playerFocus.position.z),
                                          new Vector3(target.x, 0, target.z));

            bool completedStep = false;
            if (ActiveMission.type == MissionType.ParkingChallenge)
            {
                var v = VehicleInteraction.Instance != null ? VehicleInteraction.Instance.ActiveVehicle : null;
                float spd = v != null ? v.SpeedKmh : 0f;
                if (dist <= ActiveMission.triggerRadius && spd < 5.5f) completedStep = true;
            }
            else if (dist <= ActiveMission.triggerRadius)
            {
                completedStep = true;
            }

            if (completedStep)
            {
                CurrentTargetIndex++;
                if (CurrentTargetIndex >= ActiveMission.targets.Length)
                {
                    if (!SaveSystem.Current.completedMissions.Contains(ActiveMission.id))
                        SaveSystem.Current.completedMissions.Add(ActiveMission.id);
                    if (GameManager.Instance != null)
                        GameManager.Instance.AddCredits(ActiveMission.rewardCredits, $"Completed: {ActiveMission.title}");
                    CancelMission();
                }
                else
                {
                    SpawnMarkerAt(ActiveMission.targets[CurrentTargetIndex], ActiveMission.triggerRadius);
                    GameEvents.RaiseToast("Checkpoint Reached!", $"{CurrentTargetIndex}/{ActiveMission.targets.Length}", 1.5f);
                }
            }
        }
    }
}
