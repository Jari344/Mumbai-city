using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mumbai.Editor
{
    public static class MumbaiProjectValidator
    {
        [MenuItem("Mumbai/4. Validate Project Health")]
        public static void Validate()
        {
            int issues = 0;

            string[] requiredScenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/MumbaiCity.unity" };
            foreach (var s in requiredScenes)
            {
                if (!File.Exists(s)) { Debug.LogError($"[Validator] Missing scene: {s}"); issues++; }
            }

            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
            {
                Debug.LogWarning("[Validator] Android target architecture is not set to ARM64.");
                issues++;
            }

            if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) != ScriptingImplementation.IL2CPP)
            {
                Debug.LogWarning("[Validator] Android scripting backend is not IL2CPP.");
                issues++;
            }

            string[] requiredShaders = { "Mumbai/WetRoad", "Mumbai/Water", "Mumbai/Cloth", "Mumbai/EmissivePBR" };
            foreach (var sh in requiredShaders)
            {
                if (Shader.Find(sh) == null) { Debug.LogWarning($"[Validator] Shader not found: {sh}"); issues++; }
            }

            if (issues == 0)
                Debug.Log("[Validator] PASSED — Mumbai - City of Dreams is ready for Android ARM64 build.");
            else
                Debug.LogWarning($"[Validator] Completed with {issues} warning(s)/issue(s). Run 'Mumbai -> Build Entire Project' to fix setup.");
        }
    }
}
