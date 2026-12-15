using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>The land, the workshop, the machines and the places to gather.</summary>
    public static partial class Builder
    {
        // ---------- the shape of the land ----------

        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        /// <summary>The middle of the trail, left to right, at a distance z from the workshop.</summary>
        public static float TrailX(float z) => 4f * Mathf.Sin((z - 12f) * 0.06f) * Smooth(12f, 30f, z);

        /// <summary>The smooth height of the trail: flat yard, a low rise, a dip, a small bump, then the end.</summary>
        public static float TrailY(float z) =>
            3.2f * Smooth(13f, 31f, z) - 4f * Smooth(35f, 58f, z) + 0.55f * Mathf.Exp(-(z - 67f) * (z - 67f) / 12f);

        static bool IsTrail(float x, float z)
        {
            if (z > 5f && z < 84f && Mathf.Abs(x - TrailX(z)) < 1.8f) return true;
            return new Vector2(x - TrailX(80f), z - 80f).magnitude < 5.5f;
        }

        static float Lake(float x, float z) => 1f - Smooth(4.2f, 6f, new Vector2(x - TrailX(61f) - 9f, z - 61f).magnitude);

        static bool IsYard(float x, float z)
        {
            float wob = Mathf.PerlinNoise(x * 0.35f + 9f, z * 0.35f + 5f) * 3f;
            return Mathf.Abs(x + 0.5f) < 9f + wob && z > -6.5f - wob * 0.5f && z < 5.5f + wob * 0.4f;
        }

        static bool IsSandBank(float x, float z) => new Vector2((x + 10.5f) / 1.2f, z + 5.5f).magnitude < 3f + Mathf.PerlinNoise(x, z * 1.3f);

        /// <summary>Height of the block that covers this spot, off the trail.</summary>
        static float BlockY(float x, float z)
        {
            x = Mathf.Floor(x) + 0.5f; z = Mathf.Floor(z) + 0.5f;
            float d = Mathf.Abs(x - TrailX(z));
            float inner = Mathf.Lerp(13f, 8f, Smooth(8f, 18f, z));
            float n = Mathf.PerlinNoise(x * 0.11f + 40f, z * 0.11f + 17f);
            float hill = Smooth(inner, inner + 8f, d) * (4f + 3f * n);
            hill = Mathf.Max(hill, Smooth(-11f, -18f, z) * (4f + 2f * n));
            hill = Mathf.Max(hill, Smooth(87f, 95f, z) * (4f + 3f * n));
            float lake = Lake(x, z);
            hill *= 1f - lake;
            float bumps = d > 4f && z > 10f ? Mathf.Max(0f, n - 0.45f) * 1.6f : 0f;
            float y = TrailY(z) + hill + bumps * (1f - lake) - lake * 0.75f;
            float step = hill > 1f ? 1f : 0.5f;
            return Mathf.Round(y / step) * step;
        }

        static float GroundY(float x, float z) => IsTrail(x, z) ? TrailY(z) : BlockY(x, z);

        static void BuildTerrain(Transform parent)
        {
            const float cell = 0.5f;
            const int x0 = -36, x1 = 36, z0 = -30, z1 = 110, chunk = 24;
            var holder = Empty("Land", parent, Vector3.zero);

            float H(float x, float z) => IsTrail(x, z) ? Mathf.Round(TrailY(z) * 8f) / 8f : BlockY(x, z);
            Material Top(float x, float z)
            {
                if (IsTrail(x, z) || IsYard(x, z)) return M["trail"];
                if (IsSandBank(x, z) || (Lake(x, z) > 0.02f && BlockY(x, z) < TrailY(z) + 0.6f)) return M["sand"];
                if (BlockY(x, z) - TrailY(z) > 5.4f) return M["stone"];
                return Mathf.Repeat(Mathf.Floor(x) * 12.99f + Mathf.Floor(z) * 78.23f, 1f) < 0.4f ? M["grass_b"] : M["grass_a"];
            }

            for (int cx = x0; cx < x1; cx += chunk)
                for (int cz = z0; cz < z1; cz += chunk)
                {
                    var look = new MeshForge();
                    var solid = new MeshForge();
                    for (float x = cx; x < Mathf.Min(cx + chunk, x1); x += cell)
                        for (float z = cz; z < Mathf.Min(cz + chunk, z1); z += cell)
                        {
                            float mx = x + cell / 2, mz = z + cell / 2, h = H(mx, mz);
                            bool trail = IsTrail(mx, mz);
                            var top = Top(mx, mz);
                            Vector2 U(float a, float b) => new Vector2(a, b);
                            void TopQuad(MeshForge f, float a, float b, float c, float d) =>
                                f.Quad(new Vector3(x, a, z), new Vector3(x, b, z + cell), new Vector3(x + cell, c, z + cell), new Vector3(x + cell, d, z), top,
                                    U(x, z), U(x, z + cell), U(x + cell, z + cell), U(x + cell, z));
                            TopQuad(look, h, h, h, h);
                            // The trail looks stepped but feels smooth to ride on.
                            if (trail) { float n = TrailY(z), s = TrailY(z + cell); TopQuad(solid, n, s, s, n); }
                            else TopQuad(solid, h, h, h, h);

                            for (int dir = 0; dir < 4; dir++)
                            {
                                float nx = dir == 0 ? cell : dir == 1 ? -cell : 0, nz = dir == 2 ? cell : dir == 3 ? -cell : 0;
                                float low = H(mx + nx, mz + nz);
                                if (low >= h - 0.001f) continue;
                                Vector3 a, d; // bottom corners, left then right, seen from outside
                                if (dir == 0) { a = new Vector3(x + cell, 0, z); d = new Vector3(x + cell, 0, z + cell); }
                                else if (dir == 1) { a = new Vector3(x, 0, z + cell); d = new Vector3(x, 0, z); }
                                else if (dir == 2) { a = new Vector3(x + cell, 0, z + cell); d = new Vector3(x, 0, z + cell); }
                                else { a = new Vector3(x, 0, z); d = new Vector3(x + cell, 0, z); }
                                float ua = dir < 2 ? a.z : a.x, ud = dir < 2 ? d.z : d.x;
                                bool grass = top == M["grass_a"] || top == M["grass_b"];
                                for (float t = h; t > low + 0.001f; t -= 1f)
                                {
                                    float b = Mathf.Max(low, t - 1f);
                                    var side = grass ? (t == h ? M["grass_side"] : M["dirt"]) : top;
                                    float v = 1f - (t - b);
                                    var p0 = new Vector3(a.x, b, a.z); var p1 = new Vector3(a.x, t, a.z);
                                    var p2 = new Vector3(d.x, t, d.z); var p3 = new Vector3(d.x, b, d.z);
                                    look.Quad(p0, p1, p2, p3, side, U(ua, v), U(ua, 1), U(ud, 1), U(ud, v));
                                    if (!trail || h - low > 0.2f) solid.Quad(p0, p1, p2, p3, side, U(ua, v), U(ua, 1), U(ud, 1), U(ud, v));
                                }
                            }
                        }
                    string id = "Land_" + (cx - x0) / chunk + "_" + (cz - z0) / chunk;
                    var go = look.Build(id, holder);
                    go.AddComponent<MeshCollider>().sharedMesh = MeshForge.SaveMesh(solid.ToMesh(id + "_solid"));
                    go.isStatic = true;
                }

            // The pond beside the far side of the trail.
            float wx = TrailX(61f) + 9f, wy = TrailY(61f) - 0.3f;
            var w = new MeshForge { tiles = 1f };
            w.Quad(new Vector3(wx - 6.5f, wy, 54.5f), new Vector3(wx - 6.5f, wy, 67.5f), new Vector3(wx + 6.5f, wy, 67.5f), new Vector3(wx + 6.5f, wy, 54.5f), M["water"],
                new Vector2(0, 0), new Vector2(0, 13), new Vector2(13, 13), new Vector2(13, 0));
            w.Build("Pond water", holder);

            // Invisible walls, so nobody can leave the map.
            var walls = Empty("Edge of the map", holder, Vector3.zero);
            walls.gameObject.layer = BlockerLayer;
            BoxCol(walls.gameObject, new Vector3(-24, 10, 40), new Vector3(1, 60, 130));
            BoxCol(walls.gameObject, new Vector3(24, 10, 40), new Vector3(1, 60, 130));
            BoxCol(walls.gameObject, new Vector3(0, 10, -19), new Vector3(60, 60, 1));
            BoxCol(walls.gameObject, new Vector3(0, 10, 99), new Vector3(60, 60, 1));
        }

        // ---------- plants and props ----------

        static void BuildTrees()
        {
            foreach (var kind in new[] { "leaves", "leaves_warm" })
            {
                var f = new MeshForge { tiles = 1f };
                f.Box(0, 1.25f, 0, 0.5f, 2.5f, 0.5f, M["bark"]);
                f.Box(0, 2.9f, 0, 2.5f, 1f, 2.5f, M[kind]).Box(0, 3.75f, 0, 1.9f, 0.8f, 1.9f, M[kind]).Box(0, 4.4f, 0, 1f, 0.6f, 1f, M[kind]);
                f.Box(1.1f, 2.6f, 0.5f, 0.9f, 0.7f, 0.9f, M[kind]).Box(-0.9f, 2.5f, -0.9f, 0.8f, 0.7f, 0.8f, M[kind]);
                var go = f.Build("Tree_" + kind);
                BoxCol(go, new Vector3(0, 1.25f, 0), new Vector3(0.55f, 2.5f, 0.55f));
                SavePrefab(go, "World/Tree " + kind);
            }
        }

        static void PlantThings(Transform parent)
        {
            var rng = new System.Random(21);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var trees = Empty("Trees", parent, Vector3.zero);
            var green = Prefab("World/Tree leaves"); var warm = Prefab("World/Tree leaves_warm");
            var placed = new List<Vector2>();
            for (int tries = 0; tries < 900 && placed.Count < 62; tries++)
            {
                float x = R(-32, 32), z = R(-26, 106), d = Mathf.Abs(x - TrailX(z));
                if (z < 12f && Mathf.Abs(x) < 14.5f && z > -13f) continue;
                if (d < 5.5f || Lake(x, z) > 0f || new Vector2(x - TrailX(80), z - 80).magnitude < 8f) continue;
                if (z > 10f && z < 50f && d < 7f) continue; // keep the view of the rise open
                var here = new Vector2(x, z);
                if (placed.Exists(p => (p - here).magnitude < 3.6f)) continue;
                placed.Add(here);
                x = Mathf.Floor(x) + 0.5f; z = Mathf.Floor(z) + 0.5f;
                var t = (GameObject)PrefabUtility.InstantiatePrefab(rng.Next(5) == 0 ? warm : green, trees);
                t.transform.SetLocalPositionAndRotation(new Vector3(x, BlockY(x, z) - 0.05f, z), Quaternion.Euler(0, rng.Next(4) * 90, 0));
                t.transform.localScale = Vector3.one * (0.85f + rng.Next(4) * 0.12f);
            }

            var tuft = new MeshForge { tiles = 1f };
            for (int i = 0; i < 700; i++)
            {
                float x = R(-18, 18), z = R(-12, 92);
                if (IsTrail(x, z) || IsTrail(x + 0.3f, z) || IsTrail(x - 0.3f, z) || IsYard(x, z) || IsSandBank(x, z) || Lake(x, z) > 0f) continue;
                float y = BlockY(x, z), s = R(0.12f, 0.3f);
                if (Mathf.Abs(x - Mathf.Round(x)) < 0.14f || Mathf.Abs(z - Mathf.Round(z)) < 0.14f) continue;
                tuft.Box(x, y + s / 2, z, 0.06f, s, 0.06f, M["leaves"]).Box(x + 0.07f, y + s * 0.35f, z + 0.05f, 0.06f, s * 0.7f, 0.06f, M["leaves"]);
                if (i % 5 == 0) tuft.Box(x, y + s + 0.04f, z, 0.1f, 0.08f, 0.1f, M["petal"]);
            }
            tuft.Build("Tufts and flowers", parent);

            var cloud = new MeshForge { tiles = 0.25f };
            for (int i = 0; i < 11; i++)
            {
                float x = R(-90, 90), z = R(10, 170), y = R(34, 46);
                cloud.Box(x, y, z, R(12, 20), 2, R(7, 11), M["cloud"]).Box(x + R(-4, 4), y + 1.6f, z + 1, R(6, 10), 2, R(4, 6), M["cloud"]);
            }
            var cl = cloud.Build("Clouds", parent);
            cl.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // A low fence along both sides of the trail start, to point the way.
            var fence = new MeshForge();
            foreach (int s in new[] { -1, 1 })
                for (float z = 8f; z < 15f; z += 2f)
                {
                    float a = TrailX(z) + s * 2.6f, b = TrailX(z + 2f) + s * 2.6f;
                    float ya = BlockY(a, z), yb = BlockY(b, z + 2f);
                    fence.Box(a, ya + 0.45f, z, 0.14f, 0.9f, 0.14f, M["plank_dark"]);
                    if (z < 13f)
                    {
                        fence.Beam(new Vector3(a, ya + 0.72f, z), new Vector3(b, yb + 0.72f, z + 2f), 0.06f, 0.12f, M["plank"]);
                        fence.Beam(new Vector3(a, ya + 0.4f, z), new Vector3(b, yb + 0.4f, z + 2f), 0.06f, 0.12f, M["plank"]);
                    }
                }
            fence.Build("Trail fence", parent, true);
        }

        // ---------- effects ----------

        static ParticleSystem Voxels(GameObject go, Color a, Color b, int burst, float speed, float size, float life, float gravity)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f; main.loop = burst == 0; main.playOnAwake = burst > 0;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = burst == 0 ? 14f : 0f;
            if (burst > 0) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.08f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            r.alignment = ParticleSystemRenderSpace.World;
            r.sharedMaterial = M["voxel_particle"];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static void Effect(string name, Color a, Color b, int count, float speed, float size, float life, float gravity, float ring, float light)
        {
            var go = new GameObject(name);
            Voxels(go, a, b, count, speed, size, life, gravity);
            var fx = go.AddComponent<BurstEffect>();
            fx.life = life + 0.2f;
            if (ring > 0f)
            {
                var s = new GameObject("Ring").AddComponent<SpriteRenderer>();
                s.sprite = ArtForge.SpriteAsset("ring");
                s.transform.SetParent(go.transform, false);
                s.transform.localScale = Vector3.one * 0.1f;
                fx.ring = s; fx.ringSize = ring;
            }
            if (light > 0f)
            {
                var l = new GameObject("Flash").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.type = LightType.Point; l.range = 4f; l.color = new Color(1f, 0.85f, 0.55f); l.intensity = light;
                fx.flash = l; fx.flashIntensity = light;
            }
            SavePrefab(go, "Effects/" + name);
        }

        static BurstEffect Fx(string name) => Prefab("Effects/" + name).GetComponent<BurstEffect>();

        static void BuildEffects()
        {
            Color C(string h) => ArtForge.Hex(h);
            Effect("Fuse burst", C("fff3c4"), C("ffb84d"), 26, 3.2f, 0.05f, 0.5f, 0.8f, 1.1f, 6f);
            Effect("Complete burst", C("8ce6e0"), C("ffd166"), 80, 5f, 0.08f, 1f, 1f, 3f, 10f);
            Effect("Confetti", C("db5d2c"), C("8ce6e0"), 130, 8f, 0.11f, 2.2f, 1f, 0f, 0f);
            Effect("Rock chips", C("80868b"), C("c46a3b"), 9, 2.4f, 0.07f, 0.45f, 1.6f, 0f, 0f);
            Effect("Sand puff", C("dcc591"), C("e8d4a6"), 11, 1.7f, 0.07f, 0.4f, 1.2f, 0f, 0f);
            Effect("Rubber bits", C("2b2e33"), C("555a63"), 8, 2f, 0.06f, 0.4f, 1.4f, 0f, 0f);
        }

        // ---------- gathering ----------

        static void GatherPrefab(string name, MeshForge mesh, string item, int hits, string verb, string fx, bool soft, Vector3 c, Vector3 size)
        {
            var root = new GameObject(name);
            var vis = mesh.Build("Node_" + name, root.transform);
            var n = root.AddComponent<GatherNode>();
            n.gives = Items[item]; n.hitsNeeded = hits; n.verb = verb; n.hitEffect = Fx(fx); n.soundsSoft = soft;
            n.visual = vis; n.hitCollider = BoxCol(root, c, size);
            SavePrefab(root, "World/" + name);
        }

        static void Place(string prefab, Transform parent, float x, float y, float z, float yaw)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("World/" + prefab), parent);
            g.transform.SetLocalPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
        }

        static void BuildGathering(Transform parent)
        {
            var f = new MeshForge();
            f.Box(0, 0.28f, 0, 0.62f, 0.56f, 0.62f, M["ore_rock"]).Box(-0.2f, 0.62f, 0.1f, 0.24f, 0.2f, 0.26f, M["ore_raw"]).Box(-0.33f, 0.3f, -0.1f, 0.14f, 0.24f, 0.26f, M["ore_raw"]);
            GatherPrefab("Iron ore rock", f, "ore", 3, "Chip", "Rock chips", false, new Vector3(-0.03f, 0.33f, 0), new Vector3(0.72f, 0.7f, 0.66f));
            f = new MeshForge();
            f.Box(0, 0.09f, 0, 0.9f, 0.18f, 0.9f, M["sand"]).Box(0.03f, 0.25f, -0.02f, 0.6f, 0.16f, 0.6f, M["sand"]).Box(0, 0.39f, 0, 0.3f, 0.14f, 0.3f, M["sand"]);
            GatherPrefab("Sand pile", f, "sand", 2, "Dig", "Sand puff", true, new Vector3(0, 0.22f, 0), new Vector3(0.85f, 0.46f, 0.85f));
            f = new MeshForge();
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0, 0, 25f + i * 32f);
                f.Box(q * new Vector3(0.28f, 0, 0) + new Vector3(0, 0.06f, 0), new Vector3(0.09f, 0.19f, 0.16f), M["rubber"], q);
            }
            f.Box(0.1f, 0.04f, 0.18f, 0.4f, 0.08f, 0.16f, M["rubber"]);
            GatherPrefab("Torn rubber", f, "rubber", 1, "Grab", "Rubber bits", true, new Vector3(0, 0.2f, 0.05f), new Vector3(0.74f, 0.42f, 0.46f));

            // Iron: a rocky outcrop on the right side of the yard.
            var iron = Empty("Iron deposit", parent, Vector3.zero);
            var rock = new MeshForge { tiles = 1f };
            rock.Box(11.5f, 1f, 2.5f, 2.6f, 2f, 7f, M["stone"]).Box(11.8f, 2.4f, 2f, 2f, 1f, 4f, M["stone"]).Box(12f, 3.2f, 1.5f, 1f, 0.8f, 2f, M["stone"]);
            rock.Box(10.2f, 0.3f, 2.4f, 0.9f, 0.6f, 5.4f, M["stone"]).Box(11f, 0.5f, 6.4f, 1f, 1f, 1f, M["stone"]).Box(10.6f, 0.4f, -1.4f, 1f, 0.8f, 0.9f, M["stone"]);
            rock.Build("Iron_outcrop", iron, true);
            for (int i = 0; i < 6; i++) Place("Iron ore rock", iron, 9.35f + (i % 2) * 0.1f, 0f, -0.3f + i * 1.05f, 0f);
            for (int i = 0; i < 5; i++) Place("Iron ore rock", iron, 10.0f, 0.6f, 0.3f + i * 1.05f, 0f);
            Signpost(parent, new Vector3(9.5f, 0, -2.2f), 35f, "Iron", "ore");

            // Sand: a bank on the left.
            var sand = Empty("Sand bank", parent, Vector3.zero);
            Vector2[] s = { new Vector2(-8.9f, -5.2f), new Vector2(-10f, -4.3f), new Vector2(-10.2f, -5.8f), new Vector2(-9f, -6.6f), new Vector2(-11.4f, -5f), new Vector2(-11.2f, -6.7f), new Vector2(-10.1f, -7.3f) };
            foreach (var p in s) Place("Sand pile", sand, p.x, BlockY(p.x, p.y), p.y, (p.x * 37f) % 90f);
            Signpost(parent, new Vector3(-7.4f, 0, -3.4f), -35f, "Sand", "sand");

            // Rubber: a scrap heap near the front right.
            var scrap = Empty("Rubber scrap heap", parent, Vector3.zero);
            var c = new MeshForge();
            c.Box(9.3f, 0.12f, -5.6f, 3f, 0.24f, 2.4f, M["plank_dark"]).Box(10.7f, 0.5f, -5.6f, 0.12f, 1f, 2.4f, M["plank"]).Box(9.3f, 0.4f, -4.46f, 3f, 0.8f, 0.12f, M["plank"]);
            c.Build("Scrap_pen", scrap, true);
            Vector2[] r = { new Vector2(8.2f, -6.2f), new Vector2(9.1f, -6.3f), new Vector2(10f, -6.1f), new Vector2(8.3f, -5.2f), new Vector2(9.2f, -5.3f), new Vector2(10.1f, -5.2f) };
            for (int i = 0; i < r.Length; i++) Place("Torn rubber", scrap, r[i].x, 0.24f, r[i].y, i * 50f);
            Signpost(parent, new Vector3(10.4f, 0, -4.1f), 35f, "Rubber", "rubber");
        }

        // ---------- machines ----------

        static Station MakeStation(GameObject root, StationKind kind, string name, string purpose, params string[] recipes)
        {
            var s = root.AddComponent<Station>();
            s.kind = kind; s.stationName = name; s.purpose = purpose; s.recipes = Recipes(recipes);
            s.slots = new PartSlot[0];
            return s;
        }

        static AudioSource Loop(GameObject go, string clip, float volume)
        {
            var a = go.AddComponent<AudioSource>();
            a.clip = SoundForge.Clip(clip); a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.volume = volume; a.minDistance = 2f; a.maxDistance = 22f;
            return a;
        }

        static void BuildFurnace(Transform parent, Vector3 pos)
        {
            var root = Empty("Furnace", parent, pos).gameObject;
            var f = new MeshForge { tiles = 1.5f };
            // Walls around a hollow mouth that faces the yard (-z).
            f.Box(0, 0.15f, 0, 2f, 0.3f, 1.7f, M["stone"]);
            f.Box(-0.68f, 1f, 0, 0.44f, 1.4f, 1.4f, M["brick"]).Box(0.68f, 1f, 0, 0.44f, 1.4f, 1.4f, M["brick"]);
            f.Box(0, 1f, 0.5f, 0.92f, 1.4f, 0.4f, M["brick"]).Box(0, 1.5f, -0.15f, 0.92f, 0.4f, 1.1f, M["brick"]).Box(0, 0.42f, -0.15f, 0.92f, 0.24f, 1.1f, M["stone"]);
            f.Box(0, 1.82f, 0, 1.5f, 0.24f, 1.2f, M["stone"]).Box(0, 2.1f, 0.1f, 1f, 0.36f, 0.8f, M["brick"]);
            f.Box(0, 2.9f, 0.2f, 0.56f, 1.3f, 0.56f, M["brick"]).Box(0, 3.6f, 0.2f, 0.7f, 0.16f, 0.7f, M["stone"]);
            f.Box(0, 1.34f, -0.72f, 1.04f, 0.1f, 0.08f, M["dark_steel"]).Box(-0.5f, 0.95f, -0.72f, 0.08f, 0.86f, 0.08f, M["dark_steel"]).Box(0.5f, 0.95f, -0.72f, 0.08f, 0.86f, 0.08f, M["dark_steel"]);
            f.Build("Furnace_body", root.transform, true);

            var station = MakeStation(root, StationKind.Furnace, "Furnace", "Melts ore into ingots, and sand into glass", "Iron ingot", "Glass");

            var glow = Empty("Fire", root.transform, Vector3.zero).gameObject;
            var g = new MeshForge();
            g.Box(0, 0.6f, 0.05f, 0.88f, 0.12f, 0.5f, M["glow"]).Box(0, 0.92f, 0.28f, 0.88f, 0.75f, 0.04f, M["glow"]);
            g.Build("Furnace_fire", glow.transform);
            var lamp = new GameObject("Fire light").AddComponent<Light>();
            lamp.transform.SetParent(glow.transform, false);
            lamp.transform.localPosition = new Vector3(0, 0.95f, -0.9f);
            lamp.type = LightType.Point; lamp.range = 6f; lamp.intensity = 9f; lamp.color = new Color(1f, 0.6f, 0.25f);

            var smoke = Empty("Smoke", root.transform, new Vector3(0, 3.8f, 0.2f)).gameObject;
            var ps = Voxels(smoke, ArtForge.Hex("9aa0a4"), ArtForge.Hex("c9cdd0"), 0, 1.1f, 0.3f, 2.4f, -0.08f);
            var em = ps.emission; em.rateOverTime = 7f;

            // Tray on the right for finished ingots and glass.
            var tray = Empty("Output tray", root.transform, new Vector3(1.7f, 0, -0.1f));
            var t = new MeshForge();
            t.Box(0, 0.74f, 0, 1.1f, 0.08f, 1.1f, M["dark_steel"]).Box(0, 0.82f, 0.52f, 1.1f, 0.1f, 0.06f, M["steel"]).Box(0, 0.82f, -0.52f, 1.1f, 0.1f, 0.06f, M["steel"]);
            t.Box(0.52f, 0.82f, 0, 0.06f, 0.1f, 1f, M["steel"]);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) t.Box(a * 0.46f, 0.35f, b * 0.46f, 0.1f, 0.7f, 0.1f, M["plank_dark"]);
            t.Build("Furnace_tray", tray);
            BoxCol(tray.gameObject, new Vector3(0, 0.5f, 0), new Vector3(1.1f, 1f, 1.1f));
            var mt = tray.gameObject.AddComponent<MaterialTray>();
            var spots = new List<Transform>();
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 6; i++)
                    spots.Add(Empty("Spot", tray, new Vector3(-0.33f + i % 3 * 0.33f, 0.78f + layer * 0.085f, -0.22f + i / 3 * 0.4f), Quaternion.Euler(0, layer * 90, 0)));
            mt.spots = spots.ToArray();
            station.tray = mt;

            var v = root.AddComponent<StationVisuals>();
            v.station = station; v.workingOnly = new[] { glow }; v.flickerLight = lamp; v.workingParticles = ps;
            v.workingLoop = Loop(root, "furnace_loop", 0.7f);
            v.inputSpot = Empty("Input spot", root.transform, new Vector3(0, 0.68f, -0.3f), Quaternion.Euler(0, 30, 0));
            v.inputSpot.localScale = Vector3.one * 1.5f;
            StationSign(v, "Furnace", new Vector3(0, 2.55f, -1f));
            BoardFor(station, root.transform, new Vector3(-2.1f, 1.45f, 0.1f), Quaternion.Euler(0, -14, 0), 2);
        }

        static void BuildWorkbench(Transform parent, Vector3 pos)
        {
            var root = Empty("Workbench", parent, pos).gameObject;
            const float top = 0.95f;
            var f = new MeshForge();
            f.Box(0, top - 0.06f, 0, 3.6f, 0.12f, 1.3f, M["plank"]);
            f.Box(0, 0.3f, 0.1f, 3.3f, 0.06f, 1f, M["plank_dark"]);
            foreach (float x in new[] { -1.68f, 0f, 1.68f }) foreach (int b in new[] { -1, 1 }) f.Box(x, 0.42f, b * 0.53f, 0.14f, 0.84f, 0.14f, M["plank_dark"]);
            f.Box(0, 1.75f, 0.72f, 3.6f, 1.6f, 0.08f, M["pegboard"]).Box(0, 2.58f, 0.72f, 3.72f, 0.1f, 0.14f, M["plank_dark"]);
            foreach (int s in new[] { -1, 1 }) f.Box(s * 1.82f, 1.3f, 0.72f, 0.12f, 2.6f, 0.14f, M["plank_dark"]);
            // Pegs for tyres.
            foreach (float x in new[] { -0.75f, 0.1f }) f.Box(x, 2.13f, 0.6f, 0.06f, 0.06f, 0.22f, M["dark_steel"]);
            // The press: an anvil block, a post and an arm.
            f.Box(-1.25f, top + 0.06f, 0f, 0.5f, 0.12f, 0.42f, M["dark_steel"]).Box(-1.62f, top + 0.4f, 0.05f, 0.14f, 0.8f, 0.2f, M["steel"]).Box(-1.4f, top + 0.76f, 0.02f, 0.56f, 0.12f, 0.16f, M["steel"]);
            f.Build("Workbench_body", root.transform, true);

            var head = new MeshForge();
            head.Box(0, 0.12f, 0, 0.07f, 0.3f, 0.07f, M["steel"]).Box(0, -0.07f, 0, 0.26f, 0.12f, 0.24f, M["paint"]);
            var tool = head.Build("Workbench_press", root.transform);
            tool.transform.localPosition = new Vector3(-1.25f, top + 0.62f, 0f);

            var station = MakeStation(root, StationKind.Workbench, "Workbench", "Shapes ingots, rubber and glass into bicycle parts",
                "Bicycle frame", "Handlebars", "Wheel rim", "Tyre", "Reflector");

            Transform Slot(string n, float x, float y, float z, Quaternion q) => Empty(n, root.transform, new Vector3(x, y, z), q);
            var flat = Quaternion.Euler(0, 0, 90);
            station.slots = new[]
            {
                new PartSlot { accepts = new[] { PartType.Frame }, place = Slot("Frame space", 0.95f, top - 0.15f, 0.47f, Quaternion.Euler(0, 90, 0)) },
                new PartSlot { accepts = new[] { PartType.Rim }, place = Slot("Rim space 1", 0.0f, top + 0.05f, -0.22f, flat) },
                new PartSlot { accepts = new[] { PartType.Rim }, place = Slot("Rim space 2", 0.8f, top + 0.05f, -0.22f, flat) },
                new PartSlot { accepts = new[] { PartType.Tyre }, place = Slot("Tyre peg 1", -0.75f, 1.85f, 0.6f, Quaternion.Euler(0, 90, 0)) },
                new PartSlot { accepts = new[] { PartType.Tyre }, place = Slot("Tyre peg 2", 0.1f, 1.85f, 0.6f, Quaternion.Euler(0, 90, 0)) },
                new PartSlot { accepts = new[] { PartType.Handlebars }, place = Slot("Handlebar space", 1.4f, top + 0.01f, -0.38f, Quaternion.Euler(0, 180, 0)) },
                new PartSlot { accepts = new[] { PartType.Reflector }, place = Slot("Reflector space", -0.72f, top + 0.02f, -0.4f, Quaternion.Euler(90, 0, 0)) },
            };

            var sparks = Empty("Sparks", root.transform, new Vector3(-1.25f, top + 0.2f, 0)).gameObject;
            var ps = Voxels(sparks, ArtForge.Hex("fff3c4"), ArtForge.Hex("ffb84d"), 0, 1.8f, 0.04f, 0.45f, 1f);
            var v = root.AddComponent<StationVisuals>();
            v.station = station; v.workingOnly = new GameObject[0]; v.workingParticles = ps; v.movingTool = tool.transform;
            v.toolTravel = 0.26f; v.toolSpeed = Mathf.PI / 0.35f;
            v.workingLoop = Loop(root, "bench_loop", 0.6f);
            v.inputSpot = Slot("Input spot", -1.25f, top + 0.12f, 0, Quaternion.identity);
            StationSign(v, "Workbench", new Vector3(0, 2.98f, -0.2f));
            BoardFor(station, root.transform, new Vector3(2.75f, 1.45f, 0.5f), Quaternion.Euler(0, 14, 0), 5);

            // A small lean-to roof over the bench.
            var r = new MeshForge { tiles = 1f };
            for (int i = 0; i < 5; i++) r.Box(0, 3.55f + i * 0.12f, 1.15f - i * 0.5f, 5f, 0.12f, 0.56f, M["roof"]);
            foreach (int s in new[] { -1, 1 }) r.Box(s * 2.2f, 1.77f, 1.1f, 0.2f, 3.55f, 0.2f, M["bark"]).Beam(new Vector3(s * 2.2f, 2.3f, 1.1f), new Vector3(s * 2.2f, 3.7f, -0.2f), 0.15f, 0.15f, M["bark"]).Beam(new Vector3(s * 2.2f, 3.46f, 1.1f), new Vector3(s * 2.2f, 3.96f, -0.95f), 0.16f, 0.16f, M["bark"]);
            r.Build("Workshop_roof", root.transform, true);
        }

        static BikeStand BuildStand(Transform parent, Vector3 pos, float yaw)
        {
            var root = Empty("Bicycle stand", parent, pos, Quaternion.Euler(0, yaw, 0)).gameObject;
            const float lift = 0.36f;
            var f = new MeshForge();
            f.Box(0, 0.04f, -0.05f, 1.5f, 0.08f, 1.9f, M["plank_dark"]).Box(0, 0.1f, -0.05f, 0.9f, 0.05f, 1.3f, M["plank"]);
            // A post on the left side, with an arm that grips the frame just above the pedals.
            Vector3 grip = Vector3.Lerp(Bracket, SeatTop, 0.5f) + Vector3.up * lift;
            f.Box(-0.42f, 0.55f, grip.z, 0.13f, 1.0f, 0.13f, M["steel"]);
            f.Box(-0.22f, grip.y, grip.z, 0.36f, 0.08f, 0.08f, M["steel"]);
            f.Box(-0.05f, grip.y, grip.z, 0.04f, 0.16f, 0.14f, M["paint"]);
            f.Box(-0.42f, 1.08f, grip.z, 0.18f, 0.07f, 0.18f, M["paint"]);
            f.Build("Stand_body", root.transform, true);

            var block = Empty("Walk-around space", root.transform, Vector3.zero).gameObject;
            block.layer = BlockerLayer;
            BoxCol(block, new Vector3(0, 0.8f, 0), new Vector3(0.45f, 1.6f, 1.8f));

            var p = Empty("Point: Bicycle stand", root.transform, new Vector3(0, lift, 0)).gameObject.AddComponent<AttachPoint>();
            Socket(p, "Bicycle stand", PartType.Frame, 1.1f, null);
            p.expectedItem = Items["frame"];
            p.marker.transform.localPosition = new Vector3(0, 0.62f, 0);

            var stand = root.AddComponent<BikeStand>();
            stand.framePoint = p;
            stand.bicyclePrefab = Prefab("Bicycle").GetComponent<Bicycle>();
            return stand;
        }

        static void BuildBicyclePrefab()
        {
            var root = new GameObject("Bicycle");
            root.layer = PlayerLayer;
            var cc = root.AddComponent<CharacterController>();
            cc.radius = 0.32f; cc.height = 1.3f; cc.center = new Vector3(0, 0.7f, 0); cc.stepOffset = 0.5f; cc.slopeLimit = 55f; cc.skinWidth = 0.04f;
            var b = root.AddComponent<Bicycle>();
            b.visual = Empty("Visual", root.transform, Vector3.zero);
            b.riderEye = Empty("Rider eyes", b.visual, new Vector3(0, 1.6f, -0.32f));
            b.rollingLoop = Loop(root, "ride_loop", 0f);
            b.rollingLoop.playOnAwake = true;
            b.groundMask = 1;
            SavePrefab(root, "Bicycle");
        }

        static void BuildFinish(Transform parent, Hud hud)
        {
            const float z = 77f;
            var t = Empty("Trail end", parent, new Vector3(TrailX(z), TrailY(z), z));
            var f = new MeshForge();
            foreach (int s in new[] { -1, 1 }) f.Box(s * 2.5f, 1.8f, 0, 0.3f, 3.8f, 0.3f, M["bark"]);
            f.Box(0, 3.55f, 0, 5.6f, 0.26f, 0.26f, M["bark"]).Box(0, 3.05f, 0, 4.2f, 0.7f, 0.08f, M["cloth"]);
            f.Build("Finish_arch", t, true);
            var c = WorldCanvas("Words", t, new Vector3(0, 3.05f, -0.06f), Quaternion.identity, new Vector2(700, 130), 0.005f);
            Pic(Stretch("Back", c.transform), "panel", Color.white, true, 4f);
            Label(Stretch("Text", c.transform), "Trail end", 70, TextAnchor.MiddleCenter, Cream);
            var trig = BoxCol(t.gameObject, new Vector3(0, 1.5f, 0), new Vector3(5f, 4f, 1.2f));
            trig.isTrigger = true;
            t.gameObject.layer = BlockerLayer;
            var fin = t.gameObject.AddComponent<TrailFinish>();
            fin.hud = hud; fin.effect = Fx("Confetti");
            fin.effectSpots = new[] { Empty("Confetti left", t, new Vector3(-2.2f, 3f, 1f)), Empty("Confetti right", t, new Vector3(2.2f, 3f, 1f)) };
        }
    }
}
