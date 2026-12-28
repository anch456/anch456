using System.IO;
using UnityEditor;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public static class SuspectPortraitGenerator
    {
        const string Folder = "Assets/DetectiveFiles/Resources/Portraits";
        const int Size = 512;

        static readonly PortraitSpec[] Suspects =
        {
            new PortraitSpec("elena", new Color(0.84f, 0.73f, 0.48f), new Color(0.11f, 0.13f, 0.16f), new Color(0.91f, 0.81f, 0.55f), "elena"),
            new PortraitSpec("marcus", new Color(0.77f, 0.36f, 0.27f), new Color(0.09f, 0.07f, 0.09f), new Color(0.84f, 0.52f, 0.38f), "marcus"),
            new PortraitSpec("priya", new Color(0.49f, 0.69f, 0.66f), new Color(0.09f, 0.14f, 0.16f), new Color(0.69f, 0.84f, 0.80f), "priya"),
            new PortraitSpec("jonah", new Color(0.38f, 0.52f, 0.77f), new Color(0.07f, 0.09f, 0.14f), new Color(0.59f, 0.70f, 0.86f), "jonah")
        };

        [MenuItem("Detective Files/Generate Suspect Portraits")]
        public static void GenerateFromMenu()
        {
            GenerateMissing(true);
        }

        [InitializeOnLoadMethod]
        static void EnsurePortraitsExist()
        {
            GenerateMissing(false);
        }

        public static void GenerateMissing(bool overwrite)
        {
            Directory.CreateDirectory(Folder);
            var wrote = false;
            foreach (var suspect in Suspects)
            {
                var path = Folder + "/" + suspect.Id + ".png";
                if (!overwrite && File.Exists(path))
                    continue;

                var texture = Draw(suspect);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                wrote = true;
            }

            if (!wrote)
                return;

            AssetDatabase.Refresh();
            foreach (var suspect in Suspects)
                ConfigureImporter(Folder + "/" + suspect.Id + ".png");
            AssetDatabase.SaveAssets();
        }

        static void ConfigureImporter(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = Size;
            importer.SaveAndReimport();
        }

        static Texture2D Draw(PortraitSpec spec)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            var pixels = new Color[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var top = Size - 1 - y;
                    pixels[y * Size + x] = Sample(spec, x, top);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Color Sample(PortraitSpec spec, int x, int y)
        {
            var color = new Color(0.03f, 0.035f, 0.047f);
            var edge = Mathf.Min(x, y, Size - 1 - x, Size - 1 - y);
            if (edge < 10)
                color = spec.Accent;
            else if (edge < 16)
                color = new Color(0.024f, 0.027f, 0.035f);
            else if (edge < 22)
                color = Color.Lerp(new Color(0.04f, 0.047f, 0.063f), spec.Accent, 0.45f);
            else if (x < 36 || x > 476 || y < 36 || y > 476)
                color = new Color(0.047f, 0.055f, 0.07f);

            if (CornerTick(x, y))
                color = spec.Accent;

            var side = Mathf.Max(0f, 1f - Mathf.Abs(x - 150f) / 220f) * Mathf.Max(0f, 1f - Mathf.Abs(y - 210f) / 260f);
            color = Color.Lerp(color, spec.Rim, side * 0.22f);

            var head = InsideEllipse(x, y, 256f, 198f, 72f, 90f);
            var neck = Mathf.Abs(x - 256) < 22 && y >= 278 && y <= 318;
            bool torso;
            bool collar;
            bool hair;
            if (spec.Style == "elena")
            {
                torso = y > 312 && Mathf.Abs(x - 256) < 118f - (y - 312) * 0.05f;
                collar = y >= 312 && y <= 348 && Mathf.Abs(x - 256) < 46;
                hair = head && (y < 168 || (y < 230 && Mathf.Abs(x - 256) > 48));
            }
            else if (spec.Style == "marcus")
            {
                torso = y > 318 && Mathf.Abs(x - 256) < 156f - (y - 318) * 0.02f;
                collar = y >= 318 && y <= 360 && Mathf.Abs(x - 256) < 28;
                hair = head && y < 156;
            }
            else if (spec.Style == "priya")
            {
                torso = y > 316 && Mathf.Abs(x - 256) < 132f;
                collar = y >= 316 && y <= 352 && x >= 236 && x <= 276;
                hair = head && (y < 172 || Mathf.Abs(x - 256) > 52);
            }
            else
            {
                torso = y > 322 && Mathf.Abs(x - 256) < 168f;
                collar = y >= 300 && y <= 328 && Mathf.Abs(x - 256) < 78;
                hair = false;
            }

            if (torso)
            {
                var shade = 0.18f + 0.55f * Mathf.Max(0f, (x - 170f) / 180f);
                color = Color.Lerp(new Color(0.024f, 0.027f, 0.039f), spec.Coat, 0.35f + shade * 0.4f);
                if (x > 300)
                    color = Color.Lerp(color, spec.Rim, 0.35f);
            }

            if (collar)
                color = Color.Lerp(spec.Coat, spec.Accent, spec.Style == "jonah" ? 0.25f : 0.55f);
            if (neck)
                color = Color.Lerp(new Color(0.16f, 0.13f, 0.12f), spec.Rim, 0.25f);
            if (head)
            {
                var lit = Mathf.Max(0f, (x - 210f) / 90f);
                color = Color.Lerp(new Color(0.063f, 0.055f, 0.055f), spec.Rim, 0.18f + lit * 0.62f);
                if (hair)
                    color = Color.Lerp(new Color(0.05f, 0.04f, 0.04f), spec.Rim, 0.08f + lit * 0.15f);
                if (y >= 188 && y <= 194 && ((x >= 228 && x <= 242) || (x >= 270 && x <= 284)))
                    color = Color.Lerp(color, Color.black, 0.7f);
            }

            if (spec.Style == "elena" && InsideEllipse(x, y, 318f, 214f, 5f, 7f))
                color = spec.Accent;
            if (spec.Style == "marcus" && y >= 348 && y <= 430 && x >= 248 && x <= 264)
                color = Color.Lerp(spec.Accent, new Color(0.08f, 0.06f, 0.06f), 0.25f);
            if (spec.Style == "marcus" && y >= 332 && y <= 352 && ((x >= 214 && x <= 236) || (x >= 276 && x <= 298)))
                color = Color.Lerp(spec.Coat, spec.Rim, 0.4f);
            if (spec.Style == "priya" && y >= 186 && y <= 198 && ((x >= 214 && x <= 248) || (x >= 264 && x <= 298)))
            {
                if (y == 186 || y == 198 || x == 214 || x == 248 || x == 264 || x == 298)
                    color = spec.Accent;
            }
            if (spec.Style == "jonah" && y >= 118 && y <= 148 && Mathf.Abs(x - 256) < 86)
                color = Color.Lerp(new Color(0.04f, 0.047f, 0.07f), spec.Rim, 0.35f);
            if (spec.Style == "jonah" && y >= 146 && y <= 158 && Mathf.Abs(x - 256) < 98)
                color = Color.Lerp(spec.Rim, new Color(0.03f, 0.03f, 0.04f), 0.2f);
            if (spec.Style == "jonah" && y >= 340 && y <= 358 && x >= 300 && x <= 328)
                color = spec.Accent;

            return color;
        }

        static bool CornerTick(int x, int y)
        {
            return (x >= 28 && x <= 52 && y >= 28 && y <= 32) || (x >= 28 && x <= 32 && y >= 28 && y <= 52)
                || (x >= 460 && x <= 484 && y >= 28 && y <= 32) || (x >= 480 && x <= 484 && y >= 28 && y <= 52)
                || (x >= 28 && x <= 52 && y >= 480 && y <= 484) || (x >= 28 && x <= 32 && y >= 460 && y <= 484)
                || (x >= 460 && x <= 484 && y >= 480 && y <= 484) || (x >= 480 && x <= 484 && y >= 460 && y <= 484);
        }

        static bool InsideEllipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            var dx = (x - cx) / rx;
            var dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        readonly struct PortraitSpec
        {
            public readonly string Id;
            public readonly Color Rim;
            public readonly Color Coat;
            public readonly Color Accent;
            public readonly string Style;

            public PortraitSpec(string id, Color rim, Color coat, Color accent, string style)
            {
                Id = id;
                Rim = rim;
                Coat = coat;
                Accent = accent;
                Style = style;
            }
        }
    }
}
