using System.Collections.Generic;
using Mumbai.Core;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.AI
{
    public class TrafficVehicleAI : MonoBehaviour
    {
        public VehicleType Kind { get; private set; }
        public List<Vector3> Route { get; private set; }
        public int WaypointIndex { get; private set; }
        public float LaneOffset { get; private set; } = -3.8f; // Left-hand Indian traffic!
        public float CruiseSpeed { get; private set; } = 12f;

        private float _curSpeed;
        private bool _reverseDir;
        private Transform[] _wheels;

        public void Configure(VehicleType kind, List<Vector3> route, int startIdx, bool reverseDir, Transform[] wheels)
        {
            Kind = kind;
            Route = route;
            WaypointIndex = Mathf.Clamp(startIdx, 0, Mathf.Max(0, route.Count - 1));
            _reverseDir = reverseDir;
            LaneOffset = reverseDir ? 3.8f : -3.8f;
            _wheels = wheels;
            CruiseSpeed = kind == VehicleType.BestBus ? 9.5f : (kind == VehicleType.AutoRickshaw ? 10.5f : Random.Range(12f, 17f));
            _curSpeed = CruiseSpeed;
        }

        private void Update()
        {
            if (Route == null || Route.Count < 2) return;

            // Check obstacle or traffic light ahead via lightweight forward raycast
            float targetSpeed = CruiseSpeed;
            Vector3 origin = transform.position + Vector3.up * 0.9f + transform.forward * 2.1f;
            if (UnityEngine.Physics.Raycast(origin, transform.forward, out var hit, 10.5f))
            {
                if (hit.transform != transform && (hit.transform.CompareTag(GameConstants.TagVehicle)
                    || hit.transform.CompareTag(GameConstants.TagTraffic) || hit.transform.CompareTag(GameConstants.TagPlayer)))
                    targetSpeed = hit.distance < 4.5f ? 0f : CruiseSpeed * 0.35f;
            }

            // Respect nearby red traffic signals
            var lights = TrafficManager.Instance != null ? TrafficManager.Instance.Lights : null;
            if (lights != null)
            {
                for (int i = 0; i < lights.Count; i++)
                {
                    var tl = lights[i];
                    if (tl == null || tl.CurrentState != TrafficSignalState.Red) continue;
                    Vector3 toLight = tl.transform.position - transform.position;
                    float dist = toLight.magnitude;
                    if (dist < 14f && dist > 3.5f && Vector3.Dot(transform.forward, toLight.normalized) > 0.65f)
                        targetSpeed = 0f;
                }
            }

            _curSpeed = Mathf.MoveTowards(_curSpeed, targetSpeed, Time.deltaTime * 8f);

            int nextIdx = _reverseDir ? WaypointIndex - 1 : WaypointIndex + 1;
            if (nextIdx < 0 || nextIdx >= Route.Count)
            {
                _reverseDir = !_reverseDir;
                LaneOffset = _reverseDir ? 3.8f : -3.8f;
                nextIdx = Mathf.Clamp(_reverseDir ? WaypointIndex - 1 : WaypointIndex + 1, 0, Route.Count - 1);
            }

            Vector3 segDir = (Route[nextIdx] - Route[WaypointIndex]).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, segDir).normalized;
            Vector3 goal = Route[nextIdx] + right * LaneOffset;

            Vector3 toGoal = goal - transform.position;
            toGoal.y = 0f;
            if (toGoal.magnitude < 4.2f)
            {
                WaypointIndex = nextIdx;
                return;
            }

            Quaternion look = Quaternion.LookRotation(toGoal.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 5f);
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(goal.x, Route[nextIdx].y, goal.z), _curSpeed * Time.deltaTime);

            if (_wheels != null)
                foreach (var w in _wheels) if (w != null) w.Rotate(Vector3.right, _curSpeed * 55f * Time.deltaTime, Space.Self);
        }
    }
}
