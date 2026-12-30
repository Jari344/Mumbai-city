using System.Collections.Generic;
using Mumbai.Core;
using Mumbai.Geometry;
using UnityEngine;

namespace Mumbai.World
{
    /// <summary>
    /// Procedural multi-part architectural builder generating recognizable Mumbai-inspired
    /// districts: Marine Drive Art Deco row + tetrapods, Gateway of India triple-arch monument,
    /// Bandra-Worli Sea Link cable-stayed pylons, CSMT Gothic dome/spires, Bandra cafes,
    /// Colaba market stalls, Juhu Beach sand + palm groves, Dharavi-inspired neighbourhood,
    /// Mumbai local railway elevated viaduct + station, and Worli glass towers.
    /// </summary>
    public static class MumbaiLandmarkBuilder
    {
        public static GameObject BuildDistrictChunk(DistrictId district)
        {
            var root = new GameObject($"Chunk_{district}");
            switch (district)
            {
                case DistrictId.MarineDrive: BuildMarineDrive(root.transform); break;
                case DistrictId.GatewayOfIndia: BuildGatewayOfIndia(root.transform); break;
                case DistrictId.BandraWorliSeaLink: BuildSeaLinkPylons(root.transform); break;
                case DistrictId.CSMT: BuildCSMT(root.transform); break;
                case DistrictId.Bandra: BuildBandra(root.transform); break;
                case DistrictId.Colaba: BuildColaba(root.transform); break;
                case DistrictId.JuhuBeach: BuildJuhuBeach(root.transform); break;
                case DistrictId.DharaviNeighbourhood: BuildDharaviInspired(root.transform); break;
                case DistrictId.LocalRailway: BuildLocalRailway(root.transform); break;
                case DistrictId.WorliBusinessDistrict: BuildWorli(root.transform); break;
            }
            return root;
        }

        private static void BuildMarineDrive(Transform parent)
        {
            var decoMat = MumbaiMaterialLibrary.GetLit("Mat_ArtDeco", Color.white, 0.08f, 0.35f,
                "ArtDeco_Facade_Albedo", "ArtDeco_Facade_Normal", "ArtDeco_Facade_Emissive", new Color(1f, 0.72f, 0.35f), new Vector2(1.4f, 1.4f));
            var trimMat = MumbaiMaterialLibrary.GetLit("Mat_CoastalConcrete", Color.white, 0f, 0.25f, "Concrete_Coastal_Albedo", "Concrete_Coastal_Normal");
            var trunkMat = MumbaiMaterialLibrary.GetLit("Mat_PalmTrunk", new Color(0.36f, 0.26f, 0.17f), 0f, 0.15f);
            var frondMat = MumbaiMaterialLibrary.GetLit("Mat_PalmFrond", new Color(0.14f, 0.34f, 0.15f), 0f, 0.22f);

            // Sweeping Art Deco apartment skyline facing the Arabian Sea
            var path = WorldLayout.SampleCatmullRom(WorldLayout.GetCoastalMarineDrivePath(), 5);
            var rng = new System.Random(1001);
            var decoMB = new MeshBuilder();
            var ledgeMB = new MeshBuilder();
            var tetrapodMB = new MeshBuilder();
            var trunkMB = new MeshBuilder();
            var frondMB = new MeshBuilder();

            for (int i = 2; i < path.Count - 2; i++)
            {
                Vector3 fwd = (path[i + 1] - path[i - 1]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                Vector3 bPos = path[i] + right * 28f;
                float bh = 18f + (float)rng.NextDouble() * 20f;
                float bw = 18f + (float)rng.NextDouble() * 8f;
                float bd = 15f + (float)rng.NextDouble() * 6f;
                Quaternion q = Quaternion.LookRotation(-right);

                decoMB.AddBeveledBox(bPos + Vector3.up * (bh * 0.5f), new Vector3(bw, bh, bd), 0.35f, q, 0.08f);
                // Art Deco horizontal cantilevered sunshades / curved balcony bands
                for (float y = 4.5f; y < bh - 2f; y += 3.8f)
                    ledgeMB.AddBeveledBox(bPos + Vector3.up * y - right * (bd * 0.52f), new Vector3(bw * 0.88f, 0.32f, 1.35f), 0.08f, q);
                // Rooftop Art Deco parapet fin
                ledgeMB.AddBeveledBox(bPos + Vector3.up * (bh + 1.8f), new Vector3(bw * 0.35f, 3.6f, bd * 0.45f), 0.15f, q);

                // Coastal tetrapod wave breakers along the seawall edge
                for (int t = 0; t < 4; t++)
                {
                    Vector3 tp = path[i] - right * (24f + t * 2.1f) + fwd * ((t - 1.5f) * 3.8f) + Vector3.up * (-0.85f + (float)rng.NextDouble() * 0.4f);
                    tetrapodMB.AddTetrapod(tp, 1.35f + (float)rng.NextDouble() * 0.3f,
                        Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f));
                }

                // Palm trees along promenade
                if (i % 2 == 0)
                {
                    Vector3 pp = path[i] - right * 14.5f + Vector3.up * 0.25f;
                    trunkMB.AddPalmTrunkAndFronds(frondMB, pp, 8.5f + (float)rng.NextDouble() * 3.5f,
                        -1.1f + (float)rng.NextDouble() * 0.7f, (float)rng.NextDouble() * 0.9f - 0.45f, 8, 6);
                }
            }

            AddMesh(parent, "MarineDrive_ArtDeco", decoMB.ToMesh("ArtDecoRow"), decoMat, true);
            AddMesh(parent, "MarineDrive_Balconies", ledgeMB.ToMesh("ArtDecoLedges"), trimMat, false);
            AddMesh(parent, "MarineDrive_Tetrapods", tetrapodMB.ToMesh("Tetrapods"), trimMat, false);
            AddMesh(parent, "MarineDrive_PalmTrunks", trunkMB.ToMesh("MD_Trunks"), trunkMat, false);
            AddMesh(parent, "MarineDrive_PalmFronds", frondMB.ToMesh("MD_Fronds"), frondMat, false);
        }

