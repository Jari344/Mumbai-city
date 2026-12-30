using System.Collections.Generic;
using Mumbai.Core;
using Mumbai.Geometry;
using UnityEngine;

namespace Mumbai.World
{
    public class RoadSegmentData
    {
        public string Name;
        public List<Vector3> Centerline;
        public float Width;
        public bool IsBridge;
        public bool HasPromenade;
    }

    /// <summary>
    /// Procedural spline road network generator creating realistic curved asphalt roads,
    /// concrete curbs, Art Deco sidewalks, Marine Drive promenade, streetlamps, electric poles,
    /// and traffic signal gantries. Exposes centerline splines for AI traffic & GPS routing.
    /// </summary>
    public class RoadNetwork : MonoBehaviour
    {
        public static RoadNetwork Instance { get; private set; }
        public List<RoadSegmentData> Segments { get; } = new List<RoadSegmentData>();
        public List<Light> StreetLampLights { get; } = new List<Light>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BuildNetwork()
        {
            Segments.Clear();
            StreetLampLights.Clear();

            AddRoad("MarineDrive_Coastal", WorldLayout.GetCoastalMarineDrivePath(), 18f, false, true, 16);
            AddRoad("BandraWorli_SeaLink", WorldLayout.GetSeaLinkBridgePath(), 16f, true, false, 18);
            AddRoad("Eastern_Arterial", WorldLayout.GetEasternArterialPath(), 16f, false, false, 16);
            for (int i = 0; i < 4; i++)
                AddRoad($"CrossLink_{i}", WorldLayout.GetCrossCityLinkPath(i), 13f, false, false, 10);

            BuildGroundAndSea();
        }

