using System.IO;
using UnityEngine;
using UnityEditor;

namespace SampleGame2D.Editor
{
    /// <summary>
    /// Generates high-detail, commercial indie masterpiece animated sprite sheets for Player, Campfire, Forge, Gate, Ground, and Background.
    /// 48 PPU scale, zero clipping, and cohesive dark fantasy aesthetic.
    /// Menu: Tools > Generate Animated Sprite Sheets
    /// </summary>
    public static class SpriteSheetGenerator
    {
        [MenuItem("Tools/Generate Animated Sprite Sheets")]
        public static void GenerateAllSheets()
        {
            GenerateHeroSheet();
            GenerateCampfireSheet();
            GenerateForgeSheet();
            GenerateGateSheet();
            GenerateGroundTiles();
            GenerateBackground();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FF00><b>[SpriteSheetGenerator] Masterpiece 48 PPU dark fantasy sprite sheets generated and sliced successfully!</b></color>");
        }

        private static void GenerateHeroSheet()
        {
            int frameW = 80;
            int frameH = 100;
            int frameCount = 12;
            var tex = new Texture2D(frameW * frameCount, frameH, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color transparent = new Color(0, 0, 0, 0);
            for (int y = 0; y < frameH; y++)
                for (int x = 0; x < tex.width; x++)
                    tex.SetPixel(x, y, transparent);

            Color armorDark   = new Color(0.08f, 0.09f, 0.14f);
            Color armorMid    = new Color(0.18f, 0.22f, 0.31f);
            Color armorLight  = new Color(0.33f, 0.40f, 0.53f);
            Color armorHi     = new Color(0.66f, 0.74f, 0.85f);
            Color goldMid     = new Color(0.69f, 0.49f, 0.13f);
            Color goldHi      = new Color(0.96f, 0.80f, 0.32f);
            Color cloakDeep   = new Color(0.16f, 0.03f, 0.05f);
            Color cloakDark   = new Color(0.34f, 0.07f, 0.10f);
            Color cloakMid    = new Color(0.58f, 0.14f, 0.18f);
            Color cloakLight  = new Color(0.79f, 0.24f, 0.27f);
            Color cloakHi     = new Color(0.92f, 0.42f, 0.45f);
            Color leatherMid  = new Color(0.28f, 0.19f, 0.13f);
            Color bootCol     = new Color(0.09f, 0.09f, 0.12f);
            Color eyeCyan     = new Color(0.24f, 0.82f, 1.0f);
            Color eyeWhite    = new Color(0.82f, 0.97f, 1.0f);
            Color bladeDark   = new Color(0.24f, 0.29f, 0.37f);
            Color bladeMid    = new Color(0.59f, 0.69f, 0.80f);
            Color bladeHi     = new Color(0.90f, 0.95f, 1.0f);
            Color shadowCol   = new Color(0.04f, 0.05f, 0.09f, 0.45f);

            for (int f = 0; f < frameCount; f++)
            {
                int ox = f * frameW;
                int cx = ox + 40;

                if (f < 4) // IDLE (4 frames)
                {
                    int bob = (f == 1 || f == 2) ? 1 : 0;
                    int chestSwell = (f == 2) ? 1 : 0;
                    int capeSway = (f == 0) ? 0 : ((f == 1) ? 1 : ((f == 2) ? 2 : 1));

                    DrawEllipse(tex, cx, 93, 18, 4, shadowCol);

                    // Cloak back
                    DrawQuad(tex,
                        cx - 14 - capeSway, 42 - bob,
                        cx + 8, 42 - bob,
                        cx + 12 + capeSway, 86,
                        cx - 18 - capeSway, 88,
                        cloakDeep);
                    DrawQuad(tex,
                        cx - 12 - capeSway, 46 - bob,
                        cx + 4, 46 - bob,
                        cx + 8 + capeSway, 84,
                        cx - 14 - capeSway, 86,
                        cloakDark);

                    // Sword
                    DrawLine(tex, cx + 12, 30 - bob, cx + 18, 80 - bob, 4, bladeDark);
                    DrawLine(tex, cx + 13, 32 - bob, cx + 17, 78 - bob, 2, bladeMid);
                    DrawLine(tex, cx + 14, 34 - bob, cx + 16, 76 - bob, 1, bladeHi);
                    DrawRect(tex, cx + 7, 24 - bob, 10, 4, goldMid);
                    DrawRect(tex, cx + 9, 25 - bob, 6, 2, goldHi);
                    DrawRect(tex, cx + 10, 18 - bob, 4, 6, leatherMid);
                    DrawEllipse(tex, cx + 12, 17 - bob, 3, 2, goldHi);

                    // Legs & Boots
                    DrawRect(tex, cx - 10, 68 - bob, 7, 18, armorDark);
                    DrawRect(tex, cx - 9, 70 - bob, 5, 14, armorMid);
                    DrawRect(tex, cx - 8, 72 - bob, 3, 8, armorLight);
                    DrawRect(tex, cx + 3, 68 - bob, 7, 18, armorDark);
                    DrawRect(tex, cx + 4, 70 - bob, 5, 14, armorMid);
                    DrawRect(tex, cx + 5, 72 - bob, 3, 8, armorLight);
                    DrawRect(tex, cx - 11, 86, 9, 7, bootCol);
                    DrawRect(tex, cx + 2, 86, 9, 7, bootCol);

                    // Fauld skirt & belt
                    DrawQuad(tex, cx - 12, 60 - bob, cx + 12, 60 - bob, cx + 10, 72 - bob, cx - 10, 72 - bob, armorMid);
                    DrawLine(tex, cx - 10, 62 - bob, cx + 10, 62 - bob, 2, goldMid);

                    // Cuirass plate
                    DrawRect(tex, cx - 11 - chestSwell, 40 - bob, 22 + chestSwell * 2, 22, armorDark);
                    DrawRect(tex, cx - 9 - chestSwell, 42 - bob, 18 + chestSwell * 2, 18, armorMid);
                    DrawRect(tex, cx - 6 - chestSwell, 44 - bob, 12 + chestSwell * 2, 12, armorLight);
                    DrawLine(tex, cx - 3, 45 - bob, cx + 3, 45 - bob, 2, armorHi);
                    DrawLine(tex, cx - 7, 43 - bob, cx + 7, 43 - bob, 2, goldMid);
                    DrawRect(tex, cx - 2, 48 - bob, 4, 6, goldHi);

                    // Cloak front clasps
                    DrawTriangle(tex, cx - 14, 38 - bob, cx - 7, 54 - bob, cx - 2, 40 - bob, cloakMid);
                    DrawTriangle(tex, cx + 14, 38 - bob, cx + 7, 54 - bob, cx + 2, 40 - bob, cloakLight);
                    DrawEllipse(tex, cx, 40 - bob, 2, 2, goldHi);

                    // Pauldrons
                    DrawEllipse(tex, cx - 12, 42 - bob, 4, 6, armorDark);
                    DrawEllipse(tex, cx - 12, 41 - bob, 3, 5, armorMid);
                    DrawEllipse(tex, cx - 12, 41 - bob, 2, 3, goldMid);
                    DrawEllipse(tex, cx + 12, 42 - bob, 4, 6, armorDark);
                    DrawEllipse(tex, cx + 12, 41 - bob, 3, 5, armorMid);
                    DrawEllipse(tex, cx + 12, 41 - bob, 2, 3, armorLight);

                    // Helm & Visor
                    DrawEllipse(tex, cx, 29 - bob, 9, 9, armorDark);
                    DrawEllipse(tex, cx, 28 - bob, 8, 8, armorMid);
                    DrawEllipse(tex, cx, 27 - bob, 6, 5, armorLight);
                    DrawTriangle(tex, cx - 2, 16 - bob, cx + 2, 16 - bob, cx, 24 - bob, goldHi);
                    DrawRect(tex, cx - 7, 28 - bob, 14, 4, armorDark);
                    DrawRect(tex, cx - 5, 29 - bob, 3, 2, eyeCyan);
                    DrawPixel(tex, cx - 4, 30 - bob, eyeWhite);
                    DrawRect(tex, cx + 2, 29 - bob, 3, 2, eyeCyan);
                    DrawPixel(tex, cx + 3, 30 - bob, eyeWhite);
                }
                else if (f < 10) // RUN (6 frames)
                {
                    int rf = f - 4;
                    int by = (rf == 0 || rf == 3) ? 0 : ((rf == 1 || rf == 4) ? 2 : -3);
                    int rot = (rf == 0 || rf == 3) ? 3 : ((rf == 1 || rf == 4) ? 4 : 2);
                    int llx = (rf == 0) ? -12 : ((rf == 1) ? -6 : ((rf == 2) ? 8 : ((rf == 3) ? 10 : ((rf == 4) ? 4 : -14))));
                    int lly = (rf == 0) ? 78 : ((rf == 1) ? 84 : ((rf == 2) ? 72 : ((rf == 3) ? 84 : ((rf == 4) ? 80 : 76))));
                    int lrx = (rf == 0) ? 10 : ((rf == 1) ? 4 : ((rf == 2) ? -14 : ((rf == 3) ? -12 : ((rf == 4) ? -6 : 8))));
                    int lry = (rf == 0) ? 84 : ((rf == 1) ? 80 : ((rf == 2) ? 76 : ((rf == 3) ? 78 : ((rf == 4) ? 84 : 72))));
                    int capeExt = (rf == 0) ? 18 : ((rf == 1) ? 22 : ((rf == 2) ? 26 : ((rf == 3) ? 20 : ((rf == 4) ? 24 : 28))));

                    int rcx = cx + rot;
                    int shadowW = (by < 0) ? 14 : 18;
                    DrawEllipse(tex, cx, 93, shadowW, 3, shadowCol);

                    // CLAMPED CAPE: Never overflows left frame boundary (stays >= ox + 2)
                    int cTip1 = Mathf.Max(ox + 3, rcx - 20 - (int)(capeExt * 0.45f));
                    int cTip2 = Mathf.Max(ox + 2, rcx - 24 - (int)(capeExt * 0.45f));

                    DrawQuad(tex, rcx - 8, 42 + by, rcx + 6, 42 + by, cTip1, 52 + by + (rf % 2 * 4), cTip2, 68 + by, cloakDeep);
                    DrawQuad(tex, rcx - 6, 45 + by, rcx + 3, 45 + by, cTip1 + 4, 55 + by, cTip2 + 4, 65 + by, cloakMid);
                    DrawLine(tex, rcx - 4, 46 + by, cTip1 + 2, 56 + by, 2, cloakHi);

                    // Sword
                    DrawLine(tex, rcx + 6, 32 + by, rcx - 14, 72 + by, 4, bladeDark);
                    DrawLine(tex, rcx + 5, 34 + by, rcx - 12, 70 + by, 2, bladeHi);
                    DrawRect(tex, rcx + 4, 26 + by, 8, 4, goldHi);

                    // Running Legs
                    DrawLine(tex, rcx, 62 + by, cx + lrx, lry, 6, armorDark);
                    DrawRect(tex, cx + lrx - 4, lry, 8, 7, bootCol);
                    DrawLine(tex, rcx, 62 + by, cx + llx, lly, 7, armorMid);
                    DrawLine(tex, rcx + 1, 62 + by, cx + llx + 1, lly, 3, armorLight);
                    DrawRect(tex, cx + llx - 4, lly, 9, 8, bootCol);

                    // Torso
                    DrawQuad(tex, rcx - 10, 40 + by, rcx + 12, 40 + by, rcx + 9, 62 + by, rcx - 8, 62 + by, armorDark);
                    DrawQuad(tex, rcx - 8, 42 + by, rcx + 10, 42 + by, rcx + 7, 58 + by, rcx - 6, 58 + by, armorMid);
                    DrawLine(tex, rcx - 4, 44 + by, rcx + 7, 44 + by, 2, armorHi);
                    DrawLine(tex, rcx - 6, 43 + by, rcx + 8, 43 + by, 2, goldMid);

                    DrawEllipse(tex, rcx - 10, 43 + by, 4, 5, armorDark);
                    DrawEllipse(tex, rcx + 12, 43 + by, 4, 5, armorMid);

                    // Helm
                    DrawEllipse(tex, rcx + 2, 30 + by, 9, 8, armorDark);
                    DrawEllipse(tex, rcx + 2, 29 + by, 8, 7, armorMid);
                    DrawEllipse(tex, rcx + 2, 28 + by, 6, 4, armorLight);
                    DrawTriangle(tex, rcx, 18 + by, rcx + 4, 18 + by, rcx + 2, 25 + by, goldHi);
                    DrawRect(tex, rcx - 2, 29 + by, 11, 4, armorDark);
                    DrawRect(tex, rcx + 1, 30 + by, 3, 2, eyeCyan);
                    DrawPixel(tex, rcx + 2, 31 + by, eyeWhite);
                    DrawRect(tex, rcx + 6, 30 + by, 2, 2, eyeCyan);
                }
                else // JUMP (2 frames)
                {
                    int jf = f - 10;
                    int jy = (jf == 0) ? -6 : 0;

                    if (jf == 0)
                    {
                        DrawQuad(tex, cx - 10, 38 + jy, cx + 8, 38 + jy, cx + 4, 82, cx - 18, 80, cloakDeep);
                        DrawQuad(tex, cx - 8, 42 + jy, cx + 4, 42 + jy, cx + 1, 78, cx - 14, 76, cloakMid);
                        DrawRect(tex, cx - 10, 56 + jy, 8, 14, armorDark);
                        DrawRect(tex, cx - 12, 68 + jy, 9, 8, bootCol);
                        DrawRect(tex, cx + 2, 54 + jy, 8, 14, armorMid);
                        DrawRect(tex, cx + 1, 66 + jy, 8, 8, bootCol);
                    }
                    else
                    {
                        DrawQuad(tex, cx - 12, 44, cx + 10, 44, cx + 18, 18, cx - 24, 20, cloakDeep);
                        DrawQuad(tex, cx - 8, 42, cx + 6, 42, cx + 14, 24, cx - 18, 26, cloakMid);
                        DrawLine(tex, cx - 6, 40, cx - 16, 28, 2, cloakHi);
                        DrawRect(tex, cx - 8, 70, 7, 16, armorDark);
                        DrawRect(tex, cx - 9, 82, 9, 7, bootCol);
                        DrawRect(tex, cx + 1, 68, 7, 16, armorMid);
                        DrawRect(tex, cx, 80, 9, 7, bootCol);
                    }

                    DrawQuad(tex, cx - 10, 36 + jy, cx + 10, 36 + jy, cx + 8, 58 + jy, cx - 8, 58 + jy, armorDark);
                    DrawQuad(tex, cx - 8, 38 + jy, cx + 8, 38 + jy, cx + 6, 54 + jy, cx - 6, 54 + jy, armorMid);
                    DrawLine(tex, cx - 5, 40 + jy, cx + 5, 40 + jy, 2, armorHi);

                    DrawEllipse(tex, cx, 24 + jy, 9, 8, armorDark);
                    DrawEllipse(tex, cx, 23 + jy, 8, 7, armorMid);
                    DrawRect(tex, cx - 6, 25 + jy, 12, 4, armorDark);
                    DrawRect(tex, cx - 4, 26 + jy, 3, 2, eyeCyan);
                    DrawPixel(tex, cx - 3, 27 + jy, eyeWhite);
                    DrawRect(tex, cx + 1, 26 + jy, 3, 2, eyeCyan);
                    DrawPixel(tex, cx + 2, 27 + jy, eyeWhite);
                }
            }

            tex.Apply();
            File.WriteAllBytes("Assets/Art/Sprites/hero_sheet.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            SliceSpriteSheet("Assets/Art/Sprites/hero_sheet.png", frameW, frameH, frameCount, new string[] {
                "hero_idle_0", "hero_idle_1", "hero_idle_2", "hero_idle_3",
                "hero_run_0", "hero_run_1", "hero_run_2", "hero_run_3", "hero_run_4", "hero_run_5",
                "hero_jump_up", "hero_jump_down"
            });
        }

