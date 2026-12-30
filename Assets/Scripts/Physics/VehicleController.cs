using System.Collections.Generic;
using Mumbai.Audio;
using Mumbai.Core;
using Mumbai.Geometry;
using Mumbai.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mumbai.Physics
{
    /// <summary>
    /// Realistic Rigidbody + WheelCollider vehicle physics supporting both 4-wheel vehicles
    /// and balanced 3-wheel Mumbai Auto-Rickshaws. Includes monsoon wet-road grip modulation,
    /// anti-roll bars, Ackermann steering, automatic gears + reverse mode, handbrake drift slip,
    /// headlights/brake/reverse lights, damage mesh deformation, water spray, horn, and cockpit instruments.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public VehicleType VehicleType { get; private set; }
        public VehicleSpec Spec { get; private set; }
        public BuiltVehicleVisuals Visuals { get; private set; }
        public Rigidbody Body { get; private set; }
        public VehicleAudio Audio { get; private set; }

        public bool IsPlayerDriven { get; private set; }
        public bool ReverseMode { get; private set; }
        public bool HeadlightsOn { get; private set; } = true;
        public float SpeedKmh { get; private set; }
        public float RpmNormalized { get; private set; }
        public int CurrentGear { get; private set; } = 1; // -1 = R, 0 = N, 1..6
        public float HealthNormalized { get; private set; } = 1f;
        public float SteerInput { get; private set; }
        public float ThrottleInput { get; private set; }
        public float BrakeInput { get; private set; }
        public bool HandbrakeInput { get; private set; }

        // Mobile UI touch input channels (combined with keyboard/gamepad Input System)
        public float TouchSteer { get; set; }
        public float TouchThrottle { get; set; }
        public float TouchBrake { get; set; }
        public bool TouchHandbrake { get; set; }

        private WheelCollider[] _wheels;
        private Light[] _headlightSpots;
        private ParticleSystem _sprayPS;
        private readonly List<Vector3[]> _originalVerts = new List<Vector3[]>();
        private float _lastHornTime;
        private float _smoothSteer;
        private VehicleSaveEntry _saveEntry;

        public Vector3 CockpitCamWorldPos => Visuals != null
            ? transform.TransformPoint(Visuals.CockpitCamLocalPos)
            : transform.position + Vector3.up * 1.3f;

        public Vector3 DriverSeatWorldPos => Visuals != null
            ? transform.TransformPoint(Visuals.DriverSeatLocalPos)
            : transform.position;

        public Vector3 ExitWorldPos => transform.position + transform.right * (Spec != null ? Spec.colliderSize.x * 0.85f + 0.8f : 1.9f) + Vector3.up * 0.35f;

        public static VehicleController SpawnVehicle(VehicleType type, Vector3 pos, float yaw, VehicleSaveEntry customization = null)
        {
            var go = new GameObject($"PlayerVehicle_{type}");
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.tag = GameConstants.TagVehicle;
            int vl = LayerMask.NameToLayer(GameConstants.LayerVehicle);
            if (vl >= 0) go.layer = vl;

            var vc = go.AddComponent<VehicleController>();
            vc.Initialize(type, customization ?? SaveSystem.Current.GetOrCreateVehicle(type));
            return vc;
        }

        public void Initialize(VehicleType type, VehicleSaveEntry customization)
        {
            VehicleType = type;
            _saveEntry = customization;
            Spec = VehicleSpec.GetDefault(type);
            ApplyUpgradeMultipliers();

            Body = GetComponent<Rigidbody>();
            Body.mass = Spec.mass;
            Body.linearDamping = 0.04f;
            Body.angularDamping = 0.25f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            Body.centerOfMass = Spec.centerOfMassOffset;

            var boxCol = gameObject.AddComponent<BoxCollider>();
            boxCol.size = Spec.colliderSize;
            boxCol.center = Spec.colliderCenter;

            Visuals = VehicleMeshBuilder.BuildVehicle(type, customization.BodyColor, customization.windowTint, customization.rimStyle);
            Visuals.Root.transform.SetParent(transform, false);

            // Cache base mesh vertices for crash deformation
            _originalVerts.Clear();
            if (Visuals.DeformableBodyFilters != null)
            {
                foreach (var mf in Visuals.DeformableBodyFilters)
                {
                    if (mf != null && mf.sharedMesh != null)
                        _originalVerts.Add(mf.sharedMesh.vertices);
                }
            }

            // Create physical WheelColliders matching exact visual wheel coordinates
            int wCount = Visuals.WheelOffsets.Length;
            _wheels = new WheelCollider[wCount];
            for (int i = 0; i < wCount; i++)
            {
                var wgo = new GameObject($"WheelCollider_{i}");
                wgo.transform.SetParent(transform, false);
                wgo.transform.localPosition = Visuals.WheelOffsets[i] + Vector3.up * (Spec.suspensionDist * 0.45f);
                var wc = wgo.AddComponent<WheelCollider>();
                wc.radius = Visuals.WheelRadius;
                wc.suspensionDistance = Spec.suspensionDist;
                wc.mass = Spec.type == VehicleType.BestBus ? 95f : 22f;
                wc.wheelDampingRate = 0.45f;

                var js = wc.suspensionSpring;
                js.spring = Spec.suspensionSpring;
                js.damper = Spec.suspensionDamper;
                js.targetPosition = 0.48f;
                wc.suspensionSpring = js;

                SetFriction(wc, Spec.baseGrip, Spec.baseGrip * 1.12f);
                _wheels[i] = wc;
            }

            CreateHeadlightBeams();
            CreateSprayParticles();

            Audio = gameObject.AddComponent<VehicleAudio>();
            Audio.Initialize(type);

            ApplyLightsVisuals(false, false);
        }

        private void ApplyUpgradeMultipliers()
        {
            if (_saveEntry == null) return;
            Spec.maxMotorTorque *= 1f + (_saveEntry.engineLevel - 1) * 0.14f;
            Spec.maxSpeedKmh *= 1f + (_saveEntry.engineLevel - 1) * 0.08f;
            Spec.baseGrip *= 1f + (_saveEntry.gripLevel - 1) * 0.10f;
            Spec.maxBrakeTorque *= 1f + (_saveEntry.brakeLevel - 1) * 0.12f;
        }

        public void ApplyCustomization(VehicleSaveEntry entry)
        {
            _saveEntry = entry;
            if (Visuals != null && Visuals.PaintRenderers != null)
            {
                foreach (var r in Visuals.PaintRenderers)
                {
                    if (r == null) continue;
                    if (VehicleType == VehicleType.AutoRickshaw && r.gameObject.name.Contains("Green"))
                        continue; // Keep classic Mumbai green lower tub on auto
                    if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", entry.BodyColor);
                    if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", entry.BodyColor);
                }
            }
            if (Visuals != null && Visuals.RimRenderers != null)
            {
                var rimMat = MumbaiMaterialLibrary.GetLit($"Mat_Rim_{entry.rimStyle}",
                    entry.rimStyle == 1 ? new Color(0.86f, 0.68f, 0.26f) : new Color(0.76f, 0.79f, 0.82f), 0.88f, 0.86f);
                foreach (var r in Visuals.RimRenderers) if (r != null) r.sharedMaterial = rimMat;
            }
            if (Visuals != null && Visuals.GlassRenderer != null)
            {
                Visuals.GlassRenderer.sharedMaterial = MumbaiMaterialLibrary.GetGlassMaterial($"Mat_Glass_{Mathf.RoundToInt(entry.windowTint * 10)}", entry.windowTint);
            }
        }

        private void CreateHeadlightBeams()
        {
            float z = Spec.colliderSize.z * 0.5f + 0.08f;
            float x = Spec.isThreeWheeler ? 0f : Spec.colliderSize.x * 0.34f;
            int count = Spec.isThreeWheeler ? 1 : 2;
            _headlightSpots = new Light[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"HeadlightSpot_{i}");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(count == 1 ? 0f : (i == 0 ? -x : x), Spec.isThreeWheeler ? 0.85f : 0.78f, z);
                go.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(1.0f, 0.92f, 0.72f);
                l.range = 42f;
                l.spotAngle = 58f;
                l.intensity = 2.6f;
                l.shadows = LightShadows.None;
                _headlightSpots[i] = l;
            }
        }

        private void CreateSprayParticles()
        {
            var go = new GameObject("WetRoadSpray");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.25f, -Spec.colliderSize.z * 0.38f);
            _sprayPS = go.AddComponent<ParticleSystem>();
            var main = _sprayPS.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.45f;
            main.startSpeed = 3.2f;
            main.startSize = 0.42f;
            main.maxParticles = 90;
            main.startColor = new Color(0.82f, 0.88f, 0.95f, 0.28f);
            var shape = _sprayPS.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Spec.colliderSize.x * 0.9f, 0.1f, 0.2f);
            var ren = go.GetComponent<ParticleSystemRenderer>();
            ren.material = MumbaiMaterialLibrary.CreateEmissiveUnlit("Mat_SprayMist", new Color(0.76f, 0.82f, 0.90f), 0.7f);
            var em = _sprayPS.emission;
            em.rateOverTime = 0f;
            _sprayPS.Play();
        }

        public void SetPlayerDriven(bool driven)
        {
            IsPlayerDriven = driven;
            if (!driven)
            {
                TouchSteer = 0f; TouchThrottle = 0f; TouchBrake = 0f; TouchHandbrake = false;
                SteerInput = 0f; ThrottleInput = 0f; BrakeInput = 1f; HandbrakeInput = true;
            }
        }

        public void ToggleHeadlights()
        {
            HeadlightsOn = !HeadlightsOn;
            ApplyLightsVisuals(BrakeInput > 0.15f, ReverseMode);
        }

        public void ToggleReverse()
        {
            ReverseMode = !ReverseMode;
            GameEvents.RaiseToast("Gear Mode", ReverseMode ? "Reverse Engaged (R)" : "Drive Engaged (D)", 1.4f);
        }

        public void SetReverseMode(bool rev) => ReverseMode = rev;

        public void HonkHorn()
        {
            if (Time.time - _lastHornTime < 0.25f) return;
            _lastHornTime = Time.time;
            if (Audio != null) Audio.PlayHorn();
            GameEvents.RaiseHornHonked(transform.position, 28f);
        }

        public void RepairVehicle()
        {
            HealthNormalized = 1f;
            if (Visuals != null && Visuals.DeformableBodyFilters != null)
            {
                for (int i = 0; i < Visuals.DeformableBodyFilters.Length && i < _originalVerts.Count; i++)
                {
                    var mf = Visuals.DeformableBodyFilters[i];
                    if (mf != null && mf.mesh != null)
                    {
                        mf.mesh.vertices = _originalVerts[i];
                        mf.mesh.RecalculateNormals();
                    }
                }
            }
        }

        public void ResetUpright()
        {
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.up * 1.4f;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }

        private void Update()
        {
            ReadInputs();
            UpdateVisualsAndTelemetry();
        }

        private void ReadInputs()
        {
            if (!IsPlayerDriven || (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused))
                return;

            float kbSteer = 0f, kbThrottle = 0f, kbBrake = 0f;
            bool kbHandbrake = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbSteer -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbSteer += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbThrottle = 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbBrake = 1f;
                kbHandbrake = kb.spaceKey.isPressed;

                if (kb.hKey.wasPressedThisFrame) HonkHorn();
                if (kb.lKey.wasPressedThisFrame) ToggleHeadlights();
                if (kb.rKey.wasPressedThisFrame) ToggleReverse();
            }

            // Optional accelerometer tilt steering on Android
            float tiltSteer = 0f;
            if (SaveSystem.Current.settings.steeringMode == (int)SteeringControlMode.Tilt && Accelerometer.current != null)
            {
                if (!Accelerometer.current.enabled) InputSystem.EnableDevice(Accelerometer.current);
                tiltSteer = Mathf.Clamp(Accelerometer.current.acceleration.ReadValue().x * 2.2f, -1f, 1f);
            }

            float sens = SaveSystem.Current.settings.steeringSensitivity;
            float rawSteer = Mathf.Clamp((TouchSteer + kbSteer + tiltSteer) * sens, -1f, 1f);
            _smoothSteer = Mathf.MoveTowards(_smoothSteer, rawSteer, Time.deltaTime * 5.2f);

            SteerInput = _smoothSteer;
            ThrottleInput = Mathf.Clamp01(TouchThrottle + kbThrottle);
            BrakeInput = Mathf.Clamp01(TouchBrake + kbBrake);
            HandbrakeInput = TouchHandbrake || kbHandbrake;
        }

        private void FixedUpdate()
        {
            if (_wheels == null || _wheels.Length == 0) return;

            Vector3 localVel = transform.InverseTransformDirection(Body.linearVelocity);
            float forwardSpeed = localVel.z;
            SpeedKmh = Body.linearVelocity.magnitude * 3.6f;

            // Wet road grip scaling from monsoon weather!
            float wetness = WeatherSystem.Instance != null ? WeatherSystem.Instance.RoadWetness : 0.35f;
            float gripMul = Mathf.Lerp(1.0f, 0.72f, wetness);

            float motor = 0f;
            float brake = 0f;

            if (ReverseMode)
            {
                motor = -ThrottleInput * Spec.maxMotorTorque * 0.58f;
                if (forwardSpeed > 2f && ThrottleInput > 0.1f) { motor = 0f; brake = Spec.maxBrakeTorque; }
                else brake = BrakeInput * Spec.maxBrakeTorque;
                CurrentGear = -1;
            }
            else
            {
                if (ThrottleInput > 0.05f && SpeedKmh < Spec.maxSpeedKmh)
                    motor = ThrottleInput * Spec.maxMotorTorque;
                // Pressing brake while nearly stopped backs up naturally too
                if (BrakeInput > 0.1f && forwardSpeed < 1.2f && !HandbrakeInput && IsPlayerDriven)
                {
                    motor = -BrakeInput * Spec.maxMotorTorque * 0.52f;
                    CurrentGear = -1;
                }
                else
                {
                    brake = BrakeInput * Spec.maxBrakeTorque;
                    ComputeAutomaticGear(SpeedKmh);
                }
            }

            // Speed-sensitive steering angle damping for stability at high speed
            float speedFactor = Mathf.Clamp01(SpeedKmh / 145f);
            float steerDeg = SteerInput * Mathf.Lerp(Spec.maxSteerAngle, Spec.maxSteerAngle * 0.42f, speedFactor);

            if (Spec.isThreeWheeler)
            {
                _wheels[0].steerAngle = steerDeg;
                _wheels[0].motorTorque = motor * 0.2f;
                _wheels[0].brakeTorque = brake * 0.4f;
                for (int i = 1; i < _wheels.Length; i++)
                {
                    _wheels[i].motorTorque = motor * 0.4f;
                    _wheels[i].brakeTorque = HandbrakeInput ? Spec.maxBrakeTorque * 1.4f : brake * 0.6f;
                    SetFriction(_wheels[i], Spec.baseGrip * gripMul, (HandbrakeInput ? 0.68f : 1.08f) * Spec.baseGrip * gripMul);
                }
                // Three-wheeler realistic body roll lean + anti-flip torque
                Body.AddRelativeTorque(Vector3.forward * (-SteerInput * Mathf.Clamp01(SpeedKmh / 40f) * 320f), ForceMode.Force);
            }
            else
            {
                // Front wheels steer (with subtle Ackermann inner angle boost)
                _wheels[0].steerAngle = steerDeg * (SteerInput < 0 ? 1.06f : 0.94f);
                _wheels[1].steerAngle = steerDeg * (SteerInput > 0 ? 1.06f : 0.94f);

                for (int i = 0; i < 4; i++)
                {
                    bool isRear = i >= 2;
                    bool driven = Spec.allWheelDrive || isRear;
                    _wheels[i].motorTorque = driven ? motor * (Spec.allWheelDrive ? 0.25f : 0.5f) : 0f;
                    _wheels[i].brakeTorque = (HandbrakeInput && isRear) ? Spec.maxBrakeTorque * 1.8f : brake;

                    float sideMul = (HandbrakeInput && isRear) ? 0.56f : (isRear ? 1.06f : 1.12f);
                    SetFriction(_wheels[i], Spec.baseGrip * gripMul, Spec.baseGrip * gripMul * sideMul);
                }

                ApplyAntiRoll(_wheels[0], _wheels[1]);
                ApplyAntiRoll(_wheels[2], _wheels[3]);
            }

            // Aerodynamic downforce keeps high-speed Sea Link runs planted
            Body.AddForce(-transform.up * Spec.downforce * (SpeedKmh / 100f));
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right)
        {
            float travelL = 1f, travelR = 1f;
            bool gL = left.GetGroundHit(out var hitL);
            if (gL) travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;
            bool gR = right.GetGroundHit(out var hitR);
            if (gR) travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;
            float antiRoll = (travelL - travelR) * Spec.antiRollForce;
            if (gL) Body.AddForceAtPosition(left.transform.up * -antiRoll, left.transform.position);
            if (gR) Body.AddForceAtPosition(right.transform.up * antiRoll, right.transform.position);
        }

        private void ComputeAutomaticGear(float speedKmh)
        {
            if (speedKmh < 1.5f && ThrottleInput < 0.05f)
            {
                CurrentGear = 0;
                RpmNormalized = Mathf.Lerp(RpmNormalized, 0.14f, Time.fixedDeltaTime * 5f);
                return;
            }
            var bounds = Spec.gearSpeedBoundsKmh;
            int gear = 1;
            float low = 0f;
            for (int i = 0; i < bounds.Length; i++)
            {
                if (speedKmh > bounds[i] && i < bounds.Length - 1)
                {
                    low = bounds[i];
                    gear = i + 2;
                }
                else
                {
                    RpmNormalized = Mathf.Clamp01(0.20f + Mathf.InverseLerp(low, bounds[i], speedKmh) * 0.80f);
                    break;
                }
            }
            CurrentGear = gear;
        }

        private static void SetFriction(WheelCollider wc, float fwdStiff, float sideStiff)
        {
            var ff = wc.forwardFriction;
            ff.extremumSlip = 0.35f; ff.extremumValue = 1.0f; ff.asymptoteSlip = 0.8f; ff.asymptoteValue = 0.7f;
            ff.stiffness = Mathf.Max(0.45f, fwdStiff);
            wc.forwardFriction = ff;

            var sf = wc.sidewaysFriction;
            sf.extremumSlip = 0.25f; sf.extremumValue = 1.0f; sf.asymptoteSlip = 0.55f; sf.asymptoteValue = 0.75f;
            sf.stiffness = Mathf.Max(0.45f, sideStiff);
            wc.sidewaysFriction = sf;
        }

        private void UpdateVisualsAndTelemetry()
        {
            if (Visuals == null || _wheels == null) return;

            float maxSlip = 0f;
            for (int i = 0; i < _wheels.Length && i < Visuals.WheelMeshes.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 p, out Quaternion r);
                Visuals.WheelMeshes[i].SetPositionAndRotation(p, r);
                if (_wheels[i].GetGroundHit(out var hit))
                    maxSlip = Mathf.Max(maxSlip, Mathf.Abs(hit.sidewaysSlip) + Mathf.Abs(hit.forwardSlip) * 0.5f);
            }

            if (Visuals.SteeringWheel != null)
                Visuals.SteeringWheel.localRotation = Quaternion.Euler(24f, 0f, -SteerInput * 110f);
            if (Visuals.SpeedNeedle != null)
                Visuals.SpeedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(115f, -115f, Mathf.Clamp01(SpeedKmh / Spec.maxSpeedKmh)));

            ApplyLightsVisuals(BrakeInput > 0.1f || HandbrakeInput, CurrentGear == -1);

            if (_sprayPS != null)
            {
                float wet = WeatherSystem.Instance != null ? WeatherSystem.Instance.RoadWetness : 0.35f;
                var em = _sprayPS.emission;
                em.rateOverTime = (SpeedKmh > 20f && wet > 0.35f) ? Mathf.Lerp(0f, 48f, (SpeedKmh / 120f) * wet) : 0f;
            }

            if (Audio != null)
                Audio.UpdateTelemetry(RpmNormalized, ThrottleInput, CurrentGear, maxSlip, IsPlayerDriven);
        }

        private void ApplyLightsVisuals(bool braking, bool reversing)
        {
            float night = DayNightCycle.Instance != null ? DayNightCycle.Instance.NightIntensity : 0.5f;
            bool spotsActive = HeadlightsOn && night > 0.15f;
            if (_headlightSpots != null)
                foreach (var l in _headlightSpots) if (l != null) { l.enabled = spotsActive; l.intensity = Mathf.Lerp(1.6f, 4.2f, night); }

            if (Visuals != null)
            {
                if (Visuals.HeadlightRenderers != null)
                    foreach (var r in Visuals.HeadlightRenderers)
                        if (r != null) r.material.SetColor("_BaseColor", HeadlightsOn ? new Color(1f, 0.94f, 0.78f) * 2.8f : new Color(0.35f, 0.35f, 0.35f));
                if (Visuals.BrakeLightRenderers != null)
                    foreach (var r in Visuals.BrakeLightRenderers)
                        if (r != null) r.material.SetColor("_BaseColor", new Color(1f, 0.08f, 0.05f) * (braking ? 3.8f : (HeadlightsOn ? 1.2f : 0.3f)));
                if (Visuals.ReverseLightRenderers != null)
                    foreach (var r in Visuals.ReverseLightRenderers)
                        if (r != null) r.material.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f) * (reversing ? 3.0f : 0.18f));
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impulse = collision.impulse.magnitude / Mathf.Max(1f, Body.mass);
            if (impulse < 2.2f) return;

            HealthNormalized = Mathf.Clamp01(HealthNormalized - impulse * 0.015f);
            if (Audio != null) Audio.PlayCrash(impulse * 2.5f);

            // Subtle vertex damage deformation on deformable body shell
            if (collision.contactCount > 0 && Visuals != null && Visuals.DeformableBodyFilters != null)
            {
                Vector3 hitWorld = collision.GetContact(0).point;
                float amt = Mathf.Clamp(impulse * 0.018f, 0.02f, 0.16f);
                foreach (var mf in Visuals.DeformableBodyFilters)
                {
                    if (mf == null || mf.mesh == null) continue;
                    var verts = mf.mesh.vertices;
                    Vector3 localHit = mf.transform.InverseTransformPoint(hitWorld);
                    bool changed = false;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        float d = Vector3.Distance(verts[i], localHit);
                        if (d < 1.1f)
                        {
                            Vector3 dir = (mf.transform.InverseTransformPoint(transform.position + Vector3.up * 0.9f) - verts[i]).normalized;
                            verts[i] += dir * amt * (1f - d / 1.1f);
                            changed = true;
                        }
                    }
                    if (changed) { mf.mesh.vertices = verts; mf.mesh.RecalculateNormals(); }
                }
            }
        }
    }
}
