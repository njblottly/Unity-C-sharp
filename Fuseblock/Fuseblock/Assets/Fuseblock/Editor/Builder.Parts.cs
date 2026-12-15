using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>Materials, items, recipes and part prefabs.</summary>
    public static partial class Builder
    {
        const string Base = "Assets/Fuseblock/";
        public const int PartLayer = 8, PlayerLayer = 9, BlockerLayer = 2;

        static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();
        static readonly Dictionary<string, ItemDefinition> Items = new Dictionary<string, ItemDefinition>();

        // ---------- small helpers ----------

        static T Asset<T>(string path) where T : ScriptableObject
        {
            path = Base + path + ".asset";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            EditorUtility.SetDirty(a);
            return a;
        }

        static GameObject SavePrefab(GameObject go, string path)
        {
            path = Base + "Prefabs/" + path + ".prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var p = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return p;
        }

        static GameObject Prefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Base + "Prefabs/" + path + ".prefab");

        static Transform Empty(string name, Transform parent, Vector3 pos, Quaternion? rot = null)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = rot ?? Quaternion.identity;
            return t;
        }

        static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        static BoxCollider BoxCol(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center; c.size = size;
            return c;
        }

        static void BeamCol(Transform parent, Vector3 a, Vector3 b, float thick)
        {
            var t = Empty("Tube collider", parent, (a + b) * 0.5f, Quaternion.LookRotation(b - a, Mathf.Abs((b - a).normalized.y) > 0.95f ? Vector3.forward : Vector3.up));
            BoxCol(t.gameObject, Vector3.zero, new Vector3(thick, thick, (b - a).magnitude));
        }

        // ---------- materials ----------

        static Material Mat(string name, string texture, float smooth = 0.05f, float metal = 0f, string shader = "Universal Render Pipeline/Lit")
        {
            string path = Base + "Art/Materials/" + name + ".mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            if (texture != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtForge.Root + "Textures/" + texture + ".png"));
            m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            EditorUtility.SetDirty(m);
            M[name] = m;
            return m;
        }

        static void SeeThrough(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("DepthOnly", false);
            m.renderQueue = 3000;
        }

        static void MakeMaterials()
        {
            foreach (var n in new[] { "grass_a", "grass_b", "grass_side", "dirt", "trail", "sand", "stone", "ore_rock", "plank", "plank_dark", "brick", "pegboard", "roof", "leaves", "leaves_warm", "bark", "cloth", "cloud", "petal" })
                Mat(n, n, 0f);
            Mat("ore_raw", "ore_raw", 0.15f);
            Mat("ingot", "ingot", 0.55f, 0.35f);
            Mat("steel", "steel", 0.45f, 0.3f);
            Mat("dark_steel", "dark_steel", 0.35f, 0.2f);
            Mat("paint", "paint", 0.35f);
            Mat("rubber", "rubber", 0.1f);
            Mat("leather", "leather", 0.2f);
            SeeThrough(Mat("glass", "glass", 0.8f));
            SeeThrough(Mat("water", "water", 0.7f));
            var refl = Mat("reflector", "reflector", 0.8f);
            refl.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // otherwise Unity switches the glow off again
            refl.EnableKeyword("_EMISSION");
            refl.SetTexture("_EmissionMap", refl.GetTexture("_BaseMap"));
            refl.SetColor("_EmissionColor", Color.white * 0.55f);
            var glow = Mat("glow", "glow", 0f);
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // otherwise Unity switches the glow off again
            glow.EnableKeyword("_EMISSION");
            glow.SetTexture("_EmissionMap", glow.GetTexture("_BaseMap"));
            glow.SetColor("_EmissionColor", Color.white * 0.5f);
            var ghost = Mat("ghost", "white", 0f, 0f, "Universal Render Pipeline/Unlit");
            ghost.SetColor("_BaseColor", new Color(0.45f, 0.95f, 0.95f, 0.5f));
            SeeThrough(ghost);
            Mat("voxel_particle", "white", 0f, 0f, "Universal Render Pipeline/Particles/Unlit");
        }

        // ---------- bicycle measurements (metres, ground at y = 0, forward is +z) ----------

        static readonly Vector3 RearAxle = new Vector3(0, 0.40f, -0.58f), FrontAxle = new Vector3(0, 0.40f, 0.62f);
        static readonly Vector3 Bracket = new Vector3(0, 0.36f, -0.08f), SeatTop = new Vector3(0, 0.88f, -0.28f);
        static readonly Vector3 HeadTop = new Vector3(0, 0.93f, 0.355f), HeadLow = new Vector3(0, 0.77f, 0.415f);
        static readonly Vector3 BarClamp = new Vector3(0, 0.985f, 0.334f), RearMount = new Vector3(0, 0.885f, -0.5f);

        static void Socket(AttachPoint p, string name, PartType type, float radius, List<AttachPoint> list)
        {
            p.pointName = name; p.expects = type; p.snapRadius = radius;
            list?.Add(p);
            var mk = new GameObject("Marker").AddComponent<SpriteRenderer>();
            mk.sprite = ArtForge.SpriteAsset("marker");
            mk.transform.SetParent(p.transform, false);
            mk.transform.localScale = Vector3.one * 0.13f;
            mk.enabled = false;
            p.marker = mk;
        }

        static FusePart MakePart(GameObject go, PartType type, Vector3 holdPos, Vector3 holdEuler, float holdScale, Vector3 restEuler, float restHeight, float mass)
        {
            var p = go.AddComponent<FusePart>();
            p.type = type; p.holdPosition = holdPos; p.holdEuler = holdEuler; p.holdScale = holdScale;
            p.restEuler = restEuler; p.restHeight = restHeight; p.mass = mass;
            return p;
        }

        static void BuildFrame()
        {
            var root = new GameObject("Bicycle frame");
            var f = new MeshForge();
            Material paint = M["paint"], dark = M["dark_steel"], steel = M["steel"];
            Vector3 X = Vector3.right;
            const float T = 0.062f, S = 0.036f;
            Vector3 topTubeBack = Vector3.Lerp(SeatTop, Bracket, 0.12f);
            f.Beam(Bracket, SeatTop, T, T, paint);
            f.Beam(topTubeBack, Vector3.Lerp(HeadTop, HeadLow, 0.15f), T * 0.9f, T * 0.9f, paint);
            f.Beam(Vector3.Lerp(HeadTop, HeadLow, 0.85f), Bracket, T * 1.1f, T * 1.1f, paint);
            f.Beam(HeadTop, HeadLow, 0.08f, 0.08f, paint);
            foreach (float s in new[] { -0.077f, 0.077f })
            {
                f.Beam(Bracket + X * s * 0.7f, RearAxle + X * s, S, S, paint);
                f.Beam(topTubeBack + X * s * 0.6f, RearAxle + X * s, S, S, paint);
                f.Box(RearAxle + X * s, new Vector3(0.03f, 0.08f, 0.08f), dark);
            }
            f.Box(Bracket, new Vector3(0.15f, 0.085f, 0.085f), dark);
            f.Box(SeatTop, new Vector3(0.078f, 0.04f, 0.078f), steel);
            // The arm that carries the reflector.
            f.Beam(SeatTop + Vector3.down * 0.01f, RearMount + new Vector3(0, 0, 0.02f), 0.03f, 0.022f, dark);
            f.Box(RearMount + new Vector3(0, 0, 0.012f), new Vector3(0.1f, 0.06f, 0.016f), dark);
            // Simplified drivetrain: rear sprocket and the two runs of chain.
            f.Disc(RearAxle + X * 0.105f, 0.05f, 0.016f, 8, steel);
            f.Beam(Bracket + new Vector3(0.105f, 0.09f, 0), RearAxle + new Vector3(0.105f, 0.045f, 0), 0.014f, 0.016f, dark);
            f.Beam(Bracket + new Vector3(0.105f, -0.09f, 0), RearAxle + new Vector3(0.105f, -0.045f, 0), 0.014f, 0.016f, dark);
            f.Build("Frame_body", root.transform);

            // Crank, chainring and pedals turn together.
            var crank = Empty("Crank", root.transform, Bracket);
            var c = new MeshForge();
            c.Ring(new Vector3(0.105f, 0, 0), 0.065f, 0.1f, 0.014f, 10, steel);
            c.Box(0.105f, 0, 0, 0.013f, 0.18f, 0.03f, steel).Box(0.105f, 0, 0, 0.013f, 0.03f, 0.18f, steel);
            c.Box(0, 0, 0, 0.27f, 0.032f, 0.032f, dark);
            c.Box(0.13f, -0.085f, 0, 0.022f, 0.2f, 0.034f, dark).Box(-0.13f, 0.085f, 0, 0.022f, 0.2f, 0.034f, dark);
            c.Box(0.185f, -0.175f, 0, 0.1f, 0.026f, 0.085f, M["rubber"]).Box(-0.185f, 0.175f, 0, 0.1f, 0.026f, 0.085f, M["rubber"]);
            c.Build("Frame_crank", crank);

            // Everything that steers hangs from this pivot, which leans back like a real head tube.
            var pivot = Empty("Steering", root.transform, HeadLow, Quaternion.FromToRotation(Vector3.up, (HeadTop - HeadLow).normalized));
            var k = new MeshForge();
            Vector3 crown = HeadLow + (HeadLow - HeadTop).normalized * 0.03f;
            k.Beam(crown, BarClamp, 0.042f, 0.042f, steel);
            k.Box(crown + Vector3.down * 0.005f, new Vector3(0.2f, 0.045f, 0.06f), paint);
            foreach (float s in new[] { -0.08f, 0.08f })
            {
                k.Beam(crown + X * s, FrontAxle + X * s, 0.036f, 0.042f, paint);
                k.Box(FrontAxle + X * s, new Vector3(0.03f, 0.07f, 0.07f), dark);
            }
            var fork = k.Build("Frame_fork", root.transform);
            fork.transform.SetParent(pivot, true);

            var pts = new List<AttachPoint>();
            AttachPoint P(string n, Vector3 pos, Transform parent, PartType type, float radius)
            {
                var t = Empty("Point: " + n, root.transform, pos);
                t.SetParent(parent, true);
                var a = t.gameObject.AddComponent<AttachPoint>();
                Socket(a, n, type, radius, pts);
                return a;
            }
            var front = P("Front axle", FrontAxle, pivot, PartType.Wheel, 0.6f);
            var rear = P("Rear axle", RearAxle, root.transform, PartType.Wheel, 0.6f);
            P("Handlebar clamp", BarClamp, pivot, PartType.Handlebars, 0.55f);
            P("Seat tube", SeatTop, root.transform, PartType.Saddle, 0.55f);
            P("Rear mount", RearMount, root.transform, PartType.Reflector, 0.55f);

            BeamCol(root.transform, Bracket, SeatTop, 0.1f);
            BeamCol(root.transform, topTubeBack, HeadTop, 0.1f);
            BeamCol(root.transform, HeadLow, Bracket, 0.1f);
            BeamCol(root.transform, Bracket, RearAxle, 0.14f);
            BeamCol(root.transform, topTubeBack, RearAxle, 0.12f);
            BeamCol(root.transform, HeadTop, FrontAxle, 0.14f);

            var part = MakePart(root, PartType.Frame, new Vector3(0.1f, -0.78f, 1.35f), new Vector3(0, 78, 0), 0.62f, new Vector3(0, 0, 90), 0.2f, 8f);
            part.pointsNeedStand = true;
            part.points = pts.ToArray();
            var bf = root.AddComponent<BikeFrame>();
            bf.steerPivot = pivot; bf.crank = crank; bf.frontAxle = front; bf.rearAxle = rear;
            SetLayer(root, PartLayer);
            SavePrefab(root, "Parts/Frame");
        }

        static Mesh wheelCollider, rimCollider;

        static void RoundCollider(GameObject go, Mesh mesh)
        {
            var c = go.AddComponent<MeshCollider>();
            c.sharedMesh = mesh;
            c.convex = true;
        }

        static void BuildSmallParts()
        {
            wheelCollider = MeshForge.SaveMesh(new MeshForge().Disc(Vector3.zero, 0.40f, 0.11f, 12, M["steel"]).ToMesh("Collider_wheel"));
            rimCollider = MeshForge.SaveMesh(new MeshForge().Disc(Vector3.zero, 0.31f, 0.09f, 12, M["steel"]).ToMesh("Collider_rim"));
            var flat = new Vector3(0, 0, 90);

            // Rim: a bright ring, eight spokes and a hub.
            var f = new MeshForge();
            f.Ring(Vector3.zero, 0.255f, 0.312f, 0.07f, 16, M["steel"]);
            f.Ring(Vector3.zero, 0.245f, 0.262f, 0.045f, 16, M["dark_steel"]);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(i * 45f, 0, 0);
                f.Box(q * new Vector3(0, 0.15f, 0), new Vector3(0.016f, 0.22f, 0.016f), M["ingot"], q);
            }
            f.Disc(Vector3.zero, 0.052f, 0.1f, 8, M["dark_steel"]);
            f.Box(0, 0, 0, 0.135f, 0.03f, 0.03f, M["ingot"]);
            var rim = f.Build("Rim");
            RoundCollider(rim, rimCollider);
            var rp = MakePart(rim, PartType.Rim, new Vector3(0.32f, -0.26f, 0.95f), new Vector3(0, 62, 0), 0.72f, flat, 0.06f, 2.5f);
            rp.typeWhenFilled = PartType.Wheel;
            var pt = Empty("Point: Rim edge", rim.transform, Vector3.zero).gameObject.AddComponent<AttachPoint>();
            Socket(pt, "Rim", PartType.Tyre, 0.6f, null);
            Object.DestroyImmediate(pt.marker.gameObject);
            rp.points = new[] { pt };
            SetLayer(rim, PartLayer);
            SavePrefab(rim, "Parts/Rim");

            // Tyre: a thick dark ring with stepped tread.
            f = new MeshForge();
            f.Ring(Vector3.zero, 0.3f, 0.382f, 0.092f, 16, M["rubber"]);
            for (int i = 0; i < 16; i++)
            {
                var q = Quaternion.Euler((i + 0.5f) * 22.5f, 0, 0);
                f.Box(q * new Vector3(0.018f * (i % 2 * 2 - 1), 0.384f, 0), new Vector3(0.07f, 0.034f, 0.085f), M["rubber"], q);
            }
            var tyre = f.Build("Tyre");
            RoundCollider(tyre, wheelCollider);
            MakePart(tyre, PartType.Tyre, new Vector3(0.32f, -0.28f, 1f), new Vector3(0, 62, 0), 0.72f, flat, 0.07f, 2f);
            SetLayer(tyre, PartLayer);
            SavePrefab(tyre, "Parts/Tyre");

            // Handlebars: stem, stepped bar, grips, levers and a bell.
            f = new MeshForge();
            f.Box(0, 0.035f, 0, 0.055f, 0.09f, 0.055f, M["dark_steel"]);
            f.Beam(new Vector3(0, 0.07f, 0), new Vector3(0, 0.1f, 0.07f), 0.045f, 0.045f, M["dark_steel"]);
            f.Box(0, 0.105f, 0.075f, 0.26f, 0.034f, 0.034f, M["steel"]);
            foreach (int s in new[] { -1, 1 })
            {
                f.Beam(new Vector3(0.12f * s, 0.105f, 0.075f), new Vector3(0.19f * s, 0.15f, 0.05f), 0.034f, 0.034f, M["steel"]);
                f.Beam(new Vector3(0.18f * s, 0.15f, 0.052f), new Vector3(0.36f * s, 0.15f, -0.03f), 0.034f, 0.034f, M["steel"]);
                f.Beam(new Vector3(0.255f * s, 0.15f, 0.018f), new Vector3(0.37f * s, 0.15f, -0.035f), 0.05f, 0.05f, M["rubber"]);
                f.Beam(new Vector3(0.22f * s, 0.14f, 0.07f), new Vector3(0.33f * s, 0.135f, 0.045f), 0.014f, 0.02f, M["dark_steel"]);
            }
            f.Box(0.075f, 0.14f, 0.07f, 0.045f, 0.035f, 0.045f, M["paint"]);
            var bars = f.Build("Handlebars");
            BoxCol(bars, new Vector3(0, 0.1f, 0.02f), new Vector3(0.74f, 0.16f, 0.16f));
            MakePart(bars, PartType.Handlebars, new Vector3(0.28f, -0.38f, 0.95f), new Vector3(-12, 200, 0), 0.85f, Vector3.zero, 0.02f, 2f);
            SetLayer(bars, PartLayer);
            SavePrefab(bars, "Parts/Handlebars");

            // Saddle: post, rails and a stepped leather seat.
            f = new MeshForge();
            f.Box(0, 0.05f, 0, 0.036f, 0.14f, 0.036f, M["steel"]);
            f.Box(0, 0.125f, -0.01f, 0.07f, 0.022f, 0.2f, M["dark_steel"]);
            f.Box(0, 0.16f, -0.075f, 0.2f, 0.05f, 0.14f, M["leather"]);
            f.Box(0, 0.16f, 0.03f, 0.13f, 0.048f, 0.08f, M["leather"]);
            f.Box(0, 0.158f, 0.11f, 0.07f, 0.044f, 0.09f, M["leather"]);
            f.Box(0, 0.192f, -0.095f, 0.16f, 0.018f, 0.09f, M["leather"]);
            var saddle = f.Build("Saddle");
            BoxCol(saddle, new Vector3(0, 0.1f, -0.01f), new Vector3(0.2f, 0.2f, 0.3f));
            MakePart(saddle, PartType.Saddle, new Vector3(0.28f, -0.36f, 0.85f), new Vector3(0, -50, 0), 0.95f, Vector3.zero, 0.01f, 1.5f);
            SetLayer(saddle, PartLayer);
            SavePrefab(saddle, "Parts/Saddle");

            // Reflector: a red lens of workshop glass in a metal cup, facing backwards.
            f = new MeshForge { tiles = 5f };
            f.Box(0, 0, -0.012f, 0.14f, 0.1f, 0.022f, M["steel"]);
            f.Box(0, 0, -0.03f, 0.118f, 0.08f, 0.026f, M["reflector"]);
            f.Box(0, 0, -0.046f, 0.08f, 0.048f, 0.014f, M["reflector"]);
            var lens = f.Build("Reflector");
            BoxCol(lens, new Vector3(0, 0, -0.025f), new Vector3(0.16f, 0.12f, 0.06f));
            MakePart(lens, PartType.Reflector, new Vector3(0.24f, -0.22f, 0.62f), new Vector3(0, 155, 0), 1.2f, new Vector3(90, 0, 0), 0.01f, 0.6f);
            SetLayer(lens, PartLayer);
            SavePrefab(lens, "Parts/Reflector");
        }

        static void BuildMaterialModels()
        {
            var f = new MeshForge { tiles = 3f };
            f.Box(0, 0.09f, 0, 0.2f, 0.18f, 0.18f, M["ore_raw"]).Box(0.07f, 0.07f, 0.05f, 0.16f, 0.12f, 0.16f, M["ore_raw"]).Box(-0.07f, 0.05f, -0.06f, 0.13f, 0.1f, 0.12f, M["ore_raw"]);
            SavePrefab(f.Build("Model_iron_ore"), "Materials/Iron ore");
            f = new MeshForge { tiles = 3f };
            f.Box(0, 0.025f, 0, 0.3f, 0.05f, 0.14f, M["ingot"]).Box(0, 0.065f, 0, 0.25f, 0.035f, 0.1f, M["ingot"]);
            SavePrefab(f.Build("Model_iron_ingot"), "Materials/Iron ingot");
            f = new MeshForge { tiles = 3f };
            f.Box(0, 0.03f, 0, 0.22f, 0.06f, 0.1f, M["rubber"]).Box(0.08f, 0.07f, 0.02f, 0.09f, 0.09f, 0.11f, M["rubber"]).Box(-0.1f, 0.05f, -0.03f, 0.07f, 0.1f, 0.07f, M["rubber"]);
            SavePrefab(f.Build("Model_rubber"), "Materials/Rubber scrap");
            f = new MeshForge { tiles = 3f };
            f.Box(0, 0.03f, 0, 0.26f, 0.06f, 0.26f, M["sand"]).Box(0, 0.085f, 0, 0.18f, 0.05f, 0.18f, M["sand"]).Box(0.01f, 0.13f, 0, 0.09f, 0.04f, 0.09f, M["sand"]);
            SavePrefab(f.Build("Model_sand"), "Materials/Sand");
            f = new MeshForge { tiles = 4f };
            f.Box(0, 0.12f, 0, 0.24f, 0.24f, 0.035f, M["glass"]);
            SavePrefab(f.Build("Model_glass"), "Materials/Glass");
        }

        static void MakeItems()
        {
            void Material(string key, string name, string model, string description, string hint)
            {
                var i = Asset<ItemDefinition>("Data/Items/" + name);
                i.displayName = name; i.description = description; i.firstTimeHint = hint;
                i.displayModel = Prefab("Materials/" + model);
                Items[key] = i;
            }
            void Part(string key, string name, string prefab, string description)
            {
                var i = Asset<ItemDefinition>("Data/Items/" + name);
                i.displayName = name; i.description = description;
                i.partPrefab = prefab == null ? null : Prefab("Parts/" + prefab).GetComponent<FusePart>();
                Items[key] = i;
            }
            Material("ore", "Iron ore", "Iron ore", "Rock with iron inside.", "Iron ore melts into ingots at the furnace");
            Material("ingot", "Iron ingot", "Iron ingot", "The workbench shapes ingots into a frame, handlebars and rims.", "Shape ingots at the workbench: frame, handlebars, rims");
            Material("rubber", "Rubber scrap", "Rubber scrap", "Old rubber, ready to be reshaped.", "The workbench can shape rubber into tyres");
            Material("sand", "Sand", "Sand", "Fine, clean sand.", "Sand melts into glass at the furnace");
            Material("glass", "Glass", "Glass", "The workbench cuts glass into a reflector for the bicycle.", "Cut glass into a reflector at the workbench");
            Part("frame", "Bicycle frame", "Frame", "The heart of the bicycle. Fuse it to the stand first.");
            Part("bars", "Handlebars", "Handlebars", "Steers the front wheel. Fuse it to the frame.");
            Part("rim", "Wheel rim", "Rim", "Fuse a tyre onto it to make a wheel. You need two.");
            Part("tyre", "Tyre", "Tyre", "Fuse it onto a wheel rim. You need two.");
            Part("lens", "Reflector", "Reflector", "A red lens for the back of the bicycle.");
            Part("saddle", "Saddle", "Saddle", "Somewhere to sit.");
            Part("wheel", "Wheel", null, "A rim and a tyre, fused together.");

            LinkItem("Frame", "frame"); LinkItem("Handlebars", "bars"); LinkItem("Rim", "rim"); LinkItem("Tyre", "tyre");
            LinkItem("Reflector", "lens"); LinkItem("Saddle", "saddle");

            Recipe("Iron ingot", StationKind.Furnace, "ore", 1, "ingot", 1, 2f, "Melting iron ore");
            Recipe("Glass", StationKind.Furnace, "sand", 2, "glass", 1, 3f, "Melting sand");
            Recipe("Bicycle frame", StationKind.Workbench, "ingot", 4, "frame", 1, 5f, "Shaping a frame");
            Recipe("Handlebars", StationKind.Workbench, "ingot", 2, "bars", 1, 3f, "Bending handlebars");
            Recipe("Wheel rim", StationKind.Workbench, "ingot", 1, "rim", 1, 3f, "Rolling a rim");
            Recipe("Tyre", StationKind.Workbench, "rubber", 2, "tyre", 1, 3f, "Moulding a tyre");
            Recipe("Reflector", StationKind.Workbench, "glass", 1, "lens", 1, 3f, "Cutting a lens");
        }

        static void LinkItem(string prefab, string key)
        {
            string path = Base + "Prefabs/Parts/" + prefab + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            var part = root.GetComponent<FusePart>();
            part.item = Items[key];
            if (part.type == PartType.Rim) part.itemWhenFilled = Items["wheel"];
            foreach (var p in part.points)
                p.expectedItem = p.expects == PartType.Wheel ? Items["wheel"] : p.expects == PartType.Handlebars ? Items["bars"]
                    : p.expects == PartType.Saddle ? Items["saddle"] : p.expects == PartType.Reflector ? Items["lens"] : Items["tyre"];
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static void Recipe(string name, StationKind station, string input, int need, string output, int count, float seconds, string working)
        {
            var r = Asset<RecipeDefinition>("Data/Recipes/" + name);
            r.station = station;
            r.inputs = new[] { new ItemAmount { item = Items[input], count = need } };
            r.output = new ItemAmount { item = Items[output], count = count };
            r.seconds = seconds;
            r.workingText = working;
        }

        static RecipeDefinition[] Recipes(params string[] names) =>
            System.Array.ConvertAll(names, n => AssetDatabase.LoadAssetAtPath<RecipeDefinition>(Base + "Data/Recipes/" + n + ".asset"));

        /// <summary>Icons are tiny photos of the real models, so the two always match.</summary>
        static void MakeIcons()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.68f);
            RenderSettings.fog = false;
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.transform.rotation = Quaternion.Euler(48f, -60f, 0f);

            void Icon(string key, GameObject model, Vector3 euler) => Items[key].icon = ArtForge.PhotographIcon(key, model, euler);
            Icon("ore", Prefab("Materials/Iron ore"), Vector3.zero);
            Icon("ingot", Prefab("Materials/Iron ingot"), Vector3.zero);
            Icon("rubber", Prefab("Materials/Rubber scrap"), Vector3.zero);
            Icon("sand", Prefab("Materials/Sand"), Vector3.zero);
            Icon("glass", Prefab("Materials/Glass"), Vector3.zero);
            Icon("frame", Prefab("Parts/Frame"), new Vector3(0, -118, 0));
            Icon("bars", Prefab("Parts/Handlebars"), new Vector3(0, 180, 0));
            Icon("rim", Prefab("Parts/Rim"), new Vector3(0, 60, 0));
            Icon("tyre", Prefab("Parts/Tyre"), new Vector3(0, 60, 0));
            Icon("lens", Prefab("Parts/Reflector"), Vector3.zero);
            Icon("saddle", Prefab("Parts/Saddle"), new Vector3(0, 60, 0));
            // A wheel is a rim with a tyre on it.
            var pair = new GameObject("Wheel");
            Object.Instantiate(Prefab("Parts/Rim"), pair.transform);
            Object.Instantiate(Prefab("Parts/Tyre"), pair.transform);
            Icon("wheel", pair, new Vector3(0, 60, 0));
            Object.DestroyImmediate(pair);
            foreach (var i in Items.Values) EditorUtility.SetDirty(i);
        }
    }
}
