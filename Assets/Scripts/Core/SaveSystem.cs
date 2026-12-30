using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Mumbai.Core
{
    [Serializable]
    public class VehicleSaveEntry
    {
        public VehicleType type;
        public bool unlocked;
        public float colorR = 0.95f;
        public float colorG = 0.72f;
        public float colorB = 0.12f;
        public int rimStyle = 0;
        public float windowTint = 0.35f;
        public int engineLevel = 1;
        public int gripLevel = 1;
        public int brakeLevel = 1;

        public Color BodyColor
        {
            get => new Color(colorR, colorG, colorB, 1f);
            set { colorR = value.r; colorG = value.g; colorB = value.b; }
        }
    }

    [Serializable]
    public class CharacterSaveData
    {
        public int outfitStyle = 0; // 0: Street Jacket, 1: Kurta-Denim, 2: Coastal Linen
        public float topR = 0.94f, topG = 0.42f, topB = 0.12f;
        public float clothR = 0.16f, clothG = 0.22f, clothB = 0.32f;
        public float skinR = 0.62f, skinG = 0.44f, skinB = 0.32f;
        public int hairStyle = 0;
        public bool sunglasses = true;

        public Color TopColor
        {
            get => new Color(topR, topG, topB, 1f);
            set { topR = value.r; topG = value.g; topB = value.b; }
        }
        public Color ClothColor
        {
            get => new Color(clothR, clothG, clothB, 1f);
            set { clothR = value.r; clothG = value.g; clothB = value.b; }
        }
        public Color SkinColor
        {
            get => new Color(skinR, skinG, skinB, 1f);
            set { skinR = value.r; skinG = value.g; skinB = value.b; }
        }
    }

    [Serializable]
    public class GameSettingsData
    {
        public int graphicsPreset = 1;
        public int steeringMode = 0;
        public float masterVolume = 0.9f;
        public float sfxVolume = 0.9f;
        public float ambienceVolume = 0.75f;
        public float engineVolume = 0.85f;
        public float steeringSensitivity = 1.0f;
        public float dynamicResScale = 1.0f;
        public bool enablePlanarReflections = true;
        public bool showFpsCounter = false;
        public bool autoCycleTime = true;
        public float savedTimeOfDay = 17.6f; // Golden hour sunset default
        public int savedWeather = (int)WeatherType.CoastalMist;
    }

    [Serializable]
    public class SaveData
    {
        public int credits = 25000;
        public int xp = 0;
        public VehicleType selectedVehicle = VehicleType.KaaliPeeliTaxi;
        public List<VehicleSaveEntry> vehicles = new List<VehicleSaveEntry>();
        public List<int> discoveredDistricts = new List<int>();
        public List<string> completedMissions = new List<string>();
        public CharacterSaveData character = new CharacterSaveData();
        public GameSettingsData settings = new GameSettingsData();
        public bool hasSavedPosition = false;
        public float posX, posY, posZ, rotY;

        public VehicleSaveEntry GetOrCreateVehicle(VehicleType type)
        {
            for (int i = 0; i < vehicles.Count; i++)
                if (vehicles[i].type == type) return vehicles[i];

            var entry = CreateDefaultVehicleEntry(type);
            vehicles.Add(entry);
            return entry;
        }

        public static VehicleSaveEntry CreateDefaultVehicleEntry(VehicleType type)
        {
            var e = new VehicleSaveEntry { type = type, unlocked = true };
            switch (type)
            {
                case VehicleType.KaaliPeeliTaxi:
                    e.BodyColor = new Color(0.97f, 0.76f, 0.08f);
                    e.unlocked = true;
                    break;
                case VehicleType.AutoRickshaw:
                    e.BodyColor = new Color(0.96f, 0.78f, 0.09f);
                    e.unlocked = true;
                    break;
                case VehicleType.IndianHatchback:
                    e.BodyColor = new Color(0.88f, 0.28f, 0.14f);
                    e.unlocked = true;
                    break;
                case VehicleType.ModernSedan:
                    e.BodyColor = new Color(0.76f, 0.79f, 0.84f);
                    e.unlocked = true;
                    break;
                case VehicleType.UrbanSUV:
                    e.BodyColor = new Color(0.16f, 0.22f, 0.29f);
                    e.unlocked = true;
                    break;
                case VehicleType.SportsCoupe:
                    e.BodyColor = new Color(0.98f, 0.40f, 0.08f);
                    e.unlocked = false;
                    break;
                case VehicleType.BestBus:
                    e.BodyColor = new Color(0.80f, 0.10f, 0.09f);
                    e.unlocked = true;
                    break;
                case VehicleType.LocalTrain:
                    e.BodyColor = new Color(0.46f, 0.21f, 0.56f);
                    e.unlocked = true;
                    break;
            }
            return e;
        }
    }

    public static class SaveSystem
    {
        private static SaveData _current;
        private static string SavePath => Path.Combine(Application.persistentDataPath, GameConstants.SaveFileName);

        public static SaveData Current
        {
            get
            {
                if (_current == null) Load();
                return _current;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _current = JsonUtility.FromJson<SaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to load save: {ex.Message}");
            }

            if (_current == null)
            {
                _current = new SaveData();
                EnsureDefaults(_current);
                _current.settings.graphicsPreset = (int)QualitySettingsManager.RecommendPreset();
            }
            else
            {
                EnsureDefaults(_current);
            }
        }

        public static void Save()
        {
            if (_current == null) return;
            try
            {
                string json = JsonUtility.ToJson(_current, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Failed to save: {ex.Message}");
            }
        }

        public static void Reset()
        {
            _current = new SaveData();
            EnsureDefaults(_current);
            if (File.Exists(SavePath))
            {
                try { File.Delete(SavePath); } catch { }
            }
            Save();
        }

        private static void EnsureDefaults(SaveData data)
        {
            if (data.character == null) data.character = new CharacterSaveData();
            if (data.settings == null) data.settings = new GameSettingsData();
            if (data.vehicles == null) data.vehicles = new List<VehicleSaveEntry>();
            if (data.discoveredDistricts == null) data.discoveredDistricts = new List<int>();
            if (data.completedMissions == null) data.completedMissions = new List<string>();

            foreach (VehicleType t in Enum.GetValues(typeof(VehicleType)))
                data.GetOrCreateVehicle(t);
        }
    }
}
