using System;
using System.Collections.Generic;
using System.Linq;

namespace DetectiveFiles.Data
{
    public sealed class CaseValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new List<string>();

        public void Add(string error)
        {
            if (!string.IsNullOrWhiteSpace(error))
                Errors.Add(error);
        }
    }

    public static class CaseValidator
    {
        public static CaseValidationResult Validate(CaseData caseData)
        {
            var result = new CaseValidationResult();
            if (caseData == null)
            {
                result.Add("Case data is missing.");
                return result;
            }

            Require(result, caseData.id, "Case id is required.");
            Require(result, caseData.title, "Case title is required.");
            Require(result, caseData.briefing, "Case briefing is required.");

            var sceneIds = Ids(caseData.scenes, s => s?.id, "scene", result);
            var evidenceIds = Ids(caseData.evidence, e => e?.id, "evidence", result);
            var suspectIds = Ids(caseData.suspects, s => s?.id, "suspect", result);
            var statementIds = new HashSet<string>(
                (caseData.dialogue ?? Array.Empty<DialogueNode>())
                .Where(node => node != null && !string.IsNullOrWhiteSpace(node.statementId))
                .Select(node => node.statementId));
            var contradictionIds = Ids(caseData.contradictions, c => c?.id, "contradiction", result);
            var timelineIds = Ids(caseData.timeline, t => t?.id, "timeline event", result);

            if (caseData.scenes == null || caseData.scenes.Length == 0)
                result.Add("A case needs at least one investigation location.");
            if (caseData.suspects == null || caseData.suspects.Length == 0)
                result.Add("A case needs at least one suspect.");
            if (caseData.solution == null)
                result.Add("A case needs a solution.");
            if (caseData.deduction == null)
                result.Add("A case needs deduction rules.");

            foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null) continue;
                if (!string.IsNullOrWhiteSpace(evidence.sceneId) && !sceneIds.Contains(evidence.sceneId))
                    result.Add($"Evidence '{evidence.id}' points at missing location '{evidence.sceneId}'.");
            }

            foreach (var node in caseData.dialogue ?? Array.Empty<DialogueNode>())
            {
                if (node == null) continue;
                if (!suspectIds.Contains(node.suspectId))
                    result.Add($"Dialogue '{node.id}' points at missing suspect '{node.suspectId}'.");
                foreach (var evidenceId in node.requiredEvidenceIds ?? Array.Empty<string>())
                {
                    if (!evidenceIds.Contains(evidenceId))
                        result.Add($"Dialogue '{node.id}' requires missing evidence '{evidenceId}'.");
                }
            }

            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null) continue;
                if (!statementIds.Contains(contradiction.statementId))
                    result.Add($"Contradiction '{contradiction.id}' points at missing statement '{contradiction.statementId}'.");
                var hasEvidence = !string.IsNullOrWhiteSpace(contradiction.conflictingEvidenceId);
                var hasStatement = !string.IsNullOrWhiteSpace(contradiction.conflictingStatementId);
                if (!hasEvidence && !hasStatement)
                    result.Add($"Contradiction '{contradiction.id}' needs conflicting evidence or a conflicting statement.");
                if (hasEvidence && !evidenceIds.Contains(contradiction.conflictingEvidenceId))
                    result.Add($"Contradiction '{contradiction.id}' points at missing evidence '{contradiction.conflictingEvidenceId}'.");
                if (hasStatement && !statementIds.Contains(contradiction.conflictingStatementId))
                    result.Add($"Contradiction '{contradiction.id}' points at missing statement '{contradiction.conflictingStatementId}'.");
            }

            var orders = new HashSet<int>();
            foreach (var timelineEvent in caseData.timeline ?? Array.Empty<TimelineEvent>())
            {
                if (timelineEvent == null) continue;
                if (!orders.Add(timelineEvent.verifiedOrder))
                    result.Add($"Timeline order {timelineEvent.verifiedOrder} is used more than once.");
                foreach (var evidenceId in timelineEvent.requiredEvidenceIds ?? Array.Empty<string>())
                {
                    if (!evidenceIds.Contains(evidenceId))
                        result.Add($"Timeline event '{timelineEvent.id}' requires missing evidence '{evidenceId}'.");
                }
            }

            ValidateSolution(caseData, result, evidenceIds, suspectIds, contradictionIds, timelineIds);
            return result;
        }

        static void ValidateSolution(
            CaseData caseData,
            CaseValidationResult result,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds,
            HashSet<string> contradictionIds,
            HashSet<string> timelineIds)
        {
            var solution = caseData.solution;
            if (solution == null) return;

            if (!suspectIds.Contains(solution.suspectId))
                result.Add($"Solution suspect '{solution.suspectId}' is not in the case.");
            Require(result, solution.motiveId, "Solution motive id is required.");
            Require(result, solution.motiveSummary, "Solution motive summary is required.");

            var suspect = (caseData.suspects ?? Array.Empty<SuspectData>())
                .FirstOrDefault(item => item != null && item.id == solution.suspectId);
            if (suspect != null && string.IsNullOrWhiteSpace(suspect.motive))
                result.Add($"Solution suspect '{suspect.id}' has no motive text.");

            foreach (var evidenceId in solution.supportingEvidenceIds ?? Array.Empty<string>())
            {
                if (!evidenceIds.Contains(evidenceId))
                    result.Add($"Solution requires missing evidence '{evidenceId}'.");
                var evidence = (caseData.evidence ?? Array.Empty<EvidenceData>())
                    .FirstOrDefault(item => item != null && item.id == evidenceId);
                if (evidence != null && evidence.redHerring)
                    result.Add($"Solution cannot require red herring '{evidenceId}'.");
            }

            if (solution.supportingEvidenceIds == null || solution.supportingEvidenceIds.Length == 0)
                result.Add("Solution needs supporting evidence.");

            foreach (var contradictionId in solution.contradictionIds ?? Array.Empty<string>())
            {
                if (!contradictionIds.Contains(contradictionId))
                    result.Add($"Solution requires missing contradiction '{contradictionId}'.");
            }

            var solutionOrder = solution.timelineEventIdsInOrder ?? Array.Empty<string>();
            if (solutionOrder.Length == 0)
                result.Add("Solution needs an ordered timeline.");
            foreach (var eventId in solutionOrder)
            {
                if (!timelineIds.Contains(eventId))
                    result.Add($"Solution timeline references missing event '{eventId}'.");
            }

            if (caseData.deduction == null) return;
            if (caseData.deduction.requiredSuspectId != solution.suspectId)
                result.Add("Deduction suspect does not match the solution.");
            if (caseData.deduction.requiredMotiveId != solution.motiveId)
                result.Add("Deduction motive does not match the solution.");
            if (caseData.deduction.minimumScoreForFullClear < 100)
                result.Add("A full clear must require the complete deduction, not a partial guess.");
        }

        static HashSet<string> Ids<T>(T[] items, Func<T, string> idSelector, string label, CaseValidationResult result)
        {
            var ids = new HashSet<string>();
            foreach (var item in items ?? Array.Empty<T>())
            {
                var id = item == null ? null : idSelector(item);
                if (string.IsNullOrWhiteSpace(id))
                {
                    result.Add($"A {label} is missing an id.");
                    continue;
                }
                if (!ids.Add(id))
                    result.Add($"Duplicate {label} id '{id}'.");
            }
            return ids;
        }

        static void Require(CaseValidationResult result, string value, string error)
        {
            if (string.IsNullOrWhiteSpace(value))
                result.Add(error);
        }
    }
}
