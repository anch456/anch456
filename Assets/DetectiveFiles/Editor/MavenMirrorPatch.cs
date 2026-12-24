using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace DetectiveFiles.Editor
{
    public sealed class MavenMirrorPatch : IPostGenerateGradleAndroidProject
    {
        const string Mirror = "maven { url 'https://maven-central.storage-download.googleapis.com/maven2/' }";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var root = Directory.GetParent(path)?.FullName;
            if (string.IsNullOrWhiteSpace(root)) return;
            Patch(Path.Combine(root, "settings.gradle"));
            Patch(Path.Combine(root, "build.gradle"));
            Patch(Path.Combine(path, "build.gradle"));
        }

        static void Patch(string file)
        {
            if (!File.Exists(file)) return;
            var text = File.ReadAllText(file);
            if (text.Contains("maven-central.storage-download.googleapis.com")) return;
            if (!text.Contains("mavenCentral()")) return;
            text = text.Replace("mavenCentral()", Mirror + "\n        mavenCentral()");
            File.WriteAllText(file, text);
            Debug.Log("Added the Maven Central mirror to " + file);
        }
    }
}
