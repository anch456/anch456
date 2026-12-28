using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class InterrogationPlayModeTests
    {
        [UnityTest]
        public IEnumerator SuspectInterview_ExposesAContradictionAndSavesProgress()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);

            var suspects = FindButton(bootstrap.InterfaceRoot, "Suspects");
            Assert.IsNotNull(suspects, "Suspects tab is still locked.");
            Assert.IsTrue(suspects.enabledSelf, "Suspects tab is disabled.");
            Assert.IsTrue(bootstrap.OpenSuspectsForTest(), "Suspects roster did not open.");
            yield return null;

            Assert.AreEqual("Suspects", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("suspect-marcus"), "Marcus dossier card is missing.");
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Unquestioned"), "Unquestioned badge is missing.");

            Assert.IsTrue(bootstrap.CollectEvidenceForTest("ev_latch"), "Latch evidence was not collected.");
            Assert.IsTrue(bootstrap.CollectEvidenceForTest("ev_place"), "Location history was not collected.");
            Assert.IsTrue(bootstrap.OpenSuspectForTest("marcus"), "Marcus interview did not open.");
            yield return null;

            Assert.AreEqual("Interrogation", bootstrap.CurrentScreenForTest);
            Assert.IsTrue(bootstrap.PortraitLoadedForTest, "Marcus portrait texture did not load.");
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("suspect-portrait"), "Suspect portrait frame is missing.");
            Assert.AreEqual("marcus_start", bootstrap.CurrentDialogueNodeForTest);

            Assert.IsTrue(bootstrap.ChooseDialogueForTest("marcus_to_alibi"), "Dialogue did not advance to the alibi.");
            yield return null;
            Assert.AreEqual("marcus_alibi", bootstrap.CurrentDialogueNodeForTest);
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "I stayed in the billiard room until 22:00."));

            var before = bootstrap.WrongConfrontationCountForTest;
            Assert.IsFalse(bootstrap.PresentEvidenceForTest("ev_latch"), "Wrong evidence exposed a contradiction.");
            yield return null;
            Assert.AreEqual(before + 1, bootstrap.WrongConfrontationCountForTest);
            var dismissal = bootstrap.InterfaceRoot.Q<Label>("dismissal");
            Assert.IsNotNull(dismissal, "Dismissal line is missing.");
            Assert.That(dismissal.text, Does.Contain("does not touch"));
            Assert.That(dismissal.text, Does.Not.Contain("ev_place"));
            Assert.AreEqual("marcus_alibi", bootstrap.CurrentDialogueNodeForTest);

            Assert.IsTrue(bootstrap.PresentEvidenceForTest("ev_place"), "Matching evidence did not expose the contradiction.");
            yield return null;
            var banner = bootstrap.InterfaceRoot.Q("contradiction-banner");
            Assert.IsNotNull(banner, "Contradiction banner is missing.");
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "CONTRADICTION EXPOSED"));
            Assert.AreEqual("marcus_confession", bootstrap.CurrentDialogueNodeForTest);
            Assert.IsTrue(bootstrap.SavedProgressHasContradictionForTest("con_marcus_place"), "Contradiction was not saved.");
            Assert.IsTrue(bootstrap.SavedProgressHasWrongCountForTest(before + 1), "Wrong confrontation count was not saved.");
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
