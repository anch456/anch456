using System.IO;
using UnityEditor;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public static class MobileAssetOptimizer
    {
        const string Locations = "Assets/DetectiveFiles/Resources/Locations";
        const string Portraits = "Assets/DetectiveFiles/Resources/Portraits";
        const string Evidence = "Assets/DetectiveFiles/Resources/Evidence";
        const string Audio = "Assets/DetectiveFiles/Resources/Audio";

        [MenuItem("Detective Files/Optimize Mobile Assets")]
        public static void OptimizeFromMenu()
        {
            Optimize();
        }

        [MenuItem("Detective Files/Bake And Optimize Mobile Assets")]
        public static void BakeThenOptimizeFromMenu()
        {
            BakeThenOptimize();
        }

        public static void BakeThenOptimize()
        {
            SuspectPortraitGenerator.GenerateMissing(true);
            EvidenceArtGenerator.Generate(true);
            NoirAudioGenerator.Generate(true);
            Optimize();
        }

        public static void Optimize()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                ConfigureTextures(Locations, "*.jpg", 1536);
                ConfigureTextures(Portraits, "*.png", 512);
                ConfigureTextures(Evidence, "*.png", 512);
                ConfigureAudio(Audio);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Detective Files mobile asset import settings applied.");
        }

        static void ConfigureTextures(string folder, string search, int maxSize)
        {
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.GetFiles(folder, search))
            {
                var path = file.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.maxTextureSize = maxSize;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.textureCompression = TextureImporterCompression.Compressed;

                var android = importer.GetPlatformTextureSettings("Android");
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = maxSize;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.textureCompression = TextureImporterCompression.Compressed;
                android.compressionQuality = 50;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        static void ConfigureAudio(string folder)
        {
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.GetFiles(folder, "*.wav"))
            {
                var path = file.Replace('\\', '/');
                var name = Path.GetFileName(path);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;

                var ambient = name.StartsWith("ambient_");
                var sfx = name.StartsWith("sfx_");
                if (!ambient && !sfx) continue;

                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = ambient ? 0.5f : 0.6f;
                settings.loadType = ambient
                    ? AudioClipLoadType.CompressedInMemory
                    : AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
