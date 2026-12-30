using System.Collections.Generic;
using Mumbai.Core;
using Mumbai.Geometry;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.AI
{
    /// <summary>
    /// Object-pooled Indian street traffic spawner featuring Kaali-Peeli taxis, auto-rickshaws,
    /// BEST red buses, cars, and motorcycles driving left-hand lanes with signal stops.
    /// Density automatically scales with GraphicsPreset (LOW..ULTRA).
    /// </summary>
    public class TrafficManager : MonoBehaviour
    {
        public static TrafficManager Instance { get; private set; }
        public List<TrafficLightController> Lights { get; } = new List<TrafficLightController>();

        private readonly List<TrafficVehicleAI> _active = new List<TrafficVehicleAI>();
        private Transform _focus;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            GameEvents.OnQualityChanged += _ => RefreshDensity();
        }

        public void Initialize(Transform focus)
        {
            _focus = focus;
            SpawnTrafficLights();
            SpawnPool();
        }

        private void SpawnTrafficLights()
        {
            Vector3[] junctions = {
                new Vector3(-92f, 0f, -155f),
                new Vector3(-82f, 0f, 130f),
                new Vector3(70f, 0f, -155f),
                new Vector3(60f, 0f, 210f),
                new Vector3(-35f, 0f, 585f)
            };
            for (int i = 0; i < junctions.Length; i++)
            {
                var go = new GameObject($"TrafficLight_{i}");
                go.transform.SetParent(transform, false);
                var tl = go.AddComponent<TrafficLightController>();
                tl.BuildVisuals(junctions[i] + new Vector3(10f, 0f, 6f), i * 90f, i * 5f);
                Lights.Add(tl);
            }
        }

        private void SpawnPool()
        {
            foreach (var ai in _active) if (ai != null) Destroy(ai.gameObject);
            _active.Clear();

            if (RoadNetwork.Instance == null || RoadNetwork.Instance.Segments.Count == 0) return;

            float density = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile.trafficDensity
                : 0.75f;
            int count = Mathf.Clamp(Mathf.RoundToInt(22 * density), 8, 28);

            var poolTypes = new[] {
                VehicleType.KaaliPeeliTaxi, VehicleType.AutoRickshaw, VehicleType.KaaliPeeliTaxi,
                VehicleType.IndianHatchback, VehicleType.ModernSedan, VehicleType.BestBus,
                VehicleType.AutoRickshaw, VehicleType.UrbanSUV
            };

            for (int i = 0; i < count; i++)
            {
                var seg = RoadNetwork.Instance.Segments[i % Mathf.Min(3, RoadNetwork.Instance.Segments.Count)];
                bool isBike = (i % 5 == 0);
                VehicleType kind = poolTypes[i % poolTypes.Length];
                GameObject go;
                Transform[] wheels;

                if (isBike)
                {
                    go = BuildMotorcycleVisual(i);
                    wheels = new Transform[0];
                }
                else
                {
                    Color col = kind == VehicleType.KaaliPeeliTaxi ? new Color(0.96f, 0.76f, 0.08f)
                              : kind == VehicleType.AutoRickshaw ? new Color(0.96f, 0.78f, 0.09f)
                              : kind == VehicleType.BestBus ? new Color(0.80f, 0.10f, 0.09f)
                              : new Color(Random.Range(0.2f, 0.85f), Random.Range(0.2f, 0.85f), Random.Range(0.25f, 0.9f));
                    var built = VehicleMeshBuilder.BuildVehicle(kind, col, 0.5f, 0);
                    go = built.Root;
                    go.name = $"TrafficAI_{kind}_{i}";
                    wheels = built.WheelMeshes;
                }

                go.transform.SetParent(transform, false);
                go.tag = GameConstants.TagTraffic;
                var colBox = go.AddComponent<BoxCollider>();
                colBox.size = isBike ? new Vector3(0.8f, 1.3f, 2.0f) : (kind == VehicleType.BestBus ? new Vector3(2.4f, 3.0f, 9f) : new Vector3(1.7f, 1.3f, 3.8f));
                colBox.center = new Vector3(0, colBox.size.y * 0.5f, 0);

                int idx = Random.Range(1, seg.Centerline.Count - 2);
                bool rev = (i % 2 == 0);
                go.transform.position = seg.Centerline[idx];

                var ai = go.AddComponent<TrafficVehicleAI>();
                ai.Configure(kind, seg.Centerline, idx, rev, wheels);
                _active.Add(ai);
            }
        }

        private void RefreshDensity() => SpawnPool();

        private GameObject BuildMotorcycleVisual(int id)
        {
            var go = new GameObject($"TrafficAI_Motorcycle_{id}");
            var mb = new MeshBuilder();
            mb.AddBeveledBox(new Vector3(0, 0.78f, 0), new Vector3(0.45f, 0.55f, 1.55f), 0.12f);
            mb.AddCylinder(new Vector3(-0.08f, 0.34f, 0.65f), new Vector3(0.08f, 0.34f, 0.65f), 0.32f, 0.32f, 10);
            mb.AddCylinder(new Vector3(-0.08f, 0.34f, -0.65f), new Vector3(0.08f, 0.34f, -0.65f), 0.32f, 0.32f, 10);
            mb.AddCylinder(new Vector3(-0.35f, 1.05f, 0.45f), new Vector3(0.35f, 1.05f, 0.45f), 0.03f, 0.03f, 5);
            var body = new GameObject("BikeBody");
            body.transform.SetParent(go.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh("Motorcycle");
            body.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit("Mat_BikeAccent", new Color(0.16f, 0.18f, 0.22f), 0.75f, 0.72f);
            // Rider silhouette
            var rmb = new MeshBuilder();
            rmb.AddCylinder(new Vector3(0, 0.95f, -0.1f), new Vector3(0, 1.50f, 0.05f), 0.18f, 0.20f, 8);
            rmb.AddDome(new Vector3(0, 1.55f, 0.08f), 0.14f, 1.0f, 4, 8, false);
            var rider = new GameObject("Rider");
            rider.transform.SetParent(go.transform, false);
            rider.AddComponent<MeshFilter>().sharedMesh = rmb.ToMesh("BikeRider");
            rider.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit($"Mat_Rider_{id % 4}",
                new Color[] { new Color(0.85f, 0.32f, 0.12f), new Color(0.18f, 0.45f, 0.72f), new Color(0.75f, 0.72f, 0.65f), new Color(0.22f, 0.56f, 0.34f) }[id % 4]);
            return go;
        }
    }
}
