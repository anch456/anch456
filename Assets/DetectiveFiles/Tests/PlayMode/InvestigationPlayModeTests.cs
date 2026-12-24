using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class InvestigationPlayModeTests
    {
        [UnityTest]
        public IEnumerator StudyZoom_RevealsHiddenCarpetAndKeepsTheCloseView()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenStudyForTest(), "Study did not open.");
            yield return null;

            Assert.AreEqual(1f, bootstrap.LocationZoomForTest, 0.01f);
            Assert.IsTrue(bootstrap.LocationArtLoadedForTest, "Study location image did not load.");
            Assert.IsFalse(bootstrap.HiddenCarpetVisibleForTest, "Hidden carpet was visible before zoom.");

            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(bootstrap.ZoomInForTest());
                yield return null;
            }

            Assert.GreaterOrEqual(bootstrap.LocationZoomForTest, 1.55f);
            Assert.IsTrue(bootstrap.HiddenCarpetVisibleForTest, "Close view did not reveal the carpet mark.");
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Carpet mark"), "Carpet mark was not drawn.");
        }

        [UnityTest]
        public IEnumerator DeviceRecord_CanBeOpenedAndExtracted()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenDevicesForTest(), "Devices did not open.");
            yield return null;

            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Calls"), "Phone apps did not appear.");
            Assert.IsTrue(bootstrap.SelectRecordForTest("rec_call"), "Call record did not open.");
            yield return null;

            var extract = FindButton(bootstrap.InterfaceRoot, "Extract as evidence");
            Assert.IsNotNull(extract, "Extract as evidence did not appear.");
            Assert.IsTrue(extract.enabledSelf);
        }

        static IEnumerator LoadDesk(System.Action<GameBootstrap> done)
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
            Assert.IsTrue(bootstrap.OpenInvestigationDeskForTest(), "Investigation desk did not open.");
            yield return null;
            done(bootstrap);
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

        static Label FindLabel(VisualElement root, string text)
        {
            if (root == null) return null;
            foreach (var label in root.Query<Label>().ToList())
            {
                if (label.text == text) return label;
            }
            return null;
        }
    }
}