        private static void BuildGatewayOfIndia(Transform parent)
        {
            var stoneMat = MumbaiMaterialLibrary.GetLit("Mat_GatewaySandstone", Color.white, 0.05f, 0.22f,
                "Heritage_Sandstone_Albedo", "Heritage_Sandstone_Normal");
            var plazaMat = MumbaiMaterialLibrary.GetLit("Mat_PromenadeStone", Color.white, 0f, 0.32f,
                "Promenade_Stone_Albedo", "Promenade_Stone_Normal");
            var lampGlow = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_GatewayFlood", new Color(1.0f, 0.72f, 0.32f), 2.2f);

            var pos = new Vector3(40f, 0f, -345f);
            Quaternion q = Quaternion.Euler(0f, -18f, 0f);
            var stoneMB = new MeshBuilder();

            // Iconic Indo-Saracenic triple arch pavilion (central grand arch + two side arches)
            stoneMB.AddArchBlock(pos, 18f, 22f, 9f, 9.2f, 6.2f, 8.8f, 14, q);
            stoneMB.AddArchBlock(pos + q * new Vector3(-13.5f, 0, 0), 9.5f, 16.5f, 7.6f, 4.4f, 4.5f, 5.2f, 10, q);
            stoneMB.AddArchBlock(pos + q * new Vector3(13.5f, 0, 0), 9.5f, 16.5f, 7.6f, 4.4f, 4.5f, 5.2f, 10, q);

            // Central lotus dome & 4 corner chhatri turrets
            stoneMB.AddDome(pos + Vector3.up * 22f, 4.9f, 1.05f, 8, 18, true);
            stoneMB.AddCylinder(pos + Vector3.up * 27.6f, pos + Vector3.up * 30.2f, 0.25f, 0.05f, 8);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 tp = pos + q * new Vector3(sx * 9.0f, 16.5f, sz * 3.8f);
                    stoneMB.AddCylinder(tp, tp + Vector3.up * 6.8f, 1.65f, 1.45f, 8);
                    stoneMB.AddDome(tp + Vector3.up * 6.8f, 1.75f, 1.0f, 6, 12, true);
                    stoneMB.AddCylinder(tp + Vector3.up * 8.6f, tp + Vector3.up * 10.2f, 0.14f, 0.03f, 6);
                }
            }

            // Waterfront promenade plaza
            var plazaMB = new MeshBuilder();
            plazaMB.AddBeveledBox(pos + new Vector3(-10f, 0.05f, 6f), new Vector3(72f, 0.4f, 60f), 0.1f, q, 0.12f);

