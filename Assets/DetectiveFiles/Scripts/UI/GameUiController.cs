using System;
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
        readonly IMonetizationGateway _monetization;
        readonly VisualElement _root;
        readonly Label _status;
        readonly VisualElement _fade;
        readonly GameSettings _settings;
        PlayerProgress _progress;
        bool _reducedMotion;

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

        public bool OpenStudyForTest()
        {
            RestoreProgressIfNeeded();
            EnsureInvestigation();
            if (_progress == null) return false;
            _progress.currentSceneId = "study";
            Go(AppScreen.Location);
            return _navigator.Current == AppScreen.Location;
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
            var safe = Screen.safeArea;
            var width = Mathf.Max(1f, Screen.width);
            var height = Mathf.Max(1f, Screen.height);
            var panelWidth = _root.resolvedStyle.width > 1f ? _root.resolvedStyle.width : 1920f;
            var panelHeight = _root.resolvedStyle.height > 1f ? _root.resolvedStyle.height : 1080f;
            var scaleX = panelWidth / width;
            var scaleY = panelHeight / height;
            _root.style.paddingLeft = Mathf.Max(28f, safe.xMin * scaleX + 16f);
            _root.style.paddingRight = Mathf.Max(28f, (width - safe.xMax) * scaleX + 16f);
            _root.style.paddingTop = Mathf.Max(40f, (height - safe.yMax) * scaleY + 20f);
            _root.style.paddingBottom = Mathf.Max(24f, safe.yMin * scaleY + 12f);
            _root.style.overflow = Overflow.Visible;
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
            }
            catch (System.Exception exception)
            {
                _root.Clear();
                _root.Add(new Label("The investigation desk could not open."));
                ShowStatus(exception.Message, true);
                _root.Add(_status);
            }
        }

        void RenderScreen()
        {
            _root.Clear();
            _root.AddToClassList("screen-root");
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
            _root.Add(_status);
            _root.Add(_fade);
            PulseFade();
        }

        void BuildTitle()
        {
            _root.Add(Kicker("CASE ARCHIVE"));
            _root.Add(Title("Detective Files"));
            _root.Add(Subtitle("Hidden Truth"));
            _root.Add(Subtitle("A sealed investigation desk. Open a case, search the rooms, and check the devices."));
            _root.Add(Button("Open the desk", () => Go(AppScreen.MainMenu), true));
        }

        void BuildMenu()
        {
            _root.Add(Kicker("INVESTIGATION DESK"));
            _root.Add(Title("Detective Files: Hidden Truth"));
            var load = _save.TryLoadProgress();
            var canContinue = load.found && !load.corrupt && !string.IsNullOrWhiteSpace(load.progress?.caseId);
            var row = Row();
            var continueButton = Button("Continue", ContinueSavedCase, true);
            continueButton.SetEnabled(canContinue);
            row.Add(continueButton);
            row.Add(Button("Case files", () => Go(AppScreen.CaseFiles)));
            row.Add(Button("Settings", () => Go(AppScreen.Settings)));
            _root.Add(row);
            if (load.corrupt)
                ShowStatus(load.message, true);
            else if (canContinue)
                ShowStatus("A saved investigation is ready to resume.");
            else
                ShowStatus("No investigation is in progress.");
        }

        void BuildCaseFiles()
        {
            _root.Add(Kicker("CASE FILES"));
            _root.Add(Title("Available investigations"));
            _root.Add(Subtitle(_catalog.LoadMessage));
            _root.Add(Subtitle("Search the rooms, inspect objects, and extract phone and computer records. Interviews and the final accusation come later."));

            if (_catalog.Cases != null)
            {
                foreach (var summary in _catalog.Cases)
                {
                    if (summary == null) continue;
                    var captured = summary;
                    _root.Add(Button(captured.title, () => StartCase(captured.id), true));
                }
            }

            _root.Add(Button("Back", () => _navigator.Back()));
            ShowStatus(_monetization.AdsRemoved
                ? "This build runs offline. No store services are connected."
                : "Optional services are unavailable offline.");
        }

        void BuildBriefing()
        {
            _root.Add(Kicker("BRIEFING"));
            _root.Add(Title(_library.ActiveCase?.title ?? "No case selected"));
            _root.Add(Subtitle(_library.ActiveCase?.briefing ?? "The case file could not be loaded."));
            var openDesk = Button("Open investigation desk", OpenInvestigationDesk, true);
            openDesk.style.width = Length.Percent(100);
            openDesk.RegisterCallback<PointerUpEvent>(_ => OpenInvestigationDesk());
            _root.Add(openDesk);
            _root.Add(Button("Back", () => _navigator.Back()));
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

        void EnsureInvestigation()
        {
            if (_progress == null) return;
            if (_investigation != null && _investigationProgress == _progress) return;
            _investigation = new InvestigationUi(_library, _progress, message => ShowStatus(message), Render, Persist);
            _investigationProgress = _progress;
        }

        void BuildSettings()
        {
            _root.Add(Kicker("SETTINGS"));
            _root.Add(Title("Desk preferences"));
            _root.Add(SliderRow("Music", _settings.musicVolume, value => _settings.musicVolume = value));
            _root.Add(SliderRow("Effects", _settings.sfxVolume, value => _settings.sfxVolume = value));
            _root.Add(SliderRow("Text size", (_settings.textScale - 0.85f) / 0.5f, value => _settings.textScale = 0.85f + value * 0.5f));

            var motion = new Toggle("Reduced motion") { value = _settings.reducedMotion };
            motion.RegisterValueChangedCallback(evt =>
            {
                _settings.reducedMotion = evt.newValue;
                _reducedMotion = evt.newValue;
            });
            _root.Add(motion);

            var difficulty = new DropdownField("Difficulty", new System.Collections.Generic.List<string> { "Story", "Detective", "Inspector" }, (int)_settings.difficulty);
            difficulty.style.minHeight = 52;
            difficulty.style.marginBottom = 12;
            difficulty.style.color = new Color(0.90f, 0.88f, 0.84f);
            difficulty.style.backgroundColor = new Color(0.11f, 0.16f, 0.22f);
            difficulty.RegisterValueChangedCallback(evt =>
            {
                _settings.difficulty = (DetectiveFiles.Data.DifficultyLevel)difficulty.index;
            });
            _root.Add(difficulty);

            var row = Row();
            row.Add(Button("Save settings", SaveSettings, true));
            row.Add(Button("Back", () => _navigator.Back()));
            _root.Add(row);
            ShowStatus("Preferences stay on this device.");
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
            var screen = load.progress.screen;
            if (screen == AppScreen.Title || screen == AppScreen.MainMenu || screen == AppScreen.Settings)
                screen = AppScreen.Briefing;
            _navigator.ResetTo(AppScreen.MainMenu);
            _navigator.Push(screen);
            Persist();
        }

        void StartCase(string caseId)
        {
            if (!_library.Activate(caseId))
            {
                ShowStatus(_library.LoadError, true);
                return;
            }

            _progress = new PlayerProgress
            {
                caseId = caseId,
                screen = AppScreen.Briefing,
                difficulty = _settings.difficulty,
                currentSceneId = "study"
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
            var button = new Button(action) { text = text };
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
            var slider = new Slider(0f, 1f) { value = Mathf.Clamp01(value) };
            slider.style.flexGrow = 1;
            slider.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
            row.Add(caption);
            row.Add(slider);
            return row;
        }
    }
}
