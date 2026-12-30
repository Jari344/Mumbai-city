using System.Collections.Generic;
using Mumbai.Core;
using UnityEngine;

namespace Mumbai.World
{
    public struct DistrictInfo
    {
        public DistrictId id;
        public string displayName;
        public Vector3 center;
        public float radius;
        public Vector3 fastTravelSpawn;
        public float fastTravelYaw;
        public string tagline;
    }

    /// <summary>
    /// Master spatial layout for our interconnected, Mumbai-inspired coastal open world.
    /// Note: compressed & stylized for exciting mobile gameplay — NOT an exact 1:1 GIS map.
    /// Arabian Sea lies to the West (X &lt; -135).
    /// </summary>
    public static class WorldLayout
    {
        public static readonly DistrictInfo[] Districts = new[]
        {
            new DistrictInfo {
                id = DistrictId.MarineDrive,
                displayName = "Marine Drive",
                center = new Vector3(-70f, 0f, -60f),
                radius = 165f,
                fastTravelSpawn = new Vector3(-92f, 1.2f, -150f),
                fastTravelYaw = 4f,
                tagline = "Queen's Necklace Coastal Promenade"
            },
            new DistrictInfo {
                id = DistrictId.GatewayOfIndia,
                displayName = "Gateway of India",
                center = new Vector3(40f, 0f, -345f),
                radius = 95f,
                fastTravelSpawn = new Vector3(10f, 1.2f, -310f),
                fastTravelYaw = 155f,
                tagline = "Historic Harbour Arch & Waterfront"
            },
            new DistrictInfo {
                id = DistrictId.Colaba,
                displayName = "Colaba Markets",
                center = new Vector3(25f, 0f, -240f),
                radius = 85f,
                fastTravelSpawn = new Vector3(5f, 1.2f, -235f),
                fastTravelYaw = 0f,
                tagline = "Causeway Arcades & Street Vendors"
            },
            new DistrictInfo {
                id = DistrictId.CSMT,
                displayName = "CSMT Terminus",
                center = new Vector3(135f, 0f, -145f),
                radius = 100f,
                fastTravelSpawn = new Vector3(95f, 1.2f, -145f),
                fastTravelYaw = 90f,
                tagline = "Gothic Heritage Railway Station"
            },
            new DistrictInfo {
                id = DistrictId.WorliBusinessDistrict,
                displayName = "Worli District",
                center = new Vector3(65f, 0f, 200f),
                radius = 120f,
                fastTravelSpawn = new Vector3(15f, 1.2f, 165f),
                fastTravelYaw = 0f,
                tagline = "Glass Towers & Business Arterials"
            },
            new DistrictInfo {
                id = DistrictId.BandraWorliSeaLink,
                displayName = "Bandra–Worli Sea Link",
                center = new Vector3(-195f, 8f, 355f),
                radius = 155f,
                fastTravelSpawn = new Vector3(-118f, 3.2f, 225f),
                fastTravelYaw = -22f,
                tagline = "Cable-Stayed Arabian Sea Bridge"
            },
            new DistrictInfo {
                id = DistrictId.Bandra,
                displayName = "Bandra West",
                center = new Vector3(10f, 0f, 560f),
                radius = 125f,
                fastTravelSpawn = new Vector3(-15f, 1.2f, 535f),
                fastTravelYaw = 0f,
                tagline = "Bandra Lanes, Cafes & Neon Signs"
            },
            new DistrictInfo {
                id = DistrictId.JuhuBeach,
                displayName = "Juhu Beach",
                center = new Vector3(-165f, 0f, 745f),
                radius = 135f,
                fastTravelSpawn = new Vector3(-92f, 1.2f, 710f),
                fastTravelYaw = -12f,
                tagline = "Golden Sand, Palms & Chowpatty Stalls"
            },
            new DistrictInfo {
                id = DistrictId.DharaviNeighbourhood,
                displayName = "Dharavi-Inspired Area",
                center = new Vector3(165f, 0f, 105f),
                radius = 105f,
                fastTravelSpawn = new Vector3(120f, 1.2f, 85f),
                fastTravelYaw = 90f,
                tagline = "Dense Alleys & Tin Rooftops"
            },
            new DistrictInfo {
                id = DistrictId.LocalRailway,
                displayName = "Local Railway Line",
                center = new Vector3(235f, 5f, 210f),
                radius = 95f,
                fastTravelSpawn = new Vector3(198f, 1.2f, 210f),
                fastTravelYaw = 0f,
                tagline = "Elevated EMU Suburban Corridor"
            }
        };

