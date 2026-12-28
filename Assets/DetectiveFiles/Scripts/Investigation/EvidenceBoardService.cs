using System;
using System.Collections.Generic;
using DetectiveFiles.Data;
using DetectiveFiles.Save;

namespace DetectiveFiles.Investigation
{
    public sealed class BoardLinkResult
    {
        public bool Success;
        public bool AlreadyVerified;
        public string ConnectionId;
        public string Response;
        public BoardConnectionRule Connection;
        public int WrongBoardLinkCount;
    }

    public static class EvidenceBoardService
    {
        public static List<BoardNodeData> GetVisibleNodes(CaseData caseData, PlayerProgress progress)
        {
            var visible = new List<BoardNodeData>();
            if (caseData?.boardNodes == null) return visible;

            SaveService.Normalize(progress);
            foreach (var node in caseData.boardNodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id)) continue;
                if (IsVisible(node, progress))
                    visible.Add(node);
            }

            return visible;
        }

        public static BoardLinkResult TryConnectNodes(
            CaseData caseData,
            PlayerProgress progress,
            string nodeAId,
            string nodeBId)
        {
            var result = new BoardLinkResult
            {
                WrongBoardLinkCount = progress == null ? 0 : progress.wrongBoardLinkCount
            };

            if (caseData == null || progress == null)
            {
                result.Response = "The board cannot take that pin.";
                return result;
            }

            SaveService.Normalize(progress);
            var connection = FindMatch(caseData, nodeAId, nodeBId);
            if (connection == null)
            {
                progress.wrongBoardLinkCount++;
                result.WrongBoardLinkCount = progress.wrongBoardLinkCount;
                result.Response = "Those two cards do not belong together.";
                return result;
            }

            var already = InvestigationRules.Contains(progress.verifiedBoardConnectionIds, connection.id);
            progress.verifiedBoardConnectionIds = InvestigationRules.AddUnique(progress.verifiedBoardConnectionIds, connection.id);

            result.Success = true;
            result.AlreadyVerified = already;
            result.ConnectionId = connection.id;
            result.Connection = connection;
            result.Response = string.IsNullOrWhiteSpace(connection.explanation)
                ? "The string holds. Those two cards belong together."
                : connection.explanation;
            result.WrongBoardLinkCount = progress.wrongBoardLinkCount;
            return result;
        }

        public static void SetNodePosition(PlayerProgress progress, string nodeId, float x, float y)
        {
            if (progress == null || string.IsNullOrWhiteSpace(nodeId)) return;
            SaveService.Normalize(progress);

            var positions = progress.boardNodePositions ?? Array.Empty<BoardNodePosition>();
            for (var i = 0; i < positions.Length; i++)
            {
                if (positions[i] == null || positions[i].nodeId != nodeId) continue;
                positions[i].x = x;
                positions[i].y = y;
                return;
            }

            var next = new BoardNodePosition[positions.Length + 1];
            Array.Copy(positions, next, positions.Length);
            next[positions.Length] = new BoardNodePosition { nodeId = nodeId, x = x, y = y };
            progress.boardNodePositions = next;
        }

        public static void ResetNodePositions(PlayerProgress progress)
        {
            if (progress == null) return;
            progress.boardNodePositions = Array.Empty<BoardNodePosition>();
        }

        static bool IsVisible(BoardNodeData node, PlayerProgress progress)
        {
            if (node.nodeType == BoardNodeType.Suspect) return true;

            if (!string.IsNullOrWhiteSpace(node.requiredEvidenceId)
                && !InvestigationRules.Contains(progress?.collectedEvidenceIds, node.requiredEvidenceId))
                return false;

            if (!string.IsNullOrWhiteSpace(node.requiredContradictionId)
                && !InvestigationRules.Contains(progress?.discoveredContradictionIds, node.requiredContradictionId))
                return false;

            return true;
        }

        static BoardConnectionRule FindMatch(CaseData caseData, string nodeAId, string nodeBId)
        {
            if (string.IsNullOrWhiteSpace(nodeAId) || string.IsNullOrWhiteSpace(nodeBId) || nodeAId == nodeBId)
                return null;

            foreach (var connection in caseData.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null) continue;
                if (SameUnorderedPair(connection.nodeAId, connection.nodeBId, nodeAId, nodeBId))
                    return connection;
            }

            return null;
        }

        static bool SameUnorderedPair(string a1, string b1, string a2, string b2)
        {
            if (string.IsNullOrWhiteSpace(a1) || string.IsNullOrWhiteSpace(b1)) return false;
            return (a1 == a2 && b1 == b2) || (a1 == b2 && b1 == a2);
        }
    }
}
