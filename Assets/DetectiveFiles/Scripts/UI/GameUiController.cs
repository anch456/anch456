using System;
using DetectiveFiles.Audio;
using DetectiveFiles.Cases;
using DetectiveFiles.Monetization;
using DetectiveFiles.Navigation;
using DetectiveFiles.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public sealed class GameUiController
    {
        readonly AppNavigator _navigator;
        readonly SaveService _save;
        readonly CaseCatalog _catalog;
        readonly CaseLibrary _library;
        InvestigationUi _investigation;
        PlayerProgress _investigationProgress;
        InterrogationUi _interrogation;
        PlayerProgress _interrogationProgress;
        EvidenceBoardUi _board;
        PlayerProgress _boardProgress;
        TimelineUi _timeline;
        PlayerProgress _timelineProgress;
        DeductionResultsUi _deduction;
        PlayerProgress _deductionProgress;
        readonly IMonetizationGateway _monetization;
        readonly VisualElement _root;
        readonly Label _status;
        readonly VisualElement _fade;
        readonly GameSettings _settings;
        PlayerProgress _progress;
        bool _reducedMotion;
        bool _confirmReset;

        public GameUiController(
            VisualElement root,
            AppNavigator navigator,
            SaveService save,
            CaseCatalog catalog,
            CaseLibrary library,
            IMonetizationGateway monetization,
            GameSettings settings)
        {
            _root = root;
            _navigator = navigator;
            _save = save;
            _catalog = catalog;
            _library = library;
            _monetization = monetization;
            _settings = settings;
            _reducedMotion = settings.reducedMotion;
            UiTransitionHelper.Bind(root, _reducedMotion);
            AudioService.Ensure();
            AudioService.ApplySettings(_settings);
            _status = new Label();
            _fade = new VisualElement { name = "fade" };
            _fade.AddToClassList("fade");
            _fade.pickingMode = PickingMode.Ignore;
            _navigator.ScreenChanged += _ => Render();
        }

        public string CurrentHeading { get; private set; }
        public string CurrentScreenName => _navigator.Current.ToString();

        public bool StartCaseForTest(string caseId)
        {
            StartCase(caseId);
            return _library.ActiveCase != null && _navigator.Current == AppScreen.Briefing;
        }

        public bool OpenInvestigationDeskForTest()
        {
            OpenInvestigationDesk();
            return _navigator.Current == AppScreen.InvestigationHub;
        }

        public GameSettings SettingsForTest => _settings;

        public bool OpenSettingsForTest()
        {
            Go(AppScreen.Settings);
            return _navigator.Current == AppScreen.Settings;
        }

        public bool SaveSettingsForTest()
        {
            SaveSettings();
            return true;
        }

        public bool OpenStudyForTest() => OpenLocationForTest("study");

        public bool OpenLocationForTest(string sceneId)
        {
            RestoreProgressIfNeeded();
            EnsureInvestigation();
            if (_progress == null || string.IsNullOrWhiteSpace(sceneId)) return false;
            _progress.currentSceneId = sceneId;
            Go(AppScreen.Location);
            return _navigator.Current == AppScreen.Location && _progress.currentSceneId == sceneId;
        }

        public bool ZoomInForTest()
        {
            EnsureInvestigation();
            if (_investigation == null || _navigator.Current != AppScreen.Location) return false;
            _investigation.ZoomBy(0.25f);
            Render();
            return true;
        }

        public float LocationZoomForTest => _investigation?.Zoom ?? 0f;

        public bool HiddenCarpetVisibleForTest => _investigation != null && _investigation.IsHotspotShown("hs_carpet");
        public bool LocationArtLoadedForTest => _investigation != null && _investigation.LocationArtLoaded;

        public bool OpenDevicesForTest()
        {
            RestoreProgressIfNeeded();
            EnsureInvestigation();
            if (_progress == null) return false;
            _progress.currentDeviceId = "phone_marcus";
            _progress.currentDeviceApp = "Calls";
            _progress.currentRecordId = null;
            Go(AppScreen.Device);
            return _navigator.Current == AppScreen.Device;
        }

        public bool SelectRecordForTest(string recordId)
        {
            EnsureInvestigation();
            if (_investigation == null) return false;
            _investigation.SelectRecord(recordId);
            Render();
            return FindRecordSelected();
        }

        public bool OpenHotspotForTest(string hotspotId)
        {
            RestoreProgressIfNeeded();
            EnsureInvestigation();
            if (_investigation == null || !_investigation.OpenHotspot(hotspotId)) return false;
            Go(AppScreen.Inspect);
            return _navigator.Current == AppScreen.Inspect;
        }

        public bool ToggleForensicToolForTest()
        {
            EnsureInvestigation();
            if (_investigation == null || _navigator.Current != AppScreen.Inspect) return false;
            _investigation.ToggleForensicTool();
            Render();
            return _investigation.ForensicToolOn;
        }

        public bool CollectInspectedEvidenceForTest()
        {
            EnsureInvestigation();
            if (_investigation == null || _navigator.Current != AppScreen.Inspect) return false;
            var hotspot = _library.FindHotspot(_progress.currentHotspotId);
            if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.evidenceId)) return false;
            _investigation.CollectEvidence(hotspot.evidenceId);
            return HasCollectedEvidenceForTest(hotspot.evidenceId);
        }

        public bool HasCollectedEvidenceForTest(string evidenceId)
        {
            return _progress != null && DetectiveFiles.Investigation.InvestigationRules.Contains(_progress.collectedEvidenceIds, evidenceId);
        }

        public bool ForensicNoteVisibleForTest => _investigation != null && _investigation.ForensicNoteVisible;

        public bool OpenVaultForTest()
        {
            if (!OpenDevicesForTest()) return false;
            _progress.currentDeviceApp = "Locked Vault";
            _progress.currentRecordId = null;
            Render();
            return _navigator.Current == AppScreen.Device;
        }

        public bool SubmitPinForTest(string pin)
        {
            EnsureInvestigation();
            if (_investigation == null || _navigator.Current != AppScreen.Device) return false;
            var opened = _investigation.SubmitDevicePin(pin);
            Render();
            return opened;
        }

        public string DevicePinMessageForTest => _investigation == null ? string.Empty : _investigation.DevicePinMessage;

        public bool IsRecordUnlockedForTest(string recordId)
        {
            var record = _library.FindRecord(recordId);
            return record != null && DetectiveFiles.Investigation.InvestigationRules.IsRecordUnlocked(
                record, _progress?.collectedEvidenceIds, _progress?.unlockedRecordIds);
        }

        public bool ExtractSelectedRecordForTest()
        {
            EnsureInvestigation();
            if (_investigation == null || _progress == null) return false;
            var record = _library.FindRecord(_progress.currentRecordId);
            if (record == null || string.IsNullOrWhiteSpace(record.evidenceId)) return false;
            _investigation.CollectEvidence(record.evidenceId);
            return true;
        }

        public int CountCollectedForTest(string evidenceId)
        {
            return DetectiveFiles.Investigation.InvestigationRules.CountId(_progress?.collectedEvidenceIds, evidenceId);
        }

        public bool OpenSuspectsForTest()
        {
            RestoreProgressIfNeeded();
            EnsureInterrogation();
            if (_progress == null) return false;
            Go(AppScreen.Suspects);
            return _navigator.Current == AppScreen.Suspects;
        }

        public bool OpenSuspectForTest(string suspectId)
        {
            RestoreProgressIfNeeded();
            EnsureInterrogation();
            if (_interrogation == null || !_interrogation.OpenSuspect(suspectId)) return false;
            Go(AppScreen.Interrogation);
            return _navigator.Current == AppScreen.Interrogation;
        }

        public bool CollectEvidenceForTest(string evidenceId)
        {
            RestoreProgressIfNeeded();
            if (_progress == null || string.IsNullOrWhiteSpace(evidenceId)) return false;
            _progress.collectedEvidenceIds = DetectiveFiles.Investigation.InvestigationRules.AddUnique(_progress.collectedEvidenceIds, evidenceId);
            Persist();
            return HasCollectedEvidenceForTest(evidenceId);
        }

        public bool ChooseDialogueForTest(string choiceId)
        {
            EnsureInterrogation();
            return _interrogation != null && _interrogation.Choose(choiceId);
        }

        public bool PresentEvidenceForTest(string evidenceId)
        {
            EnsureInterrogation();
            return _interrogation != null && _interrogation.PresentEvidence(evidenceId);
        }

        public bool PortraitLoadedForTest => _interrogation != null && _interrogation.PortraitLoaded;
        public string CurrentDialogueNodeForTest => _progress?.currentDialogueNodeId;
        public int WrongConfrontationCountForTest => _progress == null ? 0 : _progress.wrongConfrontationCount;

        public bool OpenBoardForTest()
        {
            RestoreProgressIfNeeded();
            EnsureBoard();
            if (_progress == null) return false;
            Go(AppScreen.Board);
            return _navigator.Current == AppScreen.Board;
        }

        public bool TryBoardConnectForTest(string nodeAId, string nodeBId)
        {
            EnsureBoard();
            return _board != null && _board.TryConnectForTest(nodeAId, nodeBId);
        }

        public int VisibleBoardCardCountForTest => _board == null ? 0 : _board.VisibleCardCount;
        public int VerifiedBoardCountForTest => _progress?.verifiedBoardConnectionIds?.Length ?? 0;
        public int WrongBoardLinkCountForTest => _progress == null ? 0 : _progress.wrongBoardLinkCount;
        public bool HasVerifiedBoardLineForTest(string connectionId) => _board != null && _board.HasVerifiedLine(connectionId);

        public bool UnlockPhase6ForTest()
        {
            RestoreProgressIfNeeded();
            if (_progress == null || _library?.ActiveCase == null) return false;
            var data = _library.ActiveCase;
            foreach (var evidence in data.evidence ?? Array.Empty<DetectiveFiles.Data.EvidenceData>())
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                _progress.collectedEvidenceIds = DetectiveFiles.Investigation.InvestigationRules.AddUnique(_progress.collectedEvidenceIds, evidence.id);
            }

            foreach (var contradiction in data.contradictions ?? Array.Empty<DetectiveFiles.Data.ContradictionData>())
            {
                if (contradiction == null || string.IsNullOrWhiteSpace(contradiction.id)) continue;
                _progress.discoveredContradictionIds = DetectiveFiles.Investigation.InvestigationRules.AddUnique(_progress.discoveredContradictionIds, contradiction.id);
            }

            foreach (var connection in data.boardConnections ?? Array.Empty<DetectiveFiles.Data.BoardConnectionRule>())
            {
                if (connection == null) continue;
                DetectiveFiles.Investigation.EvidenceBoardService.TryConnectNodes(data, _progress, connection.nodeAId, connection.nodeBId);
            }

            _progress.wrongBoardLinkCount = 0;
            Persist();
            return true;
        }

        public bool OpenTimelineForTest()
        {
            RestoreProgressIfNeeded();
            EnsureTimeline();
            if (_progress == null) return false;
            Go(AppScreen.Timeline);
            return _navigator.Current == AppScreen.Timeline;
        }

        public bool MoveTimelineEventForTest(string eventId, int delta)
        {
            EnsureTimeline();
            return _timeline != null && _timeline.MoveEvent(eventId, delta);
        }

        public bool VerifyTimelineForTest()
        {
            EnsureTimeline();
            return _timeline != null && _timeline.VerifySequence();
        }

        public int UnlockedTimelineCountForTest => _timeline == null ? 0 : _timeline.UnlockedCount;
        public bool IsTimelineVerifiedForTest => _progress != null && _progress.isTimelineVerified;
        public int WrongTimelineAttemptCountForTest => _progress == null ? 0 : _progress.wrongTimelineAttemptCount;

        public bool OpenDeductionForTest()
        {
            RestoreProgressIfNeeded();
            EnsureDeduction();
            if (_progress == null) return false;
            Go(AppScreen.Deduction);
            return _navigator.Current == AppScreen.Deduction;
        }

        public bool SelectCulpritForTest(string suspectId)
        {
            EnsureDeduction();
            return _deduction != null && _deduction.SelectCulprit(suspectId);
        }

        public bool SelectMotiveForTest(string motiveId)
        {
            EnsureDeduction();
            return _deduction != null && _deduction.SelectMotive(motiveId);
        }

        public bool ToggleSupportingEvidenceForTest(string evidenceId)
        {
            EnsureDeduction();
            return _deduction != null && _deduction.ToggleEvidence(evidenceId);
        }

        public bool SubmitDeductionForTest()
        {
            EnsureDeduction();
            return _deduction != null && _deduction.SubmitReport();
        }

        public bool ShowingDeductionResultsForTest => _deduction != null && _deduction.ShowingResults;
        public int BestScoreForTest => _progress == null ? 0 : _progress.bestScore;
        public bool IsCaseSolvedForTest => _progress != null && _progress.isCaseSolved;
        public int HintsUsedForTest => _progress == null ? 0 : _progress.hintsUsedCount;

        public bool OpenLeadForTest()
        {
            EnsureInvestigation();
            return _investigation != null && _investigation.OpenLeadForTest();
        }

        public bool ResetCaseForTest()
        {
            RestoreProgressIfNeeded();
            ConfirmResetCase();
            return _progress != null && (_progress.collectedEvidenceIds == null || _progress.collectedEvidenceIds.Length == 0);
        }

        public bool ContinueSavedCaseForTest()
        {
            var load = _save.TryLoadProgress();
            if (!load.found || load.corrupt || load.progress == null || string.IsNullOrWhiteSpace(load.progress.caseId))
                return false;
            if (!_library.Activate(load.progress.caseId))
                return false;
            ContinueSavedCase();
            return _progress != null && !string.IsNullOrWhiteSpace(_progress.caseId);
        }

        bool FindRecordSelected()
        {
            return _progress != null && !string.IsNullOrWhiteSpace(_progress.currentRecordId);
        }

        public void Attach()
        {
            ApplySafeArea();
            RestoreProgressIfNeeded();
            Render();
            _root.Add(_fade);
        }

        void RestoreProgressIfNeeded()
        {
            if (_progress != null || _library == null) return;
            var load = _save.TryLoadProgress();
            if (!load.found || load.corrupt || load.progress == null || string.IsNullOrWhiteSpace(load.progress.caseId))
                return;
            if (!_library.Activate(load.progress.caseId))
                return;
            _progress = load.progress;
        }

        public void ApplySafeArea()
        {
            var panelWidth = _root.resolvedStyle.width > 1f ? _root.resolvedStyle.width : 1920f;
            var panelHeight = _root.resolvedStyle.height > 1f ? _root.resolvedStyle.height : 1080f;
            var insets = SafeAreaHelper.FromScreenPixels(
                Screen.safeArea,
                Screen.width,
                Screen.height,
                panelWidth,
                panelHeight);
            var dossier = UsesDossierLayout(_navigator.Current);
            if (dossier)
                SafeAreaHelper.ClearPadding(_root);
            else
                SafeAreaHelper.ApplyTo(_root, insets);
            _root.style.overflow = Overflow.Visible;

            var shell = _root.Q(className: "dossier-shell");
            if (shell != null)
                SafeAreaHelper.ApplyTo(shell, insets);
        }

        public void ShowStatus(string message, bool warning = false)
        {
            _status.text = message ?? string.Empty;
            _status.EnableInClassList("warning", warning);
        }

        void Render()
        {
            try
            {
                RenderScreen();
                if (_confirmReset)
                    _root.Add(ResetConfirmPanel());
            }
            catch (System.Exception)
            {
                _root.Clear();
                _root.Add(new Label("The investigation desk could not open. Return to the menu and reopen the file."));
                ShowStatus("The desk hit a snag. Progress is still saved.", true);
                _root.Add(_status);
            }
        }

        void RenderScreen()
        {
            _root.Clear();
            _root.AddToClassList("screen-root");
            _root.EnableInClassList("dossier-screen", UsesDossierLayout(_navigator.Current));
            if (UsesDossierLayout(_navigator.Current))
                AddStudyBackdrop();
            switch (_navigator.Current)
            {
                case AppScreen.Title:
                    CurrentHeading = "Detective Files";
                    BuildTitle();
                    break;
                case AppScreen.MainMenu:
                    BuildMenu();
                    break;
                case AppScreen.CaseFiles:
                    BuildCaseFiles();
                    break;
                case AppScreen.Briefing:
                    BuildBriefing();
                    break;
                case AppScreen.InvestigationHub:
                    BuildHub();
                    break;
                case AppScreen.Suspects:
                case AppScreen.Interrogation:
                    BuildInterrogation();
                    break;
                case AppScreen.Board:
                    BuildBoard();
                    break;
                case AppScreen.Timeline:
                    BuildTimeline();
                    break;
                case AppScreen.Deduction:
                    BuildDeduction();
                    break;
                case AppScreen.Location:
                case AppScreen.Inspect:
                case AppScreen.Inventory:
                case AppScreen.Device:
                case AppScreen.Forensic:
                    BuildInvestigation();
                    break;
                case AppScreen.Settings:
                    BuildSettings();
                    break;
            }

            _status.AddToClassList("status");
            var dossierLeft = UsesDossierLayout(_navigator.Current)
                ? _root.Q(className: "dossier-column")
                : null;
            if (dossierLeft != null)
                dossierLeft.Add(_status);
            else
                _root.Add(_status);
            _root.Add(_fade);
            ApplySafeArea();
            UiTransitionHelper.Bind(_root, _reducedMotion);
            PulseFade();
            UiTransitionHelper.PlayScreenEnter(_root);
            AudioService.ApplySettings(_settings);
            AudioService.PlayAmbientFor(_navigator.Current, _progress?.currentSceneId);
        }

        void BuildTitle()
        {
            var shell = DossierShell();
            var left = DossierColumn(false);
            left.Add(Crest("CASE ARCHIVE"));
            left.Add(Title("Detective Files"));
            left.Add(Subtitle("Hidden Truth"));
            left.Add(Subtitle("A sealed investigation desk. Open a case, search the rooms, and check the devices."));
            left.Add(CompactButton("Open the desk", () => Go(AppScreen.MainMenu), true));
            shell.Add(left);
            shell.Add(PreviewCard());
            _root.Add(shell);
        }

        void BuildMenu()
        {
            var load = _save.TryLoadProgress();
            var canContinue = load.found && !load.corrupt && !string.IsNullOrWhiteSpace(load.progress?.caseId);
            var shell = DossierShell();
            var left = DossierColumn(false);
            left.Add(Crest("INVESTIGATION DESK"));
            left.Add(Title("Detective Files: Hidden Truth"));
            left.Add(Subtitle(canContinue ? "A saved investigation is ready to resume." : "No investigation is in progress."));
            var resume = CompactButton("Resume", ContinueSavedCase, true);
            resume.SetEnabled(canContinue);
            left.Add(resume);
            left.Add(CompactButton("Case Files", () => Go(AppScreen.CaseFiles)));
            left.Add(CompactButton("Settings", () => Go(AppScreen.Settings)));
            shell.Add(left);
            shell.Add(PreviewCard());
            _root.Add(shell);
            if (load.corrupt)
                ShowStatus(load.message, true);
            else if (canContinue)
                ShowStatus("A saved investigation is ready to resume.");
            else
                ShowStatus("No investigation is in progress.");
        }

        void BuildCaseFiles()
        {
            var shell = DossierShell();
            var left = DossierColumn(false);
            left.Add(Crest("CASE FILES"));
            left.Add(Title("Available investigations"));
            left.Add(Subtitle(_catalog.LoadMessage));
            left.Add(Subtitle("Search the rooms, inspect objects, extract phone and computer records, and interview the suspects. The final accusation comes later."));

            if (_catalog.Cases != null)
            {
                foreach (var summary in _catalog.Cases)
                {
                    if (summary == null) continue;
                    var captured = summary;
                    left.Add(CompactButton(captured.title, () => StartCase(captured.id), true));
                    if (!string.IsNullOrWhiteSpace(captured.difficultyLabel) || !string.IsNullOrWhiteSpace(captured.estimatedDuration))
                    {
                        var bits = new System.Collections.Generic.List<string>();
                        if (!string.IsNullOrWhiteSpace(captured.difficultyLabel)) bits.Add(captured.difficultyLabel);
                        if (!string.IsNullOrWhiteSpace(captured.estimatedDuration)) bits.Add(captured.estimatedDuration);
                        if (captured.offline) bits.Add("Offline");
                        left.Add(Meta(string.Join(" · ", bits)));
                    }
                }
            }

            left.Add(CompactButton("Back", () => _navigator.Back()));
            shell.Add(left);
            shell.Add(PreviewCard());
            _root.Add(shell);
            ShowStatus(_monetization.AdsRemoved
                ? "This build runs offline. No store services are connected."
                : "Optional services are unavailable offline.");
        }

        void BuildBriefing()
        {
            var shell = DossierShell();
            var left = DossierColumn(false);
            left.Add(Crest("BRIEFING"));
            left.Add(Title(_library.ActiveCase?.title ?? "No case selected"));
            left.Add(Subtitle(_library.ActiveCase?.briefing ?? "The case file could not be loaded."));
            var objectives = _library.ActiveCase?.objectives;
            if (objectives == null || objectives.Length == 0)
            {
                objectives = new[]
                {
                    "Search the study, service corridor, and terrace.",
                    "Inspect objects and collect physical evidence.",
                    "Extract phone and security-computer records."
                };
            }

            foreach (var objective in objectives)
            {
                if (!string.IsNullOrWhiteSpace(objective))
                    left.Add(Objective(objective));
            }
            if (HasCaseProgress())
                left.Add(CompactButton("Replay Case", RequestResetCase));
            var openDesk = CompactButton("Open investigation desk", OpenInvestigationDesk, true);
            openDesk.RegisterCallback<PointerUpEvent>(_ => OpenInvestigationDesk());
            left.Add(openDesk);
            left.Add(CompactButton("Back", () => _navigator.Back()));
            shell.Add(left);

            var right = DossierColumn(true);
            right.Add(Crest("LOCATIONS"));
            var strip = Row();
            strip.Add(LocationArt.Thumbnail("study", "strip-thumb"));
            strip.Add(LocationArt.Thumbnail("corridor", "strip-thumb"));
            strip.Add(LocationArt.Thumbnail("terrace", "strip-thumb"));
            right.Add(strip);
            var difficulty = !string.IsNullOrWhiteSpace(_library.ActiveCase?.difficultyLabel)
                ? _library.ActiveCase.difficultyLabel
                : DifficultyName(_library.ActiveCase?.recommendedDifficulty ?? _settings.difficulty);
            var duration = !string.IsNullOrWhiteSpace(_library.ActiveCase?.estimatedDuration)
                ? _library.ActiveCase.estimatedDuration
                : "15–25 min";
            right.Add(Meta("Difficulty: " + difficulty));
            right.Add(Meta("Estimated time: " + duration));
            if (_library.ActiveCase == null || _library.ActiveCase.offline)
                right.Add(Meta("Offline case"));
            shell.Add(right);
            _root.Add(shell);
            ShowStatus("Progress is saved when you change screens.");
        }

        void BuildHub()
        {
            RestoreProgressIfNeeded();
            EnsureInvestigation();
            if (_progress == null || _library.ActiveCase == null || _investigation == null)
            {
                _root.Add(Kicker("INVESTIGATION"));
                _root.Add(Title("Desk overview"));
                _root.Add(Subtitle(_library.LoadError ?? "Open a case file before investigating."));
            }
            else
            {
                _investigation.BuildHub(_root, screen => Go(screen));
            }

            var row = Row();
            row.Add(Button("Save and return to menu", ReturnToMenu, true));
            row.Add(Button("Back", () => _navigator.Back()));
            _root.Add(row);
        }

        void BuildInvestigation()
        {
            EnsureInvestigation();
            if (_library.ActiveCase == null || _progress == null)
            {
                _root.Add(Subtitle("No active investigation."));
                return;
            }

            switch (_navigator.Current)
            {
                case AppScreen.Location:
                    _investigation.BuildLocation(_root, screen => Go(screen));
                    break;
                case AppScreen.Inspect:
                    _investigation.BuildInspect(_root, screen => Go(screen));
                    break;
                case AppScreen.Forensic:
                    _investigation.BuildForensic(_root, screen => Go(screen));
                    break;
                case AppScreen.Inventory:
                    _investigation.BuildInventory(_root, screen => Go(screen));
                    break;
                case AppScreen.Device:
                    _investigation.BuildDevice(_root, screen => Go(screen));
                    break;
            }
        }

        void BuildInterrogation()
        {
            RestoreProgressIfNeeded();
            EnsureInterrogation();
            if (_library.ActiveCase == null || _progress == null || _interrogation == null)
            {
                _root.Add(Subtitle("No active investigation."));
                return;
            }

            if (_navigator.Current == AppScreen.Suspects)
                _interrogation.BuildRoster(_root, screen => Go(screen));
            else
                _interrogation.BuildInterview(_root, screen => Go(screen));
        }

        void EnsureInvestigation()
        {
            if (_progress == null) return;
            if (_investigation != null && _investigationProgress == _progress) return;
            _investigation = new InvestigationUi(_library, _progress, message => ShowStatus(message), Render, Persist);
            _investigationProgress = _progress;
        }

        void EnsureInterrogation()
        {
            if (_progress == null) return;
            if (_interrogation != null && _interrogationProgress == _progress) return;
            _interrogation = new InterrogationUi(_library, _progress, message => ShowStatus(message), Render, Persist);
            _interrogationProgress = _progress;
        }

        void BuildBoard()
        {
            RestoreProgressIfNeeded();
            EnsureBoard();
            if (_library.ActiveCase == null || _progress == null || _board == null)
            {
                _root.Add(Subtitle("No active investigation."));
                return;
            }

            _board.Build(_root, screen => Go(screen));
        }

        void EnsureBoard()
        {
            if (_progress == null) return;
            if (_board != null && _boardProgress == _progress) return;
            _board = new EvidenceBoardUi(_library, _progress, message => ShowStatus(message), Render, Persist);
            _boardProgress = _progress;
        }

        void BuildTimeline()
        {
            RestoreProgressIfNeeded();
            EnsureTimeline();
            if (_library.ActiveCase == null || _progress == null || _timeline == null)
            {
                _root.Add(Subtitle("No active investigation."));
                return;
            }

            _timeline.Build(_root, screen => Go(screen));
        }

        void EnsureTimeline()
        {
            if (_progress == null) return;
            if (_timeline != null && _timelineProgress == _progress) return;
            _timeline = new TimelineUi(_library, _progress, message => ShowStatus(message), Render, Persist);
            _timelineProgress = _progress;
        }

        void BuildDeduction()
        {
            RestoreProgressIfNeeded();
            EnsureDeduction();
            if (_library.ActiveCase == null || _progress == null || _deduction == null)
            {
                _root.Add(Subtitle("No active investigation."));
                return;
            }

            _deduction.Build(_root, screen => Go(screen));
        }

        void EnsureDeduction()
        {
            if (_progress == null) return;
            if (_deduction != null && _deductionProgress == _progress) return;
            _deduction = new DeductionResultsUi(_library, _progress, message => ShowStatus(message), Render, Persist, RequestResetCase);
            _deductionProgress = _progress;
        }

        void BuildSettings()
        {
            var shell = DossierShell();
            var left = DossierColumn(false);
            left.Add(Crest("DESK PREFERENCES"));
            left.Add(Title("Settings"));
            left.Add(Subtitle("Volume, motion, and the saved investigation on this device."));
            left.Add(SliderRow("Ambient Volume", _settings.ambientVolume, value =>
            {
                _settings.ambientVolume = value;
                _settings.musicVolume = value;
                AudioService.ApplySettings(_settings);
            }));
            left.Add(SliderRow("SFX Volume", _settings.sfxVolume, value =>
            {
                _settings.sfxVolume = value;
                AudioService.ApplySettings(_settings);
            }));

            var mute = new Toggle("Mute All") { value = _settings.isMuted, name = "mute-all" };
            mute.RegisterValueChangedCallback(evt =>
            {
                _settings.isMuted = evt.newValue;
                AudioService.ApplySettings(_settings);
            });
            left.Add(mute);

            var motion = new Toggle("Reduce Motion") { value = _settings.reducedMotion, name = "reduce-motion" };
            motion.RegisterValueChangedCallback(evt =>
            {
                _settings.reducedMotion = evt.newValue;
                _reducedMotion = evt.newValue;
                UiTransitionHelper.Bind(_root, _reducedMotion);
            });
            left.Add(motion);

            var difficulty = new DropdownField("Difficulty", new System.Collections.Generic.List<string> { "Story", "Detective", "Inspector" }, (int)_settings.difficulty);
            difficulty.style.minHeight = 52;
            difficulty.style.marginBottom = 12;
            difficulty.style.color = new Color(0.90f, 0.88f, 0.84f);
            difficulty.style.backgroundColor = new Color(0.11f, 0.16f, 0.22f);
            difficulty.RegisterValueChangedCallback(evt =>
            {
                _settings.difficulty = (DetectiveFiles.Data.DifficultyLevel)difficulty.index;
            });
            left.Add(difficulty);

            var test = CompactButton("Test Sound", () => AudioService.PlayLogged(), true);
            test.name = "test-sound";
            left.Add(test);
            var row = Row();
            row.Add(CompactButton("Save settings", SaveSettings, true));
            if (HasCaseProgress())
                row.Add(CompactButton("Reset Case Progress", RequestResetCase));
            row.Add(CompactButton("Back", () => _navigator.Back()));
            left.Add(row);

            var right = DossierColumn(true);
            right.Add(Crest("OFFLINE AUDIO"));
            right.Add(Subtitle("Rain beds follow the rooms. Clicks stay on the desk. Nothing leaves this device."));
            right.Add(Meta(_settings.isMuted ? "Muted" : "Ambient " + Mathf.RoundToInt(_settings.ambientVolume * 100f) + "%"));
            shell.Add(left);
            shell.Add(right);
            _root.Add(shell);
            ShowStatus("Preferences stay on this device.");
        }

        bool HasCaseProgress()
        {
            RestoreProgressIfNeeded();
            return _progress != null && !string.IsNullOrWhiteSpace(_progress.caseId);
        }

        void RequestResetCase()
        {
            _confirmReset = true;
            Render();
        }

        VisualElement ResetConfirmPanel()
        {
            var panel = new VisualElement { name = "reset-confirm" };
            panel.AddToClassList("lead-modal");
            var title = new Label("Replay this file?");
            title.AddToClassList("crest");
            panel.Add(title);
            var copy = new Label("The desk returns to a clean case. Best score is kept if you have already solved it.");
            copy.AddToClassList("lead-copy");
            panel.Add(copy);
            var row = Row();
            var yes = Button("Confirm Replay", ConfirmResetCase, true);
            yes.name = "confirm-replay";
            row.Add(yes);
            row.Add(Button("Cancel", () =>
            {
                _confirmReset = false;
                Render();
            }));
            panel.Add(row);
            UiTransitionHelper.PlayEnter(panel);
            return panel;
        }

        void ConfirmResetCase()
        {
            RestoreProgressIfNeeded();
            _progress = SaveService.ResetCaseProgress(_progress);
            _confirmReset = false;
            _investigation = null;
            _investigationProgress = null;
            _interrogation = null;
            _interrogationProgress = null;
            _board = null;
            _boardProgress = null;
            _timeline = null;
            _timelineProgress = null;
            _deduction = null;
            _deductionProgress = null;
            if (_library.ActiveCase == null && !string.IsNullOrWhiteSpace(_progress.caseId))
                _library.Activate(_progress.caseId);
            _navigator.ResetTo(AppScreen.MainMenu);
            _navigator.Push(AppScreen.Briefing);
            Persist();
        }

        void ContinueSavedCase()
        {
            var load = _save.TryLoadProgress();
            if (!load.found || load.corrupt || load.progress == null)
            {
                ShowStatus(load.message, true);
                return;
            }

            _progress = load.progress;
            _library.Activate(_progress.caseId);
            _settings.difficulty = load.progress.difficulty;
            var screen = SafeResumeScreen(load.progress.screen);
            _navigator.ResetTo(AppScreen.MainMenu);
            _navigator.Push(screen);
            Persist();
        }

        AppScreen SafeResumeScreen(AppScreen screen)
        {
            if (screen == AppScreen.Title || screen == AppScreen.MainMenu || screen == AppScreen.Settings)
                return AppScreen.Briefing;
            if (screen == AppScreen.Interrogation && string.IsNullOrWhiteSpace(_progress?.currentSuspectId))
                return AppScreen.Suspects;
            if ((screen == AppScreen.Inspect || screen == AppScreen.Forensic)
                && string.IsNullOrWhiteSpace(_progress?.currentHotspotId))
                return AppScreen.Location;
            if (screen == AppScreen.Location && string.IsNullOrWhiteSpace(_progress?.currentSceneId))
            {
                if (_progress != null) _progress.currentSceneId = "study";
            }

            if (screen == AppScreen.Device && string.IsNullOrWhiteSpace(_progress?.currentDeviceId) && _progress != null)
                _progress.currentDeviceId = "phone_marcus";
            return screen;
        }

        void StartCase(string caseId)
        {
            if (!_library.Activate(caseId))
            {
                ShowStatus(_library.LoadError, true);
                return;
            }

            var bestScore = 0;
            string bestRating = null;
            var prior = _save.TryLoadProgress();
            if (prior.found && !prior.corrupt && prior.progress != null && prior.progress.caseId == caseId)
            {
                bestScore = prior.progress.bestScore;
                bestRating = prior.progress.bestRating;
            }

            _progress = new PlayerProgress
            {
                caseId = caseId,
                screen = AppScreen.Briefing,
                difficulty = _settings.difficulty,
                currentSceneId = "study",
                bestScore = bestScore,
                bestRating = bestRating
            };
            _navigator.Push(AppScreen.Briefing);
            Persist();
        }

        void ReturnToMenu()
        {
            Persist();
            _navigator.ResetTo(AppScreen.MainMenu);
        }

        void SaveSettings()
        {
            _save.SaveSettings(_settings);
            AudioService.ApplySettings(_settings);
            ShowStatus("Settings saved.");
        }

        void OpenInvestigationDesk()
        {
            if (_navigator.Current == AppScreen.InvestigationHub) return;
            RestoreProgressIfNeeded();
            if (_progress == null && _library?.ActiveCase != null)
            {
                _progress = new PlayerProgress
                {
                    caseId = _library.ActiveCase.id,
                    screen = AppScreen.InvestigationHub,
                    difficulty = _settings.difficulty,
                    currentSceneId = "study"
                };
            }
            Go(AppScreen.InvestigationHub);
        }

        void Go(AppScreen screen)
        {
            RestoreProgressIfNeeded();
            _navigator.Push(screen);
            Persist();
        }

        public void Persist()
        {
            _save.SaveSettings(_settings);
            if (_progress == null || string.IsNullOrWhiteSpace(_progress.caseId))
                return;
            _progress.screen = _navigator.Current;
            _progress.difficulty = _settings.difficulty;
            _save.SaveProgress(_progress);
        }

        void PulseFade()
        {
            if (_reducedMotion)
            {
                _fade.style.opacity = 0f;
                return;
            }

            _fade.style.opacity = 0.55f;
            _fade.schedule.Execute(() => _fade.style.opacity = 0f).StartingIn(30);
            _fade.style.transitionDuration = new System.Collections.Generic.List<TimeValue> { new TimeValue(280, TimeUnit.Millisecond) };
            _fade.style.transitionProperty = new System.Collections.Generic.List<StylePropertyName> { new StylePropertyName("opacity") };
        }

        static bool UsesDossierLayout(AppScreen screen)
        {
            return screen == AppScreen.Title
                || screen == AppScreen.MainMenu
                || screen == AppScreen.CaseFiles
                || screen == AppScreen.Briefing
                || screen == AppScreen.Settings;
        }

        void AddStudyBackdrop()
        {
            var backdrop = new VisualElement { name = "study-backdrop" };
            backdrop.AddToClassList("study-backdrop");
            backdrop.pickingMode = PickingMode.Ignore;
            LocationArt.Apply(backdrop, "study");
            _root.Add(backdrop);

            var vignette = new VisualElement { name = "vignette" };
            vignette.AddToClassList("vignette");
            vignette.pickingMode = PickingMode.Ignore;
            _root.Add(vignette);
        }

        VisualElement PreviewCard()
        {
            var card = DossierColumn(true);
            card.Add(Crest("ACTIVE CASE"));
            card.Add(LocationArt.Thumbnail("study", "preview-thumb"));
            var title = _library.ActiveCase?.title;
            if (string.IsNullOrWhiteSpace(title))
            {
                var load = _save.TryLoadProgress();
                title = load.progress?.caseId == "blue_diamond" ? "The Missing Blue Diamond" : "No case opened";
            }

            card.Add(Subtitle(title));
            var collected = CollectedCount();
            var total = TotalEvidenceCount();
            card.Add(Meta(collected + " clues collected"));
            card.Add(ProgressBar(total <= 0 ? 0f : collected / (float)total));
            card.Add(Meta(CaseStatusCopy(collected, total)));
            return card;
        }

        int CollectedCount()
        {
            if (_progress?.collectedEvidenceIds != null && _progress.collectedEvidenceIds.Length > 0)
                return _progress.collectedEvidenceIds.Length;
            var load = _save.TryLoadProgress();
            return load.progress?.collectedEvidenceIds?.Length ?? 0;
        }

        int TotalEvidenceCount()
        {
            if (_library.ActiveCase?.evidence != null)
                return _library.ActiveCase.evidence.Length;
            return 0;
        }

        static string CaseStatusCopy(int collected, int total)
        {
            if (collected > 0)
                return "Investigation in progress — ready to resume";
            if (total <= 0)
                return "Open a case file to begin.";
            return collected + " / " + total + " case records";
        }

        static VisualElement DossierShell()
        {
            var shell = new VisualElement();
            shell.AddToClassList("dossier-shell");
            return shell;
        }

        static VisualElement DossierColumn(bool right)
        {
            var column = new VisualElement();
            column.AddToClassList("dossier-column");
            if (right) column.AddToClassList("dossier-column-right");
            return column;
        }

        static Label Crest(string text)
        {
            var label = new Label(text);
            label.AddToClassList("crest");
            return label;
        }

        static Label Objective(string text)
        {
            var label = new Label("•  " + text);
            label.AddToClassList("objective");
            return label;
        }

        static Label Meta(string text)
        {
            var label = new Label(text);
            label.AddToClassList("meta-badge");
            return label;
        }

        static VisualElement ProgressBar(float amount)
        {
            var track = new VisualElement();
            track.AddToClassList("progress-track");
            track.style.backgroundColor = new Color(0.04f, 0.06f, 0.09f);
            var fill = new VisualElement();
            fill.AddToClassList("progress-fill");
            fill.style.backgroundColor = new Color(0.831f, 0.659f, 0.341f);
            fill.style.width = Length.Percent(Mathf.Clamp01(amount) * 100f);
            fill.style.height = 12f;
            track.Add(fill);
            return track;
        }

        static string DifficultyName(DetectiveFiles.Data.DifficultyLevel difficulty)
        {
            if (difficulty == DetectiveFiles.Data.DifficultyLevel.Story) return "Story";
            if (difficulty == DetectiveFiles.Data.DifficultyLevel.Inspector) return "Inspector";
            return "Detective";
        }

        static Button CompactButton(string text, Action action, bool primary = false)
        {
            var button = Button(text, action, primary);
            button.AddToClassList("compact-button");
            return button;
        }

        static Label Kicker(string text)
        {
            var label = new Label(text);
            label.AddToClassList("kicker");
            return label;
        }

        static Label Title(string text)
        {
            var label = new Label(text);
            label.AddToClassList("title");
            return label;
        }

        static Label Subtitle(string text)
        {
            var label = new Label(text);
            label.AddToClassList("subtitle");
            return label;
        }

        static VisualElement Row()
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            return row;
        }

        static Button Button(string text, Action action, bool primary = false)
        {
            var button = new Button(() =>
            {
                AudioService.PlayTap();
                action?.Invoke();
            }) { text = text };
            button.AddToClassList("menu-button");
            if (primary) button.AddToClassList("primary-button");
            return button;
        }

        VisualElement SliderRow(string label, float value, Action<float> onChanged)
        {
            var row = new VisualElement();
            row.AddToClassList("slider-row");
            var caption = new Label(label);
            caption.AddToClassList("slider-label");
            var slider = new Slider(0f, 1f)
            {
                value = Mathf.Clamp01(value),
                name = label.Replace(" ", "-").ToLowerInvariant()
            };
            slider.style.flexGrow = 1;
            slider.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
            row.Add(caption);
            row.Add(slider);
            return row;
        }
    }
}
