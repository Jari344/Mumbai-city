using Mumbai.Core;
using UnityEngine;

namespace Mumbai.Geometry
{
    public class RiggedCharacterVisuals
    {
        public GameObject Root;
        public Transform Hips;
        public Transform Spine;
        public Transform Head;
        public Transform LeftUpperArm;
        public Transform RightUpperArm;
        public Transform LeftUpperLeg;
        public Transform RightUpperLeg;
        public Transform LeftLowerLeg;
        public Transform RightLowerLeg;
        public Transform ClothAnchor;
        public Renderer TopRenderer;
        public Renderer ClothRenderer;
        public Renderer SkinRenderer;
        public GameObject Sunglasses;
    }

    /// <summary>
    /// Builds an articulated humanoid rig with rounded lathe/sculpted limbs, hair, sunglasses,
    /// and a cloth garment anchor (kurta hem / jacket coat-tail / scarf) driven by real-time Verlet cloth physics.
    /// </summary>
    public static class CharacterMeshBuilder
    {
        public static RiggedCharacterVisuals BuildCharacter(CharacterSaveData look, Transform parent = null)
        {
            var root = new GameObject("PlayerCharacterRig");
            if (parent != null) root.transform.SetParent(parent, false);

            var topMat = MumbaiMaterialLibrary.GetLit("Mat_CharTop_Runtime", look.TopColor, 0.05f, 0.25f);
            var pantsMat = MumbaiMaterialLibrary.GetLit("Mat_CharPants", new Color(0.14f, 0.16f, 0.20f), 0.02f, 0.22f);
            var skinMat = MumbaiMaterialLibrary.GetLit("Mat_CharSkin_Runtime", look.SkinColor, 0.0f, 0.35f);
            var hairMat = MumbaiMaterialLibrary.GetLit("Mat_CharHair", new Color(0.08f, 0.06f, 0.05f), 0.05f, 0.38f);
            var shoeMat = MumbaiMaterialLibrary.GetLit("Mat_CharShoes", new Color(0.92f, 0.92f, 0.94f), 0.05f, 0.45f);
            var clothMat = MumbaiMaterialLibrary.GetClothMaterial("Mat_CharCloth_Runtime", look.ClothColor);

            var hips = MakeJoint(root.transform, "Hips", new Vector3(0, 0.92f, 0));
            AddSculptedPart(hips, "Pelvis", BuildCapsuleMesh(0.16f, 0.16f, 0.12f), pantsMat, Vector3.zero);

            var spine = MakeJoint(hips, "Spine", new Vector3(0, 0.08f, 0));
            float torsoLen = look.outfitStyle == 1 ? 0.56f : 0.48f; // Longer kurta torso
            var topRenderer = AddSculptedPart(spine, "Torso", BuildTorsoMesh(0.20f, torsoLen), topMat, new Vector3(0, 0.26f, 0));

            var head = MakeJoint(spine, "Head", new Vector3(0, 0.56f, 0));
            var skinRenderer = AddSculptedPart(head, "Neck", BuildCapsuleMesh(0.055f, 0.06f, 0.08f), skinMat, new Vector3(0, 0.01f, 0));
            AddSculptedPart(head, "Cranium", BuildSphereMesh(0.115f, 1.12f), skinMat, new Vector3(0, 0.13f, 0.01f));
            AddSculptedPart(head, "Hair", BuildSphereMesh(0.122f, 0.85f), hairMat, new Vector3(0, 0.175f, -0.015f));

            var shadesMB = new MeshBuilder();
            shadesMB.AddBeveledBox(new Vector3(0, 0.135f, 0.105f), new Vector3(0.17f, 0.045f, 0.03f), 0.008f);
            var shadesGO = new GameObject("Sunglasses");
            shadesGO.transform.SetParent(head, false);
            shadesGO.AddComponent<MeshFilter>().sharedMesh = shadesMB.ToMesh("Shades");
            shadesGO.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit("Mat_Shades", new Color(0.03f, 0.04f, 0.06f), 0.7f, 0.96f);
            shadesGO.SetActive(look.sunglasses);

            // Arms
            var lArm = MakeJoint(spine, "LeftUpperArm", new Vector3(-0.23f, 0.44f, 0));
            AddSculptedPart(lArm, "ArmMesh", BuildCapsuleMesh(0.058f, 0.048f, 0.50f), topMat, new Vector3(0, -0.24f, 0));
            AddSculptedPart(lArm, "LeftHand", BuildSphereMesh(0.046f, 1f), skinMat, new Vector3(0, -0.52f, 0));

            var rArm = MakeJoint(spine, "RightUpperArm", new Vector3(0.23f, 0.44f, 0));
            AddSculptedPart(rArm, "ArmMesh", BuildCapsuleMesh(0.058f, 0.048f, 0.50f), topMat, new Vector3(0, -0.24f, 0));
            AddSculptedPart(rArm, "RightHand", BuildSphereMesh(0.046f, 1f), skinMat, new Vector3(0, -0.52f, 0));

            // Legs (articulated knee joints!)
            var lUpLeg = MakeJoint(hips, "LeftUpperLeg", new Vector3(-0.105f, -0.02f, 0));
            AddSculptedPart(lUpLeg, "Thigh", BuildCapsuleMesh(0.082f, 0.068f, 0.42f), pantsMat, new Vector3(0, -0.21f, 0));
            var lLowLeg = MakeJoint(lUpLeg, "LeftLowerLeg", new Vector3(0, -0.43f, 0));
            AddSculptedPart(lLowLeg, "Shin", BuildCapsuleMesh(0.064f, 0.048f, 0.40f), pantsMat, new Vector3(0, -0.20f, 0));
            var shoeMB = new MeshBuilder();
            shoeMB.AddBeveledBox(new Vector3(0, -0.43f, 0.06f), new Vector3(0.11f, 0.09f, 0.24f), 0.025f);
            AddSculptedPart(lLowLeg, "Shoe", shoeMB.ToMesh("ShoeL"), shoeMat, Vector3.zero);

            var rUpLeg = MakeJoint(hips, "RightUpperLeg", new Vector3(0.105f, -0.02f, 0));
            AddSculptedPart(rUpLeg, "Thigh", BuildCapsuleMesh(0.082f, 0.068f, 0.42f), pantsMat, new Vector3(0, -0.21f, 0));
            var rLowLeg = MakeJoint(rUpLeg, "RightLowerLeg", new Vector3(0, -0.43f, 0));
            AddSculptedPart(rLowLeg, "Shin", BuildCapsuleMesh(0.064f, 0.048f, 0.40f), pantsMat, new Vector3(0, -0.20f, 0));
            AddSculptedPart(rLowLeg, "Shoe", shoeMB.ToMesh("ShoeR"), shoeMat, Vector3.zero);

            // Cloth scarf / jacket coat-tail anchor at upper back
            var clothAnchor = MakeJoint(spine, "ClothScarfAnchor", new Vector3(0, 0.47f, -0.14f));
            var clothGO = new GameObject("SimulatedScarfCloth");
            clothGO.transform.SetParent(clothAnchor, false);
            var clothRenderer = clothGO.AddComponent<MeshRenderer>();
            clothRenderer.sharedMaterial = clothMat;
            clothGO.AddComponent<MeshFilter>();

            return new RiggedCharacterVisuals
            {
                Root = root,
                Hips = hips,
                Spine = spine,
                Head = head,
                LeftUpperArm = lArm,
                RightUpperArm = rArm,
                LeftUpperLeg = lUpLeg,
                RightUpperLeg = rUpLeg,
                LeftLowerLeg = lLowLeg,
                RightLowerLeg = rLowLeg,
                ClothAnchor = clothAnchor,
                TopRenderer = topRenderer,
                ClothRenderer = clothRenderer,
                SkinRenderer = skinRenderer,
                Sunglasses = shadesGO
            };
        }

