using System.Collections.Generic;
using System.IO;
using System.Linq;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Monetization;
using DetectiveFiles.Save;
using NUnit.Framework;
using UnityEngine;

namespace DetectiveFiles.Tests
{
    public class Phase7FullCaseTests
    {
        [Test]
        public void BlueDiamond_SRankPath_ScoresOneHundredFromABlankFile()
        {
            var data = LoadBlueDiamond();
            var validation = CaseValidator.Validate(data);
            Assert.IsTrue(validation.IsValid, string.Join(" | ", validation.Errors));

            var progress = new PlayerProgress { caseId = data.id };
            Assert.AreEqual(0, progress.collectedEvidenceIds.Length);

            var gated = data.hotspots.First(item => item != null && item.id == "hs_blind");
            Assert.IsFalse(InvestigationRules.IsHotspotVisible(gated, progress.collectedEvidenceIds, 1f));

            CollectRooms(data, progress);
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_latch"));
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_ash"));
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_blotter"));
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_blindspot"));
            Assert.AreEqual(3, data.scenes.Length);

            CollectForensicPrint(data, progress);
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_print"));

            ExtractDigitalAndPins(data, progress);
            Assert.IsTrue(InvestigationRules.Contains(progress.unlockedRecordIds, "rec_vault"));
            Assert.IsTrue(InvestigationRules.Contains(progress.unlockedRecordIds, "rec_debt"));
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_place"));
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_debt"));

            var elenaStart = FindNode(data, "elena", "elena_start");
            var earringBefore = InterrogationService.GetChoiceStates(data, new PlayerProgress { caseId = data.id }, elenaStart)
                .First(state => state.Choice.id == "elena_to_earring");
            Assert.IsFalse(earringBefore.IsUnlocked);
            var earringAfter = InterrogationService.GetChoiceStates(data, progress, elenaStart)
                .First(state => state.Choice.id == "elena_to_earring");
            Assert.IsTrue(earringAfter.IsUnlocked);

            ExposeContradictions(data, progress);
            foreach (var id in data.solution.ResolvedContradictionIds())
                Assert.IsTrue(InvestigationRules.Contains(progress.discoveredContradictionIds, id), id);

            VerifyBoard(data, progress);
            Assert.AreEqual(data.boardConnections.Length, progress.verifiedBoardConnectionIds.Length);

            var verified = TimelineDeductionService.VerifyTimeline(
                data,
                progress,
                data.solution.ResolvedTimelineOrder().ToList());
            Assert.IsTrue(verified.Success, verified.Response);
            Assert.AreEqual(0, progress.wrongTimelineAttemptCount);
            Assert.AreEqual(0, progress.wrongConfrontationCount);
            Assert.AreEqual(0, progress.wrongBoardLinkCount);

            var scored = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                progress,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                true);

            Assert.IsTrue(scored.Passed);
            Assert.AreEqual(0, scored.PenaltyTotal);
            Assert.AreEqual(100, scored.TotalScore);
            Assert.AreEqual("S", scored.Rating);
            Assert.IsTrue(progress.isCaseSolved);
            Assert.AreEqual(100, progress.bestScore);
            Assert.AreEqual("S", progress.bestRating);
        }

        [Test]
        public void BlueDiamond_WrongGuessesAndRedHerrings_CannotReachS()
        {
            var data = LoadBlueDiamond();
            var supporting = data.solution.ResolvedSupportingEvidenceIds().ToList();

            var wrongCulprit = PlayCanonical(data);
            var elena = TimelineDeductionService.EvaluateFinalDeduction(
                data, wrongCulprit, "elena", data.solution.ResolvedMotiveId(), supporting, false);
            Assert.IsFalse(elena.Passed);
            Assert.AreNotEqual("S", elena.Rating);
            Assert.Less(elena.TotalScore, 90);

            var redHerringMotive = PlayCanonical(data);
            var cover = TimelineDeductionService.EvaluateFinalDeduction(
                data, redHerringMotive, data.solution.ResolvedCulpritId(), "motive_cover", supporting, false);
            Assert.IsFalse(cover.Passed);
            Assert.AreNotEqual("S", cover.Rating);
            Assert.Less(cover.TotalScore, 90);

            var dump = PlayCanonical(data);
            var spam = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                dump,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.evidence.Select(item => item.id).ToList(),
                true);
            Assert.Less(spam.EvidenceScore, 20);
            Assert.Less(spam.TotalScore, 100);
            Assert.AreNotEqual("S", spam.Rating);

