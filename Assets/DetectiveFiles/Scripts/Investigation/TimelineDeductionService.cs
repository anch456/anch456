using System;
using System.Collections.Generic;
using DetectiveFiles.Data;
using DetectiveFiles.Save;

namespace DetectiveFiles.Investigation
{
    public sealed class TimelineUnlockResult
    {
        public List<TimelineEvent> Events = new List<TimelineEvent>();
        public int TotalCount;
    }

    public sealed class TimelineVerifyResult
    {
        public bool Success;
        public int CorrectSlots;
        public int TotalSlots;
        public string Response;
        public int WrongTimelineAttemptCount;
    }

    public sealed class DeductionEvaluationResult
    {
        public int SuspectScore;
        public int MotiveScore;
        public int EvidenceScore;
        public int TimelineScore;
        public int ContradictionScore;
        public int BoardScore;
        public int ComponentTotal;
        public int PenaltyTotal;
        public int TotalScore;
        public string Rating;
        public bool Passed;
        public List<string> CategoryNotes = new List<string>();
        public string Response;
    }

    public static class TimelineDeductionService
    {
        const int SuspectWeight = 20;
        const int MotiveWeight = 20;
        const int EvidenceWeight = 20;
        const int TimelineWeight = 20;
        const int ContradictionWeight = 20;
        const int BoardWeight = 5;

        public static TimelineUnlockResult GetUnlockedTimelineEvents(CaseData caseData, PlayerProgress progress)
        {
            var result = new TimelineUnlockResult();
            SaveService.Normalize(progress);
            var events = Events(caseData);
            result.TotalCount = Count(events);
            foreach (var item in events)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                if (IsUnlocked(item, progress))
                    result.Events.Add(item);
            }

            return result;
        }

        public static TimelineVerifyResult VerifyTimeline(CaseData caseData, PlayerProgress progress, List<string> submittedOrder)
        {
            var result = new TimelineVerifyResult();
            if (caseData == null || progress == null)
            {
                result.Response = "The timeline cannot be checked.";
                return result;
            }

            SaveService.Normalize(progress);
            var order = submittedOrder ?? new List<string>();
            progress.playerTimelineOrder = order.ToArray();

            var expected = caseData.solution == null
                ? Array.Empty<string>()
                : caseData.solution.ResolvedTimelineOrder();
            result.TotalSlots = expected.Length;
            result.CorrectSlots = CountMatchingSlots(order, expected);

            var unlocked = GetUnlockedTimelineEvents(caseData, progress);
            if (unlocked.Events.Count < unlocked.TotalCount)
            {
                progress.wrongTimelineAttemptCount++;
                result.WrongTimelineAttemptCount = progress.wrongTimelineAttemptCount;
                result.Response = "Some hours are still locked. Collect clues, break alibis, and pin board strings first.";
                return result;
            }

            if (expected.Length > 0 && result.CorrectSlots == expected.Length && order.Count == expected.Length)
            {
                progress.isTimelineVerified = true;
                result.Success = true;
                result.WrongTimelineAttemptCount = progress.wrongTimelineAttemptCount;
                result.Response = "The hours line up.";
                return result;
            }

            progress.wrongTimelineAttemptCount++;
            progress.isTimelineVerified = false;
            result.WrongTimelineAttemptCount = progress.wrongTimelineAttemptCount;
            result.Response = result.CorrectSlots + " of " + result.TotalSlots + " hours sit in the right place.";
            return result;
        }

        public static DeductionEvaluationResult EvaluateFinalDeduction(
            CaseData caseData,
            PlayerProgress progress,
            string culpritId,
            string motiveId,
            List<string> supportingEvidenceIds,
            bool finalizeCase)
        {
            var result = new DeductionEvaluationResult();
            if (caseData == null || progress == null)
            {
                result.Response = "The accusation cannot be scored.";
                result.Rating = "D";
                return result;
            }

            SaveService.Normalize(progress);
            var selected = supportingEvidenceIds ?? new List<string>();
            progress.selectedCulpritId = culpritId;
            progress.selectedMotiveId = motiveId;
            progress.selectedSupportingEvidenceIds = selected.ToArray();

            var solution = caseData.solution;
            var requiredEvidence = solution == null ? Array.Empty<string>() : solution.ResolvedSupportingEvidenceIds();
            var requiredContradictions = solution == null ? Array.Empty<string>() : solution.ResolvedContradictionIds();
            var culpritOk = solution != null && culpritId == solution.ResolvedCulpritId();
            var motiveOk = solution != null && motiveId == solution.ResolvedMotiveId();

            var contradictionWeight = ContradictionWeight;
            var boardWeight = 0;
            if (HasBoardLinkRules(caseData))
            {
                contradictionWeight = ContradictionWeight - BoardWeight;
                boardWeight = BoardWeight;
            }

            result.SuspectScore = culpritOk ? SuspectWeight : 0;
            result.MotiveScore = motiveOk ? MotiveWeight : 0;
            result.EvidenceScore = WeightedF1(selected, requiredEvidence, EvidenceWeight);
            result.TimelineScore = progress.isTimelineVerified ? TimelineWeight : 0;
            result.ContradictionScore = WeightedF1(progress.discoveredContradictionIds, requiredContradictions, contradictionWeight);
            result.BoardScore = boardWeight == 0
                ? 0
                : WeightedF1(progress.verifiedBoardConnectionIds, BoardLinkTargets(caseData), boardWeight);
            result.ComponentTotal = result.SuspectScore + result.MotiveScore + result.EvidenceScore
                + result.TimelineScore + result.ContradictionScore + result.BoardScore;

            if (!culpritOk) result.CategoryNotes.Add("Responsible party");
            if (!motiveOk) result.CategoryNotes.Add("Motive");
            if (result.EvidenceScore < EvidenceWeight) result.CategoryNotes.Add("Supporting evidence");
            if (result.TimelineScore < TimelineWeight) result.CategoryNotes.Add("Timeline");
            if (result.ContradictionScore < contradictionWeight) result.CategoryNotes.Add("Contradictions");
            if (boardWeight > 0 && result.BoardScore < boardWeight) result.CategoryNotes.Add("Board links");

            var wrongs = progress.wrongConfrontationCount
                + progress.wrongBoardLinkCount
                + progress.wrongTimelineAttemptCount
                + progress.wrongDeductionAttemptCount;
            result.PenaltyTotal = progress.wrongConfrontationCount * 4
                + progress.wrongBoardLinkCount * 3
                + progress.wrongTimelineAttemptCount * 6
                + progress.wrongDeductionAttemptCount * 8;

            var score = result.ComponentTotal - result.PenaltyTotal;
            if (score < 0) score = 0;
            if (wrongs > 0 && score > 99) score = 99;
            if (wrongs >= 3 && score > 89) score = 89;
            result.TotalScore = score;
            result.Rating = RatingFor(score);
            result.Passed = culpritOk && motiveOk;

            if (!result.Passed && !finalizeCase)
                progress.wrongDeductionAttemptCount++;

            if (result.Passed || finalizeCase)
            {
                if (result.Passed)
                    progress.isCaseSolved = true;
                if (result.TotalScore >= progress.bestScore)
                {
                    progress.bestScore = result.TotalScore;
                    progress.bestRating = result.Rating;
                }
            }

            result.Response = result.Passed
                ? "The desk accepts the accusation."
                : "The accusation does not hold. Check the marked categories and try again.";
            return result;
        }

