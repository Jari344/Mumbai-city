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
    /// Mumbai Western-Line inspired EMU Local Train running on the elevated viaduct.
    /// Runs autonomously as ambient living world transport AND can be boarded/driven by the player!
    /// </summary>
    public class LocalTrainController : MonoBehaviour
    {
        public bool IsPlayerDriven { get; private set; }
        public float SpeedMps { get; private set; } = 16f;
        public float TouchThrottle { get; set; }
        public float TouchBrake { get; set; }

        private List<Vector3> _trackPts;
        private float _distAlongTrack;
        private float _totalLength;
        private bool _forward = true;
        private float _stopTimer;
        private Transform[] _coaches;
        private float _lastHorn;

        public Vector3 CabWorldPos => _coaches != null && _coaches.Length > 0
            ? _coaches[0].position + _coaches[0].forward * 8f + Vector3.up * 2.2f
            : transform.position;

        public static LocalTrainController SpawnLocalTrain()
        {
            var go = new GameObject("MumbaiLocalTrain_EMU");
            go.tag = GameConstants.TagLocalTrain;
            var ctrl = go.AddComponent<LocalTrainController>();
            ctrl.Build();
            return ctrl;
        }

        private void Build()
        {
            _trackPts = WorldLayout.SampleCatmullRom(WorldLayout.GetRailwayPath(), 20);
            _totalLength = 0f;
            for (int i = 1; i < _trackPts.Count; i++)
                _totalLength += Vector3.Distance(_trackPts[i - 1], _trackPts[i]);

            _coaches = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var c = VehicleMeshBuilder.BuildLocalTrainCoach($"EMU_Coach_{i}", i);
                c.transform.SetParent(transform, false);
                _coaches[i] = c.transform;
            }
            _distAlongTrack = _totalLength * 0.28f;
            PlaceCoaches();
        }

        public void SetPlayerDriven(bool driven)
        {
            IsPlayerDriven = driven;
            TouchThrottle = 0f;
            TouchBrake = 0f;
        }

        public void Honk()
        {
            if (Time.time - _lastHorn < 0.6f || AudioManager.Instance == null) return;
            _lastHorn = Time.time;
            AudioManager.Instance.Play3DOneShot(AudioManager.Instance.HornDualClip, CabWorldPos, 0.9f, 0.62f, 140f);
        }

        private void Update()
        {
            if (_trackPts == null || _trackPts.Count < 2) return;

            if (IsPlayerDriven)
            {
                float thr = TouchThrottle;
                float brk = TouchBrake;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) thr = 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) brk = 1f;
                    if (kb.hKey.wasPressedThisFrame) Honk();
                }
                if (thr > 0.05f) SpeedMps = Mathf.MoveTowards(SpeedMps, 32f * thr, Time.deltaTime * 6.5f);
                else if (brk > 0.05f) SpeedMps = Mathf.MoveTowards(SpeedMps, 0f, Time.deltaTime * 11f);
                else SpeedMps = Mathf.MoveTowards(SpeedMps, 0f, Time.deltaTime * 1.4f);
            }
            else
            {
                if (_stopTimer > 0f)
                {
                    _stopTimer -= Time.deltaTime;
                    SpeedMps = Mathf.MoveTowards(SpeedMps, 0f, Time.deltaTime * 6f);
                }
                else
                {
                    SpeedMps = Mathf.MoveTowards(SpeedMps, 19f, Time.deltaTime * 4f);
                }
            }

            _distAlongTrack += (_forward ? 1f : -1f) * SpeedMps * Time.deltaTime;
            if (_distAlongTrack >= _totalLength - 40f) { _forward = false; _stopTimer = 2.5f; }
            if (_distAlongTrack <= 40f) { _forward = true; _stopTimer = 2.5f; }

            PlaceCoaches();
        }

        private void PlaceCoaches()
        {
            if (_coaches == null) return;
            for (int i = 0; i < _coaches.Length; i++)
            {
                float d = Mathf.Clamp(_distAlongTrack - (_forward ? 1f : -1f) * (i * 19.2f), 2f, _totalLength - 2f);
                Vector3 pos = SampleAtDistance(d, out Vector3 tangent);
                _coaches[i].SetPositionAndRotation(pos, Quaternion.LookRotation(_forward ? tangent : -tangent));
            }
        }

        private Vector3 SampleAtDistance(float dist, out Vector3 tangent)
        {
            float accum = 0f;
            for (int i = 1; i < _trackPts.Count; i++)
            {
                float seg = Vector3.Distance(_trackPts[i - 1], _trackPts[i]);
                if (accum + seg >= dist)
                {
                    float t = seg > 0.001f ? (dist - accum) / seg : 0f;
                    tangent = (_trackPts[i] - _trackPts[i - 1]).normalized;
                    return Vector3.Lerp(_trackPts[i - 1], _trackPts[i], t);
                }
                accum += seg;
            }
            tangent = Vector3.forward;
            return _trackPts[_trackPts.Count - 1];
        }
    }
}
