using System.IO;
using DetectiveFiles.Data;
using UnityEditor;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public static class EvidenceArtGenerator
    {
        const string Folder = "Assets/DetectiveFiles/Resources/Evidence";
        const string CasePath = "Assets/StreamingAssets/Cases/blue_diamond/case.json";
        const int Width = 384;
        const int Height = 256;

        [MenuItem("Detective Files/Generate Evidence Art")]
        public static void GenerateFromMenu()
        {
            Generate(true);
        }

        [MenuItem("Detective Files/Generate All Case Art")]
        public static void BakeAllFromMenu()
        {
            SuspectPortraitGenerator.GenerateMissing(true);
            Generate(true);
        }

        [InitializeOnLoadMethod]
        static void EnsureEvidenceArtExists()
        {
            Generate(false);
        }

        public static void Generate(bool overwrite)
        {
            Directory.CreateDirectory(Folder);
            var wrote = false;
            foreach (var evidence in LoadEvidence())
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id))
                    continue;
                var path = Folder + "/" + evidence.id + ".png";
                if (!overwrite && File.Exists(path))
                    continue;

                var texture = Draw(evidence.id);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                wrote = true;
            }

            if (!wrote)
                return;

            AssetDatabase.Refresh();
            foreach (var evidence in LoadEvidence())
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id))
                    continue;
                ConfigureImporter(Folder + "/" + evidence.id + ".png");
            }

            AssetDatabase.SaveAssets();
        }

        static EvidenceData[] LoadEvidence()
        {
            if (!File.Exists(CasePath))
                return System.Array.Empty<EvidenceData>();
            var data = JsonUtility.FromJson<CaseData>(File.ReadAllText(CasePath));
            return data?.evidence ?? System.Array.Empty<EvidenceData>();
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
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        static Texture2D Draw(string id)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            var pixels = new Color[Width * Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var top = Height - 1 - y;
                    pixels[y * Width + x] = Sample(id, x + 0.5f, top + 0.5f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        static Color Sample(string id, float x, float y)
        {
            var accent = AccentFor(id);
            var paper = new Color(0.12f, 0.11f, 0.09f);
            var ink = new Color(0.05f, 0.055f, 0.07f);
            var nx = x / Width;
            var ny = y / Height;
            var color = Color.Lerp(paper, Color.Lerp(ink, accent, 0.22f), ny * 0.55f);
            color = Color.Lerp(color, accent, Mathf.Exp(-Mathf.Pow((nx - 0.72f) / 0.55f, 2f) - Mathf.Pow((ny - 0.28f) / 0.5f, 2f)) * 0.18f);

            var edge = Mathf.Min(x, y, Width - x, Height - y);
            Overlay(ref color, accent, Cover(8f - edge, 2.1f));
            Overlay(ref color, new Color(0.03f, 0.03f, 0.035f), Cover(edge - 12f, 1.8f) * Cover(18f - edge, 1.8f));
            Overlay(ref color, Color.Lerp(paper, accent, 0.35f), Cover(edge - 18f, 2f) * Cover(24f - edge, 2f) * 0.55f);

            DrawMotif(id, x, y, ref color, accent);

            var cx = (x - Width * 0.5f) / (Width * 0.5f);
            var cy = (y - Height * 0.5f) / (Height * 0.5f);
            var vignette = Mathf.Clamp01((cx * cx * 0.7f + cy * cy - 0.18f) / 0.9f);
            color = Color.Lerp(color, new Color(0.02f, 0.02f, 0.025f), vignette * 0.38f);

            var grain = Hash((int)x, (int)y) - 0.5f;
            color.r = Mathf.Clamp01(color.r + grain * 0.05f);
            color.g = Mathf.Clamp01(color.g + grain * 0.045f);
            color.b = Mathf.Clamp01(color.b + grain * 0.04f);
            return color;
        }

        static void DrawMotif(string id, float x, float y, ref Color color, Color accent)
        {
            var ink = new Color(0.07f, 0.075f, 0.09f);
            var pale = Color.Lerp(accent, Color.white, 0.18f);
            switch (id)
            {
                case "ev_safe":
                    Overlay(ref color, ink, RingCover(x, y, 192f, 128f, 78f, 78f, 10f));
                    Overlay(ref color, accent, RingCover(x, y, 192f, 128f, 52f, 52f, 6f));
                    Overlay(ref color, pale, EllipseCover(x, y, 192f, 128f, 10f, 10f, 1.6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 192f, 128f, 236f, 96f, 4f, 1.4f));
                    break;
                case "ev_latch":
                    Overlay(ref color, ink, CapsuleCover(x, y, 90f, 128f, 294f, 128f, 16f, 2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 250f, 128f, 250f, 176f, 7f, 1.6f));
                    Overlay(ref color, pale, EllipseCover(x, y, 250f, 188f, 14f, 10f, 1.6f));
                    break;
                case "ev_print":
                    Overlay(ref color, accent, RingCover(x, y, 192f, 128f, 78f, 96f, 14f));
                    Overlay(ref color, pale, RingCover(x, y, 196f, 136f, 54f, 68f, 11f));
                    Overlay(ref color, accent, RingCover(x, y, 200f, 144f, 32f, 40f, 9f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 176f, 70f, 176f, 188f, 5f, 1.5f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 208f, 78f, 214f, 196f, 4f, 1.5f));
                    break;
                case "ev_ash":
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 168f, 110f, 36f, 2.4f));
                    Overlay(ref color, accent, EllipseCover(x, y, 170f, 150f, 40f, 22f, 2f));
                    Overlay(ref color, pale, EllipseCover(x, y, 220f, 156f, 28f, 16f, 1.8f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 140f, 112f, 148f, 96f, 3f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 168f, 108f, 176f, 90f, 3f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 196f, 106f, 204f, 88f, 3f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 224f, 110f, 236f, 94f, 3f, 1.2f));
                    break;
                case "ev_carpet":
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 150f, 96f, 48f, 2.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 160f, 140f, 224f, 140f, 8f, 1.6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 176f, 128f, 176f, 168f, 4f, 1.3f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 208f, 128f, 208f, 168f, 4f, 1.3f));
                    break;
                case "ev_keys":
                    Overlay(ref color, ink, BoxCover(x, y, 120f, 70f, 264f, 200f, 8f));
                    Overlay(ref color, accent, EllipseCover(x, y, 160f, 110f, 10f, 10f, 1.4f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 110f, 10f, 10f, 1.4f));
                    Overlay(ref color, accent, EllipseCover(x, y, 224f, 110f, 10f, 10f, 1.4f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 160f, 150f, 224f, 150f, 5f, 1.4f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 192f, 150f, 192f, 188f, 4f, 1.3f));
                    break;
                case "ev_log":
                    Overlay(ref color, ink, BoxCover(x, y, 108f, 56f, 276f, 210f, 6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 128f, 90f, 256f, 90f, 2.2f, 1.2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 128f, 118f, 248f, 118f, 2.2f, 1.2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 128f, 146f, 236f, 146f, 2.2f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 128f, 174f, 210f, 174f, 2.4f, 1.2f));
                    break;
                case "ev_umbrella":
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 118f, 92f, 48f, 2.2f));
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 128f, 78f, 34f, 2f) * 0.85f);
                    Overlay(ref color, pale, CapsuleCover(x, y, 192f, 118f, 192f, 210f, 5f, 1.5f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 216f, 12f, 8f, 1.4f));
                    break;
                case "ev_glove":
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 150f, 48f, 70f, 2.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 168f, 92f, 168f, 40f, 8f, 1.6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 186f, 84f, 186f, 28f, 8f, 1.6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 204f, 84f, 204f, 30f, 8f, 1.6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 220f, 92f, 228f, 44f, 8f, 1.6f));
                    Overlay(ref color, pale, EllipseCover(x, y, 192f, 168f, 22f, 16f, 1.6f));
                    break;
                case "ev_footprint":
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 96f, 36f, 42f, 2f));
                    Overlay(ref color, pale, EllipseCover(x, y, 192f, 168f, 28f, 58f, 2.1f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 176f, 150f, 176f, 200f, 4f, 1.3f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 208f, 150f, 208f, 200f, 4f, 1.3f));
                    break;
                case "ev_cigarette":
                    Overlay(ref color, ink, BoxCover(x, y, 108f, 96f, 276f, 168f, 10f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 128f, 132f, 256f, 132f, 8f, 1.6f));
                    Overlay(ref color, pale, EllipseCover(x, y, 192f, 132f, 18f, 10f, 1.5f));
                    break;
                case "ev_earring":
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 88f, 10f, 10f, 1.5f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 192f, 96f, 192f, 132f, 3f, 1.2f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 168f, 28f, 40f, 2f));
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 176f, 12f, 16f, 1.6f));
                    break;
                case "ev_blindspot":
                    Overlay(ref color, ink, BoxCover(x, y, 140f, 88f, 244f, 168f, 8f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 128f, 28f, 22f, 1.8f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 160f, 96f, 224f, 160f, 4f, 1.3f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 224f, 96f, 160f, 160f, 4f, 1.3f));
                    break;
                case "ev_blotter":
                    Overlay(ref color, ink, BoxCover(x, y, 96f, 64f, 288f, 200f, 6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 120f, 100f, 264f, 100f, 2f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 132f, 148f, 148f, 164f, 3.5f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 168f, 140f, 184f, 172f, 3.5f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 204f, 148f, 212f, 164f, 3.5f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 236f, 140f, 260f, 172f, 3.5f, 1.2f));
                    break;
                case "ev_badge":
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 128f, 54f, 70f, 2.2f));
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 128f, 30f, 40f, 2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 192f, 88f, 192f, 108f, 4f, 1.3f));
                    break;
                case "ev_front_hall":
                    Overlay(ref color, ink, CapsuleCover(x, y, 192f, 40f, 192f, 220f, 4f, 1.4f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 80f, 210f, 304f, 210f, 4f, 1.4f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 120f, 80f, 192f, 40f, 3f, 1.3f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 264f, 80f, 192f, 40f, 3f, 1.3f));
                    Overlay(ref color, ink, BoxCover(x, y, 168f, 120f, 216f, 210f, 4f));
                    break;
                case "ev_msg_elena":
                case "ev_msg_marcus":
                    Overlay(ref color, ink, BoxCover(x, y, 96f, 72f, 260f, 168f, 12f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 140f, 168f, 168f, 196f, 8f, 1.5f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 120f, 104f, 236f, 104f, 2.2f, 1.2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 120f, 128f, 210f, 128f, 2.2f, 1.2f));
                    break;
                case "ev_call":
                    Overlay(ref color, accent, CapsuleCover(x, y, 140f, 88f, 244f, 88f, 14f, 2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 140f, 88f, 128f, 176f, 8f, 1.6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 244f, 88f, 256f, 176f, 8f, 1.6f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 128f, 176f, 256f, 176f, 12f, 1.8f));
                    break;
                case "ev_mail":
                case "ev_pc_mail":
                    Overlay(ref color, ink, BoxCover(x, y, 108f, 88f, 276f, 184f, 6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 108f, 88f, 192f, 148f, 4f, 1.4f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 276f, 88f, 192f, 148f, 4f, 1.4f));
                    break;
                case "ev_photo":
                    Overlay(ref color, pale, BoxCover(x, y, 124f, 52f, 260f, 204f, 8f));
                    Overlay(ref color, ink, BoxCover(x, y, 140f, 64f, 244f, 168f, 4f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 116f, 28f, 22f, 1.8f));
                    break;
                case "ev_place":
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 108f, 28f, 28f, 1.8f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 192f, 128f, 192f, 196f, 10f, 1.8f));
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 108f, 10f, 10f, 1.4f));
                    Overlay(ref color, ink, RingCover(x, y, 192f, 196f, 70f, 28f, 6f));
                    break;
                case "ev_vault":
                    Overlay(ref color, ink, EllipseCover(x, y, 192f, 128f, 54f, 54f, 2f));
                    Overlay(ref color, accent, RingCover(x, y, 192f, 128f, 36f, 36f, 6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 192f, 128f, 192f, 88f, 5f, 1.4f));
                    break;
                case "ev_pay":
                    Overlay(ref color, ink, BoxCover(x, y, 132f, 52f, 252f, 212f, 5f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 148f, 80f, 236f, 80f, 2f, 1.2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 148f, 108f, 220f, 108f, 2f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 148f, 168f, 200f, 168f, 2.4f, 1.2f));
                    break;
                case "ev_debt":
                    Overlay(ref color, ink, BoxCover(x, y, 88f, 60f, 296f, 204f, 6f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 160f, 60f, 160f, 204f, 2f, 1.2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 224f, 60f, 224f, 204f, 2f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 108f, 150f, 276f, 150f, 2.2f, 1.2f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 108f, 178f, 248f, 178f, 2.2f, 1.2f));
                    break;
                case "ev_cctv":
                    Overlay(ref color, ink, BoxCover(x, y, 96f, 64f, 288f, 192f, 8f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 128f, 48f, 32f, 2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 96f, 80f, 288f, 80f, 3f, 1.3f));
                    Overlay(ref color, accent, EllipseCover(x, y, 112f, 80f, 6f, 6f, 1.2f));
                    break;
                case "ev_cctv_note":
                    Overlay(ref color, pale, BoxCover(x, y, 120f, 64f, 264f, 200f, 6f));
                    Overlay(ref color, accent, CapsuleCover(x, y, 140f, 100f, 244f, 100f, 2.2f, 1.2f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 140f, 132f, 228f, 132f, 2.2f, 1.2f));
                    Overlay(ref color, ink, CapsuleCover(x, y, 140f, 164f, 210f, 164f, 2.2f, 1.2f));
                    break;
                default:
                    Overlay(ref color, ink, BoxCover(x, y, 118f, 70f, 266f, 196f, 7f));
                    Overlay(ref color, accent, EllipseCover(x, y, 192f, 128f, 36f, 28f, 2f));
                    Overlay(ref color, pale, CapsuleCover(x, y, 140f, 86f, 244f, 86f, 2.2f, 1.2f));
                    break;
            }
        }

        static Color AccentFor(string id)
        {
            switch (id)
            {
                case "ev_safe":
                case "ev_vault":
                    return new Color(0.84f, 0.73f, 0.48f);
                case "ev_latch":
                case "ev_print":
                    return new Color(0.69f, 0.84f, 0.80f);
                case "ev_ash":
                case "ev_cigarette":
                    return new Color(0.84f, 0.52f, 0.38f);
                case "ev_place":
                case "ev_msg_marcus":
                case "ev_debt":
                    return new Color(0.77f, 0.36f, 0.27f);
                case "ev_msg_elena":
                case "ev_earring":
                    return new Color(0.91f, 0.81f, 0.55f);
                case "ev_cctv":
                case "ev_call":
                case "ev_front_hall":
                    return new Color(0.59f, 0.70f, 0.86f);
                default:
                    return new Color(0.83f, 0.66f, 0.34f);
            }
        }

        static float EllipseCover(float x, float y, float cx, float cy, float rx, float ry, float px)
        {
            var dx = (x - cx) / rx;
            var dy = (y - cy) / ry;
            return Cover(Mathf.Sqrt(dx * dx + dy * dy) - 1f, px);
        }

        static float RingCover(float x, float y, float cx, float cy, float rx, float ry, float width)
        {
            var dx = (x - cx) / Mathf.Max(0.001f, rx);
            var dy = (y - cy) / Mathf.Max(0.001f, ry);
            return Cover(Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry) - width, 1.6f);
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

        static float BoxCover(float x, float y, float left, float top, float right, float bottom, float radius)
        {
            var cx = Mathf.Clamp(x, left + radius, right - radius);
            var cy = Mathf.Clamp(y, top + radius, bottom - radius);
            if (x >= left + radius && x <= right - radius && y >= top + radius && y <= bottom - radius)
                return 1f;
            var dx = x - cx;
            var dy = y - cy;
            return Cover(Mathf.Sqrt(dx * dx + dy * dy) - radius, 1.8f);
        }

        static float Cover(float sdf, float px)
        {
            return Mathf.SmoothStep(px, -px, sdf);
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
    }
}
