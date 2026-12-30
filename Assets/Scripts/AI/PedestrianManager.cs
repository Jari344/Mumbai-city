using System.Collections.Generic;
using Mumbai.Core;
using Mumbai.Geometry;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.AI
{
    public class PedestrianManager : MonoBehaviour
    {
        private readonly List<PedestrianAI> _peds = new List<PedestrianAI>();

        public void Initialize()
        {
            float density = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile.pedestrianDensity
                : 0.65f;
            int count = Mathf.Clamp(Mathf.RoundToInt(22 * density), 6, 26);

            var promPts = WorldLayout.SampleCatmullRom(WorldLayout.GetCoastalMarineDrivePath(), 8);
            var shirtColors = new[] {
                new Color(0.95f, 0.45f, 0.14f), new Color(0.18f, 0.56f, 0.78f),
                new Color(0.92f, 0.84f, 0.68f), new Color(0.78f, 0.20f, 0.34f),
                new Color(0.24f, 0.62f, 0.38f), new Color(0.62f, 0.32f, 0.72f)
            };

            for (int i = 0; i < count; i++)
            {
                int iA = Random.Range(2, promPts.Count - 8);
                int iB = Mathf.Min(promPts.Count - 2, iA + Random.Range(4, 10));
                Vector3 fwd = (promPts[iB] - promPts[iA]).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

                Vector3 a = promPts[iA] - right * Random.Range(13.5f, 18.5f) + Vector3.up * 0.26f;
                Vector3 b = promPts[iB] - right * Random.Range(13.5f, 18.5f) + Vector3.up * 0.26f;

                var look = new CharacterSaveData {
                    outfitStyle = i % 3,
                    TopColor = shirtColors[i % shirtColors.Length],
                    ClothColor = shirtColors[(i + 2) % shirtColors.Length],
                    SkinColor = new Color(0.58f, 0.40f, 0.28f),
                    sunglasses = false
                };

                var rig = CharacterMeshBuilder.BuildCharacter(look, transform);
                rig.Root.name = $"PedestrianNPC_{i}";
                rig.Root.tag = GameConstants.TagPedestrian;
                var ai = rig.Root.AddComponent<PedestrianAI>();
                ai.Configure(a, b, rig, Random.Range(1.2f, 2.0f));
                _peds.Add(ai);
            }
        }
    }
}
