using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace DetectiveFiles.Cases
{
    public static class StreamingAssetsText
    {
        public static IEnumerator Read(string relativePath, Action<string> onDone)
        {
            var path = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!path.Contains("://") && File.Exists(path))
            {
                onDone(File.ReadAllText(path));
                yield break;
            }

            using (var request = UnityWebRequest.Get(path))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    onDone(null);
                    yield break;
                }

                onDone(request.downloadHandler.text);
            }
        }
    }
}
