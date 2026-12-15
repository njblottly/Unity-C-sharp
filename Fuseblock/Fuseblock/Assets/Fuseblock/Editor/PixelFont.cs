using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Fuseblock.EditorTools
{
    /// <summary>A small pixel alphabet. Each letter is a list of rows, top to bottom, 5 pixels wide.</summary>
    public static class PixelFont
    {
        const string Path = "Assets/Fuseblock/Art/Font/FuseblockPixel";

        static readonly string[] Glyphs =
        {
            /* space */ "", "04 04 04 04 00 00 04", "0A 0A 0A", "0A 0A 1F 0A 1F 0A 0A", "04 0F 14 0E 05 1E 04", "18 19 02 04 08 13 03",
            "0C 12 14 08 15 12 0D", "04 04 08", "02 04 08 08 08 04 02", "08 04 02 02 02 04 08", "00 04 15 0E 15 04", "00 04 04 1F 04 04",
            "00 00 00 00 00 04 04 08", "00 00 00 0E", "00 00 00 00 00 00 04", "01 01 02 04 08 10 10",
            /* 0-9 */ "0E 11 13 15 19 11 0E", "04 0C 04 04 04 04 0E", "0E 11 01 02 04 08 1F", "1F 02 04 02 01 11 0E", "02 06 0A 12 1F 02 02",
            "1F 10 1E 01 01 11 0E", "06 08 10 1E 11 11 0E", "1F 01 02 04 08 08 08", "0E 11 11 0E 11 11 0E", "0E 11 11 0F 01 02 0C",
            "00 00 04 00 00 04", "00 00 04 00 00 04 04 08", "02 04 08 10 08 04 02", "00 00 1F 00 1F", "08 04 02 01 02 04 08", "0E 11 01 02 04 00 04", "0E 11 01 0D 15 15 0E",
            /* A-Z */ "0E 11 11 11 1F 11 11", "1E 11 11 1E 11 11 1E", "0E 11 10 10 10 11 0E", "1C 12 11 11 11 12 1C", "1F 10 10 1E 10 10 1F", "1F 10 10 1E 10 10 10",
            "0E 11 10 17 11 11 0F", "11 11 11 1F 11 11 11", "0E 04 04 04 04 04 0E", "07 02 02 02 02 12 0C", "11 12 14 18 14 12 11", "10 10 10 10 10 10 1F",
            "11 1B 15 15 11 11 11", "11 11 19 15 13 11 11", "0E 11 11 11 11 11 0E", "1E 11 11 1E 10 10 10", "0E 11 11 11 15 12 0D", "1E 11 11 1E 14 12 11",
            "0F 10 10 0E 01 01 1E", "1F 04 04 04 04 04 04", "11 11 11 11 11 11 0E", "11 11 11 11 11 0A 04", "11 11 11 15 15 15 0A", "11 11 0A 04 0A 11 11",
            "11 11 11 0A 04 04 04", "1F 01 02 04 08 10 1F",
            "0E 08 08 08 08 08 0E", "10 10 08 04 02 01 01", "0E 02 02 02 02 02 0E", "04 0A 11", "00 00 00 00 00 00 1F", "08 04 02",
            /* a-z */ "00 00 0E 01 0F 11 0F", "10 10 16 19 11 11 1E", "00 00 0E 10 10 11 0E", "01 01 0D 13 11 11 0F", "00 00 0E 11 1F 10 0E", "06 09 08 1C 08 08 08",
            "00 00 0F 11 11 11 0F 01 0E", "10 10 16 19 11 11 11", "04 00 0C 04 04 04 0E", "02 00 06 02 02 02 02 12 0C", "10 10 12 14 18 14 12", "0C 04 04 04 04 04 0E",
            "00 00 1A 15 15 11 11", "00 00 16 19 11 11 11", "00 00 0E 11 11 11 0E", "00 00 1E 11 11 11 1E 10 10", "00 00 0F 11 11 11 0F 01 01", "00 00 16 19 10 10 10",
            "00 00 0E 10 0E 01 1E", "08 08 1C 08 08 09 06", "00 00 11 11 11 13 0D", "00 00 11 11 11 0A 04", "00 00 11 11 15 15 0A", "00 00 11 0A 04 0A 11",
            "00 00 11 11 11 11 0F 01 0E", "00 00 1F 02 04 08 1F", "02 04 04 08 04 04 02", "04 04 04 04 04 04 04", "08 04 04 02 04 04 08", "00 00 08 15 02"
        };

        static int[] Rows(char ch)
        {
            int i = ch - 32;
            var rows = new int[9];
            if (i < 0 || i >= Glyphs.Length || Glyphs[i].Length == 0) return rows;
            var parts = Glyphs[i].Split(' ');
            for (int r = 0; r < parts.Length; r++) rows[r] = System.Convert.ToInt32(parts[r], 16);
            return rows;
        }

        static void Extent(char ch, out int left, out int width)
        {
            int all = 0;
            foreach (int r in Rows(ch)) all |= r;
            if (all == 0) { left = 0; width = 3; return; }
            left = 0;
            while ((all & (16 >> left)) == 0) left++;
            int right = 4;
            while ((all & (16 >> right)) == 0) right--;
            width = right - left + 1;
        }

        public static int Width(char ch) { Extent(ch, out _, out int w); return w; }

        /// <summary>Draws one letter with its baseline at (x, baseline).</summary>
        public static void Stamp(Color32[] px, int texWidth, int x, int baseline, char ch, Color32 color)
        {
            Extent(ch, out int left, out int width);
            var rows = Rows(ch);
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < width; c++)
                    if ((rows[r] & (16 >> (left + c))) != 0)
                        px[(baseline + 6 - r) * texWidth + x + c] = color;
        }

        public static Font Build()
        {
            const int cellW = 8, cellH = 11, cols = 16, texW = 128, texH = 68;
            var px = new Color32[texW * texH];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 0);
            var infos = new List<CharacterInfo>();
            for (int i = 0; i < Glyphs.Length; i++)
            {
                char ch = (char)(32 + i);
                int x = i % cols * cellW + 1, y = i / cols * cellH + 3;
                Stamp(px, texW, x, y, ch, new Color32(255, 255, 255, 255));
                int w = Width(ch);
                float u0 = (float)x / texW, u1 = (float)(x + w) / texW, v0 = (y - 2f) / texH, v1 = (y + 7f) / texH;
                infos.Add(new CharacterInfo
                {
                    index = ch, advance = w + 1,
                    minX = 0, maxX = w, minY = -2, maxY = 7,
                    uvBottomLeft = new Vector2(u0, v0), uvBottomRight = new Vector2(u1, v0),
                    uvTopLeft = new Vector2(u0, v1), uvTopRight = new Vector2(u1, v1)
                });
            }
            var tex = ArtForge.Save("Font/FuseblockPixel", px, texW, texH, false);
            var imp = (TextureImporter)AssetImporter.GetAtPath(Path + ".png");
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(Path + ".mat");
            if (mat == null) { mat = new Material(Shader.Find("UI/Default Font")); AssetDatabase.CreateAsset(mat, Path + ".mat"); }
            mat.mainTexture = tex;

            var font = AssetDatabase.LoadAssetAtPath<Font>(Path + ".fontsettings");
            if (font == null) { font = new Font("FuseblockPixel"); AssetDatabase.CreateAsset(font, Path + ".fontsettings"); }
            font.material = mat;
            font.characterInfo = infos.ToArray();
            var so = new SerializedObject(font);
            Set(so, "m_FontSize", 10f);
            Set(so, "m_LineSpacing", 12f);
            Set(so, "m_Ascent", 7f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(font);
            return font;
        }

        static void Set(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("Font has no " + name); return; }
            if (p.propertyType == SerializedPropertyType.Integer) p.intValue = (int)value; else p.floatValue = value;
        }
    }
}
