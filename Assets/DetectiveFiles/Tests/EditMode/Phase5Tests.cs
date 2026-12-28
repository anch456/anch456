using System.Linq;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using NUnit.Framework;

namespace DetectiveFiles.Tests
{
    public class Phase5Tests
    {
        [Test]
        public void Validator_RejectsAMissingBoardNodeReference()
        {
            var caseData = BoardFixture();
            caseData.boardNodes[1].requiredEvidenceId = "missing_clue";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("missing evidence"));
        }

        [Test]
        public void Validator_RejectsADuplicateUnorderedBoardLink()
        {
            var caseData = BoardFixture();
            var extra = new BoardConnectionRule
            {
                id = "link_place_reversed",
                nodeAId = "node_place",
                nodeBId = "node_marcus",
                connectionType = BoardConnectionType.AlibiBreak,
                label = "Place",
                explanation = "Location history leaves the billiard room.",
                pointsValue = 10
            };
            var connections = new BoardConnectionRule[caseData.boardConnections.Length + 1];
            caseData.boardConnections.CopyTo(connections, 0);
            connections[connections.Length - 1] = extra;
            caseData.boardConnections = connections;

            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("Duplicate board connection"));
        }

        [Test]
        public void Validator_AcceptsAValidBoard()
        {
            var result = CaseValidator.Validate(BoardFixture());
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));
        }

        [Test]
        public void GetVisibleNodes_RevealsCardsAsCluesAndContradictionsUnlock()
        {
            var caseData = BoardFixture();
            var progress = new PlayerProgress();

            var locked = EvidenceBoardService.GetVisibleNodes(caseData, progress);
            Assert.That(locked.Select(node => node.id), Is.EquivalentTo(new[] { "node_marcus", "node_elena" }));

            progress.collectedEvidenceIds = new[] { "ev_place" };
            var withClue = EvidenceBoardService.GetVisibleNodes(caseData, progress);
            Assert.That(withClue.Select(node => node.id), Does.Contain("node_place"));
            Assert.That(withClue.Select(node => node.id), Does.Contain("node_ledger"));
            Assert.That(withClue.Select(node => node.id), Does.Not.Contain("node_motive"));

            progress.discoveredContradictionIds = new[] { "con_place" };
            var open = EvidenceBoardService.GetVisibleNodes(caseData, progress);
            Assert.That(open.Select(node => node.id), Is.EquivalentTo(new[]
            {
                "node_marcus", "node_elena", "node_place", "node_ledger", "node_motive", "node_call"
            }));
        }

        [Test]
        public void TryConnectNodes_MatchesEitherOrderAndStaysDuplicateSafe()
        {
            var caseData = BoardFixture();
            var progress = new PlayerProgress { collectedEvidenceIds = new[] { "ev_place" } };

            var first = EvidenceBoardService.TryConnectNodes(caseData, progress, "node_place", "node_marcus");
            Assert.IsTrue(first.Success);
            Assert.AreEqual("link_place", first.ConnectionId);
            Assert.That(progress.verifiedBoardConnectionIds, Does.Contain("link_place"));
            Assert.AreEqual(0, progress.wrongBoardLinkCount);

            var reversed = EvidenceBoardService.TryConnectNodes(caseData, progress, "node_marcus", "node_place");
            Assert.IsTrue(reversed.Success);
            Assert.IsTrue(reversed.AlreadyVerified);
            Assert.AreEqual(1, progress.verifiedBoardConnectionIds.Length);
            Assert.AreEqual(0, progress.wrongBoardLinkCount);
        }

        [Test]
        public void TryConnectNodes_IncrementsThePenaltyOnAWrongLink()
        {
            var caseData = BoardFixture();
            var progress = new PlayerProgress();

            var result = EvidenceBoardService.TryConnectNodes(caseData, progress, "node_marcus", "node_elena");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, progress.wrongBoardLinkCount);
            Assert.IsEmpty(progress.verifiedBoardConnectionIds);
            Assert.That(result.Response, Does.Not.Contain("ev_place"));
            Assert.That(result.Response, Does.Not.Contain("link_place"));
            Assert.That(result.Response, Does.Contain("do not belong together"));
        }

        [Test]
        public void SaveService_RoundTripsBoardPositionsAndVerifiedLinks()
        {
            var progress = new PlayerProgress
            {
                caseId = "blue_diamond",
                verifiedBoardConnectionIds = new[] { "link_place" },
                wrongBoardLinkCount = 2
            };
            EvidenceBoardService.SetNodePosition(progress, "node_marcus", 12f, 40f);
            EvidenceBoardService.SetNodePosition(progress, "node_place", 80f, 16f);

            var save = new SaveService(new MemorySaveStore());
            save.SaveProgress(progress);

            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsFalse(loaded.corrupt);
            Assert.That(loaded.progress.verifiedBoardConnectionIds, Does.Contain("link_place"));
            Assert.AreEqual(2, loaded.progress.wrongBoardLinkCount);
            Assert.AreEqual(2, loaded.progress.boardNodePositions.Length);
            Assert.AreEqual("node_marcus", loaded.progress.boardNodePositions[0].nodeId);
            Assert.AreEqual(12f, loaded.progress.boardNodePositions[0].x);
            Assert.AreEqual(40f, loaded.progress.boardNodePositions[0].y);
        }

        [Test]
        public void SaveService_FillsMissingBoardFieldsOnAnOlderSave()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.ProgressKey, "{\"schemaVersion\":1,\"caseId\":\"blue_diamond\",\"screen\":4}");
            var loaded = new SaveService(store).TryLoadProgress();
            Assert.IsFalse(loaded.corrupt);
            Assert.IsNotNull(loaded.progress.verifiedBoardConnectionIds);
            Assert.IsNotNull(loaded.progress.boardNodePositions);
            Assert.AreEqual(0, loaded.progress.wrongBoardLinkCount);
        }

        [Test]
        public void BlueDiamondCase_HasReachableBoardConnectionsOnceCluesAreCollected()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            var data = UnityEngine.JsonUtility.FromJson<CaseData>(System.IO.File.ReadAllText(path));
            var result = CaseValidator.Validate(data);
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));

            Assert.GreaterOrEqual(data.boardNodes.Length, 8);
            Assert.That(data.boardConnections.Length, Is.InRange(6, 8));

            var suspectIds = data.suspects.Select(suspect => suspect.id).ToArray();
            var boardSuspects = data.boardNodes.Where(node => node.nodeType == BoardNodeType.Suspect).ToArray();
            Assert.AreEqual(4, boardSuspects.Length);
            foreach (var node in boardSuspects)
                Assert.That(suspectIds, Does.Contain(node.referenceId));

            Assert.That(data.boardNodes.Any(node => node.nodeType == BoardNodeType.Motive && !string.IsNullOrWhiteSpace(node.requiredContradictionId)));
            Assert.That(data.boardNodes.Any(node => node.nodeType == BoardNodeType.TimelineClue && !string.IsNullOrWhiteSpace(node.requiredContradictionId)));

            var progress = new PlayerProgress
            {
                caseId = data.id,
                collectedEvidenceIds = data.evidence.Select(evidence => evidence.id).ToArray(),
                discoveredContradictionIds = data.contradictions.Select(contradiction => contradiction.id).ToArray()
            };

            var visibleIds = new System.Collections.Generic.HashSet<string>(
                EvidenceBoardService.GetVisibleNodes(data, progress).Select(node => node.id));
            Assert.AreEqual(data.boardNodes.Length, visibleIds.Count);

            foreach (var connection in data.boardConnections)
            {
                Assert.That(visibleIds, Does.Contain(connection.nodeAId), connection.id + " starts on a hidden card.");
                Assert.That(visibleIds, Does.Contain(connection.nodeBId), connection.id + " ends on a hidden card.");
                var linked = EvidenceBoardService.TryConnectNodes(data, progress, connection.nodeAId, connection.nodeBId);
                Assert.IsTrue(linked.Success, connection.id + " should hold once every clue is collected.");
                Assert.AreEqual(connection.id, linked.ConnectionId);
            }

            Assert.AreEqual(data.boardConnections.Length, progress.verifiedBoardConnectionIds.Length);
            Assert.AreEqual(0, progress.wrongBoardLinkCount);
        }

        [Test]
        public void SetNodePosition_UpdatesAnExistingCardAndResetClearsThem()
        {
            var progress = new PlayerProgress();
            EvidenceBoardService.SetNodePosition(progress, "node_marcus", 10f, 20f);
            EvidenceBoardService.SetNodePosition(progress, "node_marcus", 30f, 40f);
            Assert.AreEqual(1, progress.boardNodePositions.Length);
            Assert.AreEqual(30f, progress.boardNodePositions[0].x);
            Assert.AreEqual(40f, progress.boardNodePositions[0].y);

            EvidenceBoardService.ResetNodePositions(progress);
            Assert.IsEmpty(progress.boardNodePositions);
        }

        static CaseData BoardFixture()
        {
            return new CaseData
            {
                id = "phase5_fixture",
                title = "Phase 5 Fixture",
                briefing = "An evidence board fixture.",
                scenes = new[] { new SceneData { id = "study", displayName = "Study" } },
                evidence = new[]
                {
                    new EvidenceData { id = "ev_place", title = "Location history", kind = EvidenceKind.Digital },
                    new EvidenceData { id = "ev_call", title = "Call log", kind = EvidenceKind.Document }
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
                    }
                },
                timeline = new[]
                {
                    new TimelineEvent { id = "event_1", title = "Call", verifiedOrder = 1, requiredEvidenceIds = new[] { "ev_call" } }
                },
                boardNodes = new[]
                {
                    Node("node_marcus", BoardNodeType.Suspect, "marcus", "Marcus Hale", 10f, 20f),
                    Node("node_elena", BoardNodeType.Suspect, "elena", "Elena Voss", 90f, 20f),
                    new BoardNodeData
                    {
                        id = "node_place",
                        nodeType = BoardNodeType.Evidence,
                        referenceId = "ev_place",
                        title = "Location history",
                        defaultX = 10f,
                        defaultY = 70f,
                        requiredEvidenceId = "ev_place"
                    },
                    new BoardNodeData
                    {
                        id = "node_ledger",
                        nodeType = BoardNodeType.Document,
                        referenceId = "ev_call",
                        title = "Call log",
                        defaultX = 30f,
                        defaultY = 70f,
                        requiredEvidenceId = "ev_place"
                    },
                    new BoardNodeData
                    {
                        id = "node_motive",
                        nodeType = BoardNodeType.Motive,
                        referenceId = "con_place",
                        title = "Debt",
                        defaultX = 50f,
                        defaultY = 70f,
                        requiredContradictionId = "con_place"
                    },
                    new BoardNodeData
                    {
                        id = "node_call",
                        nodeType = BoardNodeType.TimelineClue,
                        referenceId = "ev_call",
                        title = "21:18 call",
                        defaultX = 90f,
                        defaultY = 70f,
                        requiredEvidenceId = "ev_place",
                        requiredContradictionId = "con_place"
                    }
                },
                boardConnections = new[]
                {
                    new BoardConnectionRule
                    {
                        id = "link_place",
                        nodeAId = "node_marcus",
                        nodeBId = "node_place",
                        connectionType = BoardConnectionType.AlibiBreak,
                        label = "Place",
                        explanation = "Location history leaves the billiard room before 22:00.",
                        pointsValue = 10
                    }
                },
                solution = new CaseSolution
                {
                    suspectId = "marcus",
                    motiveId = "motive_debt",
                    motiveSummary = "Debt.",
                    supportingEvidenceIds = new[] { "ev_place" },
                    contradictionIds = new[] { "con_place" },
                    timelineEventIdsInOrder = new[] { "event_1" }
                },
                deduction = new DeductionRule
                {
                    requiredSuspectId = "marcus",
                    requiredMotiveId = "motive_debt",
                    minimumScoreForFullClear = 100
                }
            };
        }

        static BoardNodeData Node(string id, BoardNodeType type, string referenceId, string title, float x, float y)
        {
            return new BoardNodeData
            {
                id = id,
                nodeType = type,
                referenceId = referenceId,
                title = title,
                defaultX = x,
                defaultY = y
            };
        }
    }
}