            // Subtle architectural warm floodlight bars at base
            var floodMB = new MeshBuilder();
            for (int i = -1; i <= 1; i++)
                floodMB.AddBeveledBox(pos + q * new Vector3(i * 11f, 0.4f, 5.2f), new Vector3(2.2f, 0.22f, 0.4f), 0.03f, q);

            // Moored harbour ferries gently floating nearby
            var boatMB = new MeshBuilder();
            for (int b = 0; b < 3; b++)
            {
                Vector3 bp = pos + new Vector3(18f + b * 14f, GameConstants.SeaLevelY + 0.5f, -38f - b * 9f);
                boatMB.AddBeveledBox(bp, new Vector3(4.2f, 1.5f, 11f), 0.45f, Quaternion.Euler(0, 28f + b * 15f, 0));
                boatMB.AddBeveledBox(bp + Vector3.up * 1.45f, new Vector3(3.1f, 1.4f, 5.8f), 0.25f, Quaternion.Euler(0, 28f + b * 15f, 0));
            }

            AddMesh(parent, "Gateway_Monument", stoneMB.ToMesh("GatewayOfIndia"), stoneMat, true);
            AddMesh(parent, "Gateway_Plaza", plazaMB.ToMesh("GatewayPlaza"), plazaMat, true);
            AddMesh(parent, "Gateway_Floodlights", floodMB.ToMesh("GatewayFloods"), lampGlow, false);
            AddMesh(parent, "Gateway_Ferries", boatMB.ToMesh("HarbourFerries"),
                MumbaiMaterialLibrary.GetLit("Mat_FerryWhite", new Color(0.90f, 0.87f, 0.82f), 0.1f, 0.4f), false);
        }

        private static void BuildSeaLinkPylons(Transform parent)
        {
            var concMat = MumbaiMaterialLibrary.GetLit("Mat_CoastalConcrete", Color.white, 0f, 0.30f, "Concrete_Coastal_Albedo", "Concrete_Coastal_Normal");
            var cableMat = MumbaiMaterialLibrary.GetLit("Mat_SeaLinkCable", new Color(0.86f, 0.89f, 0.92f), 0.72f, 0.70f);
            var glowMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_SeaLinkGlow", new Color(1.0f, 0.58f, 0.18f), 2.8f);

            var pylonMB = new MeshBuilder();
            var cableMB = new MeshBuilder();
            var beaconMB = new MeshBuilder();

            // Iconic twin inclined A-frame cable-stayed pylons rising above the Arabian Sea
            Vector3[] pylonCenters = { new Vector3(-200f, 0f, 360f), new Vector3(-185f, 0f, 435f) };
            foreach (var pc in pylonCenters)
            {
                Vector3 apex = pc + new Vector3(14f, 82f, 0f);
                pylonMB.AddCylinder(pc + new Vector3(-10f, -2f, -3f), apex + new Vector3(0, 0, -1.6f), 2.6f, 1.3f, 8);
                pylonMB.AddCylinder(pc + new Vector3(-10f, -2f, 3f), apex + new Vector3(0, 0, 1.6f), 2.6f, 1.3f, 8);
                // Crossbeams
                pylonMB.AddBeveledBox(pc + new Vector3(1f, 26f, 0), new Vector3(4.2f, 3.2f, 10.5f), 0.3f);
                pylonMB.AddBeveledBox(pc + new Vector3(9f, 58f, 0), new Vector3(3.4f, 2.8f, 7.2f), 0.25f);
                beaconMB.AddBeveledBox(apex + Vector3.up * 1.4f, new Vector3(1.2f, 1.4f, 3.8f), 0.15f);

                // Fanned steel stay cables sweeping down to the bridge deck
                for (int k = 1; k <= 8; k++)
                {
                    float h = Mathf.Lerp(32f, 78f, (float)k / 8f);
                    Vector3 topL = Vector3.Lerp(pc + new Vector3(-10f, 0, -2.5f), apex + new Vector3(0, 0, -1.5f), h / 82f);
                    Vector3 topR = Vector3.Lerp(pc + new Vector3(-10f, 0, 2.5f), apex + new Vector3(0, 0, 1.5f), h / 82f);
                    float dz = k * 9.5f;
                    cableMB.AddCylinder(topL, pc + new Vector3(-8f, 12f, dz), 0.14f, 0.14f, 5, false);
                    cableMB.AddCylinder(topR, pc + new Vector3(8f, 12f, dz), 0.14f, 0.14f, 5, false);
                    cableMB.AddCylinder(topL, pc + new Vector3(-8f, 12f, -dz), 0.14f, 0.14f, 5, false);
                    cableMB.AddCylinder(topR, pc + new Vector3(8f, 12f, -dz), 0.14f, 0.14f, 5, false);
                }
            }

            AddMesh(parent, "SeaLink_Pylons", pylonMB.ToMesh("SeaLinkPylons"), concMat, true);
            AddMesh(parent, "SeaLink_Cables", cableMB.ToMesh("SeaLinkCables"), cableMat, false);
            AddMesh(parent, "SeaLink_Beacons", beaconMB.ToMesh("SeaLinkBeacons"), glowMat, false);
        }

        private static void BuildCSMT(Transform parent)
        {
            var stoneMat = MumbaiMaterialLibrary.GetLit("Mat_CSMTStone", new Color(0.84f, 0.68f, 0.52f), 0.05f, 0.28f,
                "Heritage_Sandstone_Albedo", "Heritage_Sandstone_Normal", "ArtDeco_Facade_Emissive", new Color(1.0f, 0.64f, 0.28f));
            var roofMat = MumbaiMaterialLibrary.GetLit("Mat_CSMTDome", new Color(0.68f, 0.62f, 0.55f), 0.22f, 0.38f);
            var pos = new Vector3(135f, 0f, -145f);
            var mb = new MeshBuilder();
            var dm = new MeshBuilder();

            // Grand Victorian Gothic facade facing West
            mb.AddBeveledBox(pos + new Vector3(0, 12f, 0), new Vector3(30f, 24f, 76f), 0.45f, null, 0.08f);
            mb.AddArchBlock(pos + new Vector3(-16.5f, 0, 0), 20f, 20f, 6f, 8.5f, 5f, 7.5f, 12, Quaternion.Euler(0, 90f, 0));
            // Wings flanking courtyard
            mb.AddBeveledBox(pos + new Vector3(-18f, 9f, 28f), new Vector3(24f, 18f, 18f), 0.35f, null, 0.1f);
            mb.AddBeveledBox(pos + new Vector3(-18f, 9f, -28f), new Vector3(24f, 18f, 18f), 0.35f, null, 0.1f);

            // Central octagonal ribbed dome
            dm.AddCylinder(pos + new Vector3(0, 24f, 0), pos + new Vector3(0, 32f, 0), 9.5f, 9.0f, 8);
            dm.AddDome(pos + new Vector3(0, 32f, 0), 9.2f, 1.25f, 8, 12, true);
            dm.AddCylinder(pos + new Vector3(0, 44f, 0), pos + new Vector3(0, 50f, 0), 0.45f, 0.08f, 6);

            // Flanking Gothic spires
            for (int z = -34; z <= 34; z += 17)
            {
                Vector3 sp = pos + new Vector3(-14f, 23f, z);
                dm.AddCylinder(sp, sp + Vector3.up * 11f, 1.4f, 0.12f, 6);
            }

            AddMesh(parent, "CSMT_Facade", mb.ToMesh("CSMTFacade"), stoneMat, true);
            AddMesh(parent, "CSMT_DomeAndSpires", dm.ToMesh("CSMTDomes"), roofMat, false);
        }

        private static void BuildWorli(Transform parent)
        {
            var glassMat = MumbaiMaterialLibrary.GetLit("Mat_WorliGlass", Color.white, 0.52f, 0.90f,
                "Worli_Glass_Albedo", "Worli_Glass_Normal", "Worli_Glass_Emissive", new Color(0.85f, 0.90f, 1.0f), new Vector2(1.5f, 2.5f));
            var beaconMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_AviBeacon", new Color(1.0f, 0.16f, 0.08f), 3.0f);

            var mb = new MeshBuilder();
            var bm = new MeshBuilder();
            Vector3[] towers = {
                new Vector3(115f, 0, 200f), new Vector3(118f, 0, 265f),
                new Vector3(12f, 0, 260f), new Vector3(72f, 0, 315f),
                new Vector3(10f, 0, 355f), new Vector3(88f, 0, 405f)
            };
            float[] heights = { 98f, 128f, 82f, 112f, 94f, 76f };
            for (int i = 0; i < towers.Length; i++)
            {
                float h = heights[i];
                float w = 22f + (i % 3) * 4f;
                // Stepped tapered skyscraper silhouette
                mb.AddBeveledBox(towers[i] + Vector3.up * (h * 0.35f), new Vector3(w, h * 0.7f, w), 0.6f, null, 0.05f);
                mb.AddBeveledBox(towers[i] + Vector3.up * (h * 0.85f), new Vector3(w * 0.76f, h * 0.32f, w * 0.76f), 0.5f, null, 0.05f);
                bm.AddBeveledBox(towers[i] + Vector3.up * (h + 1.2f), new Vector3(1.2f, 1.2f, 1.2f), 0.2f);
            }

            AddMesh(parent, "Worli_Skyscrapers", mb.ToMesh("WorliTowers"), glassMat, true);
            AddMesh(parent, "Worli_Beacons", bm.ToMesh("WorliBeacons"), beaconMat, false);
        }

        private static void BuildBandra(Transform parent)
        {
            var facadeMat = MumbaiMaterialLibrary.GetLit("Mat_BandraFacade", new Color(0.92f, 0.80f, 0.72f), 0.06f, 0.35f,
                "ArtDeco_Facade_Albedo", "ArtDeco_Facade_Normal", "ArtDeco_Facade_Emissive", new Color(1f, 0.68f, 0.35f));
            var neonMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_BandraNeon", new Color(1.0f, 0.42f, 0.12f), 2.5f);
            var awningMat = MumbaiMaterialLibrary.GetLit("Mat_CafeAwning", new Color(0.84f, 0.28f, 0.12f), 0f, 0.2f);

            var mb = new MeshBuilder();
            var nm = new MeshBuilder();
            var am = new MeshBuilder();
            var rng = new System.Random(55);

            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    Vector3 p = new Vector3(-20f + col * 28f, 0f, 520f + row * 34f);
                    if (Mathf.Abs(p.x - 18f) < 12f) continue; // Keep road clear
                    float h = 12f + (float)rng.NextDouble() * 18f;
                    mb.AddBeveledBox(p + Vector3.up * (h * 0.5f), new Vector3(16f, h, 18f), 0.3f);
                    // Café awnings & glowing neon signage along ground floor
                    am.AddBeveledBox(p + new Vector3(-8.8f, 3.6f, 0), new Vector3(2.2f, 0.22f, 12f), 0.05f, Quaternion.Euler(0, 0, -18f));
                    nm.AddBeveledBox(p + new Vector3(-8.4f, 4.7f, 0), new Vector3(0.25f, 0.9f, 5.4f), 0.04f);
                }
            }

            AddMesh(parent, "Bandra_Buildings", mb.ToMesh("BandraBuildings"), facadeMat, true);
            AddMesh(parent, "Bandra_CafeAwnings", am.ToMesh("BandraAwnings"), awningMat, false);
            AddMesh(parent, "Bandra_NeonSigns", nm.ToMesh("BandraNeon"), neonMat, false);
        }

        private static void BuildColaba(Transform parent)
        {
            var facadeMat = MumbaiMaterialLibrary.GetLit("Mat_ColabaHeritage", new Color(0.86f, 0.78f, 0.66f), 0.04f, 0.26f,
                "ArtDeco_Facade_Albedo", "ArtDeco_Facade_Normal", "ArtDeco_Facade_Emissive", new Color(1f, 0.72f, 0.38f));
            var canopyMat = MumbaiMaterialLibrary.GetLit("Mat_VendorCanopy", new Color(0.18f, 0.45f, 0.76f), 0f, 0.25f);
            var mb = new MeshBuilder();
            var cm = new MeshBuilder();

            for (int z = -275; z <= -205; z += 18)
            {
                // Heritage arcade buildings on both sides of Colaba street
                mb.AddBeveledBox(new Vector3(48f, 11f, z), new Vector3(16f, 22f, 14f), 0.3f);
                mb.AddBeveledBox(new Vector3(-10f, 9f, z), new Vector3(14f, 18f, 14f), 0.3f);
                // Street vendor carts & blue monsoon tarp canopies
                cm.AddBeveledBox(new Vector3(36f, 2.5f, z + 3f), new Vector3(3.2f, 0.14f, 4.2f), 0.04f, Quaternion.Euler(0, 0, 8f));
                cm.AddBeveledBox(new Vector3(36f, 0.9f, z + 3f), new Vector3(2.4f, 1.1f, 3.2f), 0.08f);
            }

            AddMesh(parent, "Colaba_Arcades", mb.ToMesh("ColabaArcades"), facadeMat, true);
            AddMesh(parent, "Colaba_MarketStalls", cm.ToMesh("ColabaStalls"), canopyMat, false);
        }

        private static void BuildJuhuBeach(Transform parent)
        {
            var sandMat = MumbaiMaterialLibrary.GetLit("Mat_JuhuSand", Color.white, 0f, 0.16f, "Juhu_Sand_Albedo", "Juhu_Sand_Normal", null, null, new Vector2(8f, 16f));
            var trunkMat = MumbaiMaterialLibrary.GetLit("Mat_PalmTrunk", new Color(0.36f, 0.26f, 0.17f), 0f, 0.15f);
            var frondMat = MumbaiMaterialLibrary.GetLit("Mat_PalmFrond", new Color(0.14f, 0.34f, 0.15f), 0f, 0.22f);
            var stallMat = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_JuhuStalls", new Color(1.0f, 0.72f, 0.26f), 1.4f);

            var sandMB = new MeshBuilder();
            sandMB.AddQuad(
                new Vector3(-215f, -1.35f, 610f), new Vector3(-112f, -0.05f, 610f),
                new Vector3(-112f, -0.05f, 900f), new Vector3(-215f, -1.35f, 900f),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));

            var tm = new MeshBuilder();
            var fm = new MeshBuilder();
            var sm = new MeshBuilder();
            var rng = new System.Random(707);

            for (int z = 630; z <= 870; z += 18)
            {
                float bx = -124f - (float)rng.NextDouble() * 30f;
                tm.AddPalmTrunkAndFronds(fm, new Vector3(bx, -0.25f, z), 9.5f + (float)rng.NextDouble() * 4f,
                    -1.4f + (float)rng.NextDouble() * 1.1f, (float)rng.NextDouble() * 1.1f - 0.5f, 9, 6);
                if (z % 36 == 0)
                    sm.AddBeveledBox(new Vector3(-118f, 1.4f, z + 6f), new Vector3(3.4f, 2.2f, 5.2f), 0.12f);
            }

            AddMesh(parent, "Juhu_BeachSand", sandMB.ToMesh("JuhuSand"), sandMat, true);
            AddMesh(parent, "Juhu_PalmTrunks", tm.ToMesh("JuhuTrunks"), trunkMat, false);
            AddMesh(parent, "Juhu_PalmFronds", fm.ToMesh("JuhuFronds"), frondMat, false);
            AddMesh(parent, "Juhu_ChowpattyStalls", sm.ToMesh("JuhuStalls"), stallMat, false);
        }

        private static void BuildDharaviInspired(Transform parent)
        {
            var wallMat = MumbaiMaterialLibrary.GetLit("Mat_DharaviWalls", new Color(0.68f, 0.56f, 0.44f), 0.02f, 0.2f,
                "ArtDeco_Facade_Albedo", "ArtDeco_Facade_Normal", "ArtDeco_Facade_Emissive", new Color(1.0f, 0.66f, 0.28f));
            var tinMat = MumbaiMaterialLibrary.GetLit("Mat_CorrugatedTin", Color.white, 0.58f, 0.42f,
                "Corrugated_Roof_Albedo", "Corrugated_Roof_Normal");
            var tankMat = MumbaiMaterialLibrary.GetLit("Mat_WaterTank", new Color(0.10f, 0.36f, 0.58f), 0.1f, 0.55f);

            var wm = new MeshBuilder();
            var rm = new MeshBuilder();
            var tankM = new MeshBuilder();
            var rng = new System.Random(808);

            for (int x = 128; x <= 205; x += 11)
            {
                for (int z = 15; z <= 185; z += 13)
                {
                    Vector3 p = new Vector3(x + (float)rng.NextDouble() * 2.5f, 0f, z + (float)rng.NextDouble() * 2.5f);
                    float w = 7.2f + (float)rng.NextDouble() * 2.5f;
                    float d = 7.5f + (float)rng.NextDouble() * 2.5f;
                    float h = 4.2f + (float)rng.NextDouble() * 5.8f;
                    wm.AddBeveledBox(p + Vector3.up * (h * 0.5f), new Vector3(w, h, d), 0.12f);
                    rm.AddBeveledBox(p + Vector3.up * (h + 0.16f), new Vector3(w + 0.6f, 0.25f, d + 0.6f), 0.04f, Quaternion.Euler((float)rng.NextDouble() * 8f - 4f, 0, 5f));
                    if (rng.NextDouble() < 0.35)
                        tankM.AddCylinder(p + new Vector3(1.2f, h + 0.3f, 0), p + new Vector3(1.2f, h + 1.5f, 0), 0.65f, 0.65f, 8);
                }
            }

            AddMesh(parent, "Dharavi_Structures", wm.ToMesh("DharaviWalls"), wallMat, true);
            AddMesh(parent, "Dharavi_TinRoofs", rm.ToMesh("DharaviRoofs"), tinMat, false);
            AddMesh(parent, "Dharavi_WaterTanks", tankM.ToMesh("DharaviTanks"), tankMat, false);
        }

        private static void BuildLocalRailway(Transform parent)
        {
            var concMat = MumbaiMaterialLibrary.GetLit("Mat_CoastalConcrete", Color.white, 0f, 0.25f, "Concrete_Coastal_Albedo", "Concrete_Coastal_Normal");
            var steelMat = MumbaiMaterialLibrary.GetLit("Mat_RailSteel", new Color(0.28f, 0.30f, 0.34f), 0.85f, 0.65f);
            var roofMat = MumbaiMaterialLibrary.GetLit("Mat_StationCanopy", new Color(0.62f, 0.18f, 0.24f), 0.25f, 0.4f);

            var vm = new MeshBuilder();
            var rm = new MeshBuilder();
            var cm = new MeshBuilder();

            var pts = WorldLayout.GetRailwayPath();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1];
                float len = Vector3.Distance(a, b);
                Vector3 mid = (a + b) * 0.5f;
                // Raised concrete viaduct deck
                vm.AddBeveledBox(mid - Vector3.up * 0.65f, new Vector3(10.5f, 1.3f, len + 0.5f), 0.1f);
                // Dual steel rails
                rm.AddBeveledBox(mid + new Vector3(-2.1f, 0.15f, 0), new Vector3(0.18f, 0.28f, len), 0.02f);
                rm.AddBeveledBox(mid + new Vector3(-0.6f, 0.15f, 0), new Vector3(0.18f, 0.28f, len), 0.02f);
                rm.AddBeveledBox(mid + new Vector3(0.6f, 0.15f, 0), new Vector3(0.18f, 0.28f, len), 0.02f);
                rm.AddBeveledBox(mid + new Vector3(2.1f, 0.15f, 0), new Vector3(0.18f, 0.28f, len), 0.02f);
                // Support piers & catenary overhead power gantries
                for (float z = a.z; z <= b.z; z += 40f)
                {
                    vm.AddCylinder(new Vector3(a.x, -0.5f, z), new Vector3(a.x, 5.2f, z), 1.35f, 1.15f, 8);
                    rm.AddBeveledBox(new Vector3(a.x - 4.8f, 9.2f, z), new Vector3(0.28f, 6.2f, 0.28f), 0.03f);
                    rm.AddBeveledBox(new Vector3(a.x + 4.8f, 9.2f, z), new Vector3(0.28f, 6.2f, 0.28f), 0.03f);
                    rm.AddBeveledBox(new Vector3(a.x, 12.2f, z), new Vector3(10.2f, 0.28f, 0.28f), 0.03f);
                }
            }

            // Suburban station platform canopies
            float[] stationsZ = { -145f, 280f, 540f };
            foreach (float sz in stationsZ)
            {
                vm.AddBeveledBox(new Vector3(228f, 6.6f, sz), new Vector3(4.5f, 1.4f, 64f), 0.1f);
                cm.AddBeveledBox(new Vector3(228f, 10.2f, sz), new Vector3(5.8f, 0.28f, 66f), 0.08f);
            }

            AddMesh(parent, "Railway_Viaduct", vm.ToMesh("RailViaduct"), concMat, true);
            AddMesh(parent, "Railway_TracksAndGantries", rm.ToMesh("RailSteel"), steelMat, false);
            AddMesh(parent, "Railway_StationCanopies", cm.ToMesh("RailCanopies"), roofMat, false);
        }

        private static GameObject AddMesh(Transform parent, string name, Mesh mesh, Material mat, bool addCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
    }
}
