using System.IO;
using DetectiveFiles.Cases;
using DetectiveFiles.Monetization;
using DetectiveFiles.Navigation;
using DetectiveFiles.Save;
using DetectiveFiles.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.Core
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] StyleSheet theme;
        [SerializeField] PanelSettings panelSettings;

        public bool IsInterfaceReady { get; private set; }
        public string CurrentHeading { get; private set; }

        public void AssignPresentation(StyleSheet styleSheet, PanelSettings settings)
        {
            theme = styleSheet;
            panelSettings = settings;
        }

        AppNavigator _navigator;
        SaveService _save;
        GameUiController _ui;
        PanelRenderer _panelRenderer;
        int _uiVersion = -1;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            var saveRoot = Path.Combine(Application.persistentDataPath, "saves");
            _save = new SaveService(new FileSaveStore(saveRoot));
            _navigator = new AppNavigator(AppScreen.Title);

            var catalog = new CaseCatalog();
            catalog.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "Cases"));

            EnsurePanel();
            _panelRenderer = gameObject.GetComponent<PanelRenderer>();
            if (_panelRenderer == null)
                _panelRenderer = gameObject.AddComponent<PanelRenderer>();
            _panelRenderer.panelSettings = panelSettings;
            _panelRenderer.RegisterUIReloadCallback(OnUiReload);

            var settings = _save.LoadSettings();
            _ui = new GameUiController(
                new VisualElement(),
                _navigator,
                _save,
                catalog,
                new OfflineMonetizationGateway(),
                settings);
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
            if (_ui != null && (Screen.width != _lastWidth || Screen.height != _lastHeight))
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                _ui.ApplySafeArea();
            }
        }

        int _lastWidth;
        int _lastHeight;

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

            var catalog = new CaseCatalog();
            catalog.LoadFromDirectory(Path.Combine(Application.streamingAssetsPath, "Cases"));
            _ui = new GameUiController(
                host,
                _navigator,
                _save,
                catalog,
                new OfflineMonetizationGateway(),
                _save.LoadSettings());
            _ui.Attach();
            IsInterfaceReady = true;
            CurrentHeading = _ui.CurrentHeading;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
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