        private static Transform MakeJoint(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        private static Renderer AddSculptedPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        private static Mesh BuildTorsoMesh(float width, float height)
        {
            var mb = new MeshBuilder();
            var profile = new[] {
                new Vector2(width * 0.72f, -height * 0.5f),
                new Vector2(width * 0.78f, -height * 0.1f),
                new Vector2(width * 1.05f, height * 0.35f),
                new Vector2(width * 0.85f, height * 0.5f)
            };
            mb.AddLathe(Vector3.zero, profile, 12, null, 1f, 1f, true);
            return mb.ToMesh("Torso");
        }

        private static Mesh BuildCapsuleMesh(float rTop, float rBot, float height)
        {
            var mb = new MeshBuilder();
            mb.AddCylinder(new Vector3(0, -height * 0.5f, 0), new Vector3(0, height * 0.5f, 0), rBot, rTop, 10, true);
            return mb.ToMesh("Limb");
        }

        private static Mesh BuildSphereMesh(float radius, float yStretch)
        {
            var mb = new MeshBuilder();
            var profile = new Vector2[7];
            for (int i = 0; i <= 6; i++)
            {
                float t = (float)i / 6f;
                float a = -Mathf.PI * 0.5f + t * Mathf.PI;
                profile[i] = new Vector2(Mathf.Max(0.005f, Mathf.Cos(a) * radius), Mathf.Sin(a) * radius * yStretch);
            }
            mb.AddLathe(Vector3.zero, profile, 12, null, 1f, 1f, true);
            return mb.ToMesh("Sphere");
        }
    }
}
