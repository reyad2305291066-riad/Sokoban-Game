using System.Collections.Generic;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Procedural beveled low-poly stylized mesh factory (tiles, crates, faceted clouds, beveled blocks).
    /// Produces warm sunlit catches along every chamfered edge instead of sharp default cubes.
    /// </summary>
    public static class ProceduralMeshes
    {
        private static Mesh _stoneTileMesh;
        private static Mesh _crateBodyMesh;
        private static Mesh _boulderBlockMesh;
        private static Mesh _robotBodyMesh;
        private static readonly Dictionary<int, Mesh> _cloudCache = new Dictionary<int, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            _stoneTileMesh = null;
            _crateBodyMesh = null;
            _boulderBlockMesh = null;
            _robotBodyMesh = null;
            _cloudCache.Clear();
        }

        public static Mesh GetStoneTileMesh()
        {
            if (_stoneTileMesh == null)
                _stoneTileMesh = CreateBeveledBox(new Vector3(0.98f, 0.60f, 0.98f), 0.055f, "StoneTileBeveled");
            return _stoneTileMesh;
        }

        public static Mesh GetCrateBodyMesh()
        {
            if (_crateBodyMesh == null)
                _crateBodyMesh = CreateBeveledBox(new Vector3(0.82f, 0.80f, 0.82f), 0.045f, "CrateBeveled");
            return _crateBodyMesh;
        }

        public static Mesh GetBoulderBlockMesh()
        {
            if (_boulderBlockMesh == null)
                _boulderBlockMesh = CreateBeveledBox(new Vector3(0.46f, 0.40f, 0.46f), 0.065f, "BoulderBlockBeveled");
            return _boulderBlockMesh;
        }

        public static Mesh GetRobotBodyMesh()
        {
            if (_robotBodyMesh == null)
                _robotBodyMesh = CreateBeveledBox(new Vector3(0.56f, 0.52f, 0.50f), 0.075f, "RobotBodyBeveled");
            return _robotBodyMesh;
        }

        /// <summary>
        /// Builds a clean 26-face chamfered/beveled box with flat-lit crisp facets and planar face UVs.
        /// </summary>
        public static Mesh CreateBeveledBox(Vector3 size, float bevel, string meshName)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);
            float ix = hx - b;
            float iy = hy - b;
            float iz = hz - b;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 bPt, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(bPt); verts.Add(c); verts.Add(d);
                uvs.Add(ua); uvs.Add(ub); uvs.Add(uc); uvs.Add(ud);
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }

            void AddTri(Vector3 a, Vector3 bPt, Vector3 c)
            {
                int i0 = verts.Count;
                verts.Add(a); verts.Add(bPt); verts.Add(c);
                uvs.Add(new Vector2(0.05f, 0.05f));
                uvs.Add(new Vector2(0.08f, 0.05f));
                uvs.Add(new Vector2(0.05f, 0.08f));
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            }

            // 6 main inner faces with full 0..1 UVs
            // Top (+Y): looking down from +Y, U->+X, V->+Z
            AddQuad(
                new Vector3(-ix, hy, -iz), new Vector3(-ix, hy,  iz),
                new Vector3( ix, hy,  iz), new Vector3( ix, hy, -iz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            // Bottom (-Y)
            AddQuad(
                new Vector3(-ix, -hy,  iz), new Vector3(-ix, -hy, -iz),
                new Vector3( ix, -hy, -iz), new Vector3( ix, -hy,  iz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            // Front (+Z)
            AddQuad(
                new Vector3( ix, -iy, hz), new Vector3( ix,  iy, hz),
                new Vector3(-ix,  iy, hz), new Vector3(-ix, -iy, hz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            // Back (-Z)
            AddQuad(
                new Vector3(-ix, -iy, -hz), new Vector3(-ix,  iy, -hz),
                new Vector3( ix,  iy, -hz), new Vector3( ix, -iy, -hz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            // Right (+X)
            AddQuad(
                new Vector3(hx, -iy, -iz), new Vector3(hx,  iy, -iz),
                new Vector3(hx,  iy,  iz), new Vector3(hx, -iy,  iz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            // Left (-X)
            AddQuad(
                new Vector3(-hx, -iy,  iz), new Vector3(-hx,  iy,  iz),
                new Vector3(-hx,  iy, -iz), new Vector3(-hx, -iy, -iz),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));

            Vector2 e0 = new Vector2(0.03f, 0.03f);
            Vector2 e1 = new Vector2(0.97f, 0.03f);
            Vector2 e2 = new Vector2(0.97f, 0.06f);
            Vector2 e3 = new Vector2(0.03f, 0.06f);

            // 4 Top Bevel Edges
            AddQuad(new Vector3(-ix, hy,  iz), new Vector3(-ix, iy,  hz), new Vector3( ix, iy,  hz), new Vector3( ix, hy,  iz), e0, e3, e2, e1);
            AddQuad(new Vector3( ix, hy, -iz), new Vector3( ix, iy, -hz), new Vector3(-ix, iy, -hz), new Vector3(-ix, hy, -iz), e0, e3, e2, e1);
            AddQuad(new Vector3( ix, hy,  iz), new Vector3( hx, iy,  iz), new Vector3( hx, iy, -iz), new Vector3( ix, hy, -iz), e0, e3, e2, e1);
            AddQuad(new Vector3(-ix, hy, -iz), new Vector3(-hx, iy, -iz), new Vector3(-hx, iy,  iz), new Vector3(-ix, hy,  iz), e0, e3, e2, e1);

            // 4 Bottom Bevel Edges
            AddQuad(new Vector3( ix, -hy,  iz), new Vector3( ix, -iy,  hz), new Vector3(-ix, -iy,  hz), new Vector3(-ix, -hy,  iz), e0, e3, e2, e1);
            AddQuad(new Vector3(-ix, -hy, -iz), new Vector3(-ix, -iy, -hz), new Vector3( ix, -iy, -hz), new Vector3( ix, -hy, -iz), e0, e3, e2, e1);
            AddQuad(new Vector3( ix, -hy, -iz), new Vector3( hx, -iy, -iz), new Vector3( hx, -iy,  iz), new Vector3( ix, -hy,  iz), e0, e3, e2, e1);
            AddQuad(new Vector3(-ix, -hy,  iz), new Vector3(-hx, -iy,  iz), new Vector3(-hx, -iy, -iz), new Vector3(-ix, -hy, -iz), e0, e3, e2, e1);

            // 4 Vertical Bevel Edges
            AddQuad(new Vector3( ix, -iy,  hz), new Vector3( hx, -iy,  iz), new Vector3( hx,  iy,  iz), new Vector3( ix,  iy,  hz), e0, e3, e2, e1);
            AddQuad(new Vector3(-hx, -iy,  iz), new Vector3(-ix, -iy,  hz), new Vector3(-ix,  iy,  hz), new Vector3(-hx,  iy,  iz), e0, e3, e2, e1);
            AddQuad(new Vector3( hx, -iy, -iz), new Vector3( ix, -iy, -hz), new Vector3( ix,  iy, -hz), new Vector3( hx,  iy, -iz), e0, e3, e2, e1);
            AddQuad(new Vector3(-ix, -iy, -hz), new Vector3(-hx, -iy, -iz), new Vector3(-hx,  iy, -iz), new Vector3(-ix,  iy, -hz), e0, e3, e2, e1);

            // 8 Corner Chamfer Triangles
            // Top 4 corners (outward normal)
            AddTri(new Vector3( ix, hy,  iz), new Vector3( ix, iy,  hz), new Vector3( hx, iy,  iz));
            AddTri(new Vector3(-ix, hy,  iz), new Vector3(-hx, iy,  iz), new Vector3(-ix, iy,  hz));
            AddTri(new Vector3( ix, hy, -iz), new Vector3( hx, iy, -iz), new Vector3( ix, iy, -hz));
            AddTri(new Vector3(-ix, hy, -iz), new Vector3(-ix, iy, -hz), new Vector3(-hx, iy, -iz));
            // Bottom 4 corners
            AddTri(new Vector3( ix, -hy,  iz), new Vector3( hx, -iy,  iz), new Vector3( ix, -iy,  hz));
            AddTri(new Vector3(-ix, -hy,  iz), new Vector3(-ix, -iy,  hz), new Vector3(-hx, -iy,  iz));
            AddTri(new Vector3( ix, -hy, -iz), new Vector3( ix, -iy, -hz), new Vector3( hx, -iy, -iz));
            AddTri(new Vector3(-ix, -hy, -iz), new Vector3(-hx, -iy, -iz), new Vector3(-ix, -iy, -hz));

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Generates a faceted low-poly cloud cluster (flat-shaded triangles catching pastel sunlight).
        /// </summary>
        public static Mesh GetFacetedCloudMesh(int variant)
        {
            if (_cloudCache.TryGetValue(variant, out var cached) && cached != null) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var rng = new System.Random(4207 + variant * 131);

            // 3 to 5 overlapping faceted icosahedron puffs flattened at base
            int puffCount = 4 + (variant % 2);
            for (int p = 0; p < puffCount; p++)
            {
                float t = (p - (puffCount - 1) * 0.5f) / Mathf.Max(1f, puffCount - 1);
                Vector3 center = new Vector3(
                    t * 1.45f,
                    (1f - Mathf.Abs(t)) * 0.34f + (float)(rng.NextDouble() * 0.14 - 0.05),
                    (float)(rng.NextDouble() * 0.55 - 0.275));
                float radius = Mathf.Lerp(0.45f, 0.78f, 1f - Mathf.Abs(t) * 0.72f);
                AppendIcosahedronPuff(verts, tris, center, radius, rng);
            }

            var mesh = new Mesh { name = $"FacetedCloud_{variant}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _cloudCache[variant] = mesh;
            return mesh;
        }

        private static void AppendIcosahedronPuff(List<Vector3> outVerts, List<int> outTris, Vector3 center, float radius, System.Random rng)
        {
            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1,  phi, 0), new Vector3( 1,  phi, 0), new Vector3(-1, -phi, 0), new Vector3( 1, -phi, 0),
                new Vector3(0, -1,  phi), new Vector3(0,  1,  phi), new Vector3(0, -1, -phi), new Vector3(0,  1, -phi),
                new Vector3( phi, 0, -1), new Vector3( phi, 0,  1), new Vector3(-phi, 0, -1), new Vector3(-phi, 0,  1)
            };

            for (int i = 0; i < raw.Length; i++)
            {
                Vector3 v = raw[i].normalized;
                float jitter = 0.88f + (float)rng.NextDouble() * 0.22f;
                v *= radius * jitter;
                if (v.y < 0f) v.y *= 0.45f; // Flat pillowy cloud underside!
                raw[i] = center + v;
            }

            int[] idx =
            {
                0,11,5,  0,5,1,  0,1,7,  0,7,10,  0,10,11,
                1,5,9,   5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4,   3,4,2,  3,2,6,  3,6,8,   3,8,9,
                4,9,5,   2,4,11, 6,2,10, 8,6,7,   9,8,1
            };

            // Duplicate vertices per triangle for crisp stylized low-poly flat shading!
            for (int i = 0; i < idx.Length; i += 3)
            {
                int b = outVerts.Count;
                outVerts.Add(raw[idx[i]]);
                outVerts.Add(raw[idx[i + 1]]);
                outVerts.Add(raw[idx[i + 2]]);
                outTris.Add(b);
                outTris.Add(b + 1);
                outTris.Add(b + 2);
            }
        }
    }
}
