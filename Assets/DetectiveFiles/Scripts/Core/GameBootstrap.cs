using System.IO;
using DetectiveFiles.Audio;
using DetectiveFiles.Cases;
using DetectiveFiles.Monetization;
using DetectiveFiles.Navigation;
using DetectiveFiles.Save;
using DetectiveFiles.UI;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;

namespace DetectiveFiles.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] StyleSheet theme;
        [SerializeField] PanelSettings panelSettings;

        public bool IsInterfaceReady { get; private set; }
        public string CurrentHeading { get; private set; }
        public string CurrentScreenForTest => _ui?.CurrentScreenName;
        public VisualElement InterfaceRoot { get; private set; }

        public bool OpenCaseForTest(string caseId) => _ui != null && _ui.StartCaseForTest(caseId);
        public bool OpenInvestigationDeskForTest() => _ui != null && _ui.OpenInvestigationDeskForTest();
        public bool OpenSettingsForTest() => _ui != null && _ui.OpenSettingsForTest();
        public bool SaveSettingsForTest() => _ui != null && _ui.SaveSettingsForTest();
        public bool OpenStudyForTest() => _ui != null && _ui.OpenStudyForTest();
        public bool OpenLocationForTest(string sceneId) => _ui != null && _ui.OpenLocationForTest(sceneId);
        public GameSettings SettingsForTest => _ui?.SettingsForTest;
        public bool ZoomInForTest() => _ui != null && _ui.ZoomInForTest();
        public float LocationZoomForTest => _ui == null ? 0f : _ui.LocationZoomForTest;
        public bool HiddenCarpetVisibleForTest => _ui != null && _ui.HiddenCarpetVisibleForTest;
        public bool LocationArtLoadedForTest => _ui != null && _ui.LocationArtLoadedForTest;
        public bool OpenDevicesForTest() => _ui != null && _ui.OpenDevicesForTest();
        public bool SelectRecordForTest(string recordId) => _ui != null && _ui.SelectRecordForTest(recordId);
        public bool OpenHotspotForTest(string hotspotId) => _ui != null && _ui.OpenHotspotForTest(hotspotId);
        public bool ToggleForensicToolForTest() => _ui != null && _ui.ToggleForensicToolForTest();
        public bool CollectInspectedEvidenceForTest() => _ui != null && _ui.CollectInspectedEvidenceForTest();
        public bool HasCollectedEvidenceForTest(string evidenceId) => _ui != null && _ui.HasCollectedEvidenceForTest(evidenceId);
        public bool ForensicNoteVisibleForTest => _ui != null && _ui.ForensicNoteVisibleForTest;

        public bool OpenVaultForTest() => _ui != null && _ui.OpenVaultForTest();
        public bool SubmitPinForTest(string pin) => _ui != null && _ui.SubmitPinForTest(pin);
        public string DevicePinMessageForTest => _ui == null ? string.Empty : _ui.DevicePinMessageForTest;
        public bool IsRecordUnlockedForTest(string recordId) => _ui != null && _ui.IsRecordUnlockedForTest(recordId);
        public bool ExtractSelectedRecordForTest() => _ui != null && _ui.ExtractSelectedRecordForTest();
        public int CountCollectedForTest(string evidenceId) => _ui == null ? 0 : _ui.CountCollectedForTest(evidenceId);
        public bool OpenSuspectsForTest() => _ui != null && _ui.OpenSuspectsForTest();
        public bool OpenSuspectForTest(string suspectId) => _ui != null && _ui.OpenSuspectForTest(suspectId);
        public bool CollectEvidenceForTest(string evidenceId) => _ui != null && _ui.CollectEvidenceForTest(evidenceId);
        public bool ChooseDialogueForTest(string choiceId) => _ui != null && _ui.ChooseDialogueForTest(choiceId);
        public bool PresentEvidenceForTest(string evidenceId) => _ui != null && _ui.PresentEvidenceForTest(evidenceId);
        public bool PortraitLoadedForTest => _ui != null && _ui.PortraitLoadedForTest;
        public string CurrentDialogueNodeForTest => _ui == null ? null : _ui.CurrentDialogueNodeForTest;
        public int WrongConfrontationCountForTest => _ui == null ? 0 : _ui.WrongConfrontationCountForTest;
        public bool OpenBoardForTest() => _ui != null && _ui.OpenBoardForTest();
        public bool TryBoardConnectForTest(string nodeAId, string nodeBId) => _ui != null && _ui.TryBoardConnectForTest(nodeAId, nodeBId);
        public int VisibleBoardCardCountForTest => _ui == null ? 0 : _ui.VisibleBoardCardCountForTest;
        public int VerifiedBoardCountForTest => _ui == null ? 0 : _ui.VerifiedBoardCountForTest;
        public int WrongBoardLinkCountForTest => _ui == null ? 0 : _ui.WrongBoardLinkCountForTest;
        public bool HasVerifiedBoardLineForTest(string connectionId) => _ui != null && _ui.HasVerifiedBoardLineForTest(connectionId);
        public bool UnlockPhase6ForTest() => _ui != null && _ui.UnlockPhase6ForTest();
        public bool OpenTimelineForTest() => _ui != null && _ui.OpenTimelineForTest();
        public bool MoveTimelineEventForTest(string eventId, int delta) => _ui != null && _ui.MoveTimelineEventForTest(eventId, delta);
        public bool VerifyTimelineForTest() => _ui != null && _ui.VerifyTimelineForTest();
        public int UnlockedTimelineCountForTest => _ui == null ? 0 : _ui.UnlockedTimelineCountForTest;
        public bool IsTimelineVerifiedForTest => _ui != null && _ui.IsTimelineVerifiedForTest;
        public int WrongTimelineAttemptCountForTest => _ui == null ? 0 : _ui.WrongTimelineAttemptCountForTest;
        public bool OpenDeductionForTest() => _ui != null && _ui.OpenDeductionForTest();
        public bool SelectCulpritForTest(string suspectId) => _ui != null && _ui.SelectCulpritForTest(suspectId);
        public bool SelectMotiveForTest(string motiveId) => _ui != null && _ui.SelectMotiveForTest(motiveId);
        public bool ToggleSupportingEvidenceForTest(string evidenceId) => _ui != null && _ui.ToggleSupportingEvidenceForTest(evidenceId);
        public bool SubmitDeductionForTest() => _ui != null && _ui.SubmitDeductionForTest();
        public bool ShowingDeductionResultsForTest => _ui != null && _ui.ShowingDeductionResultsForTest;
        public int BestScoreForTest => _ui == null ? 0 : _ui.BestScoreForTest;
        public bool IsCaseSolvedForTest => _ui != null && _ui.IsCaseSolvedForTest;
        public int HintsUsedForTest => _ui == null ? 0 : _ui.HintsUsedForTest;
        public bool ResetCaseForTest() => _ui != null && _ui.ResetCaseForTest();
        public bool ContinueSavedCaseForTest() => _ui != null && _ui.ContinueSavedCaseForTest();

        public bool SavedProgressHasBoardConnectionForTest(string connectionId)
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && DetectiveFiles.Investigation.InvestigationRules.Contains(load.progress.verifiedBoardConnectionIds, connectionId);
        }

        public bool SavedProgressHasWrongBoardCountForTest(int count)
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && load.progress.wrongBoardLinkCount == count;
        }

        public bool SavedProgressIsCaseSolvedForTest()
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && load.progress.isCaseSolved;
        }

        public int SavedBestScoreForTest()
        {
            if (_save == null) return 0;
            var load = _save.TryLoadProgress();
            return load.progress == null ? 0 : load.progress.bestScore;
        }

        public bool SavedTimelineVerifiedForTest()
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && load.progress.isTimelineVerified;
        }

        public bool SavedProgressHasContradictionForTest(string contradictionId)
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && DetectiveFiles.Investigation.InvestigationRules.Contains(load.progress.discoveredContradictionIds, contradictionId);
        }

        public bool SavedProgressHasWrongCountForTest(int count)
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && load.progress.wrongConfrontationCount == count;
        }

        public bool SavedProgressHasEvidenceForTest(string evidenceId)
        {
            if (_save == null) return false;
            var load = _save.TryLoadProgress();
            return load.progress != null && DetectiveFiles.Investigation.InvestigationRules.Contains(load.progress.collectedEvidenceIds, evidenceId);
        }

        public void AssignPresentation(StyleSheet styleSheet, PanelSettings settings)
        {
            theme = styleSheet;
            panelSettings = settings;
        }

        AppNavigator _navigator;
        SaveService _save;
        CaseCatalog _catalog;
        CaseLibrary _library;
        GameUiController _ui;
        PanelRenderer _panelRenderer;
        int _uiVersion = -1;
        bool _casesReady;

        void Awake()
        {
            Application.targetFrameRate = 60;
            EnhancedTouchSupport.Enable();
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            var saveRoot = Path.Combine(Application.persistentDataPath, "saves");
            _save = new SaveService(new FileSaveStore(saveRoot));
            _navigator = new AppNavigator(AppScreen.Title);

            _catalog = new CaseCatalog();
            _library = new CaseLibrary();
            StartCoroutine(LoadCases());

            EnsurePanel();
            _panelRenderer = gameObject.GetComponent<PanelRenderer>();
            if (_panelRenderer == null)
                _panelRenderer = gameObject.AddComponent<PanelRenderer>();
            _panelRenderer.panelSettings = panelSettings;
            _panelRenderer.RegisterUIReloadCallback(OnUiReload);

            var settings = _save.LoadSettings();
            AudioService.Ensure();
            AudioService.ApplySettings(settings);
            _ui = new GameUiController(
                new VisualElement(),
                _navigator,
                _save,
                _catalog,
                _library,
                new OfflineMonetizationGateway(),
                settings);
        }

        System.Collections.IEnumerator LoadCases()
        {
            string catalogJson = null;
            yield return StreamingAssetsText.Read("Cases/catalog.json", text => catalogJson = text);
            _catalog.LoadFromJson(catalogJson);
            if (_catalog.Cases != null)
            {
                foreach (var summary in _catalog.Cases)
                {
                    if (summary == null || string.IsNullOrWhiteSpace(summary.folder)) continue;
                    string caseJson = null;
                    yield return StreamingAssetsText.Read("Cases/" + summary.folder + "/case.json", text => caseJson = text);
                    _library.Store(summary.id, caseJson);
                }
            }

            _casesReady = true;
            if (_ui != null && _panelRenderer != null)
                _ui.ShowStatus(_catalog.LoadMessage);
        }

        void OnDestroy()
        {
            if (_panelRenderer != null)
                _panelRenderer.UnregisterUIReloadCallback(OnUiReload);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                _ui?.Persist();
        }

        void OnApplicationQuit()
        {
            _ui?.Persist();
        }

        void Update()
        {
            if (_ui == null) return;
            var safe = Screen.safeArea;
            if (Screen.width == _lastWidth && Screen.height == _lastHeight && safe == _lastSafe)
                return;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafe = safe;
            _ui.ApplySafeArea();
        }

        int _lastWidth;
        int _lastHeight;
        Rect _lastSafe;

        void OnUiReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (version == _uiVersion) return;
            _uiVersion = version;
            root.Clear();
            if (theme != null)
                root.styleSheets.Add(theme);
            root.style.flexGrow = 1;
            var host = new VisualElement { name = "game-root" };
            host.style.flexGrow = 1;
            root.Add(host);
            InterfaceRoot = host;

            _ui = new GameUiController(
                host,
                _navigator,
                _save,
                _catalog,
                _library,
                new OfflineMonetizationGateway(),
                _save.LoadSettings());
            if (!_casesReady)
                _ui.ShowStatus("Loading case files.");
            _ui.Attach();
            IsInterfaceReady = true;
            CurrentHeading = _ui.CurrentHeading;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastSafe = Screen.safeArea;
        }

        void EnsurePanel()
        {
            if (panelSettings != null) return;
            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1920, 1080);
            panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match = 0.5f;
        }
    }
}
