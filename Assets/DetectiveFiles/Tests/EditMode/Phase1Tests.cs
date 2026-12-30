using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Navigation;
using DetectiveFiles.Save;
using NUnit.Framework;

namespace DetectiveFiles.Tests
{
    public class Phase1Tests
    {
        [Test]
        public void SaveRoundTrip_RestoresCaseAndScreen()
        {
            var save = new SaveService(new MemorySaveStore());
            save.SaveProgress(new PlayerProgress
            {
                caseId = "case_fixture",
                screen = AppScreen.InvestigationHub,
                difficulty = DifficultyLevel.Inspector
            });

            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsFalse(loaded.corrupt);
            Assert.AreEqual("case_fixture", loaded.progress.caseId);
            Assert.AreEqual(AppScreen.InvestigationHub, loaded.progress.screen);
            Assert.AreEqual(DifficultyLevel.Inspector, loaded.progress.difficulty);
        }

        [Test]
        public void CorruptSave_IsReportedAndDoesNotThrow()
        {
            var store = new MemorySaveStore();
            store.Write(SaveService.ProgressKey, "{ this is not valid progress");
            var save = new SaveService(store);

            var loaded = save.TryLoadProgress();
            Assert.IsTrue(loaded.found);
            Assert.IsTrue(loaded.corrupt);
            Assert.IsNull(loaded.progress);
        }

        [Test]
        public void MissingSave_DisablesContinueState()
        {
            var save = new SaveService(new MemorySaveStore());
            var loaded = save.TryLoadProgress();
            Assert.IsFalse(loaded.found);
            Assert.IsFalse(save.HasProgress);
        }

        [Test]
        public void Settings_AreClampedAndReloaded()
        {
            var save = new SaveService(new MemorySaveStore());
            save.SaveSettings(new GameSettings
            {
                ambientVolume = 4f,
                musicVolume = 4f,
                sfxVolume = -2f,
                textScale = 3f,
                reducedMotion = true
            });

            var settings = save.LoadSettings();
            Assert.AreEqual(1f, settings.ambientVolume);
            Assert.AreEqual(1f, settings.musicVolume);
            Assert.AreEqual(0f, settings.sfxVolume);
            Assert.AreEqual(1.35f, settings.textScale);
            Assert.IsTrue(settings.reducedMotion);
            Assert.IsFalse(settings.isMuted);
        }

        [Test]
        public void Navigator_BlocksBackOnRootAndRestoresPreviousScreen()
        {
            var navigator = new AppNavigator(AppScreen.Title);
            Assert.IsFalse(navigator.Back());
            navigator.Push(AppScreen.MainMenu);
            navigator.Push(AppScreen.Settings);
            Assert.AreEqual(AppScreen.Settings, navigator.Current);
            Assert.IsTrue(navigator.Back());
            Assert.AreEqual(AppScreen.MainMenu, navigator.Current);
        }

        [Test]
        public void Navigator_RejectsOverlappingTransitions()
        {
            var navigator = new AppNavigator();
            Assert.IsTrue(navigator.TryBeginTransition());
            Assert.IsFalse(navigator.TryBeginTransition());
            navigator.EndTransition();
            Assert.IsTrue(navigator.TryBeginTransition());
        }

        [Test]
        public void EmptyCatalog_ReportsNoInstalledCases()
        {
            var catalog = new CaseCatalog();
            catalog.LoadFromJson("{\"cases\":[]}");
            Assert.AreEqual(0, catalog.Cases.Length);
            Assert.AreEqual("No case files are installed yet.", catalog.LoadMessage);
        }

        [Test]
        public void Validator_RejectsSolutionThatRequiresARedHerring()
        {
            var caseData = ValidFixture();
            caseData.evidence[0].redHerring = true;
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
            Assert.That(result.Errors, Has.Some.Contains("red herring"));
        }

        [Test]
        public void HiddenHotspot_StaysHiddenUntilTheViewIsClose()
        {
            var hotspot = new HotspotData { hidden = true, revealZoom = 1.5f };
            Assert.IsFalse(DetectiveFiles.Investigation.InvestigationRules.IsHotspotVisible(hotspot, new string[0], 1f));
            Assert.IsTrue(DetectiveFiles.Investigation.InvestigationRules.IsHotspotVisible(hotspot, new string[0], 1.6f));
        }

        [Test]
        public void LockedRecord_OpensOnlyAfterRequiredEvidence()
        {
            var record = new DeviceRecord { locked = true, unlockEvidenceId = "ev_pay" };
            Assert.IsFalse(DetectiveFiles.Investigation.InvestigationRules.IsRecordUnlocked(record, new string[0]));
            Assert.IsTrue(DetectiveFiles.Investigation.InvestigationRules.IsRecordUnlocked(record, new[] { "ev_pay" }));
        }

        [Test]
        public void BlueDiamondCaseFile_PassesValidation()
        {
            var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "StreamingAssets", "Cases", "blue_diamond", "case.json");
            var json = System.IO.File.ReadAllText(path);
            var data = UnityEngine.JsonUtility.FromJson<CaseData>(json);
            var result = CaseValidator.Validate(data);
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));
            Assert.GreaterOrEqual(data.evidence.Length, 15);
            Assert.AreEqual(3, data.scenes.Length);
            Assert.Greater(data.records.Length, 5);
        }

        [Test]
        public void Validator_AcceptsAConsistentFixture()
        {
            var result = CaseValidator.Validate(ValidFixture());
            Assert.IsTrue(result.IsValid, string.Join(" | ", result.Errors));
        }

        [Test]
        public void Validator_RejectsMissingContradictionTarget()
        {
            var caseData = ValidFixture();
            caseData.contradictions[0].conflictingEvidenceId = "missing_clue";
            var result = CaseValidator.Validate(caseData);
            Assert.IsFalse(result.IsValid);
        }

        static CaseData ValidFixture()
        {
            return new CaseData
            {
                id = "fixture_case",
                title = "Fixture Case",
                briefing = "A closed-room exercise used only by tests.",
                scenes = new[]
                {
                    new SceneData { id = "study", displayName = "Study" }
                },
                evidence = new[]
                {
                    new EvidenceData
                    {
                        id = "ledger",
                        title = "Ledger",
                        sceneId = "study",
                        redHerring = false
                    }
                },
                suspects = new[]
                {
                    new SuspectData
                    {
                        id = "suspect_a",
                        displayName = "Suspect A",
                        motive = "Debt"
                    }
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
                    requiredEvidenceIds = new[] { "ledger" },
                    requiredContradictionIds = new[] { "contradiction_1" },
                    requiredTimelineEventIds = new[] { "event_1" },
                    minimumScoreForFullClear = 100
                }
            };
        }
    }
}
