using System;
using System.Collections.Generic;
using DetectiveFiles.Data;
using DetectiveFiles.Save;

namespace DetectiveFiles.Investigation
{
    public sealed class DialogueChoiceState
    {
        public DialogueChoice Choice;
        public bool IsUnlocked;
    }

    public sealed class ConfrontationResult
    {
        public bool Success;
        public bool AlreadyDiscovered;
        public string ContradictionId;
        public string RewardNextNodeId;
        public string Response;
        public ContradictionData Contradiction;
        public int WrongConfrontationCount;
    }

    public static class InterrogationService
    {
        public static List<DialogueChoiceState> GetChoiceStates(CaseData caseData, PlayerProgress progress, DialogueNode node)
        {
            var states = new List<DialogueChoiceState>();
            if (node?.choices == null) return states;

            foreach (var choice in node.choices)
            {
                if (choice == null) continue;
                var unlocked = string.IsNullOrWhiteSpace(choice.requiredEvidenceId)
                    || InvestigationRules.Contains(progress?.collectedEvidenceIds, choice.requiredEvidenceId);
                states.Add(new DialogueChoiceState
                {
                    Choice = choice,
                    IsUnlocked = unlocked
                });
            }

            return states;
        }

        public static ConfrontationResult TryPresentEvidence(
            CaseData caseData,
            PlayerProgress progress,
            string suspectId,
            string currentNodeId,
            string evidenceId)
        {
            var result = new ConfrontationResult
            {
                WrongConfrontationCount = progress == null ? 0 : progress.wrongConfrontationCount
            };

            if (caseData == null || progress == null)
            {
                result.Response = "The interview cannot continue.";
                return result;
            }

            SaveService.Normalize(progress);
            var node = FindNode(caseData, currentNodeId);
            var contradiction = FindMatch(caseData, suspectId, currentNodeId, evidenceId, node);
            if (contradiction == null)
            {
                progress.wrongConfrontationCount++;
                result.WrongConfrontationCount = progress.wrongConfrontationCount;
                result.Response = Dismissal(caseData, suspectId);
                return result;
            }

            var already = InvestigationRules.Contains(progress.discoveredContradictionIds, contradiction.id);
            progress.discoveredContradictionIds = InvestigationRules.AddUnique(progress.discoveredContradictionIds, contradiction.id);
            progress.interrogatedSuspectIds = InvestigationRules.AddUnique(progress.interrogatedSuspectIds, suspectId);
            progress.visitedDialogueNodeIds = InvestigationRules.AddUnique(progress.visitedDialogueNodeIds, currentNodeId);
            if (!string.IsNullOrWhiteSpace(contradiction.rewardNextNodeId))
                progress.visitedDialogueNodeIds = InvestigationRules.AddUnique(progress.visitedDialogueNodeIds, contradiction.rewardNextNodeId);

            result.Success = true;
            result.AlreadyDiscovered = already;
            result.ContradictionId = contradiction.id;
            result.RewardNextNodeId = contradiction.rewardNextNodeId;
            result.Contradiction = contradiction;
            result.Response = string.IsNullOrWhiteSpace(contradiction.explanation)
                ? "That record does not match what was just said."
                : contradiction.explanation;
            result.WrongConfrontationCount = progress.wrongConfrontationCount;
            return result;
        }

        static ContradictionData FindMatch(
            CaseData caseData,
            string suspectId,
            string currentNodeId,
            string evidenceId,
            DialogueNode node)
        {
            if (string.IsNullOrWhiteSpace(evidenceId)) return null;

            foreach (var contradiction in caseData.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null) continue;
                if (!string.IsNullOrWhiteSpace(contradiction.suspectId) && contradiction.suspectId != suspectId)
                    continue;

                var target = string.IsNullOrWhiteSpace(contradiction.targetNodeId)
                    ? NodeIdForStatement(caseData, contradiction.statementId)
                    : contradiction.targetNodeId;
                if (!string.IsNullOrWhiteSpace(target) && target != currentNodeId)
                    continue;
                if (node != null && !string.IsNullOrWhiteSpace(node.contradictionId) && node.contradictionId != contradiction.id)
                    continue;

                var required = string.IsNullOrWhiteSpace(contradiction.requiredEvidenceId)
                    ? contradiction.conflictingEvidenceId
                    : contradiction.requiredEvidenceId;
                if (required == evidenceId)
                    return contradiction;
            }

            return null;
        }

        static DialogueNode FindNode(CaseData caseData, string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId)) return null;
            foreach (var node in caseData.dialogue ?? Array.Empty<DialogueNode>())
            {
                if (node != null && node.id == nodeId) return node;
            }

            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect?.dialogueNodes == null) continue;
                foreach (var node in suspect.dialogueNodes)
                {
                    if (node != null && node.id == nodeId) return node;
                }
            }

            return null;
        }

        static string NodeIdForStatement(CaseData caseData, string statementId)
        {
            if (string.IsNullOrWhiteSpace(statementId)) return null;
            foreach (var node in caseData.dialogue ?? Array.Empty<DialogueNode>())
            {
                if (node != null && node.statementId == statementId) return node.id;
            }

            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect?.dialogueNodes == null) continue;
                foreach (var node in suspect.dialogueNodes)
                {
                    if (node != null && node.statementId == statementId) return node.id;
                }
            }

            return null;
        }

        static string Dismissal(CaseData caseData, string suspectId)
        {
            var name = "The witness";
            foreach (var suspect in caseData.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null || suspect.id != suspectId) continue;
                if (!string.IsNullOrWhiteSpace(suspect.fullName)) name = suspect.fullName;
                else if (!string.IsNullOrWhiteSpace(suspect.displayName)) name = suspect.displayName;
                break;
            }

            return name + " sets the item aside. \"That does not touch what I just said.\"";
        }
    }
}
