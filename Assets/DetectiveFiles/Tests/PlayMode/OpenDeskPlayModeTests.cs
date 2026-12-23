using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class OpenDeskPlayModeTests
    {
        [UnityTest]
        public IEnumerator Briefing_OpenInvestigationDesk_ShowsDesk()
        {
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);

            GameBootstrap bootstrap = null;
            for (var frame = 0; frame < 60; frame++)
            {
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
                if (bootstrap != null && bootstrap.IsInterfaceReady)
                    break;
                yield return null;
            }

            Assert.IsNotNull(bootstrap);
            var loaded = false;
            for (var frame = 0; frame < 120; frame++)
            {
                loaded = bootstrap.OpenCaseForTest("blue_diamond");
                if (loaded) break;
                yield return null;
            }
            Assert.IsTrue(loaded, "Case file did not load.");
            yield return null;

            var button = FindButton(bootstrap.InterfaceRoot, "Open investigation desk");
            Assert.IsNotNull(button, "Open investigation desk button is missing.");
            Assert.IsTrue(button.enabledSelf, "Open investigation desk button is disabled.");

            Assert.IsTrue(bootstrap.OpenInvestigationDeskForTest(), "Investigation desk did not open.");
            yield return null;

            Assert.AreEqual("InvestigationHub", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Locations"), "Desk opened, but location controls did not appear.");
        }

        static Button FindButton(VisualElement root, string text)
        {
            if (root == null) return null;
            foreach (var button in root.Query<Button>().ToList())
            {
                if (button.text == text) return button;
            }
            return null;
        }
    }
}
