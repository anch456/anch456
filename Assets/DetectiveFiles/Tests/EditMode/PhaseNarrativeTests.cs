using System.IO;
using System.Linq;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using NUnit.Framework;
using UnityEngine;

namespace DetectiveFiles.Tests
{
    public class PhaseNarrativeTests
    {
        [Test]
        public void CatalogAndBlueDiamond_ParseWithDurationObjectivesAndOfflineFlag()
        {
            var catalogPath = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "catalog.json");
            var catalog = new CaseCatalog();
            catalog.LoadFromJson(File.ReadAllText(catalogPath));
            Assert.AreEqual(1, catalog.Cases.Length);
            var summary = catalog.Find("blue_diamond");
            Assert.IsNotNull(summary);
            Assert.AreEqual("15–25 min", summary.estimatedDuration);
            Assert.AreEqual("Detective", summary.difficultyLabel);
            Assert.IsTrue(summary.offline);
            Assert.GreaterOrEqual(summary.objectives.Length, 4);
            Assert.That(summary.briefing, Does.Not.Contain("later."));
            Assert.That(summary.briefing, Does.Not.Contain("TODO"));

            var data = LoadBlueDiamond();
            Assert.AreEqual("15–25 min", data.estimatedDuration);
            Assert.AreEqual("Detective", data.difficultyLabel);
            Assert.IsTrue(data.offline);
            Assert.GreaterOrEqual(data.objectives.Length, 4);
            Assert.That(data.briefing, Does.Not.Contain("come later"));
            Assert.That(data.solution.ResolvedSummary(), Does.Contain("Marcus Hale"));
            Assert.That(data.solution.ResolvedSummary(), Does.Contain("21:22"));
        }

