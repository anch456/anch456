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
                .Concat((caseData.suspects ?? Array.Empty<SuspectData>())
                    .Where(suspect => suspect?.dialogueNodes != null)
                    .SelectMany(suspect => suspect.dialogueNodes))
                .Where(node => node != null && !string.IsNullOrWhiteSpace(node.statementId))
                .Select(node => node.statementId));
            var contradictionIds = Ids(caseData.contradictions, c => c?.id, "contradiction", result);
            var timelineSource = TimelineEvents(caseData);
            var timelineIds = Ids(timelineSource, t => t?.id, "timeline event", result);
            var motiveIds = Ids(caseData.motiveOptions, m => m?.id, "motive", result);
            var boardConnectionIds = Ids(caseData.boardConnections, c => c?.id, "board connection", result);

            if (caseData.scenes == null || caseData.scenes.Length == 0)
                result.Add("A case needs at least one investigation location.");
            if (caseData.suspects == null || caseData.suspects.Length == 0)
                result.Add("A case needs at least one suspect.");
            if (caseData.solution == null)
                result.Add("A case needs a solution.");
            if (caseData.deduction == null && Empty(caseData.deductionRules))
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
                if (!string.IsNullOrWhiteSpace(contradiction.statementId) && !statementIds.Contains(contradiction.statementId))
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
            foreach (var timelineEvent in timelineSource)
            {
                if (timelineEvent == null) continue;
                var order = timelineEvent.ResolvedOrder();
                if (!orders.Add(order))
                    result.Add($"Timeline order {order} is used more than once.");
                foreach (var evidenceId in timelineEvent.requiredEvidenceIds ?? Array.Empty<string>())
                {
                    if (!evidenceIds.Contains(evidenceId))
                        result.Add($"Timeline event '{timelineEvent.id}' requires missing evidence '{evidenceId}'.");
                }
            }

            ValidateSolution(caseData, result, evidenceIds, suspectIds, contradictionIds, timelineIds);
            ValidateInterrogation(caseData, result, evidenceIds, suspectIds);
            ValidateBoard(caseData, result, evidenceIds, suspectIds, contradictionIds);
            ValidatePhase6(caseData, result, evidenceIds, suspectIds, contradictionIds, timelineIds, motiveIds, boardConnectionIds);
            return result;
        }

        static void ValidateBoard(
            CaseData caseData,
            CaseValidationResult result,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds,
            HashSet<string> contradictionIds)
        {
            if (!UsesBoard(caseData))
                return;

            var boardNodeIds = new HashSet<string>();
            foreach (var node in caseData.boardNodes ?? Array.Empty<BoardNodeData>())
            {
                if (node == null)
                {
                    result.Add("A board node is missing an id.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(node.id))
                {
                    result.Add("A board node is missing an id.");
                    continue;
                }

                if (!boardNodeIds.Add(node.id))
                    result.Add($"Duplicate board node id '{node.id}'.");

                if (!string.IsNullOrWhiteSpace(node.referenceId) && !KnownReference(node, evidenceIds, suspectIds, contradictionIds))
                    result.Add($"Board node '{node.id}' points at missing reference '{node.referenceId}'.");
                if (!string.IsNullOrWhiteSpace(node.requiredEvidenceId) && !evidenceIds.Contains(node.requiredEvidenceId))
                    result.Add($"Board node '{node.id}' requires missing evidence '{node.requiredEvidenceId}'.");
                if (!string.IsNullOrWhiteSpace(node.requiredContradictionId) && !contradictionIds.Contains(node.requiredContradictionId))
                    result.Add($"Board node '{node.id}' requires missing contradiction '{node.requiredContradictionId}'.");
            }

            var pairs = new HashSet<string>();
            foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null)
                {
                    result.Add("A board connection is missing an id.");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(connection.id))
                    result.Add("A board connection is missing an id.");

                if (string.IsNullOrWhiteSpace(connection.nodeAId) || string.IsNullOrWhiteSpace(connection.nodeBId))
                {
                    result.Add($"Board connection '{connection.id}' needs two node ids.");
                    continue;
                }

                if (connection.nodeAId == connection.nodeBId)
                    result.Add($"Board connection '{connection.id}' cannot link a node to itself.");

                if (!ResolvesBoardEndpoint(connection.nodeAId, boardNodeIds, evidenceIds, suspectIds))
                    result.Add($"Board connection '{connection.id}' points at missing node '{connection.nodeAId}'.");
                if (!ResolvesBoardEndpoint(connection.nodeBId, boardNodeIds, evidenceIds, suspectIds))
                    result.Add($"Board connection '{connection.id}' points at missing node '{connection.nodeBId}'.");

                var key = UnorderedPair(connection.nodeAId, connection.nodeBId);
                if (!string.IsNullOrWhiteSpace(key) && !pairs.Add(key))
                    result.Add($"Duplicate board connection between '{connection.nodeAId}' and '{connection.nodeBId}'.");
            }
        }

        static bool UsesBoard(CaseData caseData)
        {
            if (caseData.boardNodes != null && caseData.boardNodes.Length > 0) return true;
            if (caseData.boardConnections != null && caseData.boardConnections.Length > 0) return true;
            return false;
        }

        static bool KnownReference(
            BoardNodeData node,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds,
            HashSet<string> contradictionIds)
        {
            if (node == null || string.IsNullOrWhiteSpace(node.referenceId)) return true;
            if (suspectIds.Contains(node.referenceId)) return true;
            if (evidenceIds.Contains(node.referenceId)) return true;
            if (contradictionIds.Contains(node.referenceId)) return true;
            return false;
        }

        static bool ResolvesBoardEndpoint(
            string id,
            HashSet<string> boardNodeIds,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            return boardNodeIds.Contains(id) || evidenceIds.Contains(id) || suspectIds.Contains(id);
        }

        static string UnorderedPair(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return null;
            return string.CompareOrdinal(a, b) <= 0 ? a + "\u001f" + b : b + "\u001f" + a;
        }

        static void ValidateInterrogation(
            CaseData caseData,
            CaseValidationResult result,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds)
        {
            if (!UsesInterrogationGraph(caseData))
                return;

            var nodes = CollectNodes(caseData);
            var nodeIds = new HashSet<string>();
            foreach (var node in nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id))
                {
                    result.Add("An interrogation node is missing an id.");
                    continue;
                }
                if (!nodeIds.Add(node.id))
                    result.Add($"Duplicate interrogation node id '{node.id}'.");
            }

            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null) continue;
                if (string.IsNullOrWhiteSpace(suspect.startingNodeId) || !nodeIds.Contains(suspect.startingNodeId))
                    result.Add($"Suspect '{suspect.id}' needs a valid startingNodeId.");
            }

            foreach (var node in nodes)
            {
                if (node?.choices == null) continue;
                foreach (var choice in node.choices)
                {
                    if (choice == null) continue;
                    if (string.IsNullOrWhiteSpace(choice.nextNodeId) || !nodeIds.Contains(choice.nextNodeId))
                        result.Add($"Choice '{choice.id}' on node '{node.id}' points at missing node '{choice.nextNodeId}'.");
                    if (!string.IsNullOrWhiteSpace(choice.requiredEvidenceId) && !evidenceIds.Contains(choice.requiredEvidenceId))
                        result.Add($"Choice '{choice.id}' requires missing evidence '{choice.requiredEvidenceId}'.");
                }
            }

            var reachableContradictions = 0;
            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null) continue;
                var evidenceId = RequiredEvidence(contradiction);
                if (string.IsNullOrWhiteSpace(contradiction.targetNodeId) || !nodeIds.Contains(contradiction.targetNodeId))
                    result.Add($"Contradiction '{contradiction.id}' points at missing node '{contradiction.targetNodeId}'.");
                if (!string.IsNullOrWhiteSpace(contradiction.rewardNextNodeId) && !nodeIds.Contains(contradiction.rewardNextNodeId))
                    result.Add($"Contradiction '{contradiction.id}' reward points at missing node '{contradiction.rewardNextNodeId}'.");
                if (string.IsNullOrWhiteSpace(evidenceId) || !evidenceIds.Contains(evidenceId))
                    result.Add($"Contradiction '{contradiction.id}' requires missing evidence '{evidenceId}'.");
                if (!string.IsNullOrWhiteSpace(contradiction.suspectId) && !suspectIds.Contains(contradiction.suspectId))
                    result.Add($"Contradiction '{contradiction.id}' points at missing suspect '{contradiction.suspectId}'.");
                if (IsReachableContradiction(caseData, contradiction, nodeIds))
                    reachableContradictions++;
            }

            if ((caseData.suspects ?? Array.Empty<SuspectData>()).Length > 0 && reachableContradictions < 3)
                result.Add("A case with suspects needs at least 3 reachable contradictions.");
        }

        static bool UsesInterrogationGraph(CaseData caseData)
        {
            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null) continue;
                if (!string.IsNullOrWhiteSpace(suspect.startingNodeId)) return true;
                if (suspect.dialogueNodes != null && suspect.dialogueNodes.Count > 0) return true;
            }

            foreach (var node in caseData.dialogue ?? Array.Empty<DialogueNode>())
            {
                if (node?.choices != null && node.choices.Count > 0) return true;
            }

            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction != null && !string.IsNullOrWhiteSpace(contradiction.targetNodeId))
                    return true;
            }

            return false;
        }

        static List<DialogueNode> CollectNodes(CaseData caseData)
        {
            var nodes = new List<DialogueNode>();
            foreach (var node in caseData.dialogue ?? Array.Empty<DialogueNode>())
            {
                if (node != null) nodes.Add(node);
            }

            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect?.dialogueNodes == null) continue;
                foreach (var node in suspect.dialogueNodes)
                {
                    if (node != null) nodes.Add(node);
                }
            }

            return nodes;
        }

        static bool IsReachableContradiction(CaseData caseData, ContradictionData contradiction, HashSet<string> nodeIds)
        {
            if (contradiction == null || string.IsNullOrWhiteSpace(contradiction.targetNodeId) || !nodeIds.Contains(contradiction.targetNodeId))
                return false;
            var evidenceId = RequiredEvidence(contradiction);
            if (string.IsNullOrWhiteSpace(evidenceId)) return false;

            var reachable = new HashSet<string>();
            var pending = new Queue<string>();
            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null || string.IsNullOrWhiteSpace(suspect.startingNodeId)) continue;
                if (!string.IsNullOrWhiteSpace(contradiction.suspectId) && suspect.id != contradiction.suspectId) continue;
                pending.Enqueue(suspect.startingNodeId);
            }

            var nodes = CollectNodes(caseData);
            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!reachable.Add(id)) continue;
                var node = nodes.Find(item => item != null && item.id == id);
                if (node?.choices == null) continue;
                foreach (var choice in node.choices)
                {
                    if (choice != null && !string.IsNullOrWhiteSpace(choice.nextNodeId))
                        pending.Enqueue(choice.nextNodeId);
                }
            }

            foreach (var item in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (item != null && reachable.Contains(item.targetNodeId) && !string.IsNullOrWhiteSpace(item.rewardNextNodeId))
                    pending.Enqueue(item.rewardNextNodeId);
            }

            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!reachable.Add(id)) continue;
                var node = nodes.Find(item => item != null && item.id == id);
                if (node?.choices == null) continue;
                foreach (var choice in node.choices)
                {
                    if (choice != null && !string.IsNullOrWhiteSpace(choice.nextNodeId))
                        pending.Enqueue(choice.nextNodeId);
                }
            }

            return reachable.Contains(contradiction.targetNodeId);
        }

        static string RequiredEvidence(ContradictionData contradiction)
        {
            if (contradiction == null) return null;
            return string.IsNullOrWhiteSpace(contradiction.requiredEvidenceId)
                ? contradiction.conflictingEvidenceId
                : contradiction.requiredEvidenceId;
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

            var culpritId = solution.ResolvedCulpritId();
            if (!suspectIds.Contains(culpritId))
                result.Add($"Solution suspect '{culpritId}' is not in the case.");
            Require(result, solution.ResolvedMotiveId(), "Solution motive id is required.");
            Require(result, solution.ResolvedSummary(), "Solution motive summary is required.");

            var suspect = (caseData.suspects ?? Array.Empty<SuspectData>())
                .FirstOrDefault(item => item != null && item.id == culpritId);
            if (suspect != null && string.IsNullOrWhiteSpace(suspect.motive))
                result.Add($"Solution suspect '{suspect.id}' has no motive text.");

            var supporting = solution.ResolvedSupportingEvidenceIds();
            foreach (var evidenceId in supporting)
            {
                if (!evidenceIds.Contains(evidenceId))
                    result.Add($"Solution requires missing evidence '{evidenceId}'.");
                var evidence = (caseData.evidence ?? Array.Empty<EvidenceData>())
                    .FirstOrDefault(item => item != null && item.id == evidenceId);
                if (evidence != null && evidence.redHerring)
                    result.Add($"Solution cannot require red herring '{evidenceId}'.");
            }

            if (supporting.Length == 0)
                result.Add("Solution needs supporting evidence.");

            foreach (var contradictionId in solution.ResolvedContradictionIds())
            {
                if (!contradictionIds.Contains(contradictionId))
                    result.Add($"Solution requires missing contradiction '{contradictionId}'.");
            }

            var solutionOrder = solution.ResolvedTimelineOrder();
            if (solutionOrder.Length == 0)
                result.Add("Solution needs an ordered timeline.");
            foreach (var eventId in solutionOrder)
            {
                if (!timelineIds.Contains(eventId))
                    result.Add($"Solution timeline references missing event '{eventId}'.");
            }

            if (caseData.deduction == null) return;
            if (!string.IsNullOrWhiteSpace(caseData.deduction.requiredSuspectId)
                && caseData.deduction.requiredSuspectId != culpritId)
                result.Add("Deduction suspect does not match the solution.");
            if (!string.IsNullOrWhiteSpace(caseData.deduction.requiredMotiveId)
                && caseData.deduction.requiredMotiveId != solution.ResolvedMotiveId())
                result.Add("Deduction motive does not match the solution.");
            if (caseData.deduction.minimumScoreForFullClear > 0 && caseData.deduction.minimumScoreForFullClear < 100)
                result.Add("A full clear must require the complete deduction, not a partial guess.");
        }

        static void ValidatePhase6(
            CaseData caseData,
            CaseValidationResult result,
            HashSet<string> evidenceIds,
            HashSet<string> suspectIds,
            HashSet<string> contradictionIds,
            HashSet<string> timelineIds,
            HashSet<string> motiveIds,
            HashSet<string> boardConnectionIds)
        {
            if (!UsesPhase6(caseData))
                return;

            var events = TimelineEvents(caseData);
            var sorted = events
                .Where(item => item != null && !string.IsNullOrWhiteSpace(item.id))
                .OrderBy(item => item.ResolvedOrder())
                .ToList();
            var previous = 0;
            foreach (var item in sorted)
            {
                var order = item.ResolvedOrder();
                if (order <= previous)
                    result.Add($"Timeline order {order} is not strictly increasing.");
                previous = order;
            }

            foreach (var item in events)
            {
                if (item == null) continue;
                if (!string.IsNullOrWhiteSpace(item.requiredEvidenceId) && !evidenceIds.Contains(item.requiredEvidenceId))
                    result.Add($"Timeline event '{item.id}' requires missing evidence '{item.requiredEvidenceId}'.");
                if (!string.IsNullOrWhiteSpace(item.requiredContradictionId) && !contradictionIds.Contains(item.requiredContradictionId))
                    result.Add($"Timeline event '{item.id}' requires missing contradiction '{item.requiredContradictionId}'.");
                if (!string.IsNullOrWhiteSpace(item.requiredBoardConnectionId) && !boardConnectionIds.Contains(item.requiredBoardConnectionId))
                    result.Add($"Timeline event '{item.id}' requires missing board connection '{item.requiredBoardConnectionId}'.");
            }

            var solution = caseData.solution;
            if (solution != null)
            {
                var culpritId = solution.ResolvedCulpritId();
                if (!string.IsNullOrWhiteSpace(culpritId) && !suspectIds.Contains(culpritId))
                    result.Add($"Solution culprit '{culpritId}' is not in the case.");

                var motiveId = solution.ResolvedMotiveId();
                if (!string.IsNullOrWhiteSpace(motiveId) && motiveIds.Count > 0 && !motiveIds.Contains(motiveId))
                    result.Add($"Solution motive '{motiveId}' is not in the motive list.");

                foreach (var evidenceId in solution.ResolvedSupportingEvidenceIds())
                {
                    if (!evidenceIds.Contains(evidenceId))
                        result.Add($"Solution requires missing evidence '{evidenceId}'.");
                }

                foreach (var contradictionId in solution.ResolvedContradictionIds())
                {
                    if (!contradictionIds.Contains(contradictionId))
                        result.Add($"Solution requires missing contradiction '{contradictionId}'.");
                }

                var ordered = solution.ResolvedTimelineOrder();
                foreach (var eventId in ordered)
                {
                    if (!timelineIds.Contains(eventId))
                        result.Add($"Solution timeline references missing event '{eventId}'.");
                }

                var chronological = sorted.Select(item => item.id).ToArray();
                if (ordered.Length > 0 && !ordered.SequenceEqual(chronological))
                    result.Add("Solution orderedTimelineEventIds does not match chronologicalOrder.");
            }

            var ruleIds = new HashSet<string>();
            foreach (var rule in caseData.deductionRules ?? Array.Empty<DeductionRule>())
            {
                if (rule == null) continue;
                if (string.IsNullOrWhiteSpace(rule.id))
                    result.Add("A deduction rule is missing an id.");
                else if (!ruleIds.Add(rule.id))
                    result.Add($"Duplicate deduction rule id '{rule.id}'.");

                if (string.IsNullOrWhiteSpace(rule.targetId))
                {
                    result.Add($"Deduction rule '{rule.id}' needs a target id.");
                    continue;
                }

                if (!ResolvesRuleTarget(rule, suspectIds, motiveIds, evidenceIds, contradictionIds, timelineIds, boardConnectionIds))
                    result.Add($"Deduction rule '{rule.id}' points at missing {rule.ruleType.ToString().ToLowerInvariant()} '{rule.targetId}'.");
            }
        }

        static bool UsesPhase6(CaseData caseData)
        {
            if (caseData.timelineEvents != null && caseData.timelineEvents.Length > 0) return true;
            if (caseData.motiveOptions != null && caseData.motiveOptions.Length > 0) return true;
            if (caseData.deductionRules != null && caseData.deductionRules.Length > 0) return true;
            var solution = caseData.solution;
            if (solution == null) return false;
            if (!string.IsNullOrWhiteSpace(solution.culpritSuspectId)) return true;
            if (!string.IsNullOrWhiteSpace(solution.correctMotiveId)) return true;
            if (solution.orderedTimelineEventIds != null && solution.orderedTimelineEventIds.Length > 0) return true;
            if (solution.requiredSupportingEvidenceIds != null && solution.requiredSupportingEvidenceIds.Length > 0) return true;
            return false;
        }

        static TimelineEvent[] TimelineEvents(CaseData caseData)
        {
            if (caseData.timelineEvents != null && caseData.timelineEvents.Length > 0)
                return caseData.timelineEvents;
            return caseData.timeline ?? Array.Empty<TimelineEvent>();
        }

        static bool Empty(DeductionRule[] rules)
        {
            return rules == null || rules.Length == 0;
        }

        static bool ResolvesRuleTarget(
            DeductionRule rule,
            HashSet<string> suspectIds,
            HashSet<string> motiveIds,
            HashSet<string> evidenceIds,
            HashSet<string> contradictionIds,
            HashSet<string> timelineIds,
            HashSet<string> boardConnectionIds)
        {
            switch (rule.ruleType)
            {
                case DeductionRuleType.Suspect:
                    return suspectIds.Contains(rule.targetId);
                case DeductionRuleType.Motive:
                    return motiveIds.Contains(rule.targetId);
                case DeductionRuleType.Evidence:
                    return evidenceIds.Contains(rule.targetId);
                case DeductionRuleType.Contradiction:
                    return contradictionIds.Contains(rule.targetId);
                case DeductionRuleType.Timeline:
                    return timelineIds.Contains(rule.targetId);
                case DeductionRuleType.BoardLink:
                    return boardConnectionIds.Contains(rule.targetId);
                default:
                    return false;
            }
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
