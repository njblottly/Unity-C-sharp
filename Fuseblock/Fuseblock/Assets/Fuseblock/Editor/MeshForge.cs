using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>Builds blocky meshes out of boxes, beams and low-sided rings, with even pixel sizes.</summary>
    public class MeshForge
    {
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Material> mats = new List<Material>();
        readonly List<List<int>> tris = new List<List<int>>();

        /// <summary>Texture repeats per metre. 2 means 32 pixels per metre.</summary>
        public float tiles = 2f;

        List<int> For(Material m)
        {
            int i = mats.IndexOf(m);
            if (i < 0) { i = mats.Count; mats.Add(m); tris.Add(new List<int>()); }
            return tris[i];
        }

        /// <summary>Corners go bottom-left, top-left, top-right, bottom-right, seen from the front.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m, Vector2 uvA, Vector2 uvB, Vector2 uvC, Vector2 uvD)
        {
            int i = verts.Count;
            var n = Vector3.Cross(b - a, c - a).normalized;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            for (int k = 0; k < 4; k++) normals.Add(n);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
            var t = For(m);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        void SizedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Material m)
        {
            float w = (d - a).magnitude * tiles, h = (b - a).magnitude * tiles;
            // Start from a different whole pixel each time, so neighbouring blocks do not look identical.
            float ox = Mathf.Floor(Mathf.Abs(a.x * 37.7f + a.z * 91.3f)) % 16 / 16f;
            Quad(a, b, c, d, m, new Vector2(ox, 1f - h), new Vector2(ox, 1f), new Vector2(ox + w, 1f), new Vector2(ox + w, 1f - h));
        }

        public MeshForge Box(Vector3 center, Vector3 size, Material m, Quaternion? rotation = null)
        {
            Quaternion q = rotation ?? Quaternion.identity;
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + q * new Vector3(x * h.x, y * h.y, z * h.z);
            SizedQuad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), m);
            SizedQuad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), m);
            SizedQuad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), m);
            SizedQuad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), m);
            SizedQuad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), m);
            SizedQuad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), m);
            return this;
        }

        public MeshForge Box(float x, float y, float z, float sx, float sy, float sz, Material m) =>
            Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), m);

        /// <summary>A square tube from one point to another.</summary>
        public MeshForge Beam(Vector3 a, Vector3 b, float width, float height, Material m)
        {
            Vector3 d = b - a;
            Vector3 up = Mathf.Abs(Vector3.Dot(d.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            return Box((a + b) * 0.5f, new Vector3(width, height, d.magnitude), m, Quaternion.LookRotation(d, up));
        }

        /// <summary>A flat-sided ring around the X axis.</summary>
        public MeshForge Ring(Vector3 c, float inner, float outer, float width, int sides, Material m, float turn = 0f)
        {
            float w = width * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f + turn, a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f + turn;
                Vector3 d0 = new Vector3(0, Mathf.Cos(a0), Mathf.Sin(a0)), d1 = new Vector3(0, Mathf.Cos(a1), Mathf.Sin(a1));
                Vector3 X = Vector3.right * w;
                SizedQuad(c + d0 * outer - X, c + d1 * outer - X, c + d1 * outer + X, c + d0 * outer + X, m);
                if (inner > 0.001f) SizedQuad(c + d1 * inner - X, c + d0 * inner - X, c + d0 * inner + X, c + d1 * inner + X, m);
                SizedQuad(c + d0 * inner + X, c + d0 * outer + X, c + d1 * outer + X, c + d1 * inner + X, m);
                SizedQuad(c + d1 * inner - X, c + d1 * outer - X, c + d0 * outer - X, c + d0 * inner - X, m);
            }
            return this;
        }

        public MeshForge Disc(Vector3 c, float radius, float width, int sides, Material m) => Ring(c, 0f, radius, width, sides, m);

        public bool IsEmpty => verts.Count == 0;

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }

        public Material[] Materials => mats.ToArray();

        /// <summary>Saves the mesh and puts it on a new object.</summary>
        public GameObject Build(string name, Transform parent = null, bool collider = false)
        {
            var mesh = SaveMesh(ToMesh(name));
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = Materials;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        public static Mesh SaveMesh(Mesh mesh)
        {
            string path = "Assets/Fuseblock/Art/Meshes/" + mesh.name + ".asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);
            EditorUtility.SetDirty(old);
            return old;
        }
    }
}
