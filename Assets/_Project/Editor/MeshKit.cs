using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Składa wiele brył w jedną siatkę: pudełka z fazowanymi krawędziami, bryły obrotowe, rury i pierścienie.
    /// Wymiary w metrach, UV w metrach (podzielone przez <see cref="MetersPerTile"/>), więc tekstury mają realną skalę.
    /// Jedna siatka = jeden obiekt i jeden draw call, nawet gdy model ma dziesiątki detali.
    /// </summary>
    internal sealed class MeshKit
    {
        public float MetersPerTile = 0.6f;

        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        public MeshKit(float metersPerTile = 0.6f) { MetersPerTile = metersPerTile; }

        private int Vert(Vector3 p, Vector3 n, Vector2 uv)
        {
            _v.Add(p);
            _n.Add(n);
            _uv.Add(uv / MetersPerTile);
            return _v.Count - 1;
        }

        /// <summary>Trójkąt zwrócony zgodnie z normalnymi wierzchołków; zdegenerowane są pomijane.</summary>
        private void Tri(int a, int b, int c)
        {
            Vector3 cross = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
            if (cross.sqrMagnitude < 1e-16f) return;
            _t.Add(a);
            if (Vector3.Dot(cross, _n[a] + _n[b] + _n[c]) >= 0f) { _t.Add(b); _t.Add(c); }
            else { _t.Add(c); _t.Add(b); }
        }

        private void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        // ───────────── Bryły ─────────────

        /// <summary>
        /// Pudełko ze ściętymi krawędziami. Normalne zostają prostopadłe do ścian, więc faza cieniuje się gładko
        /// i łapie odblask – ta sama liczba wierzchołków co zwykły sześcian (24).
        /// </summary>
        public MeshKit Box(Vector3 center, Vector3 size, Quaternion? rotation = null, float bevel = 0.004f)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            Vector3 h = size / 2f;
            float b = Mathf.Min(bevel, 0.45f * Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            int start = _v.Count;
            for (int corner = 0; corner < 8; corner++)
            {
                var s = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                for (int axis = 0; axis < 3; axis++)
                {
                    Vector3 p = Vector3.zero, n = Vector3.zero;
                    for (int i = 0; i < 3; i++) p[i] = s[i] * (h[i] - (i == axis ? 0f : b));
                    n[axis] = s[axis];
                    Vector2 uv = axis == 0 ? new Vector2(p.z + center.z, p.y + center.y)
                        : axis == 1 ? new Vector2(p.x + center.x, p.z + center.z)
                        : new Vector2(p.x + center.x, p.y + center.y);
                    Vert(center + q * p, q * n, uv);
                }
            }

            int V(int corner, int axis) => start + corner * 3 + axis;
            for (int axis = 0; axis < 3; axis++)
            {
                int u = 1 << ((axis + 1) % 3), w = 1 << ((axis + 2) % 3), a = 1 << axis;
                foreach (int side in new[] { 0, a })
                    Quad(V(side, axis), V(side | u, axis), V(side | u | w, axis), V(side | w, axis));

                // Krawędzie równoległe do osi „axis”: łączą ściany dwóch pozostałych osi
                int ax1 = (axis + 1) % 3, ax2 = (axis + 2) % 3;
                foreach (int c in new[] { 0, u, w, u | w })
                    Quad(V(c, ax1), V(c | a, ax1), V(c | a, ax2), V(c, ax2));
            }
            for (int c = 0; c < 8; c++) Tri(V(c, 0), V(c, 1), V(c, 2));
            return this;
        }

        /// <summary>
        /// Bryła obrotowa wokół osi Y. Profil: (promień, wysokość) od dołu do góry po zewnętrznej stronie.
        /// Załamania ostrzejsze niż <paramref name="smoothAngle"/> zostają ostre.
        /// </summary>
        public MeshKit Lathe(Vector3 origin, Vector2[] profile, Quaternion? rotation = null, int segments = 24, float smoothAngle = 50f)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            int count = profile.Length - 1;
            var normals = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                Vector2 d = (profile[i + 1] - profile[i]).normalized;
                normals[i] = new Vector2(d.y, -d.x);
            }

            float length = 0f, maxR = 0.001f;
            foreach (var p in profile) maxR = Mathf.Max(maxR, p.x);
            for (int i = 0; i < count; i++)
            {
                Vector2 n0 = normals[i], n1 = normals[i];
                if (i > 0 && Vector2.Angle(normals[i - 1], normals[i]) < smoothAngle) n0 = (normals[i - 1] + normals[i]).normalized;
                if (i < count - 1 && Vector2.Angle(normals[i + 1], normals[i]) < smoothAngle) n1 = (normals[i + 1] + normals[i]).normalized;
                float next = length + Vector2.Distance(profile[i], profile[i + 1]);

                int start = _v.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    float u = a * maxR;
                    Vert(origin + q * new Vector3(cos * profile[i].x, profile[i].y, sin * profile[i].x),
                        q * new Vector3(cos * n0.x, n0.y, sin * n0.x), new Vector2(u, length));
                    Vert(origin + q * new Vector3(cos * profile[i + 1].x, profile[i + 1].y, sin * profile[i + 1].x),
                        q * new Vector3(cos * n1.x, n1.y, sin * n1.x), new Vector2(u, next));
                }
                for (int s = 0; s < segments; s++)
                {
                    int k = start + s * 2;
                    Quad(k, k + 1, k + 3, k + 2);
                }
                length = next;
            }
            return this;
        }

        /// <summary>Walec ze ściętymi rantami, środek w <paramref name="center"/>, oś Y (przed obrotem).</summary>
        public MeshKit Cylinder(Vector3 center, float diameter, float height, Quaternion? rotation = null, int segments = 20, float bevel = 0.003f)
        {
            float r = diameter / 2f, h = height / 2f, b = Mathf.Min(bevel, 0.4f * Mathf.Min(r, h));
            return Lathe(center, new[]
            {
                new Vector2(0, -h), new Vector2(r - b, -h), new Vector2(r, -h + b),
                new Vector2(r, h - b), new Vector2(r - b, h), new Vector2(0, h),
            }, rotation, segments);
        }

        /// <summary>Rura / kabel wzdłuż łamanej (gładkość zapewnia gęstość punktów – patrz <see cref="Curve"/>).</summary>
        public MeshKit Tube(IReadOnlyList<Vector3> points, float radius, int segments = 8)
        {
            Vector3 side = Vector3.zero;
            float length = 0f;
            int start = _v.Count;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 dir = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)]).normalized;
                side = i == 0
                    ? Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                    : Vector3.ProjectOnPlane(side, dir).normalized;
                Vector3 up = Vector3.Cross(dir, side);
                if (i > 0) length += Vector3.Distance(points[i], points[i - 1]);
                for (int s = 0; s <= segments; s++)
                {
                    float a = s * Mathf.PI * 2f / segments;
                    Vector3 n = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    Vert(points[i] + n * radius, n, new Vector2(a * radius, length));
                }
            }
            int ring = segments + 1;
            for (int i = 0; i < points.Count - 1; i++)
                for (int s = 0; s < segments; s++)
                {
                    int k = start + i * ring + s;
                    Quad(k, k + 1, k + ring + 1, k + ring);
                }
            return this;
        }

        /// <summary>Pierścień w płaszczyźnie XZ (przed obrotem).</summary>
        public MeshKit Torus(Vector3 center, float radius, float thickness, Quaternion? rotation = null, int segments = 24)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                points[i] = center + q * new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
            }
            return Tube(points, thickness / 2f);
        }

        /// <summary>Krzywa Catmulla–Roma przez podane punkty.</summary>
        public static List<Vector3> Curve(int steps, params Vector3[] p)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    result.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            result.Add(p[p.Length - 1]);
            return result;
        }

        /// <summary>Kabel zwisający między dwoma punktami.</summary>
        public static List<Vector3> Hang(Vector3 from, Vector3 to, float sag, int steps = 12)
        {
            var result = new List<Vector3>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                result.Add(Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t)));
            }
            return result;
        }

        // ───────────── Wynik ─────────────

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_v);
            mesh.SetNormals(_n);
            mesh.SetUVs(0, _uv);
            mesh.SetTriangles(_t, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>Obiekt z siatką, bez collidera.</summary>
        public GameObject Emit(string name, Transform parent, Material material, bool castShadows = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = ToMesh(name + "_Mesh");
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Siatka w wymiarach rzeczywistych przeliczona do obiektu o skali <paramref name="scale"/>
        /// (prymitywy Unity są skalowane, a faza ma mieć stałą szerokość w metrach). UV rozpięte 0–1.
        /// </summary>
        public Mesh ToScaledMesh(string name, Vector3 scale)
        {
            for (int i = 0; i < _v.Count; i++)
            {
                Vector3 p = _v[i], n = _n[i];
                _v[i] = new Vector3(p.x / scale.x, p.y / scale.y, p.z / scale.z);
                _n[i] = Vector3.Scale(n, scale).normalized;
                Vector3 u = _v[i];
                _uv[i] = Mathf.Abs(n.x) > 0.7f ? new Vector2(u.z, u.y) : Mathf.Abs(n.y) > 0.7f ? new Vector2(u.x, u.z) : new Vector2(u.x, u.y);
                _uv[i] += Vector2.one * 0.5f;
            }
            return ToMesh(name);
        }
    }
}
