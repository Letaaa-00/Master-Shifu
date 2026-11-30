using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MasterShifu.KungFuDojo
{
    /// <summary>
    /// Collects low-poly geometry for one mesh. Each shape names the material it uses, and every
    /// material becomes one submesh. Faces are wound automatically from an "outward" hint, so the
    /// shape code never has to think about triangle order.
    /// </summary>
    public class DojoMeshBuilder
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<string> materialOrder = new List<string>();
        readonly Dictionary<string, List<int>> triangles = new Dictionary<string, List<int>>();
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        Matrix4x4 matrix = Matrix4x4.identity;

        public int VertexCount => verts.Count;

        // ---------- transform stack ----------

        sealed class Scope : IDisposable
        {
            readonly DojoMeshBuilder owner;
            public Scope(DojoMeshBuilder owner) { this.owner = owner; }
            public void Dispose() { owner.matrix = owner.stack.Pop(); }
        }

        /// <summary>Everything added inside the using-block is placed with this local transform.</summary>
        public IDisposable Push(Matrix4x4 local)
        {
            stack.Push(matrix);
            matrix = matrix * local;
            return new Scope(this);
        }

        public IDisposable At(Vector3 position, float yawDegrees = 0, float scale = 1) =>
            Push(Matrix4x4.TRS(position, Quaternion.Euler(0, yawDegrees, 0), Vector3.one * scale));

        public IDisposable At(Vector3 position, Quaternion rotation) =>
            Push(Matrix4x4.TRS(position, rotation, Vector3.one));

        // ---------- low level ----------

        List<int> Tris(string material)
        {
            if (!triangles.TryGetValue(material, out var list))
            {
                list = new List<int>();
                triangles[material] = list;
                materialOrder.Add(material);
            }
            return list;
        }

        int Vert(Vector3 p, Vector3 n, Vector2 uv)
        {
            verts.Add(matrix.MultiplyPoint3x4(p));
            normals.Add(matrix.MultiplyVector(n).normalized);
            uvs.Add(uv);
            return verts.Count - 1;
        }

        static Vector3 FaceNormal(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
            return n.sqrMagnitude < 1e-12f ? Vector3.up : n.normalized;
        }

        /// <summary>A flat-shaded quad a-b-c-d (in order around the edge) that faces the hint.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string material, Vector3 outwardHint,
            Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 n = FaceNormal(a, b, c, d);
            bool flip = Vector3.Dot(n, outwardHint) < 0;
            if (flip) n = -n;
            int i0 = Vert(a, n, ua), i1 = Vert(b, n, ub), i2 = Vert(c, n, uc), i3 = Vert(d, n, ud);
            var t = Tris(material);
            if (flip) { t.Add(i0); t.Add(i2); t.Add(i1); t.Add(i0); t.Add(i3); t.Add(i2); }
            else { t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i0); t.Add(i2); t.Add(i3); }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string material, Vector3 outwardHint) =>
            Quad(a, b, c, d, material, outwardHint, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));

        /// <summary>A quad visible from both sides (cloth, cloud cards).</summary>
        public void QuadBoth(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string material)
        {
            Vector3 n = FaceNormal(a, b, c, d);
            Quad(a, b, c, d, material, n);
            Quad(a, b, c, d, material, -n);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, string material, Vector3 outwardHint)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            bool flip = Vector3.Dot(n, outwardHint) < 0;
            if (flip) n = -n;
            int i0 = Vert(a, n, new Vector2(a.x, a.z)), i1 = Vert(b, n, new Vector2(b.x, b.z)), i2 = Vert(c, n, new Vector2(c.x, c.z));
            var t = Tris(material);
            if (flip) { t.Add(i0); t.Add(i2); t.Add(i1); }
            else { t.Add(i0); t.Add(i1); t.Add(i2); }
        }

        // Indexed quad for smooth-shaded shapes: the vertices already carry their normals.
        void QuadIndexed(int i0, int i1, int i2, int i3, string material, Vector3 worldHint)
        {
            Vector3 n = FaceNormal(verts[i0], verts[i1], verts[i2], verts[i3]);
            var t = Tris(material);
            if (Vector3.Dot(n, worldHint) < 0) { t.Add(i0); t.Add(i2); t.Add(i1); t.Add(i0); t.Add(i3); t.Add(i2); }
            else { t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i0); t.Add(i2); t.Add(i3); }
        }

        // ---------- shapes ----------

        /// <summary>An axis-aligned box given its centre and full size.</summary>
        public void Box(Vector3 center, Vector3 size, string material)
        {
            Vector3 h = size * .5f;
            Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), material, Vector3.up);
            Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), material, Vector3.down);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), material, Vector3.back);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), P(1, -1, 1), material, Vector3.forward);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1), material, Vector3.left);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), material, Vector3.right);
        }

        /// <summary>A box whose bottom face sits on baseCenter.</summary>
        public void BoxOn(Vector3 baseCenter, Vector3 size, string material) =>
            Box(baseCenter + Vector3.up * size.y * .5f, size, material);

        /// <summary>An upright cylinder or cone frustum standing on baseCenter, smooth-shaded.</summary>
        public void Cyl(Vector3 baseCenter, float r0, float r1, float height, int sides, string material, bool caps = true)
        {
            int start = verts.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 n = (dir * height + Vector3.up * (r0 - r1)).normalized;
                Vert(baseCenter + dir * r0, n, new Vector2(i / (float)sides, 0));
                Vert(baseCenter + dir * r1 + Vector3.up * height, n, new Vector2(i / (float)sides, 1));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = start + i * 2;
                Vector3 hint = verts[a] + verts[a + 2] - 2 * matrix.MultiplyPoint3x4(baseCenter);
                hint -= Vector3.Project(hint, matrix.MultiplyVector(Vector3.up));
                QuadIndexed(a, a + 1, a + 3, a + 2, material, hint);
            }
            if (!caps) return;
            if (r1 > 1e-4f) Disc(baseCenter + Vector3.up * height, r1, sides, material, true);
            if (r0 > 1e-4f) Disc(baseCenter, r0, sides, material, false);
        }

        /// <summary>A cylinder between two arbitrary points (limbs, ropes, poles).</summary>
        public void CylBetween(Vector3 a, Vector3 b, float r0, float r1, int sides, string material, bool caps = true)
        {
            Vector3 axis = b - a;
            if (axis.sqrMagnitude < 1e-8f) return;
            using (At(a, Quaternion.FromToRotation(Vector3.up, axis.normalized)))
                Cyl(Vector3.zero, r0, r1, axis.magnitude, sides, material, caps);
        }

        /// <summary>A run of cylinders through the points, e.g. a ridge beam or a bent trunk.</summary>
        public void Tube(IList<Vector3> points, float r0, float r1, int sides, string material)
        {
            for (int i = 0; i < points.Count - 1; i++)
            {
                float a = i / (float)(points.Count - 1), b = (i + 1) / (float)(points.Count - 1);
                CylBetween(points[i], points[i + 1], Mathf.Lerp(r0, r1, a), Mathf.Lerp(r0, r1, b), sides, material);
            }
        }

        /// <summary>A flat horizontal disc. uvScale maps world metres to texture repeats.</summary>
        public void Disc(Vector3 center, float radius, int sides, string material, bool faceUp = true, float uvScale = 1)
        {
            Vector3 n = faceUp ? Vector3.up : Vector3.down;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2, a1 = (i + 1) / (float)sides * Mathf.PI * 2;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius;
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                int i0 = Vert(center, n, new Vector2(center.x, center.z) * uvScale);
                int i1 = Vert(p0, n, new Vector2(p0.x, p0.z) * uvScale);
                int i2 = Vert(p1, n, new Vector2(p1.x, p1.z) * uvScale);
                var t = Tris(material);
                Vector3 g = Vector3.Cross(verts[i1] - verts[i0], verts[i2] - verts[i0]);
                if (Vector3.Dot(g, matrix.MultiplyVector(n)) < 0) { t.Add(i0); t.Add(i2); t.Add(i1); }
                else { t.Add(i0); t.Add(i1); t.Add(i2); }
            }
        }

        /// <summary>A flat horizontal ring or arc between two radii. Angles are in degrees.</summary>
        public void Ring(Vector3 center, float inner, float outer, int sides, string material,
            float startDegrees = 0, float endDegrees = 360, float uvScale = 1)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = Mathf.Lerp(startDegrees, endDegrees, i / (float)sides) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(startDegrees, endDegrees, (i + 1) / (float)sides) * Mathf.Deg2Rad;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 a = center + d0 * inner, b = center + d0 * outer, c = center + d1 * outer, d = center + d1 * inner;
                Quad(a, b, c, d, material, Vector3.up,
                    new Vector2(a.x, a.z) * uvScale, new Vector2(b.x, b.z) * uvScale,
                    new Vector2(c.x, c.z) * uvScale, new Vector2(d.x, d.z) * uvScale);
            }
        }

        /// <summary>A smooth ellipsoid (lantern bodies, tree canopies, cloud puffs).</summary>
        public void Ellipsoid(Vector3 center, Vector3 radii, int segments, int rings, string material)
        {
            int start = verts.Count;
            for (int r = 0; r <= rings; r++)
            {
                float phi = r / (float)rings * Mathf.PI;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = s / (float)segments * Mathf.PI * 2;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    var n = new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
                    Vert(center + Vector3.Scale(unit, radii), n, new Vector2(s / (float)segments, r / (float)rings));
                }
            }
            Vector3 worldCenter = matrix.MultiplyPoint3x4(center);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int a = start + r * (segments + 1) + s, b = a + segments + 1;
                    Vector3 hint = (verts[a] + verts[a + 1] + verts[b] + verts[b + 1]) * .25f - worldCenter;
                    QuadIndexed(a, a + 1, b + 1, b, material, hint);
                }
        }

        /// <summary>
        /// Spins a profile of (radius, height) points around the vertical axis through baseCenter.
        /// List the profile from the bottom up along the outside of the shape. Flat-shaded.
        /// </summary>
        public void Lathe(Vector3 baseCenter, IList<Vector2> profile, int sides, string material)
        {
            for (int k = 0; k < profile.Count - 1; k++)
            {
                Vector2 p0 = profile[k], p1 = profile[k + 1];
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i / (float)sides * Mathf.PI * 2, a1 = (i + 1) / (float)sides * Mathf.PI * 2;
                    var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                    Vector3 a = baseCenter + d0 * p0.x + Vector3.up * p0.y, b = baseCenter + d0 * p1.x + Vector3.up * p1.y;
                    Vector3 c = baseCenter + d1 * p1.x + Vector3.up * p1.y, d = baseCenter + d1 * p0.x + Vector3.up * p0.y;
                    // Outward normal of a lathed surface: rise along the radius, minus run along up.
                    Vector3 hint = (d0 + d1).normalized * (p1.y - p0.y) - Vector3.up * (p1.x - p0.x);
                    if (p0.x < 1e-5f) Tri(a, b, c, material, hint);
                    else if (p1.x < 1e-5f) Tri(a, b, d, material, hint);
                    else Quad(a, b, c, d, material, hint);
                }
            }
        }

        /// <summary>A flat circle standing in the local XY plane, visible from both sides.</summary>
        public void Fan(Vector3 center, float radius, int sides, string material, float clipBelowY = float.NegativeInfinity)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i / (float)sides * Mathf.PI * 2, a1 = (i + 1) / (float)sides * Mathf.PI * 2;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0) * radius;
                Vector3 p1 = center + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0) * radius;
                Vector3 c = center;
                p0.y = Mathf.Max(p0.y, clipBelowY); p1.y = Mathf.Max(p1.y, clipBelowY); c.y = Mathf.Max(c.y, clipBelowY);
                Tri(c, p0, p1, material, Vector3.back);
                Tri(c, p0, p1, material, Vector3.forward);
            }
        }

        /// <summary>A curved band in the local XY plane whose radius changes along its length (spirals, arcs).</summary>
        public void ArcStrip(Vector3 center, float startRadius, float endRadius, float startDegrees, float endDegrees,
            float width, int segments, string material)
        {
            for (int i = 0; i < segments; i++)
            {
                float t0 = i / (float)segments, t1 = (i + 1) / (float)segments;
                float a0 = Mathf.Lerp(startDegrees, endDegrees, t0) * Mathf.Deg2Rad, a1 = Mathf.Lerp(startDegrees, endDegrees, t1) * Mathf.Deg2Rad;
                float r0 = Mathf.Lerp(startRadius, endRadius, t0), r1 = Mathf.Lerp(startRadius, endRadius, t1);
                float w0 = width * Mathf.Lerp(1, .45f, t0) * .5f, w1 = width * Mathf.Lerp(1, .45f, t1) * .5f;
                var d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0);
                var d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
                QuadBoth(center + d0 * (r0 - w0), center + d0 * (r0 + w0), center + d1 * (r1 + w1), center + d1 * (r1 - w1), material);
            }
        }

        // ---------- output ----------

        public Mesh Build(string name, out string[] materials)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = materialOrder.Count;
            for (int i = 0; i < materialOrder.Count; i++) mesh.SetTriangles(triangles[materialOrder[i]], i);
            mesh.RecalculateBounds();
            materials = materialOrder.ToArray();
            return mesh;
        }
    }
}
