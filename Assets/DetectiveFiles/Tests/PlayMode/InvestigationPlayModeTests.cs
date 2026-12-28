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
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("pin-hs_carpet"), "Carpet pin was not drawn.");
        }

        [UnityTest]
        public IEnumerator StudyPins_ReplaceTheOldHotspotBoxes()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenStudyForTest(), "Study did not open.");
            yield return null;
            yield return null;

            var pins = bootstrap.InterfaceRoot.Query(className: "hotspot-pin").ToList();
            Assert.Greater(pins.Count, 0, "Study pins did not appear.");
            Assert.AreEqual(0, bootstrap.InterfaceRoot.Query(className: "hotspot").ToList().Count, "Old hotspot boxes are still drawn.");
            foreach (var pin in pins)
            {
                Assert.GreaterOrEqual(pin.resolvedStyle.width, 48f, "Pin hit target is smaller than 48px.");
                Assert.LessOrEqual(pin.resolvedStyle.width, 64f, "Pin hit target is oversized.");
                var reticle = pin.Q(className: "hotspot-reticle");
                Assert.IsNotNull(reticle, "Pin reticle is missing.");
                Assert.GreaterOrEqual(reticle.resolvedStyle.width, 28f);
                Assert.LessOrEqual(reticle.resolvedStyle.width, 36f);
                Assert.AreNotEqual(new Color(0.77f, 0.65f, 0.45f, 0.18f), pin.resolvedStyle.backgroundColor);
            }

            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Back to Desk"));
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Scan"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q<Label>("scene-clue-count"));
        }

        [UnityTest]
        public IEnumerator ForensicInspect_CollectsEvidenceAndSavesProgress()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenStudyForTest(), "Study did not open.");
            Assert.IsTrue(bootstrap.OpenHotspotForTest("hs_latch"), "Window latch inspector did not open.");
            yield return null;

            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("object-inspector"), "Object inspector modal is missing.");
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Collect as Evidence"), "Collect as Evidence is missing.");
            Assert.IsTrue(bootstrap.ToggleForensicToolForTest(), "Magnifier / UV Light did not turn on.");
            yield return null;

            Assert.IsTrue(bootstrap.ForensicNoteVisibleForTest, "Forensic note stayed hidden.");
            var note = bootstrap.InterfaceRoot.Q<Label>("forensic-note");
            Assert.IsNotNull(note);
            Assert.That(note.text, Does.Contain("UV light"));

            Assert.IsTrue(bootstrap.CollectInspectedEvidenceForTest(), "Collecting the latch failed.");
            yield return null;

            Assert.IsTrue(bootstrap.HasCollectedEvidenceForTest("ev_latch"), "PlayerProgress did not record the latch.");
            Assert.IsTrue(bootstrap.SavedProgressHasEvidenceForTest("ev_latch"), "SaveService did not store the latch.");
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "LOGGED"), "LOGGED stamp did not appear.");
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

            var extract = FindButton(bootstrap.InterfaceRoot, "Extract Evidence");
            Assert.IsNotNull(extract, "Extract Evidence did not appear.");
            Assert.IsTrue(extract.enabledSelf);
        }

        [UnityTest]
        public IEnumerator VaultPin_RejectsTheWrongCodeAndOpensOn1847()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenVaultForTest(), "Locked Vault did not open.");
            yield return null;

            Assert.IsFalse(bootstrap.SubmitPinForTest("0000"), "Wrong PIN opened the vault.");
            yield return null;
            Assert.IsFalse(bootstrap.IsRecordUnlockedForTest("rec_vault"), "Vault unlocked after a wrong PIN.");
            Assert.That(bootstrap.DevicePinMessageForTest, Does.Contain("does not open"));

            Assert.IsTrue(bootstrap.SubmitPinForTest("1847"), "Correct PIN did not open the vault.");
            yield return null;
            Assert.IsTrue(bootstrap.IsRecordUnlockedForTest("rec_vault"), "Vault stayed locked after the correct PIN.");
        }

        [UnityTest]
        public IEnumerator DigitalExtract_DoesNotDuplicateInventoryEntries()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);
            Assert.IsTrue(bootstrap.OpenDevicesForTest(), "Devices did not open.");
            Assert.IsTrue(bootstrap.SelectRecordForTest("rec_call"), "Call record did not open.");
            yield return null;

            Assert.IsTrue(bootstrap.ExtractSelectedRecordForTest(), "First extract failed.");
            yield return null;
            Assert.AreEqual(1, bootstrap.CountCollectedForTest("ev_call"));
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "EXTRACTED"), "EXTRACTED badge did not appear.");

            Assert.IsTrue(bootstrap.ExtractSelectedRecordForTest(), "Second extract failed.");
            yield return null;
            Assert.AreEqual(1, bootstrap.CountCollectedForTest("ev_call"), "Extracting twice duplicated the call record.");
            Assert.IsTrue(bootstrap.SavedProgressHasEvidenceForTest("ev_call"), "Extracted call was not saved.");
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
