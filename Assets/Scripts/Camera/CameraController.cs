using Mumbai.Character;
using Mumbai.Core;
using Mumbai.Physics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Mumbai.CameraRig
{
    /// <summary>
    /// Multi-mode camera rig supporting Third-Person Follow, First-Person Cockpit Dashboard,
    /// Cinematic Orbit, On-Foot Shoulder Camera, and Garage/Character Turntable.
    /// Integrates seamlessly with Cinemachine Brain when present on the Main Camera.
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public CameraViewMode ViewMode { get; private set; } = CameraViewMode.ThirdPerson;
        private Camera _cam;
        private Transform _followTarget;
        private VehicleController _activeVehicle;
        private PlayerController _player;
        private Vector3 _smoothVel;
        private float _orbitYaw = 28f;
        private float _turntableAngle;
        private float _shake;
        private bool _turntableMode;
        private Transform _turntableTarget;
        private float _turntableDist = 6.2f;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _cam = GetComponent<Camera>() ?? Camera.main;
            if (_cam != null)
            {
                _cam.nearClipPlane = 0.14f;
                _cam.farClipPlane = 1150f;
            }
        }

        public void Bind(PlayerController player, VehicleController startVehicle)
        {
            _player = player;
            _activeVehicle = startVehicle;
            _followTarget = startVehicle != null ? startVehicle.transform : player?.transform;
        }

        public void SetTargets(Transform focus, VehicleController vehicle)
        {
            _followTarget = focus;
            _activeVehicle = vehicle;
        }

        public void SetTurntable(bool active, Transform target, float dist = 6.0f)
        {
            _turntableMode = active;
            _turntableTarget = target;
            _turntableDist = dist;
        }

        public void AddShake(float intensity) => _shake = Mathf.Max(_shake, Mathf.Clamp01(intensity));

        public void CycleCameraMode()
        {
            int next = ((int)ViewMode + 1) % 3;
            ViewMode = (CameraViewMode)next;
            GameEvents.RaiseCameraViewChanged(ViewMode);
            string label = ViewMode == CameraViewMode.ThirdPerson ? "Chase Camera"
                         : (ViewMode == CameraViewMode.Cockpit ? "First-Person Cockpit" : "Cinematic Orbit");
            GameEvents.RaiseToast("Camera", label, 1.4f);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.cKey.wasPressedThisFrame) CycleCameraMode();
        }

        private void LateUpdate()
        {
            if (_cam == null) return;
            float dt = Time.unscaledDeltaTime;

            if (_turntableMode && _turntableTarget != null)
            {
                _turntableAngle += dt * 16f;
                float rad = _turntableAngle * Mathf.Deg2Rad;
                Vector3 center = _turntableTarget.position + Vector3.up * 1.15f;
                Vector3 pos = center + new Vector3(Mathf.Sin(rad) * _turntableDist, _turntableDist * 0.34f, Mathf.Cos(rad) * _turntableDist);
                transform.position = Vector3.Lerp(transform.position, pos, dt * 6f);
                transform.LookAt(center);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 48f, dt * 5f);
                return;
            }

            if (_followTarget == null) return;
            bool inVehicle = VehicleInteraction.Instance != null && VehicleInteraction.Instance.IsInVehicle;

            if (inVehicle && _activeVehicle != null && ViewMode == CameraViewMode.Cockpit)
            {
                // First-person cockpit right inside dashboard behind steering wheel
                Vector3 seat = _activeVehicle.CockpitCamWorldPos;
                transform.position = seat;
                Quaternion look = _activeVehicle.transform.rotation * Quaternion.Euler(4f, _activeVehicle.SteerInput * 6f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 14f);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 68f + Mathf.Clamp01(_activeVehicle.SpeedKmh / 160f) * 10f, dt * 6f);
                return;
            }

            Vector3 desiredPos;
            Vector3 lookTarget = _followTarget.position + Vector3.up * (inVehicle ? 1.35f : 1.48f);

            if (ViewMode == CameraViewMode.CinematicOrbit && inVehicle)
            {
                _orbitYaw += dt * 18f;
                Vector3 offset = Quaternion.Euler(14f, _orbitYaw, 0f) * (Vector3.back * 8.4f);
                desiredPos = lookTarget + offset;
            }
            else if (inVehicle)
            {
                float backDist = _activeVehicle != null && _activeVehicle.VehicleType == VehicleType.BestBus ? 13.5f
                               : (_activeVehicle != null && _activeVehicle.VehicleType == VehicleType.AutoRickshaw ? 5.6f : 7.0f);
                float h = _activeVehicle != null && _activeVehicle.VehicleType == VehicleType.BestBus ? 4.4f : 2.65f;
                desiredPos = _followTarget.position - _followTarget.forward * backDist + Vector3.up * h;
            }
            else
            {
                // Smooth on-foot shoulder camera
                desiredPos = _followTarget.position - _followTarget.forward * 4.4f + Vector3.up * 2.15f + _followTarget.right * 0.45f;
            }

            // Camera collision push-in raycast
            Vector3 toCam = desiredPos - lookTarget;
            float dist = toCam.magnitude;
            if (dist > 0.2f && UnityEngine.Physics.Raycast(lookTarget, toCam / dist, out var hit, dist, ~(1 << 5)))
            {
                if (!hit.transform.IsChildOf(_followTarget))
                    desiredPos = hit.point + hit.normal * 0.35f;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVel, inVehicle ? 0.08f : 0.12f);
            if (_shake > 0.01f)
            {
                transform.position += Random.insideUnitSphere * (_shake * 0.28f);
                _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.4f);
            }
            transform.LookAt(lookTarget + _followTarget.forward * (inVehicle ? 2.2f : 0.8f));

            float targetFov = inVehicle && _activeVehicle != null
                ? Mathf.Lerp(60f, 76f, Mathf.Clamp01(_activeVehicle.SpeedKmh / 180f))
                : 58f;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 4.5f);
        }
    }
}