        [Test]
        public void BlueDiamondCase_SolutionIsReachableFromZeroClues()
        {
            var data = LoadBlueDiamond();
            var result = CaseValidator.Validate(data);
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));

            Assert.AreEqual(3, data.scenes.Length);
            Assert.GreaterOrEqual(data.evidence.Length, 15);
            Assert.GreaterOrEqual(data.evidence.Count(item => item != null && item.redHerring), 3);
            Assert.GreaterOrEqual(data.contradictions.Length, 3);
            Assert.AreEqual(4, data.motiveOptions.Length);
            Assert.AreEqual(6, data.timelineEvents.Length);
            Assert.That(data.boardConnections.Length, Is.InRange(6, 8));

            var hidden = data.hotspots.Where(item => item != null && item.hidden).ToArray();
            Assert.GreaterOrEqual(hidden.Length, 3);
            Assert.IsTrue(hidden.All(item => item.minZoom > 1.0f));

            var forensicNotes = data.evidence.Count(item => item != null && !string.IsNullOrWhiteSpace(item.forensicNote));
            Assert.GreaterOrEqual(forensicNotes, 4);
            Assert.IsTrue(data.hotspots.Any(item => item != null && item.forensic));
            Assert.IsTrue(data.evidence.Any(item => item != null && item.kind == EvidenceKind.Forensic));

            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Messages"));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Calls"));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Emails"));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Gallery" && (item.meta ?? "").Contains("EXIF")));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Location History"));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "CCTV Logs" && (item.body ?? "").ToLowerInvariant().Contains("gap")));
            Assert.IsTrue(data.records.Any(item => item != null && item.app == "Financial & Access Records"));

            var vault = data.records.First(item => item != null && item.pin == "1847");
            Assert.AreEqual("Locked Vault", vault.app);
            Assert.IsTrue(data.evidence.Any(item => item != null && item.id == "ev_ash" && item.description.Contains("1847")));

            var sealedFile = data.records.First(item => item != null && item.pin == "7304");
            Assert.AreEqual("Encrypted Documents", sealedFile.app);
            Assert.IsTrue(data.evidence.Any(item => item != null && (item.description ?? "").Contains("7304")));

            foreach (var suspect in data.suspects)
            {
                var redHerringChoices = suspect.dialogueNodes
                    .SelectMany(node => node.choices ?? new System.Collections.Generic.List<DialogueChoice>())
                    .Count(choice => choice != null && !string.IsNullOrWhiteSpace(choice.requiredEvidenceId) &&
                                     data.evidence.Any(item => item != null && item.id == choice.requiredEvidenceId && item.redHerring));
                Assert.Greater(redHerringChoices, 0, suspect.id + " has no red-herring reaction.");
            }
        }

        [Test]
        public void BlueDiamondCase_ResourcePathsExist()
        {
            var data = LoadBlueDiamond();
            foreach (var scene in data.scenes)
            {
                Assert.IsNotNull(Resources.Load<Texture2D>("Locations/" + scene.id), "Missing location image for " + scene.id);
            }

            foreach (var suspect in data.suspects)
            {
                var path = string.IsNullOrWhiteSpace(suspect.portraitResourcePath)
                    ? "Portraits/" + suspect.portraitKey
                    : suspect.portraitResourcePath;
                Assert.IsNotNull(Resources.Load<Texture2D>(path), "Missing portrait for " + suspect.id);
            }
        }

        [Test]
        public void Validator_RejectsACircularEvidenceLock()
        {
            var caseData = CircularFixture();
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            var errors = string.Join(" | ", result.Errors);
            Assert.That(errors, Does.Contain("ledger").Or.Contain("Circular"));
        }

        [Test]
        public void Validator_RejectsAPinWithNoInCaseSource()
        {
            var caseData = CircularFixture();
            caseData.hotspots = System.Array.Empty<HotspotData>();
            caseData.records = new[]
            {
                new DeviceRecord
                {
                    id = "rec_vault",
                    evidenceId = "ledger",
                    locked = true,
                    pin = "9999"
                }
            };
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(string.Join(" | ", result.Errors), Does.Contain("9999"));
        }

        static CaseData LoadBlueDiamond()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            return JsonUtility.FromJson<CaseData>(File.ReadAllText(path));
        }

        static CaseData CircularFixture()
        {
            return new CaseData
            {
                id = "circular_case",
                title = "Circular Case",
                briefing = "A closed-room exercise used only by tests.",
                scenes = new[] { new SceneData { id = "study", displayName = "Study" } },
                hotspots = new[]
                {
                    new HotspotData
                    {
                        id = "hs_ledger",
                        sceneId = "study",
                        evidenceId = "ledger",
                        requiredEvidenceId = "ev_lock"
                    }
                },
                records = new[]
                {
                    new DeviceRecord
                    {
                        id = "rec_lock",
                        evidenceId = "ev_lock",
                        locked = true,
                        unlockEvidenceId = "ledger"
                    }
                },
                evidence = new[]
                {
                    new EvidenceData { id = "ledger", title = "Ledger", sceneId = "study" },
                    new EvidenceData { id = "ev_lock", title = "Lock", sceneId = "study" }
                },
                suspects = new[]
                {
                    new SuspectData { id = "suspect_a", displayName = "Suspect A", motive = "Debt" }
                },
                dialogue = new[]
                {
                    new DialogueNode
                    {
                        id = "node_1",
                        suspectId = "suspect_a",
                        statementId = "statement_alibi",
                        text = "I was elsewhere."
                    }
                },
                contradictions = new[]
                {
                    new ContradictionData
                    {
                        id = "contradiction_1",
                        statementId = "statement_alibi",
                        conflictingEvidenceId = "ledger"
                    }
                },
                timeline = new[]
                {
                    new TimelineEvent
                    {
                        id = "event_1",
                        title = "Ledger opened",
                        verifiedOrder = 1,
                        requiredEvidenceIds = new[] { "ledger" }
                    }
                },
                solution = new CaseSolution
                {
                    suspectId = "suspect_a",
                    motiveId = "motive_debt",
                    motiveSummary = "The debt explains the theft.",
                    supportingEvidenceIds = new[] { "ledger" },
                    contradictionIds = new[] { "contradiction_1" },
                    timelineEventIdsInOrder = new[] { "event_1" }
                },
                deduction = new DeductionRule
                {
                    requiredSuspectId = "suspect_a",
                    requiredMotiveId = "motive_debt",
                    minimumScoreForFullClear = 100
                }
            };
        }
    }
}