            var unverified = PlayCanonical(data, verifyTimeline: false);
            var noHours = TimelineDeductionService.EvaluateFinalDeduction(
                data, unverified, data.solution.ResolvedCulpritId(), data.solution.ResolvedMotiveId(), supporting, false);
            Assert.AreEqual(0, noHours.TimelineScore);
            Assert.AreNotEqual("S", noHours.Rating);
            Assert.Less(noHours.TotalScore, 90);

            var noisy = PlayCanonical(data);
            noisy.wrongConfrontationCount = 2;
            noisy.wrongBoardLinkCount = 2;
            var penalized = TimelineDeductionService.EvaluateFinalDeduction(
                data, noisy, data.solution.ResolvedCulpritId(), data.solution.ResolvedMotiveId(), supporting, true);
            Assert.Greater(penalized.PenaltyTotal, 0);
            Assert.Less(penalized.TotalScore, 100);
            Assert.AreNotEqual("S", penalized.Rating);
        }

        [Test]
        public void BlueDiamond_HintStagesThenReplayKeepsBestScore()
        {
            var data = LoadBlueDiamond();
            var progress = new PlayerProgress { caseId = data.id };

            var room = CaseHintService.NextHint(data, progress);
            Assert.That(room.Body, Does.Contain("Hartwell study").Or.Contain("room"));
            AssertNoCulpritLeak(room.Body, data);

            CollectRooms(data, progress);
            CollectForensicPrint(data, progress);
            var vault = CaseHintService.NextHint(data, progress);
            Assert.That(vault.Body, Does.Contain("4-digit").Or.Contain("fireplace").Or.Contain("blotter"));
            AssertNoCulpritLeak(vault.Body, data);

            ExtractDigitalAndPins(data, progress);
            var afterDigital = CaseHintService.NextHint(data, progress);
            Assert.That(afterDigital.Screen, Is.EqualTo(AppScreen.Suspects).Or.EqualTo(AppScreen.Board));
            AssertNoCulpritLeak(afterDigital.Body, data);

            ExposeContradictions(data, progress);
            var afterTalk = CaseHintService.NextHint(data, progress);
            Assert.That(afterTalk.Screen, Is.EqualTo(AppScreen.Board).Or.EqualTo(AppScreen.Timeline));
            AssertNoCulpritLeak(afterTalk.Body, data);

            VerifyBoard(data, progress);
            var hours = CaseHintService.NextHint(data, progress);
            Assert.AreEqual(AppScreen.Timeline, hours.Screen);
            AssertNoCulpritLeak(hours.Body, data);

            TimelineDeductionService.VerifyTimeline(data, progress, data.solution.ResolvedTimelineOrder().ToList());
            var deduction = CaseHintService.NextHint(data, progress);
            Assert.AreEqual(AppScreen.Deduction, deduction.Screen);
            Assert.That(deduction.Body, Does.Contain("final deduction").IgnoreCase);
            AssertNoCulpritLeak(deduction.Body, data);

            var scored = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                progress,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                true);
            Assert.AreEqual(100, scored.TotalScore);
            progress.hintsUsedCount = 2;

            var reset = SaveService.ResetCaseProgress(progress);
            Assert.AreEqual("blue_diamond", reset.caseId);
            Assert.AreEqual(0, reset.collectedEvidenceIds.Length);
            Assert.AreEqual(0, reset.discoveredContradictionIds.Length);
            Assert.AreEqual(0, reset.verifiedBoardConnectionIds.Length);
            Assert.IsFalse(reset.isTimelineVerified);
            Assert.IsFalse(reset.isCaseSolved);
            Assert.AreEqual(0, reset.hintsUsedCount);
            Assert.AreEqual(100, reset.bestScore);
            Assert.AreEqual("S", reset.bestRating);
            Assert.That(CaseHintService.NextHint(data, reset).Body, Does.Contain("Hartwell study").Or.Contain("room"));
        }

        [Test]
        public void BlueDiamond_CatalogHintSaveAndScore_RunFullyOffline()
        {
            var catalogPath = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "catalog.json");
            var catalog = new CaseCatalog();
            catalog.LoadFromJson(File.ReadAllText(catalogPath));
            var summary = catalog.Find("blue_diamond");
            Assert.IsNotNull(summary);
            Assert.IsTrue(summary.offline);
            Assert.That(catalogPath, Does.Not.StartWith("http"));

            var data = LoadBlueDiamond();
            Assert.IsTrue(data.offline);
            var vault = data.records.First(item => item != null && item.id == "rec_vault");
            Assert.IsTrue(InvestigationRules.PinMatches(vault, "1847"));
            Assert.IsFalse(InvestigationRules.PinMatches(vault, "0000"));

            var store = new MemorySaveStore();
            var save = new SaveService(store);
            var progress = PlayCanonical(data);
            TimelineDeductionService.EvaluateFinalDeduction(
                data,
                progress,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                true);
            save.SaveProgress(progress);
            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsFalse(loaded.corrupt);
            Assert.AreEqual(100, loaded.progress.bestScore);

            var hint = CaseHintService.NextHint(data, loaded.progress);
            Assert.IsFalse(string.IsNullOrWhiteSpace(hint.Body));
            AssertNoCulpritLeak(hint.Body, data);

            var ads = new OfflineMonetizationGateway();
            Assert.IsTrue(ads.AdsRemoved);
            Assert.IsFalse(ads.CanOfferRewardedHint);
            Assert.IsFalse(ads.HasPremiumPack("hints"));
        }

        static void AssertNoCulpritLeak(string body, CaseData data)
        {
            Assert.That(body, Does.Not.Contain("motive_debt"));
            Assert.That(body, Does.Not.Contain("culprit"));
            Assert.That(body, Does.Not.Contain("took the stone"));
            Assert.That(body, Does.Not.Contain(data.solution.ResolvedSummary()));
        }

        static PlayerProgress PlayCanonical(CaseData data, bool verifyTimeline = true)
        {
            var progress = new PlayerProgress { caseId = data.id };
            CollectRooms(data, progress);
            CollectForensicPrint(data, progress);
            ExtractDigitalAndPins(data, progress);
            ExposeContradictions(data, progress);
            VerifyBoard(data, progress);
            if (verifyTimeline)
            {
                TimelineDeductionService.VerifyTimeline(
                    data,
                    progress,
                    data.solution.ResolvedTimelineOrder().ToList());
            }

            return progress;
        }

        static void CollectRooms(CaseData data, PlayerProgress progress)
        {
            var pending = true;
            while (pending)
            {
                pending = false;
                foreach (var hotspot in data.hotspots ?? System.Array.Empty<HotspotData>())
                {
                    if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.evidenceId)) continue;
                    if (InvestigationRules.Contains(progress.collectedEvidenceIds, hotspot.evidenceId)) continue;
                    if (!InvestigationRules.IsHotspotVisible(hotspot, progress.collectedEvidenceIds, 2f)) continue;
                    progress.collectedEvidenceIds = InvestigationRules.AddUnique(progress.collectedEvidenceIds, hotspot.evidenceId);
                    pending = true;
                }
            }
        }

        static void CollectForensicPrint(CaseData data, PlayerProgress progress)
        {
            Assert.IsTrue(InvestigationRules.Contains(progress.collectedEvidenceIds, "ev_latch"));
            Assert.IsTrue(data.evidence.Any(item => item != null && item.id == "ev_print" && item.kind == EvidenceKind.Forensic));
            progress.collectedEvidenceIds = InvestigationRules.AddUnique(progress.collectedEvidenceIds, "ev_print");
        }

        static void ExtractDigitalAndPins(CaseData data, PlayerProgress progress)
        {
            foreach (var record in data.records ?? System.Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                Assert.IsTrue(InvestigationRules.PinMatches(record, record.pin));
                progress.unlockedRecordIds = InvestigationRules.AddUnique(progress.unlockedRecordIds, record.id);
            }

            foreach (var record in data.records ?? System.Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.evidenceId)) continue;
                if (!InvestigationRules.IsRecordUnlocked(record, progress.collectedEvidenceIds, progress.unlockedRecordIds))
                    continue;
                progress.collectedEvidenceIds = InvestigationRules.AddUnique(progress.collectedEvidenceIds, record.evidenceId);
            }
        }

        static void ExposeContradictions(CaseData data, PlayerProgress progress)
        {
            foreach (var contradiction in data.contradictions ?? System.Array.Empty<ContradictionData>())
            {
                if (contradiction == null) continue;
                var suspect = FindSuspect(data, contradiction.suspectId);
                Assert.IsNotNull(suspect, contradiction.id);
                progress.currentSuspectId = suspect.id;
                progress.currentDialogueNodeId = suspect.startingNodeId;
                progress.interrogatedSuspectIds = InvestigationRules.AddUnique(progress.interrogatedSuspectIds, suspect.id);

                var reached = WalkToNode(data, progress, suspect, contradiction.targetNodeId);
                Assert.IsTrue(reached, "Could not reach " + contradiction.targetNodeId);
                var evidenceId = string.IsNullOrWhiteSpace(contradiction.requiredEvidenceId)
                    ? contradiction.conflictingEvidenceId
                    : contradiction.requiredEvidenceId;
                var result = InterrogationService.TryPresentEvidence(
                    data, progress, suspect.id, progress.currentDialogueNodeId, evidenceId);
                Assert.IsTrue(result.Success, contradiction.id + " " + result.Response);
            }
        }

        static bool WalkToNode(CaseData data, PlayerProgress progress, SuspectData suspect, string targetNodeId)
        {
            var seen = new HashSet<string>();
            var queue = new Queue<string>();
            queue.Enqueue(suspect.startingNodeId);
            while (queue.Count > 0)
            {
                var nodeId = queue.Dequeue();
                if (!seen.Add(nodeId)) continue;
                progress.currentDialogueNodeId = nodeId;
                if (nodeId == targetNodeId) return true;

                var node = FindNode(data, suspect.id, nodeId);
                foreach (var state in InterrogationService.GetChoiceStates(data, progress, node))
                {
                    if (state.IsUnlocked && state.Choice != null && !string.IsNullOrWhiteSpace(state.Choice.nextNodeId))
                        queue.Enqueue(state.Choice.nextNodeId);
                }
            }

            return false;
        }

        static void VerifyBoard(CaseData data, PlayerProgress progress)
        {
            foreach (var connection in data.boardConnections ?? System.Array.Empty<BoardConnectionRule>())
            {
                if (connection == null) continue;
                var result = EvidenceBoardService.TryConnectNodes(data, progress, connection.nodeAId, connection.nodeBId);
                Assert.IsTrue(result.Success, connection.id + " " + result.Response);
            }

            progress.wrongBoardLinkCount = 0;
        }

        static SuspectData FindSuspect(CaseData data, string id)
        {
            foreach (var suspect in data.suspects ?? System.Array.Empty<SuspectData>())
            {
                if (suspect != null && suspect.id == id) return suspect;
            }

            return null;
        }

        static DialogueNode FindNode(CaseData data, string suspectId, string nodeId)
        {
            var suspect = FindSuspect(data, suspectId);
            if (suspect?.dialogueNodes == null) return null;
            foreach (var node in suspect.dialogueNodes)
            {
                if (node != null && node.id == nodeId) return node;
            }

            return null;
        }

        static CaseData LoadBlueDiamond()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            return JsonUtility.FromJson<CaseData>(File.ReadAllText(path));
        }
    }
}
