using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class TimelineDeductionPlayModeTests
    {
        [UnityTest]
        public IEnumerator TimelineTab_VerifiesOrderThenAcceptsTheFinalReport()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);

            var timelineTab = FindButton(bootstrap.InterfaceRoot, "Timeline");
            Assert.IsNotNull(timelineTab, "Timeline tab is still locked.");
            Assert.IsTrue(timelineTab.enabledSelf, "Timeline tab is disabled.");
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("desk-final-deduction"), "Desk deduction badge is missing.");

            Assert.IsTrue(bootstrap.UnlockPhase6ForTest(), "Phase 6 gates did not unlock.");
            Assert.IsTrue(bootstrap.OpenTimelineForTest(), "Timeline did not open.");
            yield return null;
            yield return null;

            Assert.AreEqual("Timeline", bootstrap.CurrentScreenForTest);
            Assert.AreEqual(6, bootstrap.UnlockedTimelineCountForTest);
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "6 / 6 Events Uncovered"));
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Unverified"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("timeline-card-tl_plan"));
            Assert.AreEqual("?", bootstrap.InterfaceRoot.Q<Label>("timeline-time-tl_plan")?.text);
            Assert.IsNull(bootstrap.InterfaceRoot.Q("timeline-verified-stamp"));

            var before = bootstrap.WrongTimelineAttemptCountForTest;
            Assert.IsTrue(bootstrap.MoveTimelineEventForTest("tl_plan", 1), "Event did not move down.");
            yield return null;
            Assert.IsFalse(bootstrap.VerifyTimelineForTest(), "Scrambled hours verified.");
            yield return null;
            Assert.AreEqual(before + 1, bootstrap.WrongTimelineAttemptCountForTest);
            var banner = bootstrap.InterfaceRoot.Q<Label>("timeline-banner");
            Assert.IsNotNull(banner, "Mismatch banner is missing.");
            Assert.That(banner.text, Does.Contain("of"));
            Assert.That(banner.text, Does.Contain("right place"));
            Assert.That(banner.text, Does.Contain("costs points"));
            Assert.That(banner.text, Does.Not.Contain("tl_lock"));
            Assert.IsFalse(bootstrap.IsTimelineVerifiedForTest);

            Assert.IsTrue(bootstrap.MoveTimelineEventForTest("tl_plan", -1), "Event did not move back up.");
            yield return null;
            Assert.IsTrue(bootstrap.VerifyTimelineForTest(), "Canonical hours did not verify.");
            yield return null;
            Assert.IsTrue(bootstrap.IsTimelineVerifiedForTest);
            Assert.IsTrue(bootstrap.SavedTimelineVerifiedForTest(), "Verified timeline was not saved.");
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("timeline-verified-stamp"));
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "TIMELINE VERIFIED"));
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Verified"));
            Assert.AreEqual("20:51", bootstrap.InterfaceRoot.Q<Label>("timeline-time-tl_plan")?.text);
            var proceed = bootstrap.InterfaceRoot.Q("proceed-deduction");
            Assert.IsNotNull(proceed);
            Assert.IsTrue(proceed.ClassListContains("timeline-proceed-ready"));

            Assert.IsTrue(bootstrap.OpenDeductionForTest(), "Final deduction did not open.");
            yield return null;
            Assert.AreEqual("Deduction", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("culprit-marcus"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("motive-motive_debt"));
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Timeline Verified"));

            Assert.IsTrue(bootstrap.SelectCulpritForTest("marcus"));
            Assert.IsTrue(bootstrap.SelectMotiveForTest("motive_debt"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_msg_marcus"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_place"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_carpet"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_cctv"));
            Assert.IsTrue(bootstrap.ToggleSupportingEvidenceForTest("ev_debt"));
            yield return null;
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "Selected: 5"));

            Assert.IsTrue(bootstrap.SubmitDeductionForTest(), "Final report did not submit.");
            yield return null;
            Assert.IsTrue(bootstrap.ShowingDeductionResultsForTest);
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("results-card"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("results-score"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("results-rating"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-suspect"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-motive"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-evidence"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-timeline"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-contradictions"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("breakdown-penalties"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("results-summary"));
            Assert.IsTrue(bootstrap.IsCaseSolvedForTest);
            Assert.Greater(bootstrap.BestScoreForTest, 0);
            Assert.IsTrue(bootstrap.SavedProgressIsCaseSolvedForTest(), "Solved flag was not saved.");
            Assert.Greater(bootstrap.SavedBestScoreForTest(), 0);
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
