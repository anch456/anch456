using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class BootScenePlayModeTests
    {
        [UnityTest]
        public IEnumerator BootScene_ShowsTitleScreen()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);

            GameBootstrap bootstrap = null;
            for (var frame = 0; frame < 30; frame++)
            {
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
                if (bootstrap != null && bootstrap.IsInterfaceReady)
                    break;
                yield return null;
            }

            Assert.IsNotNull(bootstrap, "Boot scene is missing GameBootstrap.");
            Assert.IsNotNull(bootstrap.GetComponent<PanelRenderer>(), "Boot scene is missing the UI panel.");
            Assert.IsTrue(bootstrap.IsInterfaceReady, "The title interface did not finish loading.");
            Assert.AreEqual("Detective Files", bootstrap.CurrentHeading);
        }
    }
}
