using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>Draws every texture, icon and letter in the prototype, pixel by pixel.</summary>
    public static class ArtForge
    {
        public const string Root = "Assets/Fuseblock/Art/";

        public static Color32 Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out Color c);
            return c;
        }

        static Color32 Shade(Color32 c, float k) => new Color32(
            (byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        // ---------- surface textures ----------

        public static Texture2D Surface(string name, Func<int, int, System.Random, Color32> paint, int size = 16)
        {
            var rng = new System.Random(name.GetHashCode() & 0xffff);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = paint(x, y, rng);
            return Save("Textures/" + name, px, size, size, false);
        }

        static Func<int, int, System.Random, Color32> Speckle(string basis, float spread, params string[] flecks)
        {
            Color32 b = Hex(basis);
            return (x, y, r) =>
            {
                if (flecks.Length > 0 && r.NextDouble() < 0.12) return Hex(flecks[r.Next(flecks.Length)]);
                return Shade(b, 1f + (float)(Math.Round(r.NextDouble() * 4) / 4 - 0.5) * spread);
            };
        }

        public static void DrawAllSurfaces()
        {
            Surface("grass_a", Speckle("6f8f50", 0.16f, "7f9f5b", "62824a"));
            Surface("grass_b", Speckle("698a4e", 0.2f, "86a563", "5b7a45"));
            var dirt = Speckle("7b5d45", 0.2f, "6a4f3b", "8d6d52");
            Surface("dirt", dirt);
            int[] fringe = { 3, 4, 3, 2, 3, 5, 4, 3, 2, 3, 4, 4, 3, 2, 4, 3 };
            var grass = Speckle("6f8f50", 0.16f, "7f9f5b");
            Surface("grass_side", (x, y, r) => y >= 16 - fringe[x] ? grass(x, y, r) : dirt(x, y, r));
            Surface("trail", Speckle("b3986f", 0.12f, "c4aa82", "9f845e", "8f8577"));
            Surface("sand", Speckle("dcc591", 0.09f, "e8d4a6", "cdb37d"));
            var stone = Speckle("80868b", 0.14f, "71777d", "8f959a");
            Surface("stone", (x, y, r) => (x * 5 + y * 3) % 23 == 0 ? Hex("676d73") : stone(x, y, r));
            Surface("ore_rock", (x, y, r) =>
            {
                int cx = (x / 5) * 5 + 2, cy = (y / 5) * 5 + 2;
                bool blob = ((x / 5) + (y / 5) * 2) % 3 != 0 && Math.Abs(x - cx) + Math.Abs(y - cy) <= 2;
                if (!blob) return Shade(stone(x, y, r), 0.82f);
                return y > cy ? Hex("e0925a") : r.NextDouble() < 0.4 ? Hex("a3522f") : Hex("c46a3b");
            });
            Surface("ore_raw", Speckle("8e5a41", 0.22f, "d98850", "c46a3b", "6d6a6b"));
            Surface("ingot", (x, y, r) => y > 12 ? Hex("eef2f3") : y < 3 ? Hex("98a2a9") : x % 8 == 0 ? Hex("b7c0c6") : Hex("cfd6da"));
            Surface("steel", (x, y, r) => y % 8 == 7 ? Hex("bcc4c9") : y % 8 == 0 ? Hex("858e95") : Shade(Hex("a1aab0"), 1f + (float)r.NextDouble() * 0.06f));
            Surface("dark_steel", (x, y, r) => y % 8 == 7 ? Hex("666f77") : Shade(Hex("4a5259"), 1f + (float)r.NextDouble() * 0.1f));
            Surface("paint", (x, y, r) => y % 8 == 6 ? Hex("f38b50") : y % 8 == 0 ? Hex("b4441f") : Shade(Hex("db5d2c"), 1f + (float)r.NextDouble() * 0.05f));
            Surface("rubber", (x, y, r) => (x + y) % 4 == 0 ? Hex("41454c") : Shade(Hex("2b2e33"), 1f + (float)r.NextDouble() * 0.15f));
            Surface("plank", (x, y, r) => y % 4 == 0 ? Hex("7d5737") : (x + (y / 4) * 7) % 16 == 0 ? Hex("84603e") : Shade(Hex("aa7e52"), 0.96f + (float)r.NextDouble() * 0.1f));
            Surface("plank_dark", (x, y, r) => y % 4 == 0 ? Hex("46342a") : (x + (y / 4) * 7) % 16 == 0 ? Hex("4c382c") : Shade(Hex("6a4f3c"), 0.95f + (float)r.NextDouble() * 0.12f));
            Surface("brick", (x, y, r) =>
            {
                int row = y / 4;
                bool mortar = y % 4 == 0 || (x + row % 2 * 4) % 8 == 0;
                return mortar ? Hex("5b4b48") : Shade(Hex(row % 3 == 0 ? "93675a" : "855a4e"), 0.95f + (float)r.NextDouble() * 0.12f);
            });
            Surface("pegboard", (x, y, r) => x % 4 == 2 && y % 4 == 2 ? Hex("6b5a42") : Hex("c0a277"));
            Surface("roof", (x, y, r) => y % 4 == 0 ? Hex("3f535f") : (x + y / 4 * 4) % 8 == 0 ? Hex("4b616e") : Shade(Hex("5c7482"), 0.95f + (float)r.NextDouble() * 0.1f));
            Surface("leather", (x, y, r) => y == 13 && x % 3 != 0 ? Hex("c79b6a") : Shade(Hex("6e4429"), 0.94f + (float)r.NextDouble() * 0.14f));
            Surface("leaves", Speckle("4f7a46", 0.26f, "66935a", "3e6439"));
            Surface("leaves_warm", Speckle("a58a3e", 0.24f, "bfa552", "86702f"));
            Surface("bark", (x, y, r) => x % 4 == 0 ? Hex("4a382b") : Shade(Hex("654d3a"), 0.92f + (float)r.NextDouble() * 0.16f));
            Surface("glow", (x, y, r) => { float n = (float)r.NextDouble(); return n > 0.7f ? Hex("fff0a6") : n > 0.35f ? Hex("ffb63f") : Hex("f4762a"); });
            Surface("glass", (x, y, r) =>
            {
                bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                bool shine = x + y == 12 || x + y == 13 || x + y == 20;
                Color32 c = edge ? Hex("e6fbfa") : shine ? Hex("f7ffff") : Hex("a8dedd");
                c.a = (byte)(edge ? 235 : shine ? 220 : 125);
                return c;
            });
            Surface("reflector", (x, y, r) => (x % 4 == 0 || y % 4 == 0) ? Hex("8f1620") : (x % 4 + y % 4) > 5 ? Hex("ff7a5c") : Hex("dc2f34"));
            Surface("water", (x, y, r) => { Color32 c = (y % 8 == 3 && (x + y) % 9 < 5) ? Hex("a5d6dc") : Hex("5d9fb0"); c.a = 190; return c; });
            Surface("cloth", (x, y, r) => ((x / 4) + (y / 4)) % 2 == 0 ? Hex("db5d2c") : Hex("f1e4c8"));
            Surface("cloud", (x, y, r) => Shade(Hex("f5f5f0"), 0.98f + (float)r.NextDouble() * 0.03f));
            Surface("petal", (x, y, r) => r.NextDouble() < 0.3 ? Hex("f7e9a8") : Hex("f0d978"));
            Surface("white", (x, y, r) => new Color32(255, 255, 255, 255), 4);
        }

        // ---------- saving ----------

        public static Texture2D Save(string name, Color32[] px, int w, int h, bool sprite, Vector4 border = default, int ppu = 100)
        {
            string path = Root + name + ".png";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = !sprite;
            imp.wrapMode = sprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.npotScale = TextureImporterNPOTScale.None;
            if (sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.spriteBorder = border;
                var s = new TextureImporterSettings();
                imp.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(s);
            }
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Sprite SpriteAsset(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Sprites/" + name + ".png");

        // ---------- interface sprites ----------

        static Sprite FromRows(string name, Dictionary<char, Color32> key, string[] rows, int ppu = 100, Vector4 border = default)
        {
            int h = rows.Length, w = rows[0].Length;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[(h - 1 - y) * w + x] = key.TryGetValue(rows[y][x], out Color32 c) ? c : new Color32(0, 0, 0, 0);
            Save("Sprites/" + name, px, w, h, true, border, ppu);
            return SpriteAsset(name);
        }

        static void KeyCap(string name, string letters)
        {
            int textW = -1;
            foreach (char ch in letters) textW += PixelFont.Width(ch) + 1;
            int w = Mathf.Max(15, textW + 8), h = 16;
            var px = new Color32[w * h];
            Color32 edge = Hex("2b2f36"), face = Hex("f1e9d8"), low = Hex("b9ab90");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool corner = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    bool rim = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                    px[y * w + x] = corner ? new Color32(0, 0, 0, 0) : rim ? edge : y < 4 ? low : face;
                }
            int cx = (w - textW) / 2;
            foreach (char ch in letters)
            {
                PixelFont.Stamp(px, w, cx, 6, ch, edge);
                cx += PixelFont.Width(ch) + 1;
            }
            Save("Sprites/" + name, px, w, h, true);
        }

        public static void DrawInterface()
        {
            KeyCap("key_e", "E"); KeyCap("key_f", "F"); KeyCap("key_q", "Q");
            var k = new Dictionary<char, Color32>
            {
                { '#', Hex("2b2f36") }, { 'w', Hex("f1e9d8") }, { 'l', Hex("b9ab90") }, { 'o', Hex("db5d2c") },
                { 'y', Hex("ffd166") }, { 'W', new Color32(255, 255, 255, 255) }, { 'd', Hex("242a33") }, { 'b', Hex("4c5966") },
                { 'c', Hex("8ce6e0") }
            };
            FromRows("key_mouse", k, new[] {
                "...#######...", "..#ooo#www#..", ".#oooo#wwww#.", ".#oooo#wwww#.", ".#oooo#wwww#.", ".#oooo#wwww#.",
                ".###########.", ".#wwwwwwwww#.", ".#wwwwwwwww#.", ".#wwwwwwwww#.", ".#wwwwwwwww#.", ".#wwwwwwwww#.",
                ".#lwwwwwwwl#.", "..#llwwwll#..", "...#######..." });
            FromRows("warning", k, new[] {
                ".......#.......", "......#y#......", "......#y#......", ".....#yyy#.....", ".....#y#y#.....", "....#yy#yy#....",
                "....#yy#yy#....", "...#yyy#yyy#...", "...#yyy#yyy#...", "..#yyyyyyyyy#..", "..#yyyy#yyyy#..", ".#yyyyyyyyyyy#.", ".#############." });
            FromRows("crosshair", k, new[] { "..#..", ".#W#.", "#WWW#", ".#W#.", "..#.." });
            FromRows("arrow", k, new[] { "......W...", "......WW..", "WWWWWWWWW.", "WWWWWWWWWW", "WWWWWWWWW.", "......WW..", "......W..." });
            FromRows("marker", k, new[] {
                "...#####...", "..#ccccc#..", ".#cc###cc#.", "#ccc#W#ccc#", "#c###W###c#", "#c#WWWWW#c#", "#c###W###c#", "#ccc#W#ccc#", ".#cc###cc#.", "..#ccccc#..", "...#####..." }, 11);
            FromRows("panel", k, new[] {
                "..########..", ".#bbbbbbbb#.", "#bddddddddb#", "#bddddddddb#", "#bddddddddb#", "#bddddddddb#", "#bddddddddb#", "#bddddddddb#",
                "#bddddddddb#", "#bddddddddb#", ".#bbbbbbbb#.", "..########.." }, 100, new Vector4(4, 4, 4, 4));
            FromRows("button", k, new[] {
                ".##########.", "#WWWWWWWWWW#", "#WWWWWWWWWW#", "#WWWWWWWWWW#", "#WWWWWWWWWW#", "#WWWWWWWWWW#", "#WWWWWWWWWW#", "#WWWWWWWWWW#",
                "#llllllllll#", ".##########." }, 100, new Vector4(3, 3, 3, 3));
            FromRows("block", k, new[] { "WWWW", "WWWW", "WWWW", "WWWW" });

            // The ring that grows when parts fuse.
            int n = 24;
            var ring = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - 11.5f, y - 11.5f).magnitude;
                    ring[y * n + x] = d < 11.6f && d > 9.4f ? Hex("fff3c4") : d <= 9.4f && d > 8.4f ? Hex("ffb84d") : new Color32(0, 0, 0, 0);
                }
            Save("Sprites/ring", ring, n, n, true, default, n);
        }

        // ---------- icons photographed from the real 3D models ----------

        /// <summary>Takes a tiny 32 pixel photo of a model and gives it a dark outline.</summary>
        public static Sprite PhotographIcon(string name, GameObject prefab, Vector3 modelEuler)
        {
            const int n = 32;
            var model = UnityEngine.Object.Instantiate(prefab, Vector3.zero, Quaternion.Euler(modelEuler));
            foreach (var sr in model.GetComponentsInChildren<SpriteRenderer>()) sr.enabled = false;
            // See-through materials would show the backdrop, so use a solid copy for the photo.
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i].renderQueue < 3000) continue;
                    var solidCopy = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    solidCopy.SetTexture("_BaseMap", mats[i].GetTexture("_BaseMap"));
                    mats[i] = solidCopy;
                }
                r.sharedMaterials = mats;
            }
            var bounds = new Bounds();
            bool first = true;
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
            }
            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 40f;
            cam.transform.rotation = Quaternion.Euler(22f, -28f, 0f);
            cam.transform.position = bounds.center - cam.transform.forward * 10f;
            // Fit the model's corners exactly.
            float half = 0f;
            for (int i = 0; i < 8; i++)
            {
                var c = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                var v = cam.transform.InverseTransformPoint(c);
                half = Mathf.Max(half, Mathf.Abs(v.x), Mathf.Abs(v.y));
            }
            cam.orthographicSize = half * 1.04f;
            var rt = new RenderTexture(n, n, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1, filterMode = FilterMode.Point };
            cam.targetTexture = rt;
            var shot = new Texture2D(n, n, TextureFormat.RGBA32, false);
            Color32[] px = null;
            var solid = new bool[n * n];
            for (int pass = 0; pass < 2; pass++)
            {
                cam.Render();
                RenderTexture.active = rt;
                shot.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                shot.Apply();
                RenderTexture.active = null;
                px = shot.GetPixels32();
                int x0 = n, x1 = 0, y0 = n, y1 = 0;
                for (int i = 0; i < px.Length; i++)
                {
                    solid[i] = !(px[i].r > 200 && px[i].b > 200 && px[i].g < 70);
                    if (!solid[i]) continue;
                    x0 = Mathf.Min(x0, i % n); x1 = Mathf.Max(x1, i % n); y0 = Mathf.Min(y0, i / n); y1 = Mathf.Max(y1, i / n);
                }
                if (pass == 1) break;
                // Second photo: move closer so the model fills the picture.
                float unit = cam.orthographicSize * 2f / n;
                cam.transform.position += cam.transform.right * (((x0 + x1 + 1) * 0.5f - n * 0.5f) * unit)
                                        + cam.transform.up * (((y0 + y1 + 1) * 0.5f - n * 0.5f) * unit);
                cam.orthographicSize *= (Mathf.Max(x1 - x0, y1 - y0) + 3f) / n;
            }
            // Only the outside gets an outline, so the holes in wheels and frames stay open.
            var outside = new bool[n * n];
            var todo = new Stack<int>();
            for (int i = 0; i < n; i++) { todo.Push(i); todo.Push((n - 1) * n + i); todo.Push(i * n); todo.Push(i * n + n - 1); }
            while (todo.Count > 0)
            {
                int i = todo.Pop();
                if (outside[i] || solid[i]) continue;
                outside[i] = true;
                if (i % n > 0) todo.Push(i - 1);
                if (i % n < n - 1) todo.Push(i + 1);
                if (i >= n) todo.Push(i - n);
                if (i < n * (n - 1)) todo.Push(i + n);
            }
            // Dark things, like rubber, get a pale edge so they show up on the dark panels.
            float light = 0f; int count = 0;
            for (int i = 0; i < px.Length; i++) if (solid[i]) { light += px[i].r + px[i].g + px[i].b; count++; }
            Color32 edge = light / Mathf.Max(1, count) < 260f ? Hex("8b96a1") : Hex("20242b");
            var result = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = y * n + x;
                    if (solid[i]) { var c = px[i]; c.a = 255; result[i] = c; continue; }
                    bool near = (x > 0 && solid[i - 1]) || (x < n - 1 && solid[i + 1]) || (y > 0 && solid[i - n]) || (y < n - 1 && solid[i + n]);
                    result[i] = near && outside[i] ? edge : new Color32(0, 0, 0, 0);
                }
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(shot);
            UnityEngine.Object.DestroyImmediate(camGo);
            UnityEngine.Object.DestroyImmediate(model);
            Save("Sprites/icon_" + name, result, n, n, true, default, 32);
            return SpriteAsset("icon_" + name);
        }
    }
}
