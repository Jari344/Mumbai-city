using Mumbai.Core;
using Mumbai.Geometry;
using UnityEngine;

namespace Mumbai.AI
{
    public enum TrafficSignalState { Green, Amber, Red }

    public class TrafficLightController : MonoBehaviour
    {
        public TrafficSignalState CurrentState { get; private set; } = TrafficSignalState.Green;
        public float PhaseOffset;

        private Renderer _redR, _amberR, _greenR;
        private float _timer;

        public void BuildVisuals(Vector3 position, float yaw, float phaseOffset)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            PhaseOffset = phaseOffset;
            _timer = phaseOffset;

            var poleMB = new MeshBuilder();
            poleMB.AddCylinder(Vector3.zero, Vector3.up * 5.6f, 0.12f, 0.09f, 6);
            poleMB.AddCylinder(new Vector3(0, 5.2f, 0), new Vector3(3.4f, 5.2f, 0), 0.09f, 0.07f, 6);
            poleMB.AddBeveledBox(new Vector3(2.8f, 4.9f, 0), new Vector3(0.45f, 1.35f, 0.42f), 0.04f);

            var pgo = new GameObject("SignalPole");
            pgo.transform.SetParent(transform, false);
            pgo.AddComponent<MeshFilter>().sharedMesh = poleMB.ToMesh("SignalPole");
            pgo.AddComponent<MeshRenderer>().sharedMaterial = MumbaiMaterialLibrary.GetLit("Mat_DarkSteel", new Color(0.14f, 0.16f, 0.19f), 0.72f, 0.55f);

            _redR = MakeLamp("Red", new Vector3(2.8f, 5.32f, -0.22f));
            _amberR = MakeLamp("Amber", new Vector3(2.8f, 4.90f, -0.22f));
            _greenR = MakeLamp("Green", new Vector3(2.8f, 4.48f, -0.22f));
            ApplyLampColors();
        }

        private Renderer MakeLamp(string label, Vector3 pos)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var mb = new MeshBuilder();
            mb.AddCylinder(Vector3.zero, Vector3.back * 0.05f, 0.14f, 0.14f, 8);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(label);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = MumbaiMaterialLibrary.CreateEmissiveUnlit($"Mat_Sig_{label}_{GetInstanceID()}", Color.black, 1f);
            return r;
        }

        private void Update()
        {
            _timer = (_timer + Time.deltaTime) % 24f;
            TrafficSignalState next = _timer < 11f ? TrafficSignalState.Green
                                    : (_timer < 14f ? TrafficSignalState.Amber : TrafficSignalState.Red);
            if (next != CurrentState)
            {
                CurrentState = next;
                ApplyLampColors();
            }
        }

        private void ApplyLampColors()
        {
            if (_redR != null) _redR.material.SetColor("_BaseColor", CurrentState == TrafficSignalState.Red ? Color.red * 3.5f : new Color(0.18f, 0.04f, 0.04f));
            if (_amberR != null) _amberR.material.SetColor("_BaseColor", CurrentState == TrafficSignalState.Amber ? new Color(1f, 0.65f, 0.05f) * 3.5f : new Color(0.18f, 0.12f, 0.02f));
            if (_greenR != null) _greenR.material.SetColor("_BaseColor", CurrentState == TrafficSignalState.Green ? new Color(0.1f, 1f, 0.35f) * 3.2f : new Color(0.03f, 0.16f, 0.06f));
        }
    }
}
