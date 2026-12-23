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
            IMonetizationGateway monetization,
            GameSettings settings)
        {
            _root = root;
            _navigator = navigator;
            _save = save;
            _catalog = catalog;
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

        public void Attach()
        {
            ApplySafeArea();
            Render();
            _root.Add(_fade);
        }

        public void ApplySafeArea()
        {
            var safe = Screen.safeArea;
            var width = Mathf.Max(1f, Screen.width);
            var height = Mathf.Max(1f, Screen.height);
            _root.style.paddingLeft = safe.xMin / width * 100f;
            _root.style.paddingRight = (width - safe.xMax) / width * 100f;
            _root.style.paddingTop = (height - safe.yMax) / height * 100f;
            _root.style.paddingBottom = safe.yMin / height * 100f;
        }

        public void ShowStatus(string message, bool warning = false)
        {
            _status.text = message ?? string.Empty;
            _status.EnableInClassList("warning", warning);
        }

        void Render()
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
            _root.Add(Subtitle("A sealed investigation desk. The first case file is still being prepared."));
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
            _root.Add(Subtitle("The Missing Blue Diamond is planned as the first full case. It is not installed in this build."));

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
            _root.Add(Title(string.IsNullOrWhiteSpace(_progress?.caseId) ? "No case selected" : _progress.caseId));
            _root.Add(Subtitle("The briefing shell is ready. Case text will load from the case file when that investigation is installed."));
            var row = Row();
            row.Add(Button("Open investigation desk", () => Go(AppScreen.InvestigationHub), true));
            row.Add(Button("Back", () => _navigator.Back()));
            _root.Add(row);
            ShowStatus("Progress is saved when you change screens.");
        }

        void BuildHub()
        {
            _root.Add(Kicker("INVESTIGATION"));
            _root.Add(Title("Desk overview"));
            _root.Add(Subtitle("Later phases unlock locations, devices, interrogations, the evidence board, and the timeline."));
            foreach (var label in new[]
                     {
                         "Locations — locked until crime-scene investigation is installed",
                         "Devices — locked until digital investigation is installed",
                         "Suspects — locked until interrogation is installed",
                         "Evidence board — locked until board review is installed",
                         "Timeline — locked until reconstruction is installed"
                     })
            {
                var locked = new Label(label);
                locked.AddToClassList("locked");
                _root.Add(locked);
            }

            var row = Row();
            row.Add(Button("Save and return to menu", ReturnToMenu, true));
            row.Add(Button("Back", () => _navigator.Back()));
            _root.Add(row);
            ShowStatus("Investigation tools are not part of this phase.");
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
            _progress = new PlayerProgress
            {
                caseId = caseId,
                screen = AppScreen.Briefing,
                difficulty = _settings.difficulty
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

        void Go(AppScreen screen)
        {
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
