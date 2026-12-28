using System.Collections.Generic;
using System.Linq;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using NUnit.Framework;

namespace DetectiveFiles.Tests
{
    public class Phase6Tests
    {
        [Test]
        public void Validator_RejectsMismatchedTimelineOrder()
        {
            var caseData = DeductionFixture();
            caseData.solution.orderedTimelineEventIds = new[] { "tl_photo", "tl_lock", "tl_leave" };
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("orderedTimelineEventIds"));
        }

        [Test]
        public void Validator_RejectsInvalidCulpritAndMotiveIds()
        {
            var caseData = DeductionFixture();
            caseData.solution.culpritSuspectId = "nobody";
            caseData.solution.correctMotiveId = "motive_ghost";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            var errors = string.Join(" | ", result.Errors);
            Assert.That(errors, Does.Contain("nobody"));
            Assert.That(errors, Does.Contain("motive_ghost"));
        }

        [Test]
        public void Validator_RejectsABrokenTimelinePrerequisite()
        {
            var caseData = DeductionFixture();
            caseData.timelineEvents[1].requiredEvidenceId = "missing_clue";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("missing evidence"));
        }

        [Test]
        public void Validator_AcceptsACompleteDeductionCase()
        {
            var result = CaseValidator.Validate(DeductionFixture());
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));
        }

        [Test]
        public void BlueDiamondCase_CanonicalSolutionScoresOneHundred()
        {
            var data = LoadBlueDiamond();
            var result = CaseValidator.Validate(data);
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));

            Assert.AreEqual(6, data.timelineEvents.Length);
            Assert.AreEqual(4, data.motiveOptions.Length);
            Assert.AreEqual("marcus", data.solution.ResolvedCulpritId());
            Assert.AreEqual("motive_debt", data.solution.ResolvedMotiveId());
            Assert.That(data.solution.ResolvedSupportingEvidenceIds().Length, Is.InRange(3, 5));
            Assert.AreEqual(data.timelineEvents.Length, data.solution.ResolvedTimelineOrder().Length);

            var progress = UnlockBlueDiamond(data);
            var verified = TimelineDeductionService.VerifyTimeline(
                data,
                progress,
                data.solution.ResolvedTimelineOrder().ToList());
            Assert.IsTrue(verified.Success, verified.Response);
            Assert.AreEqual(0, progress.wrongTimelineAttemptCount);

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
        }

        [Test]
        public void BlueDiamondCase_BlindEvidenceDumpScoresLowerThanTheDecisiveSet()
        {
            var data = LoadBlueDiamond();
            var progress = UnlockBlueDiamond(data);
            TimelineDeductionService.VerifyTimeline(data, progress, data.solution.ResolvedTimelineOrder().ToList());

            var precise = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                progress,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                true);
            var spam = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                progress,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.evidence.Select(item => item.id).ToList(),
                true);

            Assert.Less(spam.EvidenceScore, precise.EvidenceScore);
            Assert.Less(spam.TotalScore, precise.TotalScore);
        }

        [Test]
        public void BlueDiamondCase_WrongCulpritOrUnverifiedTimelineCannotReachS()
        {
            var data = LoadBlueDiamond();
            var unlocked = UnlockBlueDiamond(data);
            TimelineDeductionService.VerifyTimeline(data, unlocked, data.solution.ResolvedTimelineOrder().ToList());
            var wrongCulprit = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                unlocked,
                "elena",
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                false);

            var unverified = UnlockBlueDiamond(data);
            var noTimeline = TimelineDeductionService.EvaluateFinalDeduction(
                data,
                unverified,
                data.solution.ResolvedCulpritId(),
                data.solution.ResolvedMotiveId(),
                data.solution.ResolvedSupportingEvidenceIds().ToList(),
                false);

            Assert.IsFalse(wrongCulprit.Passed);
            Assert.AreNotEqual("S", wrongCulprit.Rating);
            Assert.Less(wrongCulprit.TotalScore, 90);
            Assert.AreNotEqual("S", noTimeline.Rating);
            Assert.AreEqual(0, noTimeline.TimelineScore);
            Assert.Less(noTimeline.TotalScore, 90);
        }

        [Test]
        public void VerifyTimeline_ReportsCorrectSlotsAndIncrementsThePenalty()
        {
            var caseData = DeductionFixture();
            var progress = UnlockedProgress();
            var result = TimelineDeductionService.VerifyTimeline(
                caseData,
                progress,
                new List<string> { "tl_lock", "tl_photo", "tl_leave" });

            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, result.CorrectSlots);
            Assert.AreEqual(3, result.TotalSlots);
            Assert.AreEqual(1, progress.wrongTimelineAttemptCount);
            Assert.IsFalse(progress.isTimelineVerified);
            Assert.That(result.Response, Does.Contain("1 of 3"));
            Assert.That(progress.playerTimelineOrder, Is.EqualTo(new[] { "tl_lock", "tl_photo", "tl_leave" }));
        }

        [Test]
        public void VerifyTimeline_AcceptsTheExactOrder()
        {
            var caseData = DeductionFixture();
            var progress = UnlockedProgress();
            var result = TimelineDeductionService.VerifyTimeline(
                caseData,
                progress,
                new List<string> { "tl_lock", "tl_leave", "tl_photo" });

            Assert.IsTrue(result.Success);
            Assert.AreEqual(3, result.CorrectSlots);
            Assert.AreEqual(0, progress.wrongTimelineAttemptCount);
            Assert.IsTrue(progress.isTimelineVerified);
        }

        [Test]
        public void EvaluateFinalDeduction_ScoresACleanRunAtOneHundred()
        {
            var caseData = DeductionFixture();
            var progress = SolvedProgress();
            var result = TimelineDeductionService.EvaluateFinalDeduction(
                caseData,
                progress,
                "marcus",
                "motive_debt",
                new List<string> { "ev_place", "ev_cctv" },
                true);

            Assert.IsTrue(result.Passed);
            Assert.AreEqual(100, result.TotalScore);
            Assert.AreEqual("S", result.Rating);
            Assert.AreEqual(0, result.PenaltyTotal);
            Assert.IsTrue(progress.isCaseSolved);
            Assert.AreEqual(100, progress.bestScore);
            Assert.AreEqual("S", progress.bestRating);
        }

        [Test]
        public void EvaluateFinalDeduction_LosesPrecisionWhenEveryClueIsSelected()
        {
            var caseData = DeductionFixture();
            var progress = SolvedProgress();
            var spam = caseData.evidence.Select(item => item.id).ToList();
            var result = TimelineDeductionService.EvaluateFinalDeduction(
                caseData,
                progress,
                "marcus",
                "motive_debt",
                spam,
                true);

            Assert.IsTrue(result.Passed);
            Assert.Less(result.EvidenceScore, 20);
            Assert.Less(result.TotalScore, 100);
            Assert.That(result.CategoryNotes, Does.Contain("Supporting evidence"));
        }

        [Test]
        public void EvaluateFinalDeduction_WrongCulpritAndMotiveCannotReachMaxScore()
        {
            var caseData = DeductionFixture();
            var progress = SolvedProgress();
            var result = TimelineDeductionService.EvaluateFinalDeduction(
                caseData,
                progress,
                "elena",
                "motive_pride",
                new List<string> { "ev_place", "ev_cctv" },
                false);

            Assert.IsFalse(result.Passed);
            Assert.AreEqual(0, result.SuspectScore);
            Assert.AreEqual(0, result.MotiveScore);
            Assert.Less(result.TotalScore, 100);
            Assert.AreNotEqual("S", result.Rating);
            Assert.AreEqual(1, progress.wrongDeductionAttemptCount);
            Assert.IsFalse(progress.isCaseSolved);
            Assert.That(result.CategoryNotes, Does.Contain("Responsible party"));
            Assert.That(result.CategoryNotes, Does.Contain("Motive"));
            Assert.That(result.Response, Does.Not.Contain("marcus"));
            Assert.That(result.Response, Does.Not.Contain("motive_debt"));
        }

        [Test]
        public void EvaluateFinalDeduction_AppliesWrongAttemptPenaltiesFromEarlierPhases()
        {
            var caseData = DeductionFixture();
            var progress = SolvedProgress();
            progress.wrongConfrontationCount = 2;
            progress.wrongBoardLinkCount = 2;
            progress.wrongTimelineAttemptCount = 2;
            progress.wrongDeductionAttemptCount = 1;
            var result = TimelineDeductionService.EvaluateFinalDeduction(
                caseData,
                progress,
                "marcus",
                "motive_debt",
                new List<string> { "ev_place", "ev_cctv" },
                true);

            Assert.IsTrue(result.Passed);
            Assert.Greater(result.PenaltyTotal, 0);
            Assert.Less(result.TotalScore, 100);
            Assert.AreNotEqual("S", result.Rating);
        }

        [Test]
        public void SaveService_RoundTripsSolvedDeductionState()
        {
            var caseData = DeductionFixture();
            var progress = SolvedProgress();
            TimelineDeductionService.VerifyTimeline(
                caseData,
                progress,
                new List<string> { "tl_lock", "tl_leave", "tl_photo" });
            TimelineDeductionService.EvaluateFinalDeduction(
                caseData,
                progress,
                "marcus",
                "motive_debt",
                new List<string> { "ev_place", "ev_cctv" },
                true);

            var save = new SaveService(new MemorySaveStore());
            save.SaveProgress(progress);
            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsFalse(loaded.corrupt);
            Assert.IsTrue(loaded.progress.isCaseSolved);
            Assert.IsTrue(loaded.progress.isTimelineVerified);
            Assert.AreEqual(100, loaded.progress.bestScore);
            Assert.AreEqual("S", loaded.progress.bestRating);
            Assert.That(loaded.progress.playerTimelineOrder, Is.EqualTo(new[] { "tl_lock", "tl_leave", "tl_photo" }));
            Assert.AreEqual("marcus", loaded.progress.selectedCulpritId);
        }

        [Test]
        public void SaveService_FillsMissingDeductionFieldsOnAnOlderSave()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.ProgressKey, "{\"schemaVersion\":1,\"caseId\":\"blue_diamond\",\"screen\":4}");
            var loaded = new SaveService(store).TryLoadProgress();
            Assert.IsFalse(loaded.corrupt);
            Assert.IsNotNull(loaded.progress.playerTimelineOrder);
            Assert.IsNotNull(loaded.progress.selectedSupportingEvidenceIds);
            Assert.IsFalse(loaded.progress.isTimelineVerified);
            Assert.IsFalse(loaded.progress.isCaseSolved);
            Assert.AreEqual(0, loaded.progress.wrongTimelineAttemptCount);
            Assert.AreEqual(0, loaded.progress.wrongDeductionAttemptCount);
            Assert.AreEqual(0, loaded.progress.bestScore);
        }

        static CaseData LoadBlueDiamond()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            return UnityEngine.JsonUtility.FromJson<CaseData>(System.IO.File.ReadAllText(path));
        }

        static PlayerProgress UnlockBlueDiamond(CaseData data)
        {
            var progress = new PlayerProgress
            {
                caseId = data.id,
                collectedEvidenceIds = data.evidence.Select(item => item.id).ToArray(),
                discoveredContradictionIds = data.contradictions.Select(item => item.id).ToArray()
            };
            foreach (var connection in data.boardConnections ?? System.Array.Empty<BoardConnectionRule>())
            {
                if (connection == null) continue;
                EvidenceBoardService.TryConnectNodes(data, progress, connection.nodeAId, connection.nodeBId);
            }

            progress.wrongBoardLinkCount = 0;
            return progress;
        }

        static PlayerProgress UnlockedProgress()
        {
            return new PlayerProgress
            {
                caseId = "phase6_fixture",
                collectedEvidenceIds = new[] { "ev_place", "ev_cctv", "ev_call", "ev_latch" },
                discoveredContradictionIds = new[] { "con_place", "con_cctv" },
                verifiedBoardConnectionIds = new[] { "link_place" }
            };
        }

        static PlayerProgress SolvedProgress()
        {
            var progress = UnlockedProgress();
            progress.isTimelineVerified = true;
            progress.playerTimelineOrder = new[] { "tl_lock", "tl_leave", "tl_photo" };
            return progress;
        }

        static CaseData DeductionFixture()
        {
            return new CaseData
            {
                id = "phase6_fixture",
                title = "Phase 6 Fixture",
                briefing = "A deduction fixture.",
                scenes = new[] { new SceneData { id = "study", displayName = "Study" } },
                evidence = new[]
                {
                    new EvidenceData { id = "ev_place", title = "Location history", kind = EvidenceKind.Digital },
                    new EvidenceData { id = "ev_cctv", title = "Camera gap", kind = EvidenceKind.Digital },
                    new EvidenceData { id = "ev_call", title = "Call log", kind = EvidenceKind.Document },
                    new EvidenceData { id = "ev_latch", title = "Window latch", kind = EvidenceKind.Physical, redHerring = true }
                },
                suspects = new[]
                {
                    new SuspectData { id = "marcus", displayName = "Marcus Hale", motive = "Debt" },
                    new SuspectData { id = "elena", displayName = "Elena Voss", motive = "Pride" }
                },
                dialogue = new[]
                {
                    new DialogueNode
                    {
                        id = "dlg_alibi",
                        suspectId = "marcus",
                        statementId = "statement_alibi",
                        text = "I stayed in the billiard room."
                    }
                },
                contradictions = new[]
                {
                    new ContradictionData
                    {
                        id = "con_place",
                        statementId = "statement_alibi",
                        conflictingEvidenceId = "ev_place"
                    },
                    new ContradictionData
                    {
                        id = "con_cctv",
                        statementId = "statement_alibi",
                        conflictingEvidenceId = "ev_cctv"
                    }
                },
                motiveOptions = new[]
                {
                    new MotiveOption { id = "motive_debt", label = "Hidden debt", description = "The diamond was collateral." },
                    new MotiveOption { id = "motive_pride", label = "Pride", description = "A curator covering a mistake." }
                },
                timelineEvents = new[]
                {
                    new TimelineEvent
                    {
                        id = "tl_lock",
                        title = "Study locked",
                        description = "Elena locked the study.",
                        timeLabel = "21:10",
                        chronologicalOrder = 1,
                        requiredEvidenceId = "ev_call"
                    },
                    new TimelineEvent
                    {
                        id = "tl_leave",
                        title = "Phone leaves the billiard room",
                        timeLabel = "21:22",
                        chronologicalOrder = 2,
                        requiredEvidenceId = "ev_place"
                    },
                    new TimelineEvent
                    {
                        id = "tl_photo",
                        title = "Terrace photo",
                        timeLabel = "21:31",
                        chronologicalOrder = 3,
                        requiredEvidenceId = "ev_cctv",
                        requiredContradictionId = "con_place"
                    }
                },
                boardConnections = new[]
                {
                    new BoardConnectionRule
                    {
                        id = "link_place",
                        nodeAId = "marcus",
                        nodeBId = "ev_place",
                        connectionType = BoardConnectionType.AlibiBreak,
                        label = "Timestamp Conflict",
                        explanation = "Location history leaves the billiard room.",
                        pointsValue = 10
                    }
                },
                deductionRules = new[]
                {
                    Rule("rule_suspect", DeductionRuleType.Suspect, "marcus", 20),
                    Rule("rule_motive", DeductionRuleType.Motive, "motive_debt", 20),
                    Rule("rule_evidence", DeductionRuleType.Evidence, "ev_place", 20),
                    Rule("rule_contradiction", DeductionRuleType.Contradiction, "con_place", 15),
                    Rule("rule_timeline", DeductionRuleType.Timeline, "tl_leave", 20),
                    Rule("rule_board", DeductionRuleType.BoardLink, "link_place", 5)
                },
                solution = new CaseSolution
                {
                    culpritSuspectId = "marcus",
                    correctMotiveId = "motive_debt",
                    summaryExplanation = "Marcus took the stone for the debt.",
                    requiredSupportingEvidenceIds = new[] { "ev_place", "ev_cctv" },
                    requiredContradictionIds = new[] { "con_place", "con_cctv" },
                    orderedTimelineEventIds = new[] { "tl_lock", "tl_leave", "tl_photo" }
                },
                deduction = new DeductionRule
                {
                    requiredSuspectId = "marcus",
                    requiredMotiveId = "motive_debt",
                    minimumScoreForFullClear = 100
                }
            };
        }

        static DeductionRule Rule(string id, DeductionRuleType type, string targetId, int points)
        {
            return new DeductionRule
            {
                id = id,
                ruleType = type,
                targetId = targetId,
                description = id,
                pointsValue = points
            };
        }
    }
}