        static bool IsUnlocked(TimelineEvent item, PlayerProgress progress)
        {
            if (!string.IsNullOrWhiteSpace(item.requiredEvidenceId)
                && !InvestigationRules.Contains(progress?.collectedEvidenceIds, item.requiredEvidenceId))
                return false;

            foreach (var evidenceId in item.requiredEvidenceIds ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(evidenceId)
                    && !InvestigationRules.Contains(progress?.collectedEvidenceIds, evidenceId))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(item.requiredContradictionId)
                && !InvestigationRules.Contains(progress?.discoveredContradictionIds, item.requiredContradictionId))
                return false;

            if (!string.IsNullOrWhiteSpace(item.requiredBoardConnectionId)
                && !InvestigationRules.Contains(progress?.verifiedBoardConnectionIds, item.requiredBoardConnectionId))
                return false;

            return true;
        }

        static TimelineEvent[] Events(CaseData caseData)
        {
            if (caseData?.timelineEvents != null && caseData.timelineEvents.Length > 0)
                return caseData.timelineEvents;
            return caseData?.timeline ?? Array.Empty<TimelineEvent>();
        }

        static int Count(TimelineEvent[] events)
        {
            var count = 0;
            foreach (var item in events ?? Array.Empty<TimelineEvent>())
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.id))
                    count++;
            }

            return count;
        }

        static int CountMatchingSlots(List<string> submitted, string[] expected)
        {
            var count = 0;
            var limit = Math.Min(submitted.Count, expected.Length);
            for (var i = 0; i < limit; i++)
            {
                if (submitted[i] == expected[i])
                    count++;
            }

            return count;
        }

        static int WeightedF1(IEnumerable<string> selected, string[] required, int weight)
        {
            if (weight <= 0) return 0;
            var requiredSet = new HashSet<string>();
            foreach (var id in required ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(id))
                    requiredSet.Add(id);
            }

            if (requiredSet.Count == 0) return weight;

            var selectedSet = new HashSet<string>();
            if (selected != null)
            {
                foreach (var id in selected)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        selectedSet.Add(id);
                }
            }

            if (selectedSet.Count == 0) return 0;

            var hits = 0;
            foreach (var id in selectedSet)
            {
                if (requiredSet.Contains(id))
                    hits++;
            }

            var precision = (float)hits / selectedSet.Count;
            var recall = (float)hits / requiredSet.Count;
            if (precision <= 0f || recall <= 0f) return 0;
            var f1 = 2f * precision * recall / (precision + recall);
            return (int)Math.Round(weight * f1);
        }

        static bool HasBoardLinkRules(CaseData caseData)
        {
            foreach (var rule in caseData.deductionRules ?? Array.Empty<DeductionRule>())
            {
                if (rule != null && rule.ruleType == DeductionRuleType.BoardLink)
                    return true;
            }

            return false;
        }

        static string[] BoardLinkTargets(CaseData caseData)
        {
            var ids = new List<string>();
            foreach (var rule in caseData.deductionRules ?? Array.Empty<DeductionRule>())
            {
                if (rule != null && rule.ruleType == DeductionRuleType.BoardLink && !string.IsNullOrWhiteSpace(rule.targetId))
                    ids.Add(rule.targetId);
            }

            return ids.ToArray();
        }

        static string RatingFor(int score)
        {
            if (score >= 90) return "S";
            if (score >= 75) return "A";
            if (score >= 60) return "B";
            if (score >= 45) return "C";
            return "D";
        }
    }
}