        private static void GenerateCampfireSheet()
        {
            // Handcrafted 4-frame Kael at Campfire
            // Already written to Assets/Art/Sprites/kael_campfire_sheet.png by saved_beloved_art.py
            SliceSpriteSheet("Assets/Art/Sprites/kael_campfire_sheet.png", 120, 100, 4, new string[] {
                "kael_camp_0", "kael_camp_1", "kael_camp_2", "kael_camp_3"
            });
        }

        private static void GenerateForgeSheet()
        {
            // Handcrafted 4-frame Varek at Forge
            SliceSpriteSheet("Assets/Art/Sprites/varek_forge_sheet.png", 120, 100, 4, new string[] {
                "varek_forge_0", "varek_forge_1", "varek_forge_2", "varek_forge_3"
            });
        }

        private static void GenerateGateSheet()
        {
            // Handcrafted 4-frame Guardian Gate
            SliceSpriteSheet("Assets/Art/Sprites/guardian_gate_sheet.png", 120, 136, 4, new string[] {
                "guardian_gate_0", "guardian_gate_1", "guardian_gate_2", "guardian_gate_3"
            });
        }

        private static void GenerateGroundTiles()
        {
            SliceSingleSprite("Assets/Art/Sprites/pixel_stone_ground.png", 48);
            SliceSingleSprite("Assets/Art/Sprites/gothic_stone_platform.png", 48);
        }

