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
            GenerateMissing(false);
        }

        [MenuItem("Detective Files/Regenerate Suspect Portraits")]
        public static void ForceRegenerateFromMenu()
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
            importer.filterMode = FilterMode.Bilinear;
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
            var fx = x + 0.5f;
            var fy = y + 0.5f;
            var nx = fx / Size;
            var ny = fy / Size;

            var topWash = Color.Lerp(new Color(0.035f, 0.04f, 0.055f), spec.Rim, 0.18f);
            var floorWash = Color.Lerp(spec.Coat, new Color(0.02f, 0.022f, 0.03f), 0.35f);
            var color = Color.Lerp(topWash, floorWash, Smooth(ny));
            var rimFalloff = Mathf.Exp(-Mathf.Pow((nx - 0.22f) / 0.42f, 2f) - Mathf.Pow((ny - 0.38f) / 0.55f, 2f));
            color = Color.Lerp(color, spec.Rim, rimFalloff * 0.28f);

            var edge = Mathf.Min(fx, fy, Size - fx, Size - fy);
            Overlay(ref color, spec.Accent, Cover(10f - edge, 2.4f) * 0.92f);
            Overlay(ref color, new Color(0.02f, 0.022f, 0.03f), Cover(edge - 16f, 2.2f) * Cover(22f - edge, 2.2f));
            Overlay(ref color, Color.Lerp(new Color(0.05f, 0.055f, 0.07f), spec.Accent, 0.4f), Cover(edge - 22f, 2.4f) * Cover(30f - edge, 2.4f) * 0.7f);
            Overlay(ref color, spec.Accent, CornerTick(fx, fy));

            var leftShoulder = EllipseCover(fx, fy, 150f, 430f, 118f, 86f, 2.4f);
            var rightShoulder = EllipseCover(fx, fy, 362f, 430f, 118f, 86f, 2.4f);
            var torso = Mathf.Max(leftShoulder, rightShoulder);
            torso = Mathf.Max(torso, CapsuleCover(fx, fy, 256f, 330f, 256f, 500f, 108f, 2.6f));
            var coat = Color.Lerp(spec.Coat, spec.Rim, Smooth((fx - 210f) / 140f) * 0.55f);
            Overlay(ref color, coat, torso);

            var collar = 0f;
            var hair = 0f;
            var extra = 0f;
            var extraColor = spec.Accent;
            if (spec.Style == "elena")
            {
                collar = Mathf.Max(
                    CapsuleCover(fx, fy, 214f, 318f, 298f, 318f, 16f, 2.2f),
                    EllipseCover(fx, fy, 256f, 338f, 52f, 18f, 2.2f));
                hair = Mathf.Max(
                    EllipseCover(fx, fy, 256f, 168f, 86f, 72f, 2.4f),
                    EllipseCover(fx, fy, 186f, 230f, 42f, 88f, 2.6f),
                    EllipseCover(fx, fy, 326f, 232f, 42f, 90f, 2.6f));
                extra = EllipseCover(fx, fy, 328f, 236f, 6.5f, 9f, 1.6f);
            }
            else if (spec.Style == "marcus")
            {
                collar = CapsuleCover(fx, fy, 244f, 328f, 268f, 328f, 12f, 2f);
                hair = EllipseCover(fx, fy, 256f, 148f, 78f, 42f, 2.4f);
                extra = Mathf.Max(
                    CapsuleCover(fx, fy, 256f, 350f, 256f, 430f, 9f, 1.8f),
                    EllipseCover(fx, fy, 224f, 340f, 16f, 10f, 1.8f),
                    EllipseCover(fx, fy, 288f, 340f, 16f, 10f, 1.8f));
                extraColor = Color.Lerp(spec.Accent, spec.Coat, 0.35f);
            }
            else if (spec.Style == "priya")
            {
                collar = CapsuleCover(fx, fy, 236f, 322f, 276f, 322f, 14f, 2.1f);
                hair = Mathf.Max(
                    EllipseCover(fx, fy, 256f, 176f, 92f, 80f, 2.5f),
                    EllipseCover(fx, fy, 176f, 248f, 36f, 86f, 2.4f),
                    EllipseCover(fx, fy, 336f, 248f, 36f, 86f, 2.4f));
                extra = Mathf.Max(
                    RingCover(fx, fy, 228f, 196f, 16f, 11f, 1.7f),
                    RingCover(fx, fy, 284f, 196f, 16f, 11f, 1.7f),
                    CapsuleCover(fx, fy, 244f, 196f, 268f, 196f, 1.6f, 1.2f));
            }
            else
            {
                collar = CapsuleCover(fx, fy, 196f, 312f, 316f, 312f, 18f, 2.3f);
                hair = EllipseCover(fx, fy, 256f, 154f, 70f, 28f, 2.2f);
                extra = Mathf.Max(
                    EllipseCover(fx, fy, 256f, 128f, 96f, 22f, 2.2f),
                    CapsuleCover(fx, fy, 168f, 138f, 344f, 138f, 8f, 2f),
                    EllipseCover(fx, fy, 314f, 352f, 16f, 10f, 1.8f));
            }

            var hairColor = Color.Lerp(new Color(0.04f, 0.035f, 0.035f), spec.Rim, 0.12f + Smooth((fx - 210f) / 120f) * 0.22f);
            Overlay(ref color, hairColor, hair);

            Overlay(ref color, Color.Lerp(spec.Coat, spec.Accent, spec.Style == "jonah" ? 0.28f : 0.58f), collar);

            var neck = CapsuleCover(fx, fy, 256f, 278f, 256f, 328f, 22f, 2.1f);
            Overlay(ref color, Color.Lerp(new Color(0.16f, 0.13f, 0.12f), spec.Rim, 0.22f), neck);

            var head = EllipseCover(fx, fy, 256f, 198f, 74f, 92f, 2.5f);
            var faceLit = Color.Lerp(new Color(0.07f, 0.06f, 0.06f), spec.Rim, 0.16f + Smooth((fx - 200f) / 110f) * 0.7f);
            Overlay(ref color, faceLit, head);
            Overlay(ref color, hairColor, hair * (1f - head) + EllipseCover(fx, fy, 256f, 136f, 66f, 26f, 2.1f) * head * 0.9f);

            var leftEye = EllipseCover(fx, fy, 232f, 192f, 8f, 4.2f, 1.4f);
            var rightEye = EllipseCover(fx, fy, 280f, 192f, 8f, 4.2f, 1.4f);
            Overlay(ref color, new Color(0.02f, 0.02f, 0.025f), Mathf.Max(leftEye, rightEye) * 0.82f);

            Overlay(ref color, extraColor, extra);

            var cx = (fx - 256f) / 256f;
            var cy = (fy - 256f) / 256f;
            var vignette = Mathf.Clamp01((cx * cx + cy * cy - 0.22f) / 0.95f);
            color = Color.Lerp(color, new Color(0.015f, 0.016f, 0.02f), vignette * 0.42f);

            var grain = Hash(x, y) - 0.5f;
            color.r = Mathf.Clamp01(color.r + grain * 0.045f);
            color.g = Mathf.Clamp01(color.g + grain * 0.04f);
            color.b = Mathf.Clamp01(color.b + grain * 0.035f);
            return color;
        }

        static float CornerTick(float x, float y)
        {
            var a = CapsuleCover(x, y, 30f, 30f, 52f, 30f, 1.6f, 1.2f);
            var b = CapsuleCover(x, y, 30f, 30f, 30f, 52f, 1.6f, 1.2f);
            var c = CapsuleCover(x, y, 482f, 30f, 460f, 30f, 1.6f, 1.2f);
            var d = CapsuleCover(x, y, 482f, 30f, 482f, 52f, 1.6f, 1.2f);
            var e = CapsuleCover(x, y, 30f, 482f, 52f, 482f, 1.6f, 1.2f);
            var f = CapsuleCover(x, y, 30f, 482f, 30f, 460f, 1.6f, 1.2f);
            var g = CapsuleCover(x, y, 482f, 482f, 460f, 482f, 1.6f, 1.2f);
            var h = CapsuleCover(x, y, 482f, 482f, 482f, 460f, 1.6f, 1.2f);
            return Mathf.Max(a, Mathf.Max(b, Mathf.Max(c, Mathf.Max(d, Mathf.Max(e, Mathf.Max(f, Mathf.Max(g, h)))))));
        }

        static float EllipseCover(float x, float y, float cx, float cy, float rx, float ry, float px)
        {
            var dx = (x - cx) / rx;
            var dy = (y - cy) / ry;
            return Cover(Mathf.Sqrt(dx * dx + dy * dy) - 1f, px);
        }

        static float RingCover(float x, float y, float cx, float cy, float rx, float ry, float width)
        {
            var dx = (x - cx) / rx;
            var dy = (y - cy) / ry;
            return Cover(Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 1f) - width / Mathf.Max(rx, ry), 1.3f);
        }

        static float CapsuleCover(float x, float y, float ax, float ay, float bx, float by, float radius, float px)
        {
            var pax = x - ax;
            var pay = y - ay;
            var bax = bx - ax;
            var bay = by - ay;
            var denom = bax * bax + bay * bay;
            var t = denom <= 0.0001f ? 0f : Mathf.Clamp01((pax * bax + pay * bay) / denom);
            var dx = pax - bax * t;
            var dy = pay - bay * t;
            return Cover(Mathf.Sqrt(dx * dx + dy * dy) - radius, px);
        }

        static float Cover(float sdf, float px)
        {
            return Mathf.SmoothStep(px, -px, sdf);
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        static void Overlay(ref Color dst, Color src, float alpha)
        {
            if (alpha <= 0.001f) return;
            dst = Color.Lerp(dst, src, Mathf.Clamp01(alpha));
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                var n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return (n & 0xffff) / 65535f;
            }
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
