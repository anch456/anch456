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
            ValidateReachability(caseData, result);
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

        static void ValidateReachability(CaseData caseData, CaseValidationResult result)
        {
            ValidatePinSources(caseData, result);

            var obtainedEvidence = new HashSet<string>();
            var unlockedRecords = new HashSet<string>();
            var visitedNodes = new HashSet<string>();
            var foundContradictions = new HashSet<string>();
            var openBoardNodes = new HashSet<string>();
            var openLinks = new HashSet<string>();
            var openTimeline = new HashSet<string>();

            var sourcedEvidence = SourcedEvidenceIds(caseData);
            foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                if (sourcedEvidence.Contains(evidence.id)) continue;
                if (IsForensicFollowUp(caseData, evidence)) continue;
                obtainedEvidence.Add(evidence.id);
            }

            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null || string.IsNullOrWhiteSpace(suspect.startingNodeId)) continue;
                visitedNodes.Add(suspect.startingNodeId);
            }

            var nodes = CollectNodes(caseData);
            var changed = true;
            var guard = 0;
            while (changed && guard++ < 80)
            {
                changed = false;

                foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
                {
                    if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.evidenceId)) continue;
                    if (!RequirementMet(hotspot.requiredEvidenceId, obtainedEvidence)) continue;
                    if (obtainedEvidence.Add(hotspot.evidenceId)) changed = true;
                }

                foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
                {
                    if (record == null || string.IsNullOrWhiteSpace(record.id)) continue;
                    if (!RecordUnlockable(caseData, record, obtainedEvidence, unlockedRecords)) continue;
                    if (unlockedRecords.Add(record.id)) changed = true;
                    if (!string.IsNullOrWhiteSpace(record.evidenceId) && obtainedEvidence.Add(record.evidenceId))
                        changed = true;
                }

                foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
                {
                    if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                    if (!IsForensicFollowUp(caseData, evidence)) continue;
                    if (!ForensicParentObtained(caseData, evidence, obtainedEvidence)) continue;
                    if (obtainedEvidence.Add(evidence.id)) changed = true;
                }

                foreach (var node in nodes)
                {
                    if (node == null || !visitedNodes.Contains(node.id) || node.choices == null) continue;
                    foreach (var choice in node.choices)
                    {
                        if (choice == null || string.IsNullOrWhiteSpace(choice.nextNodeId)) continue;
                        if (!RequirementMet(choice.requiredEvidenceId, obtainedEvidence)) continue;
                        if (visitedNodes.Add(choice.nextNodeId)) changed = true;
                    }
                }

                foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
                {
                    if (contradiction == null || string.IsNullOrWhiteSpace(contradiction.id)) continue;
                    var evidenceId = RequiredEvidence(contradiction);
                    if (!RequirementMet(evidenceId, obtainedEvidence)) continue;
                    if (!string.IsNullOrWhiteSpace(contradiction.targetNodeId) &&
                        !visitedNodes.Contains(contradiction.targetNodeId))
                        continue;
                    if (foundContradictions.Add(contradiction.id)) changed = true;
                    if (!string.IsNullOrWhiteSpace(contradiction.rewardNextNodeId) &&
                        visitedNodes.Add(contradiction.rewardNextNodeId))
                        changed = true;
                }

                foreach (var node in caseData.boardNodes ?? Array.Empty<BoardNodeData>())
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.id)) continue;
                    if (!RequirementMet(node.requiredEvidenceId, obtainedEvidence)) continue;
                    if (!string.IsNullOrWhiteSpace(node.requiredContradictionId) &&
                        !foundContradictions.Contains(node.requiredContradictionId))
                        continue;
                    if (openBoardNodes.Add(node.id)) changed = true;
                }

                foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
                {
                    if (connection == null || string.IsNullOrWhiteSpace(connection.id)) continue;
                    if (!BoardEndpointOpen(connection.nodeAId, openBoardNodes, obtainedEvidence, caseData)) continue;
                    if (!BoardEndpointOpen(connection.nodeBId, openBoardNodes, obtainedEvidence, caseData)) continue;
                    if (openLinks.Add(connection.id)) changed = true;
                }

                foreach (var timelineEvent in TimelineEvents(caseData))
                {
                    if (timelineEvent == null || string.IsNullOrWhiteSpace(timelineEvent.id)) continue;
                    if (!RequirementMet(timelineEvent.requiredEvidenceId, obtainedEvidence)) continue;
                    if (!string.IsNullOrWhiteSpace(timelineEvent.requiredContradictionId) &&
                        !foundContradictions.Contains(timelineEvent.requiredContradictionId))
                        continue;
                    if (!string.IsNullOrWhiteSpace(timelineEvent.requiredBoardConnectionId) &&
                        !openLinks.Contains(timelineEvent.requiredBoardConnectionId))
                        continue;
                    var ready = true;
                    foreach (var evidenceId in timelineEvent.requiredEvidenceIds ?? Array.Empty<string>())
                    {
                        if (!RequirementMet(evidenceId, obtainedEvidence))
                        {
                            ready = false;
                            break;
                        }
                    }

                    if (!ready) continue;
                    if (openTimeline.Add(timelineEvent.id)) changed = true;
                }
            }

            var required = RequiredSolutionIds(caseData);
            foreach (var evidenceId in required.Evidence)
            {
                if (!obtainedEvidence.Contains(evidenceId))
                    result.Add($"Solution evidence '{evidenceId}' is not reachable from zero clues.");
            }

            foreach (var contradictionId in required.Contradictions)
            {
                if (!foundContradictions.Contains(contradictionId))
                    result.Add($"Solution contradiction '{contradictionId}' is not reachable from zero clues.");
            }

            foreach (var eventId in required.Timeline)
            {
                if (!openTimeline.Contains(eventId))
                    result.Add($"Solution timeline event '{eventId}' is not reachable from zero clues.");
            }

            foreach (var nodeId in required.BoardNodes)
            {
                if (!openBoardNodes.Contains(nodeId))
                    result.Add($"Board node '{nodeId}' needed for the solution is not reachable from zero clues.");
            }

            foreach (var linkId in required.BoardLinks)
            {
                if (!openLinks.Contains(linkId))
                    result.Add($"Board rule '{linkId}' needed for the solution is not reachable from zero clues.");
            }

            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                if (string.IsNullOrWhiteSpace(record.evidenceId) || !required.Evidence.Contains(record.evidenceId))
                    continue;
                if (!unlockedRecords.Contains(record.id))
                    result.Add($"PIN or passcode for '{record.id}' is not reachable from in-case evidence.");
            }

            foreach (var cycle in FindCircularLocks(caseData, required))
                result.Add($"Circular lock: {cycle}.");
        }

        static void ValidatePinSources(CaseData caseData, CaseValidationResult result)
        {
            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                if (!PinHasExternalSource(caseData, record))
                    result.Add($"PIN '{record.pin}' on '{record.id}' is not written in any other in-case clue.");
            }
        }

        static bool PinHasExternalSource(CaseData caseData, DeviceRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.pin)) return false;
            foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
            {
                if (ContainsPin(EvidenceText(evidence), record.pin)) return true;
            }

            foreach (var other in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (other == null || other.id == record.id) continue;
                if (ContainsPin(RecordText(other), record.pin)) return true;
            }

            return false;
        }

        static bool RecordUnlockable(
            CaseData caseData,
            DeviceRecord record,
            HashSet<string> obtainedEvidence,
            HashSet<string> unlockedRecords)
        {
            if (record == null) return false;
            if (!string.IsNullOrWhiteSpace(record.pin))
                return PinAppearsInObtained(caseData, record.pin, obtainedEvidence, unlockedRecords);
            if (!record.locked) return true;
            return RequirementMet(record.unlockEvidenceId, obtainedEvidence);
        }

        static bool PinAppearsInObtained(
            CaseData caseData,
            string pin,
            HashSet<string> obtainedEvidence,
            HashSet<string> unlockedRecords)
        {
            foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null || !obtainedEvidence.Contains(evidence.id)) continue;
                if (ContainsPin(EvidenceText(evidence), pin)) return true;
            }

            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || !unlockedRecords.Contains(record.id)) continue;
                if (ContainsPin(RecordText(record), pin)) return true;
            }

            return false;
        }

        static bool ContainsPin(string text, string pin)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(pin)) return false;
            return text.IndexOf(pin, StringComparison.Ordinal) >= 0;
        }

        static string EvidenceText(EvidenceData evidence)
        {
            if (evidence == null) return string.Empty;
            return (evidence.title ?? "") + "\n" + (evidence.description ?? "") + "\n" +
                   (evidence.reverseDescription ?? "") + "\n" + (evidence.forensicNote ?? "");
        }

        static string RecordText(DeviceRecord record)
        {
            if (record == null) return string.Empty;
            return (record.title ?? "") + "\n" + (record.body ?? "") + "\n" + (record.meta ?? "");
        }

        static HashSet<string> SourcedEvidenceIds(CaseData caseData)
        {
            var ids = new HashSet<string>();
            foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot != null && !string.IsNullOrWhiteSpace(hotspot.evidenceId))
                    ids.Add(hotspot.evidenceId);
            }

            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record != null && !string.IsNullOrWhiteSpace(record.evidenceId))
                    ids.Add(record.evidenceId);
            }

            return ids;
        }

        static bool IsForensicFollowUp(CaseData caseData, EvidenceData evidence)
        {
            if (evidence == null || evidence.kind != EvidenceKind.Forensic) return false;
            foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot == null || !hotspot.forensic) continue;
                if (string.IsNullOrWhiteSpace(evidence.sceneId) || hotspot.sceneId == evidence.sceneId)
                    return true;
            }

            return false;
        }

        static bool ForensicParentObtained(CaseData caseData, EvidenceData evidence, HashSet<string> obtainedEvidence)
        {
            foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot == null || !hotspot.forensic) continue;
                if (!string.IsNullOrWhiteSpace(evidence.sceneId) && hotspot.sceneId != evidence.sceneId) continue;
                if (!string.IsNullOrWhiteSpace(hotspot.evidenceId) && obtainedEvidence.Contains(hotspot.evidenceId))
                    return true;
            }

            return false;
        }

        static bool RequirementMet(string requiredId, HashSet<string> obtained)
        {
            return string.IsNullOrWhiteSpace(requiredId) || obtained.Contains(requiredId);
        }

        static bool BoardEndpointOpen(string id, HashSet<string> openBoardNodes, HashSet<string> obtainedEvidence, CaseData caseData)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (openBoardNodes.Contains(id)) return true;
            if (obtainedEvidence.Contains(id)) return true;
            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect != null && suspect.id == id) return true;
            }

            return false;
        }

        sealed class RequiredSet
        {
            public HashSet<string> Evidence { get; } = new HashSet<string>();
            public HashSet<string> Contradictions { get; } = new HashSet<string>();
            public HashSet<string> Timeline { get; } = new HashSet<string>();
            public HashSet<string> BoardNodes { get; } = new HashSet<string>();
            public HashSet<string> BoardLinks { get; } = new HashSet<string>();
        }

        static RequiredSet RequiredSolutionIds(CaseData caseData)
        {
            var required = new RequiredSet();
            var solution = caseData.solution;
            if (solution == null) return required;

            foreach (var id in solution.ResolvedSupportingEvidenceIds())
                if (!string.IsNullOrWhiteSpace(id)) required.Evidence.Add(id);
            foreach (var id in solution.ResolvedContradictionIds())
                if (!string.IsNullOrWhiteSpace(id)) required.Contradictions.Add(id);
            foreach (var id in solution.ResolvedTimelineOrder())
                if (!string.IsNullOrWhiteSpace(id)) required.Timeline.Add(id);

            foreach (var timelineEvent in TimelineEvents(caseData))
            {
                if (timelineEvent == null || !required.Timeline.Contains(timelineEvent.id)) continue;
                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredEvidenceId))
                    required.Evidence.Add(timelineEvent.requiredEvidenceId);
                foreach (var evidenceId in timelineEvent.requiredEvidenceIds ?? Array.Empty<string>())
                {
                    if (!string.IsNullOrWhiteSpace(evidenceId)) required.Evidence.Add(evidenceId);
                }

                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredContradictionId))
                    required.Contradictions.Add(timelineEvent.requiredContradictionId);
                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredBoardConnectionId))
                    required.BoardLinks.Add(timelineEvent.requiredBoardConnectionId);
            }

            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null || !required.Contradictions.Contains(contradiction.id)) continue;
                var evidenceId = RequiredEvidence(contradiction);
                if (!string.IsNullOrWhiteSpace(evidenceId)) required.Evidence.Add(evidenceId);
            }

            foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null || !required.BoardLinks.Contains(connection.id)) continue;
                if (!string.IsNullOrWhiteSpace(connection.nodeAId)) required.BoardNodes.Add(connection.nodeAId);
                if (!string.IsNullOrWhiteSpace(connection.nodeBId)) required.BoardNodes.Add(connection.nodeBId);
            }

            foreach (var node in caseData.boardNodes ?? Array.Empty<BoardNodeData>())
            {
                if (node == null || !required.BoardNodes.Contains(node.id)) continue;
                if (!string.IsNullOrWhiteSpace(node.requiredEvidenceId)) required.Evidence.Add(node.requiredEvidenceId);
                if (!string.IsNullOrWhiteSpace(node.requiredContradictionId))
                    required.Contradictions.Add(node.requiredContradictionId);
            }

            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin)) continue;
                if (!string.IsNullOrWhiteSpace(record.evidenceId) && required.Evidence.Contains(record.evidenceId))
                {
                    foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
                    {
                        if (evidence != null && ContainsPin(EvidenceText(evidence), record.pin))
                            required.Evidence.Add(evidence.id);
                    }
                }
            }

            return required;
        }

        static List<string> FindCircularLocks(CaseData caseData, RequiredSet required)
        {
            var graph = new Dictionary<string, HashSet<string>>();

            void Edge(string from, string to)
            {
                if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || from == to) return;
                if (!graph.TryGetValue(from, out var edges))
                {
                    edges = new HashSet<string>();
                    graph[from] = edges;
                }

                edges.Add(to);
            }

            foreach (var hotspot in caseData.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.evidenceId)) continue;
                if (!string.IsNullOrWhiteSpace(hotspot.requiredEvidenceId))
                    Edge("e:" + hotspot.evidenceId, "e:" + hotspot.requiredEvidenceId);
            }

            foreach (var record in caseData.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.evidenceId)) continue;
                if (!string.IsNullOrWhiteSpace(record.pin))
                {
                    foreach (var evidence in caseData.evidence ?? Array.Empty<EvidenceData>())
                    {
                        if (evidence != null && ContainsPin(EvidenceText(evidence), record.pin))
                            Edge("e:" + record.evidenceId, "e:" + evidence.id);
                    }
                }
                else if (record.locked && !string.IsNullOrWhiteSpace(record.unlockEvidenceId))
                {
                    Edge("e:" + record.evidenceId, "e:" + record.unlockEvidenceId);
                }
            }

            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null || string.IsNullOrWhiteSpace(contradiction.id)) continue;
                var evidenceId = RequiredEvidence(contradiction);
                if (!string.IsNullOrWhiteSpace(evidenceId))
                    Edge("c:" + contradiction.id, "e:" + evidenceId);
            }

            foreach (var timelineEvent in TimelineEvents(caseData))
            {
                if (timelineEvent == null || string.IsNullOrWhiteSpace(timelineEvent.id)) continue;
                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredEvidenceId))
                    Edge("t:" + timelineEvent.id, "e:" + timelineEvent.requiredEvidenceId);
                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredContradictionId))
                    Edge("t:" + timelineEvent.id, "c:" + timelineEvent.requiredContradictionId);
                if (!string.IsNullOrWhiteSpace(timelineEvent.requiredBoardConnectionId))
                    Edge("t:" + timelineEvent.id, "l:" + timelineEvent.requiredBoardConnectionId);
            }

            foreach (var node in caseData.boardNodes ?? Array.Empty<BoardNodeData>())
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id)) continue;
                if (!string.IsNullOrWhiteSpace(node.requiredEvidenceId))
                    Edge("n:" + node.id, "e:" + node.requiredEvidenceId);
                if (!string.IsNullOrWhiteSpace(node.requiredContradictionId))
                    Edge("n:" + node.id, "c:" + node.requiredContradictionId);
            }

            foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null || string.IsNullOrWhiteSpace(connection.id)) continue;
                if (!string.IsNullOrWhiteSpace(connection.nodeAId))
                    Edge("l:" + connection.id, "n:" + connection.nodeAId);
                if (!string.IsNullOrWhiteSpace(connection.nodeBId))
                    Edge("l:" + connection.id, "n:" + connection.nodeBId);
            }

            var interesting = new HashSet<string>();
            foreach (var id in required.Evidence) interesting.Add("e:" + id);
            foreach (var id in required.Contradictions) interesting.Add("c:" + id);
            foreach (var id in required.Timeline) interesting.Add("t:" + id);
            foreach (var id in required.BoardNodes) interesting.Add("n:" + id);
            foreach (var id in required.BoardLinks) interesting.Add("l:" + id);

            var cycles = new List<string>();
            var visiting = new HashSet<string>();
            var visited = new HashSet<string>();
            var stack = new List<string>();

            foreach (var start in interesting)
                WalkCycles(start, graph, visiting, visited, stack, cycles);

            return cycles;
        }

        static void WalkCycles(
            string node,
            Dictionary<string, HashSet<string>> graph,
            HashSet<string> visiting,
            HashSet<string> visited,
            List<string> stack,
            List<string> cycles)
        {
            if (visited.Contains(node)) return;
            if (visiting.Contains(node))
            {
                var index = stack.IndexOf(node);
                if (index >= 0)
                    cycles.Add(string.Join(" -> ", stack.GetRange(index, stack.Count - index).ToArray()) + " -> " + node);
                return;
            }

            visiting.Add(node);
            stack.Add(node);
            if (graph.TryGetValue(node, out var edges))
            {
                foreach (var next in edges)
                    WalkCycles(next, graph, visiting, visited, stack, cycles);
            }

            stack.RemoveAt(stack.Count - 1);
            visiting.Remove(node);
            visited.Add(node);
        }
    }
}