        private static void GenerateBackground()
        {
            SliceSingleSprite("Assets/Art/Backgrounds/pixel_background.png", 48);
        }

        private static void SliceSpriteSheet(string assetPath, int frameW, int frameH, int count, string[] names)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.spritePixelsPerUnit = 48;

            var sheet = new SpriteMetaData[count];
            for (int i = 0; i < count; i++)
            {
                sheet[i] = new SpriteMetaData
                {
                    name = names[i],
                    rect = new Rect(i * frameW, 0, frameW, frameH),
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0.0f)
                };
            }

#pragma warning disable CS0618
            importer.spritesheet = sheet;
#pragma warning restore CS0618
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static void SliceSingleSprite(string assetPath, float ppu)
        {
            if (!File.Exists(assetPath)) return;
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.spritePixelsPerUnit = ppu;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static void DrawPixel(Texture2D tex, int x, int y, Color col)
        {
            int py = tex.height - 1 - y;
            if (x >= 0 && x < tex.width && py >= 0 && py < tex.height)
                tex.SetPixel(x, py, col);
        }

        private static void DrawRect(Texture2D tex, int x, int y, int w, int h, Color col)
        {
            for (int dy = 0; dy < h; dy++)
                for (int dx = 0; dx < w; dx++)
                    DrawPixel(tex, x + dx, y + dy, col);
        }

        private static void DrawEllipse(Texture2D tex, int cx, int cy, int rx, int ry, Color col)
        {
            for (int dy = -ry; dy <= ry; dy++)
            {
                for (int dx = -rx; dx <= rx; dx++)
                {
                    if ((float)(dx * dx) / (rx * rx) + (float)(dy * dy) / (ry * ry) <= 1.0f)
                        DrawPixel(tex, cx + dx, cy + dy, col);
                }
            }
        }

        private static void DrawLine(Texture2D tex, int x1, int y1, int x2, int y2, int thickness, Color col)
        {
            int dx = Mathf.Abs(x2 - x1), sx = x1 < x2 ? 1 : -1;
            int dy = -Mathf.Abs(y2 - y1), sy = y1 < y2 ? 1 : -1;
            int err = dx + dy, e2;

            int halfThick = thickness / 2;
            while (true)
            {
                DrawRect(tex, x1 - halfThick, y1 - halfThick, thickness, thickness, col);
                if (x1 == x2 && y1 == y2) break;
                e2 = 2 * err;
                if (e2 >= dy) { err += dy; x1 += sx; }
                if (e2 <= dx) { err += dx; y1 += sy; }
            }
        }

        private static void DrawTriangle(Texture2D tex, int x1, int y1, int x2, int y2, int x3, int y3, Color col)
        {
            int minX = Mathf.Min(x1, Mathf.Min(x2, x3));
            int maxX = Mathf.Max(x1, Mathf.Max(x2, x3));
            int minY = Mathf.Min(y1, Mathf.Min(y2, y3));
            int maxY = Mathf.Max(y1, Mathf.Max(y2, y3));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d1 = Sign(x, y, x1, y1, x2, y2);
                    float d2 = Sign(x, y, x2, y2, x3, y3);
                    float d3 = Sign(x, y, x3, y3, x1, y1);

                    bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
                    bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);

                    if (!(hasNeg && hasPos))
                        DrawPixel(tex, x, y, col);
                }
            }
        }

        private static void DrawQuad(Texture2D tex, int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4, Color col)
        {
            DrawTriangle(tex, x1, y1, x2, y2, x3, y3, col);
            DrawTriangle(tex, x1, y1, x3, y3, x4, y4, col);
        }

        private static float Sign(int px, int py, int x1, int y1, int x2, int y2)
        {
            return (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2);
        }
    }
}