        public static DistrictInfo GetInfo(DistrictId id)
        {
            for (int i = 0; i < Districts.Length; i++)
                if (Districts[i].id == id) return Districts[i];
            return Districts[0];
        }

        public static DistrictId GetNearestDistrict(Vector3 worldPos)
        {
            DistrictId best = DistrictId.MarineDrive;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Districts.Length; i++)
            {
                float d = (worldPos - Districts[i].center).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    best = Districts[i].id;
                }
            }
            return best;
        }

        public static Vector3[] GetCoastalMarineDrivePath()
        {
            return new[]
            {
                new Vector3(12f, 0f, -315f),    // Gateway approach
                new Vector3(-18f, 0f, -275f),
                new Vector3(-68f, 0f, -225f),   // South Queen's Necklace
                new Vector3(-102f, 0f, -155f),  // Hero spawn point
                new Vector3(-115f, 0f, -65f),
                new Vector3(-112f, 0f, 35f),
                new Vector3(-92f, 0f, 130f),
                new Vector3(-65f, 0f, 215f),    // North end near Worli
            };
        }

        public static Vector3[] GetSeaLinkBridgePath()
        {
            return new[]
            {
                new Vector3(-65f, 0f, 215f),
                new Vector3(-110f, 2.5f, 240f),
                new Vector3(-168f, 8.5f, 295f),
                new Vector3(-200f, 12.0f, 360f), // Main pylon span
                new Vector3(-185f, 11.5f, 435f),
                new Vector3(-135f, 6.0f, 505f),
                new Vector3(-65f, 1.5f, 555f),
                new Vector3(-35f, 0f, 585f)      // Bandra landfall
            };
        }

        public static Vector3[] GetEasternArterialPath()
        {
            return new[]
            {
                new Vector3(12f, 0f, -315f),    // Gateway loop
                new Vector3(25f, 0f, -240f),    // Colaba
                new Vector3(70f, 0f, -155f),    // CSMT junction
                new Vector3(85f, 0f, -35f),
                new Vector3(95f, 0f, 85f),      // Dharavi border
                new Vector3(60f, 0f, 210f),     // Worli business arterial
                new Vector3(35f, 0f, 360f),
                new Vector3(18f, 0f, 515f),
                new Vector3(-35f, 0f, 585f),    // Bandra junction
                new Vector3(-78f, 0f, 675f),
                new Vector3(-100f, 0f, 775f)    // Juhu Beach road
            };
        }

        public static Vector3[] GetCrossCityLinkPath(int index)
        {
            switch (index)
            {
                case 0: // South cross: Marine Drive <-> CSMT
                    return new[] { new Vector3(-102f, 0f, -155f), new Vector3(-15f, 0f, -155f), new Vector3(70f, 0f, -155f), new Vector3(145f, 0f, -155f) };
                case 1: // Central cross: Marine Drive <-> Worli <-> Dharavi
                    return new[] { new Vector3(-92f, 0f, 130f), new Vector3(-10f, 0f, 155f), new Vector3(60f, 0f, 210f), new Vector3(175f, 0f, 155f) };
                case 2: // Bandra loop
                    return new[] { new Vector3(-35f, 0f, 585f), new Vector3(55f, 0f, 585f), new Vector3(85f, 0f, 515f), new Vector3(18f, 0f, 515f) };
                default: // North loop back from Juhu
                    return new[] { new Vector3(-100f, 0f, 775f), new Vector3(-12f, 0f, 780f), new Vector3(30f, 0f, 700f), new Vector3(18f, 0f, 515f) };
            }
        }

        public static Vector3[] GetRailwayPath()
        {
            return new[]
            {
                new Vector3(235f, 6f, -240f),
                new Vector3(235f, 6f, -145f), // CSMT Station
                new Vector3(235f, 6f, 100f),
                new Vector3(235f, 6f, 280f),  // Dadar/Worli Station
                new Vector3(235f, 6f, 540f),  // Bandra Station
                new Vector3(235f, 6f, 820f)
            };
        }

        public static List<Vector3> SampleCatmullRom(Vector3[] pts, int samplesPerSeg = 14)
        {
            var result = new List<Vector3>();
            if (pts == null || pts.Length < 2) return result;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)];
                Vector3 p1 = pts[i];
                Vector3 p2 = pts[i + 1];
                Vector3 p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                int count = (i == pts.Length - 2) ? samplesPerSeg + 1 : samplesPerSeg;
                for (int s = 0; s < count; s++)
                {
                    float t = (float)s / samplesPerSeg;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    Vector3 v = 0.5f * (
                        (2f * p1) +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    result.Add(v);
                }
            }
            return result;
        }
    }
}
