using Mumbai.Core;
using Mumbai.World;
using UnityEngine;

namespace Mumbai.Physics
{
    /// <summary>
    /// Mobile-optimized real-time Verlet cloth simulation for character scarves/kurta hems
    /// and urban wind-responsive cloth. Supports wind turbulence, character movement drag,
    /// body capsule collision, distance constraints, and quality-tiered substep scaling.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class ClothSimulator : MonoBehaviour
    {
        public int GridWidth = 6;
        public int GridHeight = 8;
        public float ClothWidth = 0.28f;
        public float ClothLength = 0.68f;
        public float Damping = 0.96f;
        public Transform BodyCollisionCenter;
        public float CollisionRadius = 0.24f;

        private Vector3[] _pos;
        private Vector3[] _prev;
        private Mesh _mesh;
        private Vector3[] _localVerts;
        private float _restX, _restY;
        private Vector3 _lastRootPos;

        private void Start()
        {
            InitializeCloth();
        }

        private void InitializeCloth()
        {
            int count = GridWidth * GridHeight;
            _pos = new Vector3[count];
            _prev = new Vector3[count];
            _localVerts = new Vector3[count];
            _restX = ClothWidth / Mathf.Max(1, GridWidth - 1);
            _restY = ClothLength / Mathf.Max(1, GridHeight - 1);

            Vector2[] uvs = new Vector2[count];
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    int idx = y * GridWidth + x;
                    Vector3 local = new Vector3((x / (float)(GridWidth - 1) - 0.5f) * ClothWidth, -y * _restY, 0f);
                    Vector3 world = transform.TransformPoint(local);
                    _pos[idx] = world;
                    _prev[idx] = world;
                    _localVerts[idx] = local;
                    uvs[idx] = new Vector2((float)x / (GridWidth - 1), 1f - (float)y / (GridHeight - 1));
                }
            }

            int[] tris = new int[(GridWidth - 1) * (GridHeight - 1) * 6];
            int ti = 0;
            for (int y = 0; y < GridHeight - 1; y++)
            {
                for (int x = 0; x < GridWidth - 1; x++)
                {
                    int a = y * GridWidth + x;
                    int b = a + 1;
                    int c = a + GridWidth;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                }
            }

            _mesh = new Mesh { name = "SimulatedClothMesh" };
            _mesh.MarkDynamic();
            _mesh.vertices = _localVerts;
            _mesh.uv = uvs;
            _mesh.triangles = tris;
            _mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            _lastRootPos = transform.position;
        }

        private void LateUpdate()
        {
            if (_pos == null) return;
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > 48f * 48f)
                return; // Skip distant cloth sim for mobile perf

            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0.0001f) return;

            int substeps = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile.clothSubsteps
                : 2;

            Vector3 wind = WeatherSystem.Instance != null ? WeatherSystem.Instance.WindVector : new Vector3(2.2f, 0f, 1.0f);
            Vector3 rootVel = (transform.position - _lastRootPos) / dt;
            _lastRootPos = transform.position;

            Vector3 grav = new Vector3(0f, -9.81f, 0f);
            float t = Time.time;

            // Verlet integration
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    int idx = y * GridWidth + x;
                    if (y == 0)
                    {
                        Vector3 pinLocal = new Vector3((x / (float)(GridWidth - 1) - 0.5f) * ClothWidth, 0f, 0f);
                        _pos[idx] = transform.TransformPoint(pinLocal);
                        _prev[idx] = _pos[idx];
                        continue;
                    }
                    Vector3 cur = _pos[idx];
                    Vector3 vel = (cur - _prev[idx]) * Damping;
                    float gust = 0.6f + 0.4f * Mathf.Sin(t * 4.5f + x * 0.9f + y * 0.6f);
                    Vector3 accel = grav + (wind * gust - rootVel * 0.35f) * 1.4f;
                    _prev[idx] = cur;
                    _pos[idx] = cur + vel + accel * (dt * dt);
                }
            }

            // Distance & collision constraint relaxation
            Vector3 colCenter = BodyCollisionCenter != null ? BodyCollisionCenter.position : transform.position + transform.forward * 0.22f - Vector3.up * 0.3f;
            for (int iter = 0; iter < substeps; iter++)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    for (int x = 0; x < GridWidth; x++)
                    {
                        int idx = y * GridWidth + x;
                        if (x + 1 < GridWidth) Satisfy(idx, idx + 1, _restX, y == 0);
                        if (y + 1 < GridHeight) Satisfy(idx, idx + GridWidth, _restY, y == 0);

                        if (y > 0)
                        {
                            Vector3 delta = _pos[idx] - colCenter;
                            float dist = delta.magnitude;
                            if (dist < CollisionRadius && dist > 0.0001f)
                                _pos[idx] = colCenter + (delta / dist) * CollisionRadius;
                        }
                    }
                }
            }

            // Write back into local mesh space
            for (int i = 0; i < _pos.Length; i++)
                _localVerts[i] = transform.InverseTransformPoint(_pos[i]);
            _mesh.vertices = _localVerts;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        private void Satisfy(int a, int b, float rest, bool pinA)
        {
            Vector3 delta = _pos[b] - _pos[a];
            float dist = delta.magnitude;
            if (dist < 0.0001f) return;
            float diff = (dist - rest) / dist;
            if (pinA)
            {
                _pos[b] -= delta * diff;
            }
            else
            {
                _pos[a] += delta * (diff * 0.5f);
                _pos[b] -= delta * (diff * 0.5f);
            }
        }
    }
}
