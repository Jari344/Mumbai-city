using Mumbai.Core;
using UnityEngine;

namespace Mumbai.Geometry
{
    public class BuiltVehicleVisuals
    {
        public GameObject Root;
        public Renderer[] PaintRenderers;
        public Renderer GlassRenderer;
        public Renderer[] RimRenderers;
        public Renderer[] HeadlightRenderers;
        public Renderer[] BrakeLightRenderers;
        public Renderer[] ReverseLightRenderers;
        public Transform[] WheelMeshes;
        public Transform SteeringWheel;
        public Transform SpeedNeedle;
        public MeshFilter[] DeformableBodyFilters;
        public Vector3 DriverSeatLocalPos;
        public Vector3 CockpitCamLocalPos;
        public float WheelRadius;
        public Vector3[] WheelOffsets;
        public bool IsThreeWheeler;
    }

    /// <summary>
    /// Builds sculpted multi-part 3D vehicle models (curved cabins, wheel wells, roof racks,
    /// mirrors, spoked alloy rims, glowing headlight/tail pods, interior dashboards & steering wheels)
    /// for all iconic Mumbai vehicles. Zero raw primitive boxes as final vehicle bodies.
    /// </summary>
    public static class VehicleMeshBuilder
    {
        public static BuiltVehicleVisuals BuildVehicle(VehicleType type, Color paintColor, float windowTint = 0.45f, int rimStyle = 0)
        {
            var root = new GameObject($"Visual_{type}");
            var paintMat = MumbaiMaterialLibrary.CreateUniqueCarPaint(paintColor, type == VehicleType.SportsCoupe ? 0.78f : 0.56f, 0.88f);
            var blackMat = MumbaiMaterialLibrary.GetLit("Mat_VehicleBlackTrim", new Color(0.08f, 0.085f, 0.095f), 0.25f, 0.5f);
            var chromeMat = MumbaiMaterialLibrary.GetLit("Mat_VehicleChrome", new Color(0.84f, 0.86f, 0.9f), 0.95f, 0.92f);
            var tireMat = MumbaiMaterialLibrary.GetLit("Mat_TireRubber", new Color(0.11f, 0.11f, 0.12f), 0.05f, 0.24f, "Tire_Tread_Albedo", "Tire_Tread_Normal");
            var rimMat = MumbaiMaterialLibrary.GetLit($"Mat_Rim_{rimStyle}", rimStyle == 1 ? new Color(0.86f, 0.68f, 0.26f) : new Color(0.76f, 0.79f, 0.82f), 0.88f, 0.86f);
            var glassMat = MumbaiMaterialLibrary.GetGlassMaterial($"Mat_Glass_{Mathf.RoundToInt(windowTint * 10)}", windowTint);
            var headlightMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_Headlight", new Color(1.0f, 0.94f, 0.78f), 2.8f);
            var brakeMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_BrakeLight", new Color(1.0f, 0.10f, 0.05f), 1.4f);
            var revMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_ReverseLight", new Color(0.95f, 0.96f, 1.0f), 0.2f);
            var dashMat = MumbaiMaterialLibrary.GetLit("Mat_DashDark", new Color(0.09f, 0.095f, 0.11f), 0.1f, 0.35f);
            var greenMat = MumbaiMaterialLibrary.CreateUniqueCarPaint(new Color(0.06f, 0.36f, 0.20f), 0.35f, 0.72f);

            switch (type)
            {
                case VehicleType.AutoRickshaw:
                    return BuildAutoRickshaw(root, paintMat, greenMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                case VehicleType.BestBus:
                    return BuildBestBus(root, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                case VehicleType.SportsCoupe:
                    return BuildCar(root, 1.96f, 4.45f, 1.18f, 0.36f, 0.95f, 0.48f, true, false, false, false, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                case VehicleType.UrbanSUV:
                    return BuildCar(root, 1.98f, 4.65f, 1.78f, 0.42f, 1.08f, 0.72f, false, true, false, false, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                case VehicleType.IndianHatchback:
                    return BuildCar(root, 1.74f, 3.85f, 1.48f, 0.32f, 0.90f, 0.56f, false, false, true, false, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                case VehicleType.ModernSedan:
                    return BuildCar(root, 1.84f, 4.55f, 1.44f, 0.34f, 0.92f, 0.52f, false, false, false, false, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
                default: // Kaali-Peeli Premier Padmini Taxi
                    return BuildCar(root, 1.70f, 4.18f, 1.50f, 0.31f, 0.92f, 0.58f, false, false, false, true, paintMat, blackMat, chromeMat, tireMat, rimMat, glassMat, headlightMat, brakeMat, revMat, dashMat);
            }
        }

        private static BuiltVehicleVisuals BuildCar(GameObject root, float width, float length, float height, float wheelR, float cabinRatio, float cabinH,
            bool sporty, bool suv, bool hatch, bool kaaliPeeli,
            Material paintMat, Material blackMat, Material chromeMat, Material tireMat, Material rimMat,
            Material glassMat, Material hlMat, Material brkMat, Material revMat, Material dashMat)
        {
            var bodyMB = new MeshBuilder();
            var trimMB = new MeshBuilder();
            var glassMB = new MeshBuilder();
            var hlMB = new MeshBuilder();
            var brkMB = new MeshBuilder();
            var revMB = new MeshBuilder();
            var chromeMB = new MeshBuilder();

            float lowerH = height - cabinH - wheelR * 0.65f;
            float baseY = wheelR * 0.68f;
            float halfL = length * 0.5f;
            float halfW = width * 0.5f;

            // Main sculpted lower body with curved bevels
            bodyMB.AddBeveledBox(new Vector3(0, baseY + lowerH * 0.5f, 0), new Vector3(width, lowerH, length), sporty ? 0.14f : 0.11f, null, 0.5f);

            // Sloped hood & trunk profile
            float hoodLen = length * (sporty ? 0.34f : (hatch ? 0.24f : 0.28f));
            bodyMB.AddBeveledBox(new Vector3(0, baseY + lowerH * 0.95f, halfL - hoodLen * 0.52f),
                new Vector3(width * 0.94f, lowerH * 0.24f, hoodLen), 0.08f, Quaternion.Euler(sporty ? 6f : 3f, 0, 0), 0.5f);

            // Cabin roof shell (black upper for classic Kaali-Peeli!)
            float cabZ = hatch ? -0.22f : (suv ? -0.20f : (sporty ? -0.18f : -0.08f));
            float cabLen = length * (suv ? 0.64f : (hatch ? 0.56f : (sporty ? 0.44f : 0.50f)));
            var roofTarget = kaaliPeeli ? trimMB : bodyMB;
            roofTarget.AddBeveledBox(new Vector3(0, baseY + lowerH + cabinH - 0.07f, cabZ),
                new Vector3(width * 0.84f, 0.14f, cabLen * 0.84f), 0.06f, null, 0.5f);

            // Pillars A, B, C framing cabin glass
            float pillarY = baseY + lowerH + cabinH * 0.48f;
            float pW = width * 0.40f;
            for (int side = -1; side <= 1; side += 2)
            {
                roofTarget.AddBeveledBox(new Vector3(side * pW, pillarY, cabZ + cabLen * 0.42f), new Vector3(0.09f, cabinH, 0.11f), 0.02f, Quaternion.Euler(-22f, 0, side * 8f));
                roofTarget.AddBeveledBox(new Vector3(side * pW, pillarY, cabZ), new Vector3(0.08f, cabinH, 0.11f), 0.02f, Quaternion.Euler(0, 0, side * 6f));
                roofTarget.AddBeveledBox(new Vector3(side * pW, pillarY, cabZ - cabLen * 0.42f), new Vector3(0.11f, cabinH, 0.14f), 0.02f, Quaternion.Euler(suv ? 6f : 24f, 0, side * 8f));
                // Side mirrors
                trimMB.AddBeveledBox(new Vector3(side * (halfW + 0.11f), baseY + lowerH + 0.08f, cabZ + cabLen * 0.30f), new Vector3(0.18f, 0.11f, 0.14f), 0.03f);
                // Side skirt flares
                trimMB.AddBeveledBox(new Vector3(side * (halfW - 0.02f), baseY + 0.08f, 0), new Vector3(0.08f, 0.15f, length * 0.54f), 0.02f);
            }

            // Glass greenhouse
            glassMB.AddBeveledBox(new Vector3(0, baseY + lowerH + cabinH * 0.46f, cabZ),
                new Vector3(width * 0.80f, cabinH * 0.82f, cabLen * 0.84f), 0.05f);

            // Bumpers, grille, license plates
            chromeMB.AddBeveledBox(new Vector3(0, baseY + 0.18f, halfL + 0.05f), new Vector3(width * 0.94f, 0.16f, 0.14f), 0.04f);
            chromeMB.AddBeveledBox(new Vector3(0, baseY + 0.18f, -halfL - 0.05f), new Vector3(width * 0.94f, 0.16f, 0.14f), 0.04f);
            trimMB.AddBeveledBox(new Vector3(0, baseY + lowerH * 0.45f, halfL + 0.02f), new Vector3(width * 0.52f, lowerH * 0.36f, 0.06f), 0.02f);

            // Sporty rear wing / SUV roof rails / Kaali-Peeli taxi sign
            if (sporty)
            {
                trimMB.AddBeveledBox(new Vector3(0, baseY + lowerH + 0.34f, -halfL + 0.25f), new Vector3(width * 0.92f, 0.06f, 0.30f), 0.02f);
                trimMB.AddBeveledBox(new Vector3(-width * 0.32f, baseY + lowerH + 0.18f, -halfL + 0.28f), new Vector3(0.06f, 0.28f, 0.20f), 0.01f);
                trimMB.AddBeveledBox(new Vector3(width * 0.32f, baseY + lowerH + 0.18f, -halfL + 0.28f), new Vector3(0.06f, 0.28f, 0.20f), 0.01f);
            }
            if (suv)
            {
                for (int side = -1; side <= 1; side += 2)
                    chromeMB.AddBeveledBox(new Vector3(side * width * 0.34f, baseY + lowerH + cabinH + 0.06f, cabZ), new Vector3(0.06f, 0.08f, cabLen * 0.72f), 0.02f);
                // Rear spare wheel housing
                trimMB.AddCylinder(new Vector3(0, baseY + lowerH * 0.65f, -halfL - 0.02f), new Vector3(0, baseY + lowerH * 0.65f, -halfL - 0.24f), wheelR * 0.85f, wheelR * 0.85f, 14);
            }
            if (kaaliPeeli)
            {
                // Yellow & black classic Mumbai hood & roof taxi lamp
                bodyMB.AddBeveledBox(new Vector3(0, baseY + lowerH + cabinH + 0.07f, cabZ + 0.32f), new Vector3(0.42f, 0.14f, 0.20f), 0.03f);
                // Yellow lower belt stripe around black roof
                bodyMB.AddBeveledBox(new Vector3(0, baseY + lowerH + 0.03f, 0), new Vector3(width + 0.02f, 0.12f, length * 0.96f), 0.02f);
                // Dual round chrome headlamp bezels
                for (int side = -1; side <= 1; side += 2)
                    chromeMB.AddCylinder(new Vector3(side * width * 0.35f, baseY + lowerH * 0.56f, halfL - 0.02f), new Vector3(side * width * 0.35f, baseY + lowerH * 0.56f, halfL + 0.06f), 0.14f, 0.13f, 12);
            }

            // Headlights, Brake lights & Reverse lights
            float lightY = baseY + lowerH * 0.56f;
            for (int side = -1; side <= 1; side += 2)
            {
                hlMB.AddBeveledBox(new Vector3(side * width * 0.35f, lightY, halfL + 0.03f), new Vector3(kaaliPeeli ? 0.20f : 0.32f, 0.14f, 0.06f), 0.02f);
                brkMB.AddBeveledBox(new Vector3(side * width * 0.35f, lightY + 0.04f, -halfL - 0.03f), new Vector3(0.32f, 0.13f, 0.06f), 0.02f);
                revMB.AddBeveledBox(new Vector3(side * width * 0.22f, lightY - 0.06f, -halfL - 0.03f), new Vector3(0.14f, 0.09f, 0.05f), 0.01f);
            }

            var bodyGO = CreatePart(root.transform, "BodyShell", bodyMB.ToMesh("CarBody"), kaaliPeeli ? trimMat : paintMat);
            // Make Kaali-Peeli fenders/doors yellow!
            if (kaaliPeeli)
                bodyGO.GetComponent<MeshRenderer>().sharedMaterial = paintMat;
            var trimGO = CreatePart(root.transform, "TrimRoof", trimMB.ToMesh("CarTrim"), kaaliPeeli ? blackMat : blackMat);
            var glassGO = CreatePart(root.transform, "Glass", glassMB.ToMesh("CarGlass"), glassMat);
            CreatePart(root.transform, "Chrome", chromeMB.ToMesh("CarChrome"), chromeMat);
            var hlGO = CreatePart(root.transform, "Headlights", hlMB.ToMesh("Headlights"), hlMat);
            var brkGO = CreatePart(root.transform, "BrakeLights", brkMB.ToMesh("BrakeLights"), brkMat);
            var revGO = CreatePart(root.transform, "ReverseLights", revMB.ToMesh("ReverseLights"), revMat);

            // Interior dashboard + steering wheel (right-hand drive for India!)
            float rhdX = width * 0.22f;
            float dashZ = cabZ + cabLen * 0.24f;
            float dashY = baseY + lowerH + 0.06f;
            var dashMB = new MeshBuilder();
            dashMB.AddBeveledBox(new Vector3(0, dashY - 0.08f, dashZ), new Vector3(width * 0.78f, 0.26f, 0.42f), 0.04f);
            CreatePart(root.transform, "InteriorDashboard", dashMB.ToMesh("Dashboard"), dashMat);

            // Glowing gauge backing
            var gaugeMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_DashGauge", new Color(1.0f, 0.45f, 0.12f), 1.6f);
            var gaugeMB = new MeshBuilder();
            gaugeMB.AddBeveledBox(new Vector3(rhdX, dashY + 0.05f, dashZ - 0.19f), new Vector3(0.32f, 0.12f, 0.04f), 0.01f);
            CreatePart(root.transform, "DashGauges", gaugeMB.ToMesh("DashGauges"), gaugeMat);

            var steerGO = BuildSteeringWheel(root.transform, new Vector3(rhdX, dashY + 0.10f, dashZ - 0.28f), blackMat, chromeMat);
            var needleGO = new GameObject("SpeedNeedle");
            needleGO.transform.SetParent(root.transform, false);
            needleGO.transform.localPosition = new Vector3(rhdX, dashY + 0.05f, dashZ - 0.215f);
            var nMB = new MeshBuilder();
            nMB.AddBeveledBox(new Vector3(0, 0.03f, 0), new Vector3(0.012f, 0.06f, 0.008f), 0.002f);
            CreatePart(needleGO.transform, "NeedleBlade", nMB.ToMesh("Needle"), brkMat);

            // Four detailed wheels
            float axleFrontZ = halfL * 0.64f;
            float axleRearZ = -halfL * 0.62f;
            float trackX = halfW - 0.06f;
            Vector3[] offsets = {
                new Vector3(-trackX, wheelR, axleFrontZ),
                new Vector3(trackX, wheelR, axleFrontZ),
                new Vector3(-trackX, wheelR, axleRearZ),
                new Vector3(trackX, wheelR, axleRearZ)
            };
            var wheelMeshes = new Transform[4];
            var rimRenderers = new Renderer[4];
            for (int w = 0; w < 4; w++)
            {
                var builtW = BuildWheel(root.transform, $"Wheel_{w}", offsets[w], wheelR, sporty ? 0.26f : 0.22f, tireMat, rimMat);
                wheelMeshes[w] = builtW.wheelTransform;
                rimRenderers[w] = builtW.rimRenderer;
            }

            return new BuiltVehicleVisuals
            {
                Root = root,
                PaintRenderers = new[] { bodyGO.GetComponent<Renderer>() },
                GlassRenderer = glassGO.GetComponent<Renderer>(),
                RimRenderers = rimRenderers,
                HeadlightRenderers = new[] { hlGO.GetComponent<Renderer>() },
                BrakeLightRenderers = new[] { brkGO.GetComponent<Renderer>() },
                ReverseLightRenderers = new[] { revGO.GetComponent<Renderer>() },
                WheelMeshes = wheelMeshes,
                SteeringWheel = steerGO.transform,
                SpeedNeedle = needleGO.transform,
                DeformableBodyFilters = new[] { bodyGO.GetComponent<MeshFilter>() },
                DriverSeatLocalPos = new Vector3(rhdX, baseY + 0.30f, cabZ - 0.02f),
                CockpitCamLocalPos = new Vector3(rhdX, baseY + lowerH + cabinH * 0.44f, cabZ - 0.08f),
                WheelRadius = wheelR,
                WheelOffsets = offsets,
                IsThreeWheeler = false
            };
        }

        private static BuiltVehicleVisuals BuildAutoRickshaw(GameObject root, Material yellowMat, Material greenMat, Material blackMat,
            Material chromeMat, Material tireMat, Material rimMat, Material glassMat, Material hlMat, Material brkMat, Material revMat, Material dashMat)
        {
            var yellowMB = new MeshBuilder();
            var greenMB = new MeshBuilder();
            var canopyMB = new MeshBuilder();
            var glassMB = new MeshBuilder();
            var chromeMB = new MeshBuilder();
            var hlMB = new MeshBuilder();
            var brkMB = new MeshBuilder();

            // Iconic curved front cowling & lower green tub
            greenMB.AddBeveledBox(new Vector3(0, 0.56f, -0.35f), new Vector3(1.26f, 0.56f, 1.52f), 0.14f);
            greenMB.AddBeveledBox(new Vector3(0, 0.58f, 0.65f), new Vector3(0.98f, 0.62f, 0.65f), 0.18f);
            // Yellow upper belt band
            yellowMB.AddBeveledBox(new Vector3(0, 0.86f, -0.32f), new Vector3(1.28f, 0.18f, 1.48f), 0.06f);
            yellowMB.AddBeveledBox(new Vector3(0, 0.88f, 0.65f), new Vector3(1.02f, 0.24f, 0.64f), 0.09f);
            // Front mudguard fairing
            yellowMB.AddDome(new Vector3(0, 0.38f, 1.05f), 0.25f, 0.72f, 5, 10, false);

            // Curved black canvas canopy top (classic Mumbai auto silhouette!)
            canopyMB.AddBeveledBox(new Vector3(0, 1.62f, -0.15f), new Vector3(1.28f, 0.18f, 2.02f), 0.09f);
            // Tubular canopy frame posts
            for (int side = -1; side <= 1; side += 2)
            {
                chromeMB.AddCylinder(new Vector3(side * 0.52f, 0.96f, 0.65f), new Vector3(side * 0.54f, 1.58f, 0.56f), 0.03f, 0.03f, 6);
                chromeMB.AddCylinder(new Vector3(side * 0.58f, 0.92f, -0.95f), new Vector3(side * 0.58f, 1.58f, -1.02f), 0.03f, 0.03f, 6);
                // Passenger side guard bar
                chromeMB.AddCylinder(new Vector3(side * 0.60f, 0.96f, -0.05f), new Vector3(side * 0.60f, 0.96f, -0.95f), 0.025f, 0.025f, 6);
            }
            // Rear canvas flap & passenger bench
            canopyMB.AddBeveledBox(new Vector3(0, 1.28f, -1.06f), new Vector3(1.22f, 0.66f, 0.09f), 0.04f);
            canopyMB.AddBeveledBox(new Vector3(0, 0.72f, -0.68f), new Vector3(1.10f, 0.22f, 0.44f), 0.05f);

            // Front angled windshield
            glassMB.AddBeveledBox(new Vector3(0, 1.28f, 0.66f), new Vector3(0.98f, 0.56f, 0.06f), 0.02f, Quaternion.Euler(-14f, 0, 0));

            // Center round headlamp & twin rear tail pods
            hlMB.AddCylinder(new Vector3(0, 0.72f, 0.98f), new Vector3(0, 0.72f, 1.06f), 0.11f, 0.10f, 10);
            for (int side = -1; side <= 1; side += 2)
                brkMB.AddBeveledBox(new Vector3(side * 0.48f, 0.65f, -1.12f), new Vector3(0.16f, 0.11f, 0.05f), 0.02f);

            var yellowGO = CreatePart(root.transform, "AutoYellowTrim", yellowMB.ToMesh("AutoYellow"), yellowMat);
            var greenGO = CreatePart(root.transform, "AutoGreenBody", greenMB.ToMesh("AutoGreen"), greenMat);
            CreatePart(root.transform, "AutoCanopy", canopyMB.ToMesh("AutoCanopy"), blackMat);
            var glassGO = CreatePart(root.transform, "Glass", glassMB.ToMesh("AutoGlass"), glassMat);
            CreatePart(root.transform, "Chrome", chromeMB.ToMesh("AutoChrome"), chromeMat);
            var hlGO = CreatePart(root.transform, "Headlight", hlMB.ToMesh("AutoHL"), hlMat);
            var brkGO = CreatePart(root.transform, "BrakeLights", brkMB.ToMesh("AutoBrk"), brkMat);

            // Handlebar steer
            var steerGO = new GameObject("AutoHandlebar");
            steerGO.transform.SetParent(root.transform, false);
            steerGO.transform.localPosition = new Vector3(0, 0.98f, 0.52f);
            var hbMB = new MeshBuilder();
            hbMB.AddCylinder(new Vector3(-0.28f, 0, 0), new Vector3(0.28f, 0, 0), 0.024f, 0.024f, 6);
            hbMB.AddCylinder(new Vector3(0, -0.25f, 0), new Vector3(0, 0, 0), 0.03f, 0.025f, 6);
            CreatePart(steerGO.transform, "Bar", hbMB.ToMesh("AutoBar"), chromeMat);

            // Three wheels (1 front centered, 2 rear)
            float wheelR = 0.24f;
            Vector3[] offsets = {
                new Vector3(0f, wheelR, 0.96f),
                new Vector3(-0.56f, wheelR, -0.82f),
                new Vector3(0.56f, wheelR, -0.82f)
            };
            var wheelMeshes = new Transform[3];
            var rimRenderers = new Renderer[3];
            for (int w = 0; w < 3; w++)
            {
                var bw = BuildWheel(root.transform, $"Wheel_{w}", offsets[w], wheelR, 0.14f, tireMat, rimMat);
                wheelMeshes[w] = bw.wheelTransform;
                rimRenderers[w] = bw.rimRenderer;
            }

            return new BuiltVehicleVisuals
            {
                Root = root,
                PaintRenderers = new[] { yellowGO.GetComponent<Renderer>(), greenGO.GetComponent<Renderer>() },
                GlassRenderer = glassGO.GetComponent<Renderer>(),
                RimRenderers = rimRenderers,
                HeadlightRenderers = new[] { hlGO.GetComponent<Renderer>() },
                BrakeLightRenderers = new[] { brkGO.GetComponent<Renderer>() },
                ReverseLightRenderers = new Renderer[0],
                WheelMeshes = wheelMeshes,
                SteeringWheel = steerGO.transform,
                SpeedNeedle = null,
                DeformableBodyFilters = new[] { greenGO.GetComponent<MeshFilter>() },
                DriverSeatLocalPos = new Vector3(0f, 0.72f, 0.10f),
                CockpitCamLocalPos = new Vector3(0f, 1.32f, 0.12f),
                WheelRadius = wheelR,
                WheelOffsets = offsets,
                IsThreeWheeler = true
            };
        }

        private static BuiltVehicleVisuals BuildBestBus(GameObject root, Material redMat, Material blackMat, Material chromeMat,
            Material tireMat, Material rimMat, Material glassMat, Material hlMat, Material brkMat, Material revMat, Material dashMat)
        {
            var redMB = new MeshBuilder();
            var whiteMB = new MeshBuilder();
            var glassMB = new MeshBuilder();
            var hlMB = new MeshBuilder();
            var brkMB = new MeshBuilder();
            var trimMB = new MeshBuilder();

            // Iconic Mumbai BEST Double-Decker Red Bus!
            float w = 2.48f, l = 9.4f;
            redMB.AddBeveledBox(new Vector3(0, 1.35f, 0), new Vector3(w, 1.72f, l), 0.16f);
            redMB.AddBeveledBox(new Vector3(0, 3.05f, -0.05f), new Vector3(w - 0.04f, 1.75f, l - 0.15f), 0.18f);
            whiteMB.AddBeveledBox(new Vector3(0, 2.22f, 0), new Vector3(w + 0.03f, 0.24f, l - 0.05f), 0.03f);
            // Destination board amber LED
            var signMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_BusDest", new Color(1.0f, 0.65f, 0.15f), 1.8f);
            var signMB = new MeshBuilder();
            signMB.AddBeveledBox(new Vector3(0, 2.24f, l * 0.5f + 0.01f), new Vector3(1.5f, 0.30f, 0.06f), 0.02f);
            CreatePart(root.transform, "DestBoard", signMB.ToMesh("BusSign"), signMat);

            // Lower & upper window bands
            glassMB.AddBeveledBox(new Vector3(0, 1.62f, 0.10f), new Vector3(w + 0.01f, 0.78f, l - 0.4f), 0.04f);
            glassMB.AddBeveledBox(new Vector3(0, 3.22f, 0.0f), new Vector3(w - 0.02f, 0.85f, l - 0.45f), 0.04f);

            // Bumpers & mirrors
            trimMB.AddBeveledBox(new Vector3(0, 0.52f, l * 0.5f + 0.08f), new Vector3(w * 0.96f, 0.28f, 0.20f), 0.05f);
            trimMB.AddBeveledBox(new Vector3(0, 0.52f, -l * 0.5f - 0.08f), new Vector3(w * 0.96f, 0.28f, 0.20f), 0.05f);

            for (int s = -1; s <= 1; s += 2)
            {
                hlMB.AddBeveledBox(new Vector3(s * 0.92f, 0.78f, l * 0.5f + 0.04f), new Vector3(0.32f, 0.20f, 0.08f), 0.02f);
                brkMB.AddBeveledBox(new Vector3(s * 0.92f, 0.82f, -l * 0.5f - 0.04f), new Vector3(0.28f, 0.24f, 0.08f), 0.02f);
            }

            var redGO = CreatePart(root.transform, "BusBody", redMB.ToMesh("BusBody"), redMat);
            CreatePart(root.transform, "BusStripe", whiteMB.ToMesh("BusStripe"), MumbaiMaterialLibrary.GetLit("Mat_Cream", new Color(0.94f, 0.91f, 0.84f)));
            var glassGO = CreatePart(root.transform, "Glass", glassMB.ToMesh("BusGlass"), glassMat);
            CreatePart(root.transform, "BusTrim", trimMB.ToMesh("BusTrim"), blackMat);
            var hlGO = CreatePart(root.transform, "Headlights", hlMB.ToMesh("BusHL"), hlMat);
            var brkGO = CreatePart(root.transform, "BrakeLights", brkMB.ToMesh("BusBrk"), brkMat);
            var steerGO = BuildSteeringWheel(root.transform, new Vector3(0.75f, 1.48f, l * 0.5f - 0.9f), blackMat, chromeMat);

            float wheelR = 0.52f;
            Vector3[] offsets = {
                new Vector3(-1.12f, wheelR, 3.0f),
                new Vector3(1.12f, wheelR, 3.0f),
                new Vector3(-1.12f, wheelR, -2.85f),
                new Vector3(1.12f, wheelR, -2.85f)
            };
            var wheelMeshes = new Transform[4];
            var rimRenderers = new Renderer[4];
            for (int i = 0; i < 4; i++)
            {
                var bw = BuildWheel(root.transform, $"Wheel_{i}", offsets[i], wheelR, 0.30f, tireMat, rimMat);
                wheelMeshes[i] = bw.wheelTransform;
                rimRenderers[i] = bw.rimRenderer;
            }

            return new BuiltVehicleVisuals
            {
                Root = root,
                PaintRenderers = new[] { redGO.GetComponent<Renderer>() },
                GlassRenderer = glassGO.GetComponent<Renderer>(),
                RimRenderers = rimRenderers,
                HeadlightRenderers = new[] { hlGO.GetComponent<Renderer>() },
                BrakeLightRenderers = new[] { brkGO.GetComponent<Renderer>() },
                ReverseLightRenderers = new Renderer[0],
                WheelMeshes = wheelMeshes,
                SteeringWheel = steerGO.transform,
                SpeedNeedle = null,
                DeformableBodyFilters = new[] { redGO.GetComponent<MeshFilter>() },
                DriverSeatLocalPos = new Vector3(0.75f, 1.35f, l * 0.5f - 1.15f),
                CockpitCamLocalPos = new Vector3(0.75f, 1.92f, l * 0.5f - 1.10f),
                WheelRadius = wheelR,
                WheelOffsets = offsets,
                IsThreeWheeler = false
            };
        }

        public static GameObject BuildLocalTrainCoach(string name, int coachIndex)
        {
            var go = new GameObject(name);
            var bodyMat = MumbaiMaterialLibrary.GetLit("Mat_EMU_PurpleCream", new Color(0.45f, 0.20f, 0.56f), 0.35f, 0.65f);
            var stripeMat = MumbaiMaterialLibrary.GetLit("Mat_EMU_Cream", new Color(0.95f, 0.90f, 0.78f), 0.1f, 0.5f);
            var roofMat = MumbaiMaterialLibrary.GetLit("Mat_EMU_Roof", new Color(0.32f, 0.34f, 0.37f), 0.45f, 0.3f);
            var glassMat = MumbaiMaterialLibrary.GetGlassMaterial("Mat_EMU_Glass", 0.55f);
            var hlMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_TrainHL", new Color(1.0f, 0.92f, 0.72f), 3.0f);

            var mb = new MeshBuilder();
            mb.AddBeveledBox(new Vector3(0, 2.0f, 0), new Vector3(3.2f, 2.75f, 18.0f), 0.18f);
            CreatePart(go.transform, "CoachShell", mb.ToMesh("CoachShell"), bodyMat);

            var sm = new MeshBuilder();
            sm.AddBeveledBox(new Vector3(0, 1.55f, 0), new Vector3(3.24f, 0.55f, 17.85f), 0.04f);
            CreatePart(go.transform, "CreamStripe", sm.ToMesh("CoachStripe"), stripeMat);

            var rm = new MeshBuilder();
            rm.AddBeveledBox(new Vector3(0, 3.48f, 0), new Vector3(3.05f, 0.32f, 17.8f), 0.14f);
            CreatePart(go.transform, "Roof", rm.ToMesh("CoachRoof"), roofMat);

            var gm = new MeshBuilder();
            gm.AddBeveledBox(new Vector3(0, 2.42f, 0), new Vector3(3.23f, 0.78f, 16.4f), 0.03f);
            CreatePart(go.transform, "Windows", gm.ToMesh("CoachWin"), glassMat);

            if (coachIndex == 0)
            {
                var hmb = new MeshBuilder();
                hmb.AddBeveledBox(new Vector3(0, 2.1f, 9.04f), new Vector3(0.45f, 0.32f, 0.08f), 0.03f);
                CreatePart(go.transform, "Headlamp", hmb.ToMesh("TrainHL"), hlMat);
            }
            // Bogies
            var bmb = new MeshBuilder();
            bmb.AddBeveledBox(new Vector3(0, 0.45f, 6.2f), new Vector3(2.2f, 0.65f, 3.2f), 0.06f);
            bmb.AddBeveledBox(new Vector3(0, 0.45f, -6.2f), new Vector3(2.2f, 0.65f, 3.2f), 0.06f);
            CreatePart(go.transform, "Bogies", bmb.ToMesh("Bogies"), roofMat);

            return go;
        }

        private static GameObject BuildSteeringWheel(Transform parent, Vector3 localPos, Material blackMat, Material chromeMat)
        {
            var go = new GameObject("SteeringWheel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            var mb = new MeshBuilder();
            int segs = 14;
            float rad = 0.175f;
            for (int i = 0; i < segs; i++)
            {
                float a0 = (float)i / segs * Mathf.PI * 2f;
                float a1 = (float)(i + 1) / segs * Mathf.PI * 2f;
                mb.AddCylinder(
                    new Vector3(Mathf.Cos(a0) * rad, Mathf.Sin(a0) * rad, 0),
                    new Vector3(Mathf.Cos(a1) * rad, Mathf.Sin(a1) * rad, 0), 0.02f, 0.02f, 5, false);
            }
            mb.AddCylinder(new Vector3(0, 0, 0.04f), new Vector3(0, 0, -0.02f), 0.055f, 0.045f, 8);
            mb.AddBeveledBox(new Vector3(0, -0.08f, 0), new Vector3(0.04f, 0.16f, 0.02f), 0.005f);
            mb.AddBeveledBox(new Vector3(-0.08f, 0, 0), new Vector3(0.16f, 0.04f, 0.02f), 0.005f);
            mb.AddBeveledBox(new Vector3(0.08f, 0, 0), new Vector3(0.16f, 0.04f, 0.02f), 0.005f);
            CreatePart(go.transform, "Rim", mb.ToMesh("SteeringWheel"), blackMat);
            return go;
        }

        private static (Transform wheelTransform, Renderer rimRenderer) BuildWheel(Transform parent, string name, Vector3 localPos, float radius, float width, Material tireMat, Material rimMat)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;

            var tireMB = new MeshBuilder();
            tireMB.AddCylinder(new Vector3(-width * 0.5f, 0, 0), new Vector3(width * 0.5f, 0, 0), radius, radius, 16, true);
            CreatePart(pivot.transform, "Tire", tireMB.ToMesh("Tire"), tireMat);

            var rimMB = new MeshBuilder();
            float rimR = radius * 0.62f;
            rimMB.AddCylinder(new Vector3(-width * 0.52f, 0, 0), new Vector3(width * 0.52f, 0, 0), rimR, rimR, 12, true);
            // 5 raised alloy spokes
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f;
                rimMB.AddBeveledBox(new Vector3(width * 0.52f, 0, 0), new Vector3(0.04f, rimR * 1.85f, 0.065f), 0.008f, Quaternion.Euler(ang, 0, 0));
                rimMB.AddBeveledBox(new Vector3(-width * 0.52f, 0, 0), new Vector3(0.04f, rimR * 1.85f, 0.065f), 0.008f, Quaternion.Euler(ang, 0, 0));
            }
            var rimGO = CreatePart(pivot.transform, "AlloyRim", rimMB.ToMesh("Rim"), rimMat);
            return (pivot.transform, rimGO.GetComponent<Renderer>());
        }

        private static GameObject CreatePart(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }
    }
}
