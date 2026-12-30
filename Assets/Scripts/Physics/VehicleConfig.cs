using Mumbai.Core;
using UnityEngine;

namespace Mumbai.Physics
{
    [System.Serializable]
    public class VehicleSpec
    {
        public VehicleType type;
        public string displayName;
        public int priceCredits;
        public float mass = 1150f;
        public float maxMotorTorque = 1650f;
        public float maxBrakeTorque = 3200f;
        public float maxSpeedKmh = 135f;
        public float maxSteerAngle = 32f;
        public float suspensionDist = 0.22f;
        public float suspensionSpring = 32000f;
        public float suspensionDamper = 4200f;
        public float antiRollForce = 6500f;
        public float baseGrip = 1.65f;
        public float downforce = 65f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.35f, 0.08f);
        public Vector3 colliderSize = new Vector3(1.70f, 1.15f, 4.10f);
        public Vector3 colliderCenter = new Vector3(0f, 0.85f, 0f);
        public bool allWheelDrive = false;
        public bool isThreeWheeler = false;
        public float[] gearSpeedBoundsKmh = { 28f, 54f, 84f, 114f, 145f };

        public static VehicleSpec GetDefault(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.KaaliPeeliTaxi:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 1040f, maxMotorTorque = 1550f, maxBrakeTorque = 3100f, maxSpeedKmh = 128f,
                        maxSteerAngle = 34f, baseGrip = 1.62f, antiRollForce = 5600f,
                        colliderSize = new Vector3(1.68f, 1.18f, 4.12f), colliderCenter = new Vector3(0f, 0.88f, 0f)
                    };
                case VehicleType.AutoRickshaw:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 440f, maxMotorTorque = 780f, maxBrakeTorque = 1600f, maxSpeedKmh = 72f,
                        maxSteerAngle = 42f, suspensionDist = 0.18f, suspensionSpring = 18000f, suspensionDamper = 2600f,
                        antiRollForce = 4200f, baseGrip = 1.48f, downforce = 18f, isThreeWheeler = true,
                        centerOfMassOffset = new Vector3(0f, -0.28f, -0.15f),
                        colliderSize = new Vector3(1.28f, 1.25f, 2.38f), colliderCenter = new Vector3(0f, 0.90f, -0.1f),
                        gearSpeedBoundsKmh = new[] { 20f, 38f, 56f, 75f }
                    };
                case VehicleType.BestBus:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 7800f, maxMotorTorque = 6200f, maxBrakeTorque = 14000f, maxSpeedKmh = 88f,
                        maxSteerAngle = 29f, suspensionDist = 0.28f, suspensionSpring = 110000f, suspensionDamper = 16000f,
                        antiRollForce = 24000f, baseGrip = 1.38f, downforce = 140f,
                        centerOfMassOffset = new Vector3(0f, -0.45f, 0f),
                        colliderSize = new Vector3(2.45f, 3.25f, 9.2f), colliderCenter = new Vector3(0f, 2.05f, 0f),
                        gearSpeedBoundsKmh = new[] { 18f, 34f, 52f, 70f, 92f }
                    };
                case VehicleType.IndianHatchback:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 960f, maxMotorTorque = 1480f, maxBrakeTorque = 3000f, maxSpeedKmh = 142f,
                        maxSteerAngle = 35f, baseGrip = 1.72f,
                        colliderSize = new Vector3(1.72f, 1.18f, 3.80f), colliderCenter = new Vector3(0f, 0.88f, 0f)
                    };
                case VehicleType.ModernSedan:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 1360f, maxMotorTorque = 2150f, maxBrakeTorque = 3900f, maxSpeedKmh = 178f,
                        maxSteerAngle = 31f, baseGrip = 1.82f, antiRollForce = 7800f, allWheelDrive = true,
                        colliderSize = new Vector3(1.82f, 1.12f, 4.48f), colliderCenter = new Vector3(0f, 0.85f, 0f),
                        gearSpeedBoundsKmh = new[] { 34f, 66f, 102f, 138f, 172f, 200f }
                    };
                case VehicleType.UrbanSUV:
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 0,
                        mass = 1880f, maxMotorTorque = 2850f, maxBrakeTorque = 4800f, maxSpeedKmh = 162f,
                        maxSteerAngle = 32f, suspensionDist = 0.28f, suspensionSpring = 46000f, suspensionDamper = 5800f,
                        baseGrip = 1.76f, antiRollForce = 9200f, allWheelDrive = true,
                        centerOfMassOffset = new Vector3(0f, -0.42f, 0.05f),
                        colliderSize = new Vector3(1.94f, 1.42f, 4.55f), colliderCenter = new Vector3(0f, 1.05f, 0f),
                        gearSpeedBoundsKmh = new[] { 30f, 60f, 95f, 130f, 168f }
                    };
                default: // SportsCoupe
                    return new VehicleSpec {
                        type = type, displayName = GameConstants.GetVehicleDisplayName(type), priceCredits = 18000,
                        mass = 1280f, maxMotorTorque = 3650f, maxBrakeTorque = 5600f, maxSpeedKmh = 238f,
                        maxSteerAngle = 28f, suspensionDist = 0.16f, suspensionSpring = 48000f, suspensionDamper = 6200f,
                        baseGrip = 2.08f, antiRollForce = 11500f, downforce = 165f, allWheelDrive = true,
                        centerOfMassOffset = new Vector3(0f, -0.42f, -0.05f),
                        colliderSize = new Vector3(1.94f, 0.96f, 4.38f), colliderCenter = new Vector3(0f, 0.72f, 0f),
                        gearSpeedBoundsKmh = new[] { 44f, 84f, 128f, 172f, 212f, 250f }
                    };
            }
        }
    }
}