        private void AddRoad(string name, Vector3[] controlPts, float width, bool isBridge, bool hasPromenade, int density)
        {
            var pts = WorldLayout.SampleCatmullRom(controlPts, density);
            var seg = new RoadSegmentData { Name = name, Centerline = pts, Width = width, IsBridge = isBridge, HasPromenade = hasPromenade };
            Segments.Add(seg);

            var root = new GameObject($"Road_{name}");
            root.transform.SetParent(transform, false);
            root.layer = LayerMask.NameToLayer(GameConstants.LayerRoad) >= 0 ? LayerMask.NameToLayer(GameConstants.LayerRoad) : 0;

            var roadMB = new MeshBuilder();
            var curbMB = new MeshBuilder();
            var promMB = new MeshBuilder();
            var lampPostMB = new MeshBuilder();
            var lampBulbMB = new MeshBuilder();

            float uvV = 0f;
            float hw = width * 0.5f;
            float lampDist = 0f;

            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                Vector3 segVec = b - a;
                float segLen = segVec.magnitude;
                if (segLen < 0.01f) continue;

                Vector3 fwd = segVec / segLen;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float uvVNext = uvV + segLen / 18f;

                roadMB.AddQuad(
                    a - right * hw, a + right * hw, b + right * hw, b - right * hw,
                    new Vector2(0, uvV), new Vector2(1, uvV), new Vector2(1, uvVNext), new Vector2(0, uvVNext));

                // Sidewalks / bridge crash barriers
                float curbW = isBridge ? 1.0f : 3.2f;
                float curbH = isBridge ? 1.15f : 0.24f;
                curbMB.AddBeveledBox((a + b) * 0.5f - right * (hw + curbW * 0.5f) + Vector3.up * (curbH * 0.5f),
                    new Vector3(curbW, curbH, segLen + 0.3f), 0.04f, Quaternion.LookRotation(fwd));
                curbMB.AddBeveledBox((a + b) * 0.5f + right * (hw + curbW * 0.5f) + Vector3.up * (curbH * 0.5f),
                    new Vector3(curbW, curbH, segLen + 0.3f), 0.04f, Quaternion.LookRotation(fwd));

                if (isBridge)
                {
                    // Underside deck girder
                    curbMB.AddBeveledBox((a + b) * 0.5f - Vector3.up * 0.85f, new Vector3(width + 2.2f, 1.7f, segLen + 0.4f), 0.08f, Quaternion.LookRotation(fwd));
                }

                if (hasPromenade)
                {
                    // Wide Marine Drive Queen's Necklace coastal promenade on West (left) side
                    float pw = 10.5f;
                    Vector3 pa = a - right * (hw + 3.0f);
                    Vector3 pb = b - right * (hw + 3.0f);
                    promMB.AddQuad(
                        pa - right * pw + Vector3.up * 0.26f, pa + Vector3.up * 0.26f,
                        pb + Vector3.up * 0.26f, pb - right * pw + Vector3.up * 0.26f,
                        new Vector2(0, uvV), new Vector2(1.5f, uvV), new Vector2(1.5f, uvVNext), new Vector2(0, uvVNext));
                    // Low sea-facing parapet wall
                    curbMB.AddBeveledBox((pa + pb) * 0.5f - right * (pw - 0.35f) + Vector3.up * 0.72f,
                        new Vector3(0.75f, 0.92f, segLen + 0.3f), 0.05f, Quaternion.LookRotation(fwd));
                }

                // Queen's Necklace street lamps every ~28m
                lampDist += segLen;
                if (lampDist >= (hasPromenade ? 22f : 34f))
                {
                    lampDist = 0f;
                    int sides = hasPromenade ? -1 : (i % 2 == 0 ? 1 : -1);
                    Vector3 basePos = a + right * sides * (hw + (isBridge ? 0.6f : 1.9f));
                    Vector3 topPos = basePos + Vector3.up * (isBridge ? 7.8f : 7.0f);
                    Vector3 armEnd = topPos - right * sides * 1.9f + Vector3.up * 0.35f;
                    lampPostMB.AddCylinder(basePos, topPos, 0.14f, 0.08f, 6, false);
                    lampPostMB.AddCylinder(topPos - Vector3.up * 0.2f, armEnd, 0.07f, 0.05f, 5, false);
                    lampBulbMB.AddBeveledBox(armEnd - Vector3.up * 0.1f, new Vector3(0.45f, 0.16f, 0.72f), 0.03f, Quaternion.LookRotation(fwd));

                    // Sparse real point lights only along Marine Drive for mobile perf budget
                    if (hasPromenade && StreetLampLights.Count < 14 && (i % 3 == 0))
                    {
                        var lgo = new GameObject($"LampLight_{StreetLampLights.Count}");
                        lgo.transform.SetParent(root.transform, false);
                        lgo.transform.position = armEnd - Vector3.up * 0.45f;
                        var l = lgo.AddComponent<Light>();
                        l.type = LightType.Point;
                        l.color = new Color(1.0f, 0.68f, 0.30f);
                        l.range = 24f;
                        l.intensity = 1.6f;
                        l.shadows = LightShadows.None;
                        StreetLampLights.Add(l);
                    }
                }

                uvV = uvVNext;
            }

            // Road mesh + collider
            var roadGO = new GameObject("AsphaltDeck");
            roadGO.transform.SetParent(root.transform, false);
            roadGO.tag = GameConstants.TagRoad;
            var rm = roadMB.ToMesh($"{name}_Road");
            roadGO.AddComponent<MeshFilter>().sharedMesh = rm;
            roadGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetRoadMaterial();
            roadGO.AddComponent<MeshCollider>().sharedMesh = rm;

            // Sidewalks / bridge girders + collider
            var curbGO = new GameObject("CurbsAndDeck");
            curbGO.transform.SetParent(root.transform, false);
            var cm = curbMB.ToMesh($"{name}_Curbs");
            curbGO.AddComponent<MeshFilter>().sharedMesh = cm;
            curbGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit(
                "Mat_CoastalConcrete", Color.white, 0f, 0.25f, "Concrete_Coastal_Albedo", "Concrete_Coastal_Normal", null, null, new Vector2(2f, 2f));
            curbGO.AddComponent<MeshCollider>().sharedMesh = cm;

