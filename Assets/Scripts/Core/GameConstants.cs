using UnityEngine;

namespace Mumbai.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        Loading,
        FreeRoam,
        Mission,
        Garage,
        CharacterCustomize,
        Paused
    }

    public enum DistrictId
    {
        MarineDrive,
        GatewayOfIndia,
        BandraWorliSeaLink,
        CSMT,
        Bandra,
        Colaba,
        JuhuBeach,
        DharaviNeighbourhood,
        LocalRailway,
        WorliBusinessDistrict
    }

    public enum VehicleType
    {
        KaaliPeeliTaxi,
        AutoRickshaw,
        BestBus,
        IndianHatchback,
        ModernSedan,
        UrbanSUV,
        SportsCoupe,
        LocalTrain
    }

    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    public enum SteeringControlMode
    {
        VirtualWheel = 0,
        Joystick = 1,
        Tilt = 2
    }

    public enum CameraViewMode
    {
        ThirdPerson = 0,
        Cockpit = 1,
        CinematicOrbit = 2
    }

    public enum WeatherType
    {
        GoldenClear = 0,
        CoastalMist = 1,
        MonsoonRain = 2,
        HeavyStorm = 3
    }

    public enum MissionType
    {
        CheckpointRace,
        ParkingChallenge,
        Exploration
    }

    public static class GameConstants
    {
        public const string SceneMainMenu = "MainMenu";
        public const string SceneCity = "MumbaiCity";

        public const string TagPlayer = "Player";
        public const string TagVehicle = "Vehicle";
        public const string TagTraffic = "TrafficVehicle";
        public const string TagPedestrian = "Pedestrian";
        public const string TagRoad = "Road";
        public const string TagLocalTrain = "LocalTrain";

        public const string LayerPlayer = "Player";
        public const string LayerVehicle = "Vehicle";
        public const string LayerTraffic = "Traffic";
        public const string LayerRoad = "Road";
        public const string LayerBuilding = "Building";
        public const string LayerWater = "WaterSurface";
        public const string LayerMinimapOnly = "MinimapOnly";
        public const string LayerReflectionIgnore = "ReflectionIgnore";

        public const int MaxWorldRadius = 1100;
        public const float SeaLevelY = -1.6f;
        public const float RoadSurfaceY = 0.0f;

        public const string SaveFileName = "mumbai_save_v1.json";

        public static string GetDistrictDisplayName(DistrictId id)
        {
            switch (id)
            {
                case DistrictId.MarineDrive: return "Marine Drive — Queen's Necklace";
                case DistrictId.GatewayOfIndia: return "Gateway of India — Waterfront";
                case DistrictId.BandraWorliSeaLink: return "Bandra–Worli Sea Link";
                case DistrictId.CSMT: return "CSMT Heritage Terminus";
                case DistrictId.Bandra: return "Bandra West — Cafes & Lanes";
                case DistrictId.Colaba: return "Colaba Causeway & Markets";
                case DistrictId.JuhuBeach: return "Juhu Beach — Coastal Strip";
                case DistrictId.DharaviNeighbourhood: return "Dharavi-Inspired District";
                case DistrictId.LocalRailway: return "Mumbai Local Rail Corridor";
                case DistrictId.WorliBusinessDistrict: return "Worli Business District";
                default: return "Mumbai";
            }
        }

        public static string GetVehicleDisplayName(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.KaaliPeeliTaxi: return "Kaali-Peeli Classic Taxi";
                case VehicleType.AutoRickshaw: return "Mumbai Auto-Rickshaw";
                case VehicleType.BestBus: return "BEST Red Double-Decker Bus";
                case VehicleType.IndianHatchback: return "IndiHatch Compact 5-Door";
                case VehicleType.ModernSedan: return "Deccan Executive Sedan";
                case VehicleType.UrbanSUV: return "Sahyadri Urban SUV";
                case VehicleType.SportsCoupe: return "Arabian GT Coupe";
                case VehicleType.LocalTrain: return "Western Line EMU Local";
                default: return "Vehicle";
            }
        }
    }
}
