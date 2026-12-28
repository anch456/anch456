using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using NUnit.Framework;

namespace DetectiveFiles.Tests
{
    public class Phase4Tests
    {
        [Test]
        public void Validator_RejectsAMissingDialogueLink()
        {
            var caseData = InterrogationFixture();
            caseData.suspects[0].dialogueNodes[0].choices[0].nextNodeId = "missing_node";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("missing node"));
        }

        [Test]
        public void Validator_RejectsAMissingChoiceEvidenceId()
        {
            var caseData = InterrogationFixture();
            caseData.suspects[0].dialogueNodes[0].choices[1].requiredEvidenceId = "missing_clue";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("missing evidence"));
        }

        [Test]
        public void Validator_AcceptsAReachableInterrogationGraph()
        {
            var result = CaseValidator.Validate(InterrogationFixture());
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));
        }

        [Test]
        public void Choice_StaysLockedUntilItsEvidenceIsCollected()
        {
            var caseData = InterrogationFixture();
            var node = caseData.suspects[0].dialogueNodes[0];
            var progress = new PlayerProgress();

            var locked = InterrogationService.GetChoiceStates(caseData, progress, node);
            Assert.IsTrue(locked[0].IsUnlocked);
            Assert.IsFalse(locked[1].IsUnlocked);

            progress.collectedEvidenceIds = new[] { "ev_place" };
            var open = InterrogationService.GetChoiceStates(caseData, progress, node);
            Assert.IsTrue(open[1].IsUnlocked);
        }

        [Test]
        public void CorrectConfrontation_RecordsTheContradictionAndRewardNode()
        {
            var caseData = InterrogationFixture();
            var progress = new PlayerProgress { collectedEvidenceIds = new[] { "ev_place" } };

            var result = InterrogationService.TryPresentEvidence(caseData, progress, "marcus", "node_alibi", "ev_place");
            Assert.IsTrue(result.Success);
            Assert.AreEqual("node_cornered", result.RewardNextNodeId);
            Assert.AreEqual("con_place", result.ContradictionId);
            Assert.That(progress.discoveredContradictionIds, Does.Contain("con_place"));

            var again = InterrogationService.TryPresentEvidence(caseData, progress, "marcus", "node_alibi", "ev_place");
            Assert.IsTrue(again.Success);
            Assert.IsTrue(again.AlreadyDiscovered);
            Assert.AreEqual(1, progress.discoveredContradictionIds.Length);
            Assert.AreEqual(0, progress.wrongConfrontationCount);
        }

        [Test]
        public void WrongConfrontation_IncrementsThePenaltyWithoutUnlocking()
        {
            var caseData = InterrogationFixture();
            var progress = new PlayerProgress { collectedEvidenceIds = new[] { "ev_call" } };

            var result = InterrogationService.TryPresentEvidence(caseData, progress, "marcus", "node_alibi", "ev_call");
            Assert.IsFalse(result.Success);
            Assert.AreEqual(1, progress.wrongConfrontationCount);
            Assert.IsEmpty(progress.discoveredContradictionIds);
            Assert.That(result.Response, Does.Not.Contain("ev_place"));
            Assert.That(result.Response, Does.Contain("does not touch"));
        }

        [Test]
        public void SaveService_RoundTripsInterrogationProgress()
        {
            var save = new SaveService(new MemorySaveStore());
            save.SaveProgress(new PlayerProgress
            {
                caseId = "blue_diamond",
                interrogatedSuspectIds = new[] { "marcus" },
                visitedDialogueNodeIds = new[] { "node_alibi", "node_cornered" },
                discoveredContradictionIds = new[] { "con_place" },
                wrongConfrontationCount = 2
            });

            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsFalse(loaded.corrupt);
            Assert.That(loaded.progress.interrogatedSuspectIds, Does.Contain("marcus"));
            Assert.That(loaded.progress.visitedDialogueNodeIds, Does.Contain("node_cornered"));
            Assert.That(loaded.progress.discoveredContradictionIds, Does.Contain("con_place"));
            Assert.AreEqual(2, loaded.progress.wrongConfrontationCount);
        }

        [Test]
        public void BlueDiamondCase_HasPortraitsAndSolvableContradictions()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            var data = UnityEngine.JsonUtility.FromJson<CaseData>(System.IO.File.ReadAllText(path));
            var result = CaseValidator.Validate(data);
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));

            Assert.AreEqual(4, data.suspects.Length);
            var gatedChoices = 0;
            var expressions = new System.Collections.Generic.HashSet<string>();
            foreach (var suspect in data.suspects)
            {
                Assert.That(suspect.dialogueNodes.Count, Is.InRange(4, 6));
                var portrait = UnityEngine.Resources.Load<UnityEngine.Texture2D>("Portraits/" + suspect.portraitKey);
                Assert.IsNotNull(portrait, "Missing portrait for " + suspect.id);
                Assert.AreEqual(512, portrait.width);
                Assert.AreEqual(512, portrait.height);

                foreach (var node in suspect.dialogueNodes)
                {
                    expressions.Add(node.expression);
                    if (node.choices == null) continue;
                    foreach (var choice in node.choices)
                    {
                        if (choice != null && !string.IsNullOrWhiteSpace(choice.requiredEvidenceId))
                            gatedChoices++;
                    }
                }
            }

            Assert.GreaterOrEqual(gatedChoices, 4);
            Assert.That(expressions, Does.Contain("Neutral"));
            Assert.That(expressions, Does.Contain("Calm"));
            Assert.That(expressions, Does.Contain("Guarded"));
            Assert.That(expressions, Does.Contain("Nervous"));
            Assert.That(expressions, Does.Contain("Defensive"));
            Assert.That(expressions, Does.Contain("Cornered"));

            var evidenceIds = new System.Collections.Generic.HashSet<string>();
            var physical = false;
            var digital = false;
            foreach (var evidence in data.evidence)
            {
                if (evidence == null) continue;
                evidenceIds.Add(evidence.id);
            }

            Assert.GreaterOrEqual(data.contradictions.Length, 3);
            foreach (var contradiction in data.contradictions)
            {
                var evidenceId = string.IsNullOrWhiteSpace(contradiction.requiredEvidenceId)
                    ? contradiction.conflictingEvidenceId
                    : contradiction.requiredEvidenceId;
                Assert.That(evidenceIds, Does.Contain(evidenceId), contradiction.id + " uses missing evidence.");

                foreach (var evidence in data.evidence)
                {
                    if (evidence == null || evidence.id != evidenceId) continue;
                    if (evidence.kind == EvidenceKind.Physical) physical = true;
                    if (evidence.kind == EvidenceKind.Digital) digital = true;
                }

                var progress = new DetectiveFiles.Save.PlayerProgress
                {
                    caseId = data.id,
                    collectedEvidenceIds = new[] { evidenceId }
                };
                var confrontation = InterrogationService.TryPresentEvidence(
                    data,
                    progress,
                    contradiction.suspectId,
                    contradiction.targetNodeId,
                    evidenceId);
                Assert.IsTrue(confrontation.Success, contradiction.id + " should break on " + evidenceId);
                Assert.AreEqual(contradiction.rewardNextNodeId, confrontation.RewardNextNodeId);
                Assert.That(progress.discoveredContradictionIds, Does.Contain(contradiction.id));
            }

            Assert.IsTrue(physical, "At least one contradiction should use physical evidence.");
            Assert.IsTrue(digital, "At least one contradiction should use digital evidence.");
        }

        [Test]
        public void SaveService_FillsMissingInterrogationFieldsOnAnOlderSave()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.ProgressKey, "{\"schemaVersion\":1,\"caseId\":\"blue_diamond\",\"screen\":4}");
            var loaded = new SaveService(store).TryLoadProgress();
            Assert.IsFalse(loaded.corrupt);
            Assert.IsNotNull(loaded.progress.interrogatedSuspectIds);
            Assert.IsNotNull(loaded.progress.visitedDialogueNodeIds);
            Assert.IsNotNull(loaded.progress.discoveredContradictionIds);
            Assert.AreEqual(0, loaded.progress.wrongConfrontationCount);
        }

        static CaseData InterrogationFixture()
        {
            var start = new DialogueNode
            {
                id = "node_alibi",
                statementId = "statement_con_place",
                speakerName = "Marcus Hale",
                statementText = "I stayed in the billiard room until 22:00.",
                expression = "Guarded",
                expressionKind = DialogueExpression.Guarded,
                isConfrontable = true,
                contradictionId = "con_place",
                choices = new System.Collections.Generic.List<DialogueChoice>
                {
                    new DialogueChoice { id = "choice_press", label = "Ask about the billiard room", nextNodeId = "node_press" },
                    new DialogueChoice { id = "choice_place", label = "Ask about the phone", nextNodeId = "node_cornered", requiredEvidenceId = "ev_place" }
                }
            };
            var press = Node("node_press", "node_camera");
            var camera = ConfrontNode("node_camera", "con_cctv", "node_camera_reward");
            camera.statementId = "statement_con_cctv";
            var cameraReward = Node("node_camera_reward", "node_call");
            var call = ConfrontNode("node_call", "con_call", "node_call_reward");
            call.statementId = "statement_con_call";
            var callReward = Node("node_call_reward", "node_cornered");
            var cornered = Node("node_cornered", "node_press");

            return new CaseData
            {
                id = "phase4_fixture",
                title = "Phase 4 Fixture",
                briefing = "An interrogation fixture.",
                scenes = new[] { new SceneData { id = "study", displayName = "Study" } },
                evidence = new[]
                {
                    new EvidenceData { id = "ev_place", title = "Location history", kind = EvidenceKind.Digital },
                    new EvidenceData { id = "ev_cctv", title = "Camera gap", kind = EvidenceKind.Digital },
                    new EvidenceData { id = "ev_call", title = "Call", kind = EvidenceKind.Digital }
                },
                suspects = new[]
                {
                    new SuspectData
                    {
                        id = "marcus",
                        displayName = "Marcus Hale",
                        fullName = "Marcus Hale",
                        motive = "Debt",
                        startingNodeId = "node_alibi",
                        dialogueNodes = new System.Collections.Generic.List<DialogueNode>
                        {
                            start, press, camera, cameraReward, call, callReward, cornered
                        }
                    }
                },
                contradictions = new[]
                {
                    Contradiction("con_place", "marcus", "node_alibi", "ev_place", "node_cornered"),
                    Contradiction("con_cctv", "marcus", "node_camera", "ev_cctv", "node_camera_reward"),
                    Contradiction("con_call", "marcus", "node_call", "ev_call", "node_call_reward")
                },
                timeline = new[]
                {
                    new TimelineEvent { id = "event_1", title = "Call", verifiedOrder = 1, requiredEvidenceIds = new[] { "ev_call" } }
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

        static DialogueNode Node(string id, string nextNodeId)
        {
            return new DialogueNode
            {
                id = id,
                speakerName = "Marcus Hale",
                statementText = "Go on.",
                choices = new System.Collections.Generic.List<DialogueChoice>
                {
                    new DialogueChoice { id = id + "_next", label = "Continue", nextNodeId = nextNodeId }
                }
            };
        }

        static DialogueNode ConfrontNode(string id, string contradictionId, string nextNodeId)
        {
            var node = Node(id, nextNodeId);
            node.isConfrontable = true;
            node.contradictionId = contradictionId;
            return node;
        }

        static ContradictionData Contradiction(string id, string suspectId, string targetNodeId, string evidenceId, string rewardNodeId)
        {
            return new ContradictionData
            {
                id = id,
                suspectId = suspectId,
                targetNodeId = targetNodeId,
                requiredEvidenceId = evidenceId,
                title = id,
                explanation = "The record breaks the statement.",
                rewardNextNodeId = rewardNodeId,
                pointsValue = 10,
                statementId = "statement_" + id,
                conflictingEvidenceId = evidenceId
            };
        }
    }
}