            if (hasPromenade)
            {
                var pGO = new GameObject("Promenade");
                pGO.transform.SetParent(root.transform, false);
                var pm = promMB.ToMesh($"{name}_Promenade");
                pGO.AddComponent<MeshFilter>().sharedMesh = pm;
                pGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit(
                    "Mat_PromenadeStone", Color.white, 0f, 0.32f, "Promenade_Stone_Albedo", "Promenade_Stone_Normal", null, null, new Vector2(1f, 1f));
                pGO.AddComponent<MeshCollider>().sharedMesh = pm;
            }

            if (lampPostMB.VertexCount > 0)
            {
                var lpGO = new GameObject("StreetLampPosts");
                lpGO.transform.SetParent(root.transform, false);
                lpGO.AddComponent<MeshFilter>().sharedMesh = lampPostMB.ToMesh($"{name}_Posts");
                lpGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit("Mat_DarkSteel", new Color(0.14f, 0.16f, 0.19f), 0.72f, 0.55f);

                var lbGO = new GameObject("StreetLampBulbs");
                lbGO.transform.SetParent(root.transform, false);
                lbGO.AddComponent<MeshFilter>().sharedMesh = lampBulbMB.ToMesh($"{name}_Bulbs");
                lbGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_QueensNecklaceGlow", new Color(1.0f, 0.64f, 0.22f), 2.8f);
            }
        }

        private void BuildGroundAndSea()
        {
            // City land base plateau (east of coastline X >= -118)
            var landMB = new MeshBuilder();
            landMB.AddQuad(
                new Vector3(-118f, -0.08f, -450f), new Vector3(420f, -0.08f, -450f),
                new Vector3(420f, -0.08f, 920f), new Vector3(-118f, -0.08f, 920f),
                new Vector2(0, 0), new Vector2(60, 0), new Vector2(60, 140), new Vector2(0, 140));
            var landGO = new GameObject("MumbaiLandBase");
            landGO.transform.SetParent(transform, false);
            var lm = landMB.ToMesh("LandBase");
            landGO.AddComponent<MeshFilter>().sharedMesh = lm;
            landGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit(
                "Mat_CityGround", new Color(0.45f, 0.43f, 0.40f), 0f, 0.22f, "Concrete_Coastal_Albedo", "Concrete_Coastal_Normal");
            landGO.AddComponent<MeshCollider>().sharedMesh = lm;

            // Arabian Sea ocean plane (high resolution grid for smooth Gerstner waves)
            var seaMB = new MeshBuilder();
            int gx = 32, gz = 40;
            float minX = -1200f, maxX = 180f, minZ = -900f, maxZ = 1400f;
            for (int z = 0; z < gz; z++)
            {
                float z0 = Mathf.Lerp(minZ, maxZ, (float)z / gz);
                float z1 = Mathf.Lerp(minZ, maxZ, (float)(z + 1) / gz);
                for (int x = 0; x < gx; x++)
                {
                    float x0 = Mathf.Lerp(minX, maxX, (float)x / gx);
                    float x1 = Mathf.Lerp(minX, maxX, (float)(x + 1) / gx);
                    seaMB.AddQuad(
                        new Vector3(x0, GameConstants.SeaLevelY, z0),
                        new Vector3(x0, GameConstants.SeaLevelY, z1),
                        new Vector3(x1, GameConstants.SeaLevelY, z1),
                        new Vector3(x1, GameConstants.SeaLevelY, z0),
                        new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                }
            }
            var seaGO = new GameObject("ArabianSeaOcean");
            seaGO.transform.SetParent(transform, false);
            seaGO.tag = "Water";
            int waterLayer = LayerMask.NameToLayer(GameConstants.LayerWater);
            if (waterLayer >= 0) seaGO.layer = waterLayer;
            seaGO.AddComponent<MeshFilter>().sharedMesh = seaMB.ToMesh("ArabianSea", false);
            seaGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetWaterMaterial();
        }
    }
}
