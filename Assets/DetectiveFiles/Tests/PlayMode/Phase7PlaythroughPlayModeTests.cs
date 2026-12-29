using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class Phase7PlaythroughPlayModeTests
    {
        [UnityTest]
        [Timeout(180000)]
        public IEnumerator BlueDiamond_SmokeWalkthrough_ReachesResultsThenResets()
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
            Assert.AreEqual("Detective Files", bootstrap.CurrentHeading);

            var loaded = false;
            for (var frame = 0; frame < 120; frame++)
            {
                loaded = bootstrap.OpenCaseForTest("blue_diamond");
                if (loaded) break;
                yield return null;
            }

            Assert.IsTrue(loaded, "Case file did not load.");
            yield return null;
            Assert.AreEqual("Briefing", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "The Missing Blue Diamond"));
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Open investigation desk"));

            Assert.IsTrue(bootstrap.OpenInvestigationDeskForTest(), "Investigation desk did not open.");
            yield return null;
            Assert.AreEqual("InvestigationHub", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Locations"));
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Lead"));
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Final Deduction"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("desk-clues"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("desk-contradictions"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("desk-board"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("desk-timeline"));

            Assert.IsTrue(bootstrap.OpenStudyForTest(), "Study did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.OpenHotspotForTest("hs_latch"), "Window latch inspector did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.CollectInspectedEvidenceForTest(), "Collecting the latch failed.");
            Assert.IsTrue(bootstrap.HasCollectedEvidenceForTest("ev_latch"));

            Assert.IsTrue(bootstrap.OpenDevicesForTest(), "Devices did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.SelectRecordForTest("rec_place"), "Location history did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.ExtractSelectedRecordForTest(), "Extract Evidence failed.");
            Assert.IsTrue(bootstrap.HasCollectedEvidenceForTest("ev_place"));

            Assert.IsTrue(bootstrap.OpenSuspectsForTest(), "Suspects roster did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.OpenSuspectForTest("marcus"), "Marcus interview did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.ChooseDialogueForTest("marcus_to_alibi"), "Dialogue did not reach the alibi.");
            yield return null;
            Assert.IsTrue(bootstrap.PresentEvidenceForTest("ev_place"), "Matching evidence did not expose the contradiction.");
            yield return null;
            Assert.IsTrue(bootstrap.SavedProgressHasContradictionForTest("con_marcus_place"));

            Assert.IsTrue(bootstrap.OpenBoardForTest(), "Evidence board did not open.");
            yield return null;
            yield return null;
            Assert.IsTrue(bootstrap.TryBoardConnectForTest("board_marcus", "board_place"), "Matching pair did not verify.");
            yield return null;
            Assert.IsTrue(bootstrap.HasVerifiedBoardLineForTest("link_timestamp_conflict"));

            Assert.IsTrue(bootstrap.UnlockPhase6ForTest(), "Remaining gates did not unlock.");
            Assert.IsTrue(bootstrap.OpenTimelineForTest(), "Timeline did not open.");
            yield return null;
            yield return null;
            Assert.AreEqual(6, bootstrap.UnlockedTimelineCountForTest);
            Assert.IsTrue(bootstrap.VerifyTimelineForTest(), "Canonical hours did not verify.");
            yield return null;
            Assert.IsTrue(bootstrap.IsTimelineVerifiedForTest);

            Assert.IsTrue(bootstrap.OpenDeductionForTest(), "Final deduction did not open.");
            yield return null;
            Assert.IsTrue(bootstrap.SelectCulpritForTest("marcus"));
            Assert.IsTrue(bootstrap.SelectMotiveForTest("motive_debt"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_msg_marcus"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_place"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_carpet"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_cctv"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_debt"));
            yield return null;
            Assert.IsTrue(bootstrap.SubmitDeductionForTest(), "Final report did not submit.");
            yield return null;
            Assert.IsTrue(bootstrap.ShowingDeductionResultsForTest);
            var score = bootstrap.InterfaceRoot.Q<Label>("results-score");
            var rating = bootstrap.InterfaceRoot.Q<Label>("results-rating");
            Assert.IsNotNull(score, "Results score is missing.");
            Assert.IsNotNull(rating, "Results rating is missing.");
            Assert.That(score.text, Does.Match(@"^\d+$"));
            Assert.That(rating.text, Is.EqualTo("S").Or.EqualTo("A").Or.EqualTo("B").Or.EqualTo("C").Or.EqualTo("D"));
            Assert.IsTrue(bootstrap.IsCaseSolvedForTest);
            Assert.Greater(bootstrap.BestScoreForTest, 0);
            Assert.IsTrue(bootstrap.SavedProgressIsCaseSolvedForTest());
            var best = bootstrap.SavedBestScoreForTest();
            Assert.Greater(best, 0);

            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            bootstrap = null;
            for (var frame = 0; frame < 60; frame++)
            {
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
                if (bootstrap != null && bootstrap.IsInterfaceReady)
                    break;
                yield return null;
            }

            Assert.IsNotNull(bootstrap);
            var resumed = false;
            for (var frame = 0; frame < 120; frame++)
            {
                resumed = bootstrap.ContinueSavedCaseForTest();
                if (resumed) break;
                yield return null;
            }

            Assert.IsTrue(resumed, "Saved investigation did not resume.");
            yield return null;
            Assert.IsTrue(bootstrap.IsCaseSolvedForTest);
            Assert.AreEqual(best, bootstrap.BestScoreForTest);
            Assert.IsTrue(bootstrap.HasCollectedEvidenceForTest("ev_latch"));

            Assert.IsTrue(bootstrap.ResetCaseForTest(), "Replay did not clear the file.");
            yield return null;
            Assert.AreEqual("Briefing", bootstrap.CurrentScreenForTest);
            Assert.IsFalse(bootstrap.HasCollectedEvidenceForTest("ev_latch"));
            Assert.IsFalse(bootstrap.IsCaseSolvedForTest);
            Assert.AreEqual(best, bootstrap.BestScoreForTest);
            Assert.IsNotNull(FindButton(bootstrap.InterfaceRoot, "Replay Case"));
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
