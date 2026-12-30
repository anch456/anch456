using System.IO;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using NUnit.Framework;
using UnityEngine;

namespace DetectiveFiles.Tests
{
    public class Phase7Tests
    {
        [Test]
        public void SaveService_FillsMissingHintCountOnAnOlderSave()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.ProgressKey, "{\"schemaVersion\":1,\"caseId\":\"blue_diamond\",\"screen\":4}");
            var loaded = new SaveService(store).TryLoadProgress();
            Assert.IsFalse(loaded.corrupt);
            Assert.AreEqual(0, loaded.progress.hintsUsedCount);
        }

        [Test]
        public void ResetCaseProgress_ClearsCluesAndKeepsBestScore()
        {
            var progress = new PlayerProgress
            {
                caseId = "blue_diamond",
                collectedEvidenceIds = new[] { "ev_latch", "ev_place" },
                discoveredContradictionIds = new[] { "con_marcus_place" },
                unlockedRecordIds = new[] { "rec_vault" },
                verifiedBoardConnectionIds = new[] { "link_timestamp_conflict" },
                playerTimelineOrder = new[] { "tl_lock" },
                isTimelineVerified = true,
                isCaseSolved = true,
                bestScore = 92,
                bestRating = "A",
                hintsUsedCount = 3,
                selectedCulpritId = "marcus"
            };

            var reset = SaveService.ResetCaseProgress(progress);
            Assert.AreEqual("blue_diamond", reset.caseId);
            Assert.AreEqual(0, reset.collectedEvidenceIds.Length);
            Assert.AreEqual(0, reset.discoveredContradictionIds.Length);
            Assert.AreEqual(0, reset.unlockedRecordIds.Length);
            Assert.AreEqual(0, reset.verifiedBoardConnectionIds.Length);
            Assert.AreEqual(0, reset.playerTimelineOrder.Length);
            Assert.IsFalse(reset.isTimelineVerified);
            Assert.IsFalse(reset.isCaseSolved);
            Assert.AreEqual(0, reset.hintsUsedCount);
            Assert.AreEqual(92, reset.bestScore);
            Assert.AreEqual("A", reset.bestRating);
            Assert.IsTrue(string.IsNullOrEmpty(reset.selectedCulpritId));
        }

        [Test]
        public void CaseHintService_PointsAtARoomThenTheVaultThenDeduction()
        {
            var data = LoadBlueDiamond();
            var start = CaseHintService.NextHint(data, new PlayerProgress { caseId = data.id });
            Assert.That(start.Body, Does.Contain("Hartwell study").Or.Contain("room"));

            var afterRooms = new PlayerProgress { caseId = data.id };
            foreach (var hotspot in data.hotspots)
            {
                if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.evidenceId)) continue;
                afterRooms.collectedEvidenceIds = InvestigationRules.AddUnique(afterRooms.collectedEvidenceIds, hotspot.evidenceId);
            }

            afterRooms.collectedEvidenceIds = InvestigationRules.AddUnique(afterRooms.collectedEvidenceIds, "ev_print");
            var vault = CaseHintService.NextHint(data, afterRooms);
            Assert.That(vault.Body, Does.Contain("4-digit").Or.Contain("fireplace").Or.Contain("blotter"));

            var ready = UnlockBlueDiamond(data);
            ready.isTimelineVerified = true;
            ready.isCaseSolved = false;
            var deduction = CaseHintService.NextHint(data, ready);
            Assert.That(deduction.Body, Does.Contain("final deduction").IgnoreCase);
            Assert.AreEqual(AppScreen.Deduction, deduction.Screen);
        }

        [Test]
        public void CaseHintService_SnapshotCountsMatchTheCaseFile()
        {
            var data = LoadBlueDiamond();
            var snapshot = CaseHintService.Snapshot(data, new PlayerProgress());
            Assert.AreEqual(data.evidence.Length, snapshot.CluesTotal);
            Assert.AreEqual(0, snapshot.CluesFound);
            Assert.AreEqual(data.contradictions.Length, snapshot.ContradictionsTotal);
            Assert.AreEqual(data.boardConnections.Length, snapshot.BoardLinksTotal);
            Assert.AreEqual(data.timelineEvents.Length, snapshot.TimelineTotal);
            Assert.IsFalse(snapshot.TimelineVerified);
            Assert.IsFalse(snapshot.DeductionReady);
        }

        [Test]
        public void LockedChoiceGuidance_StaysInUniverse()
        {
            var data = LoadBlueDiamond();
            var digital = CaseHintService.LockedChoiceGuidance(data, "ev_cctv");
            Assert.That(digital, Does.Contain("timestamps").IgnoreCase);
            Assert.That(digital, Does.Not.Contain("TODO"));
            Assert.That(digital, Does.Not.Contain("null"));
            var pin = CaseHintService.PinGuidance(data, new DeviceRecord { app = "Locked Vault", pin = "1847" });
            Assert.That(pin, Does.Contain("fireplace"));
        }

        static CaseData LoadBlueDiamond()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            return JsonUtility.FromJson<CaseData>(File.ReadAllText(path));
        }

        static PlayerProgress UnlockBlueDiamond(CaseData data)
        {
            var progress = new PlayerProgress { caseId = data.id };
            foreach (var evidence in data.evidence)
            {
                if (evidence == null) continue;
                progress.collectedEvidenceIds = InvestigationRules.AddUnique(progress.collectedEvidenceIds, evidence.id);
            }

            foreach (var contradiction in data.contradictions)
            {
                if (contradiction == null) continue;
                progress.discoveredContradictionIds = InvestigationRules.AddUnique(progress.discoveredContradictionIds, contradiction.id);
            }

            foreach (var record in data.records)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                progress.unlockedRecordIds = InvestigationRules.AddUnique(progress.unlockedRecordIds, record.id);
            }

            foreach (var suspect in data.suspects)
            {
                if (suspect == null) continue;
                progress.interrogatedSuspectIds = InvestigationRules.AddUnique(progress.interrogatedSuspectIds, suspect.id);
            }

            foreach (var connection in data.boardConnections)
            {
                if (connection == null) continue;
                EvidenceBoardService.TryConnectNodes(data, progress, connection.nodeAId, connection.nodeBId);
            }

            progress.wrongBoardLinkCount = 0;
            return progress;
        }
    }
}
