using System.Collections.Generic;
using UnityEngine;

namespace Mumbai.Geometry
{
    /// <summary>
    /// Procedural 3D geometry builder supporting beveled volumes, arches, ribbed domes,
    /// lathe/revolution profiles, spline extrusions, coastal tetrapods, palm trees, and LOD-friendly
    /// combined meshes with proper normals, UVs, and tangents.
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _tris = new List<int>();

        public int VertexCount => _verts.Count;

        public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD, bool doubleSided = false)
        {
            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c); _verts.Add(d);
            _uvs.Add(uvA); _uvs.Add(uvB); _uvs.Add(uvC); _uvs.Add(uvD);
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
            _tris.Add(idx); _tris.Add(idx + 2); _tris.Add(idx + 3);
            if (doubleSided)
            {
                _tris.Add(idx); _tris.Add(idx + 2); _tris.Add(idx + 1);
                _tris.Add(idx); _tris.Add(idx + 3); _tris.Add(idx + 2);
            }
        }

        public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC)
        {
            int idx = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _uvs.Add(uvA); _uvs.Add(uvB); _uvs.Add(uvC);
            _tris.Add(idx); _tris.Add(idx + 1); _tris.Add(idx + 2);
        }

        public void AddBeveledBox(Vector3 center, Vector3 size, float bevel = 0.08f, Quaternion? rot = null, float uvScale = 0.25f)
        {
            Quaternion q = rot ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.45f);
            Vector3 i = h - Vector3.one * b;

            // Core faces (6 outer quads inset by bevel)
            AddLocalQuad(center, q, new Vector3(-i.x, -i.y, h.z), new Vector3(i.x, -i.y, h.z), new Vector3(i.x, i.y, h.z), new Vector3(-i.x, i.y, h.z), size.x * uvScale, size.y * uvScale);
            AddLocalQuad(center, q, new Vector3(i.x, -i.y, -h.z), new Vector3(-i.x, -i.y, -h.z), new Vector3(-i.x, i.y, -h.z), new Vector3(i.x, i.y, -h.z), size.x * uvScale, size.y * uvScale);
            AddLocalQuad(center, q, new Vector3(h.x, -i.y, i.z), new Vector3(h.x, -i.y, -i.z), new Vector3(h.x, i.y, -i.z), new Vector3(h.x, i.y, i.z), size.z * uvScale, size.y * uvScale);
            AddLocalQuad(center, q, new Vector3(-h.x, -i.y, -i.z), new Vector3(-h.x, -i.y, i.z), new Vector3(-h.x, i.y, i.z), new Vector3(-h.x, i.y, -i.z), size.z * uvScale, size.y * uvScale);
            AddLocalQuad(center, q, new Vector3(-i.x, h.y, i.z), new Vector3(i.x, h.y, i.z), new Vector3(i.x, h.y, -i.z), new Vector3(-i.x, h.y, -i.z), size.x * uvScale, size.z * uvScale);
            AddLocalQuad(center, q, new Vector3(-i.x, -h.y, -i.z), new Vector3(i.x, -h.y, -i.z), new Vector3(i.x, -h.y, i.z), new Vector3(-i.x, -h.y, i.z), size.x * uvScale, size.z * uvScale);

            if (b > 0.001f)
            {
                // Top bevel chamfer strip
                AddLocalQuad(center, q, new Vector3(-i.x, i.y, h.z), new Vector3(i.x, i.y, h.z), new Vector3(i.x, h.y, i.z), new Vector3(-i.x, h.y, i.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(i.x, i.y, -h.z), new Vector3(-i.x, i.y, -h.z), new Vector3(-i.x, h.y, -i.z), new Vector3(i.x, h.y, -i.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(h.x, i.y, i.z), new Vector3(h.x, i.y, -i.z), new Vector3(i.x, h.y, -i.z), new Vector3(i.x, h.y, i.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(-h.x, i.y, -i.z), new Vector3(-h.x, i.y, i.z), new Vector3(-i.x, h.y, i.z), new Vector3(-i.x, h.y, -i.z), 1f, 0.2f);
                // Bottom bevel chamfer strip
                AddLocalQuad(center, q, new Vector3(-i.x, -h.y, i.z), new Vector3(i.x, -h.y, i.z), new Vector3(i.x, -i.y, h.z), new Vector3(-i.x, -i.y, h.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(i.x, -h.y, -i.z), new Vector3(-i.x, -h.y, -i.z), new Vector3(-i.x, -i.y, -h.z), new Vector3(i.x, -i.y, -h.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(i.x, -h.y, i.z), new Vector3(i.x, -h.y, -i.z), new Vector3(h.x, -i.y, -i.z), new Vector3(h.x, -i.y, i.z), 1f, 0.2f);
                AddLocalQuad(center, q, new Vector3(-i.x, -h.y, -i.z), new Vector3(-i.x, -h.y, i.z), new Vector3(-h.x, -i.y, i.z), new Vector3(-h.x, -i.y, -i.z), 1f, 0.2f);
                // Vertical corner chamfers
                AddLocalQuad(center, q, new Vector3(i.x, -i.y, h.z), new Vector3(h.x, -i.y, i.z), new Vector3(h.x, i.y, i.z), new Vector3(i.x, i.y, h.z), 0.2f, 1f);
                AddLocalQuad(center, q, new Vector3(h.x, -i.y, -i.z), new Vector3(i.x, -i.y, -h.z), new Vector3(i.x, i.y, -h.z), new Vector3(h.x, i.y, -i.z), 0.2f, 1f);
                AddLocalQuad(center, q, new Vector3(-i.x, -i.y, -h.z), new Vector3(-h.x, -i.y, -i.z), new Vector3(-h.x, i.y, -i.z), new Vector3(-i.x, i.y, -h.z), 0.2f, 1f);
                AddLocalQuad(center, q, new Vector3(-h.x, -i.y, i.z), new Vector3(-i.x, -i.y, h.z), new Vector3(-i.x, i.y, h.z), new Vector3(-h.x, i.y, i.z), 0.2f, 1f);
            }
        }

        private void AddLocalQuad(Vector3 center, Quaternion q, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uMax, float vMax)
        {
            AddQuad(center + q * a, center + q * b, center + q * c, center + q * d,
                new Vector2(0, 0), new Vector2(uMax, 0), new Vector2(uMax, vMax), new Vector2(0, vMax));
        }

        public void AddLathe(Vector3 basePos, Vector2[] profileRY, int segments = 16, Quaternion? rot = null, float uvU = 2f, float uvV = 1f, bool capTop = false)
        {
            Quaternion q = rot ?? Quaternion.identity;
            for (int p = 0; p < profileRY.Length - 1; p++)
            {
                float r0 = profileRY[p].x, y0 = profileRY[p].y;
                float r1 = profileRY[p + 1].x, y1 = profileRY[p + 1].y;
                float v0 = (float)p / (profileRY.Length - 1) * uvV;
                float v1 = (float)(p + 1) / (profileRY.Length - 1) * uvV;

                for (int s = 0; s < segments; s++)
                {
                    float a0 = (float)s / segments * Mathf.PI * 2f;
                    float a1 = (float)(s + 1) / segments * Mathf.PI * 2f;
                    float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                    float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);
                    Vector3 vA = basePos + q * new Vector3(c0 * r0, y0, s0 * r0);
                    Vector3 vB = basePos + q * new Vector3(c1 * r0, y0, s1 * r0);
                    Vector3 vC = basePos + q * new Vector3(c1 * r1, y1, s1 * r1);
                    Vector3 vD = basePos + q * new Vector3(c0 * r1, y1, s0 * r1);
                    float u0 = (float)s / segments * uvU;
                    float u1 = (float)(s + 1) / segments * uvU;
                    AddQuad(vA, vB, vC, vD, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
                }
            }

            if (capTop && profileRY.Length > 0)
            {
                var top = profileRY[profileRY.Length - 1];
                Vector3 cPos = basePos + q * new Vector3(0, top.y, 0);
                for (int s = 0; s < segments; s++)
                {
                    float a0 = (float)s / segments * Mathf.PI * 2f;
                    float a1 = (float)(s + 1) / segments * Mathf.PI * 2f;
                    Vector3 vA = basePos + q * new Vector3(Mathf.Cos(a0) * top.x, top.y, Mathf.Sin(a0) * top.x);
                    Vector3 vB = basePos + q * new Vector3(Mathf.Cos(a1) * top.x, top.y, Mathf.Sin(a1) * top.x);
                    AddTri(cPos, vB, vA, new Vector2(0.5f, 0.5f), new Vector2(1, 0), new Vector2(0, 0));
                }
            }
        }

        public void AddCylinder(Vector3 bottom, Vector3 top, float rBottom, float rTop, int segments = 12, bool caps = true)
        {
            Vector3 dir = top - bottom;
            float len = dir.magnitude;
            if (len < 0.0001f) return;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            var profile = new[] { new Vector2(rBottom, 0), new Vector2(rTop, len) };
            AddLathe(bottom, profile, segments, q, 1f, 1f, caps);
        }

        public void AddDome(Vector3 center, float radius, float heightScale = 1.0f, int rings = 8, int segments = 16, bool onionProfile = false)
        {
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float r;
                float y;
                if (onionProfile)
                {
                    // Indo-Saracenic lotus dome curve
                    float ang = t * Mathf.PI * 0.5f;
                    float bulge = 1f + 0.16f * Mathf.Sin(t * Mathf.PI);
                    r = Mathf.Max(0.01f, Mathf.Cos(ang) * radius * bulge * (1f - Mathf.Pow(t, 4f) * 0.35f));
                    y = Mathf.Sin(ang) * radius * heightScale * 1.18f;
                }
                else
                {
                    float ang = t * Mathf.PI * 0.5f;
                    r = Mathf.Max(0.01f, Mathf.Cos(ang) * radius);
                    y = Mathf.Sin(ang) * radius * heightScale;
                }
                profile[i] = new Vector2(r, y);
            }
            AddLathe(center, profile, segments, Quaternion.identity, 2f, 1f, true);
        }

        public void AddArchBlock(Vector3 center, float totalWidth, float totalHeight, float depth, float archWidth, float archSpringY, float archHeight, int archSegs = 12, Quaternion? rot = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            float hw = totalWidth * 0.5f;
            float aw = archWidth * 0.5f;
            float hd = depth * 0.5f;
            float pierW = hw - aw;

            // Left & right piers
            AddBeveledBox(center + q * new Vector3(-aw - pierW * 0.5f, totalHeight * 0.5f, 0), new Vector3(pierW, totalHeight, depth), 0.12f, q, 0.15f);
            AddBeveledBox(center + q * new Vector3(aw + pierW * 0.5f, totalHeight * 0.5f, 0), new Vector3(pierW, totalHeight, depth), 0.12f, q, 0.15f);

            // Top spandrel lintel above arch apex
            float apexY = archSpringY + archHeight;
            float topH = Mathf.Max(0.5f, totalHeight - apexY);
            AddBeveledBox(center + q * new Vector3(0, apexY + topH * 0.5f, 0), new Vector3(archWidth + 0.1f, topH, depth), 0.1f, q, 0.15f);

            // Curved pointed Indo-Saracenic arch spandrels & soffit intrados
            for (int s = 0; s < archSegs; s++)
            {
                float t0 = (float)s / archSegs;
                float t1 = (float)(s + 1) / archSegs;
                Vector2 p0 = SamplePointedArch(t0, aw, archHeight, archSpringY);
                Vector2 p1 = SamplePointedArch(t1, aw, archHeight, archSpringY);

                // Intrados (inner curve underside)
                AddLocalQuad(center, q,
                    new Vector3(p0.x, p0.y, -hd), new Vector3(p1.x, p1.y, -hd),
                    new Vector3(p1.x, p1.y, hd), new Vector3(p0.x, p0.y, hd), 0.5f, 1f);
                // Front spandrel fill up to apexY
                AddLocalQuad(center, q,
                    new Vector3(p0.x, p0.y, hd), new Vector3(p1.x, p1.y, hd),
                    new Vector3(p1.x, apexY, hd), new Vector3(p0.x, apexY, hd), 0.2f, 0.3f);
                // Back spandrel fill
                AddLocalQuad(center, q,
                    new Vector3(p1.x, p1.y, -hd), new Vector3(p0.x, p0.y, -hd),
                    new Vector3(p0.x, apexY, -hd), new Vector3(p1.x, apexY, -hd), 0.2f, 0.3f);
            }
        }

        private static Vector2 SamplePointedArch(float t, float halfW, float h, float springY)
        {
            // Subtle ogee/Indo-Saracenic pointed arch
            float ang = t * Mathf.PI;
            float x = -Mathf.Cos(ang) * halfW;
            float archCurve = Mathf.Sin(ang);
            float point = 1f - Mathf.Abs(t - 0.5f) * 2f;
            float y = springY + (archCurve * 0.72f + Mathf.Pow(point, 1.35f) * 0.28f) * h;
            return new Vector2(x, y);
        }

        public void AddTetrapod(Vector3 center, float armLen = 1.45f, Quaternion? rot = null)
        {
            Quaternion q = rot ?? Quaternion.identity;
            Vector3[] dirs = {
                new Vector3(0, 1, 0),
                new Vector3(0.9428f, -0.3333f, 0),
                new Vector3(-0.4714f, -0.3333f, 0.8165f),
                new Vector3(-0.4714f, -0.3333f, -0.8165f)
            };
            foreach (var d in dirs)
            {
                Vector3 tip = center + q * (d * armLen);
                AddCylinder(center, tip, 0.42f, 0.24f, 6, true);
            }
        }

        public void AddPalmTrunkAndFronds(MeshBuilder frondBuilder, Vector3 basePos, float height, float bendX, float bendZ, int frondCount = 9, int segs = 7)
        {
            Vector3 prev = basePos;
            for (int i = 1; i <= segs; i++)
            {
                float t = (float)i / segs;
                float y = height * t;
                Vector3 cur = basePos + new Vector3(bendX * t * t, y, bendZ * t * t);
                float r0 = Mathf.Lerp(0.30f, 0.14f, (float)(i - 1) / segs);
                float r1 = Mathf.Lerp(0.30f, 0.14f, t);
                AddCylinder(prev, cur, r0, r1, 6, false);
                prev = cur;
            }

            Vector3 crown = prev;
            for (int f = 0; f < frondCount; f++)
            {
                float yaw = (float)f / frondCount * Mathf.PI * 2f + bendX * 0.3f;
                float pitch = (f % 2 == 0) ? 0.28f : -0.05f;
                Vector3 fwd = new Vector3(Mathf.Cos(yaw), pitch, Mathf.Sin(yaw)).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
                float frondLen = height * (0.34f + (f % 3) * 0.05f);
                Vector3 p0 = crown;
                for (int s = 1; s <= 4; s++)
                {
                    float st = (float)s / 4f;
                    Vector3 p1 = crown + fwd * (frondLen * st) + Vector3.down * (st * st * frondLen * 0.48f);
                    float w0 = Mathf.Sin(((float)(s - 1) / 4f) * Mathf.PI) * 0.55f + 0.1f;
                    float w1 = Mathf.Sin(st * Mathf.PI) * 0.55f + 0.04f;
                    frondBuilder.AddQuad(
                        p0 - right * w0, p0 + right * w0, p1 + right * w1, p1 - right * w1,
                        new Vector2(0, st - 0.25f), new Vector2(1, st - 0.25f), new Vector2(1, st), new Vector2(0, st), true);
                    p0 = p1;
                }
            }
        }

        public Mesh ToMesh(string name, bool recalculateTangents = true)
        {
            var mesh = new Mesh { name = name };
            if (_verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            if (recalculateTangents) mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
