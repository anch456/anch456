using System.Collections;
using DetectiveFiles.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace DetectiveFiles.Tests
{
    public class EvidenceBoardPlayModeTests
    {
        [UnityTest]
        public IEnumerator BoardTab_ConnectsAValidPairAndSavesProgress()
        {
            GameBootstrap bootstrap = null;
            yield return LoadDesk(value => bootstrap = value);

            var boardTab = FindButton(bootstrap.InterfaceRoot, "Board");
            Assert.IsNotNull(boardTab, "Board tab is still locked.");
            Assert.IsTrue(boardTab.enabledSelf, "Board tab is disabled.");
            Assert.IsTrue(bootstrap.CollectEvidenceForTest("ev_place"), "Location history was not collected.");
            Assert.IsTrue(bootstrap.OpenBoardForTest(), "Evidence board did not open.");
            yield return null;
            yield return null;

            Assert.AreEqual("Board", bootstrap.CurrentScreenForTest);
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("board-card-board_marcus"), "Marcus board card is missing.");
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("board-card-board_elena"), "Elena board card is missing.");
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("board-card-board_place"), "Location history card is missing.");
            Assert.GreaterOrEqual(bootstrap.VisibleBoardCardCountForTest, 5);
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "0 / 8 Connections Verified"));

            var before = bootstrap.WrongBoardLinkCountForTest;
            Assert.IsFalse(bootstrap.TryBoardConnectForTest("board_marcus", "board_elena"), "Wrong pair verified a string.");
            yield return null;
            Assert.AreEqual(before + 1, bootstrap.WrongBoardLinkCountForTest);
            Assert.AreEqual(0, bootstrap.VerifiedBoardCountForTest);
            Assert.IsFalse(bootstrap.HasVerifiedBoardLineForTest("link_timestamp_conflict"));
            var dismissal = bootstrap.InterfaceRoot.Q<Label>("board-dismissal");
            Assert.IsNotNull(dismissal, "Dismissal line is missing.");
            Assert.That(dismissal.text, Does.Contain("do not belong together"));
            Assert.That(dismissal.text, Does.Not.Contain("link_timestamp_conflict"));
            Assert.IsNull(bootstrap.InterfaceRoot.Q("board-line-label-link_timestamp_conflict"));

            Assert.IsTrue(bootstrap.TryBoardConnectForTest("board_marcus", "board_place"), "Matching pair did not verify.");
            yield return null;
            Assert.AreEqual(1, bootstrap.VerifiedBoardCountForTest);
            Assert.IsTrue(bootstrap.HasVerifiedBoardLineForTest("link_timestamp_conflict"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("board-banner"), "Verified banner is missing.");
            Assert.IsNotNull(FindLabel(bootstrap.InterfaceRoot, "1 / 8 Connections Verified"));
            Assert.IsNotNull(bootstrap.InterfaceRoot.Q("board-line-label-link_timestamp_conflict"));
            Assert.IsTrue(bootstrap.SavedProgressHasBoardConnectionForTest("link_timestamp_conflict"), "Verified string was not saved.");
            Assert.IsTrue(bootstrap.SavedProgressHasWrongBoardCountForTest(before + 1), "Wrong board link count was not saved.");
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
