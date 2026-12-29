using System;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public sealed class InterrogationUi
    {
        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _status;
        readonly Action _refresh;
        readonly Action _persist;

        bool _profileOpen;
        bool _evidenceOpen;
        string _bannerTitle;
        string _bannerExplanation;
        string _dismissal;
        Texture2D _portrait;

        public InterrogationUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
        }

        public bool PortraitLoaded => _portrait != null;
        public string CurrentNodeId => _progress?.currentDialogueNodeId;

        public void BuildRoster(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            var hud = ScreenHud();
            hud.Add(HudPill("Back to Desk", () => go(AppScreen.InvestigationHub)));
            hud.Add(Heading("SUSPECTS", _library.ActiveCase?.title ?? "Interviews"));
            root.Add(hud);

            var grid = new VisualElement { name = "suspect-grid" };
            grid.AddToClassList("suspect-grid");
            if (_library.ActiveCase?.suspects != null)
            {
                foreach (var suspect in _library.ActiveCase.suspects)
                {
                    if (suspect == null) continue;
                    grid.Add(SuspectCard(suspect, go));
                }
            }

            root.Add(grid);
            _status("Choose a suspect to begin the interview.");
        }

        public void BuildInterview(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            var suspect = FindSuspect(_progress.currentSuspectId);
            if (suspect == null)
            {
                root.Add(Heading("INTERVIEW", "No suspect selected"));
                root.Add(ActionButton("Back to Suspects", () => go(AppScreen.Suspects)));
                return;
            }

            EnsureNode(suspect);
            var node = FindNode(suspect, _progress.currentDialogueNodeId);
            var expression = ExpressionName(node);

            var hud = ScreenHud();
            hud.Add(HudPill("Back to Desk", () =>
            {
                ClearInterviewChrome();
                go(AppScreen.InvestigationHub);
            }));
            hud.Add(HudPill("Back to Suspects", () =>
            {
                ClearInterviewChrome();
                go(AppScreen.Suspects);
            }));
            root.Add(hud);

            var layout = new VisualElement { name = "interrogation-layout" };
            layout.AddToClassList("interrogation-layout");
            layout.Add(LeftColumn(suspect, expression));
            layout.Add(RightColumn(suspect, node, go));
            root.Add(layout);
            _status("Question the suspect or present evidence to challenge a claim.");
        }

        public bool OpenSuspect(string suspectId)
        {
            var suspect = FindSuspect(suspectId);
            if (suspect == null) return false;
            _progress.currentSuspectId = suspect.id;
            _progress.currentDialogueNodeId = suspect.startingNodeId;
            _progress.interrogatedSuspectIds = InvestigationRules.AddUnique(_progress.interrogatedSuspectIds, suspect.id);
            Visit(suspect.startingNodeId);
            ClearInterviewChrome();
            _persist();
            return true;
        }

        public bool Choose(string choiceId)
        {
            var suspect = FindSuspect(_progress.currentSuspectId);
            var node = FindNode(suspect, _progress.currentDialogueNodeId);
            if (node?.choices == null) return false;
            foreach (var state in InterrogationService.GetChoiceStates(_library.ActiveCase, _progress, node))
            {
                if (state.Choice == null || state.Choice.id != choiceId || !state.IsUnlocked) continue;
                _progress.currentDialogueNodeId = state.Choice.nextNodeId;
                Visit(state.Choice.nextNodeId);
                _bannerTitle = null;
                _bannerExplanation = null;
                _dismissal = null;
                _evidenceOpen = false;
                _persist();
                _refresh();
                return true;
            }

            return false;
        }

        public bool PresentEvidence(string evidenceId)
        {
            var result = InterrogationService.TryPresentEvidence(
                _library.ActiveCase,
                _progress,
                _progress.currentSuspectId,
                _progress.currentDialogueNodeId,
                evidenceId);
            _evidenceOpen = false;
            if (result.Success)
            {
                _dismissal = null;
                _bannerTitle = result.Contradiction?.title ?? "Contradiction";
                _bannerExplanation = result.Response;
                if (!string.IsNullOrWhiteSpace(result.RewardNextNodeId))
                    _progress.currentDialogueNodeId = result.RewardNextNodeId;
                _status("Contradiction exposed.");
            }
            else
            {
                _bannerTitle = null;
                _bannerExplanation = null;
                _dismissal = result.Response;
                _status(result.Response);
            }

            _persist();
            _refresh();
            return result.Success;
        }

        VisualElement SuspectCard(SuspectData suspect, Action<AppScreen> go)
        {
            var captured = suspect;
            var card = new Button(() =>
            {
                if (!OpenSuspect(captured.id)) return;
                go(AppScreen.Interrogation);
            });
            card.AddToClassList("suspect-card");
            card.name = "suspect-" + captured.id;
            card.text = string.Empty;

            var portrait = PortraitElement(captured, "suspect-card-portrait");
            card.Add(portrait);

            var details = new VisualElement();
            details.AddToClassList("suspect-card-details");
            details.pickingMode = PickingMode.Ignore;
            var name = new Label(DisplayName(captured));
            name.AddToClassList("suspect-card-name");
            name.pickingMode = PickingMode.Ignore;
            details.Add(name);

            var role = new Label(captured.role ?? string.Empty);
            role.AddToClassList("suspect-card-role");
            role.pickingMode = PickingMode.Ignore;
            details.Add(role);

            var alibi = new Label(Snippet(captured.alibi));
            alibi.AddToClassList("suspect-card-alibi");
            alibi.pickingMode = PickingMode.Ignore;
            details.Add(alibi);

            var status = new Label(StatusLabel(captured));
            status.AddToClassList("suspect-status");
            status.pickingMode = PickingMode.Ignore;
            details.Add(status);

            var count = ExposedCount(captured);
            var exposed = new Label(count + (count == 1 ? " contradiction exposed" : " contradictions exposed"));
            exposed.AddToClassList("suspect-count");
            exposed.pickingMode = PickingMode.Ignore;
            details.Add(exposed);
            card.Add(details);
            return card;
        }

        VisualElement LeftColumn(SuspectData suspect, string expression)
        {
            var left = new VisualElement { name = "interrogation-left" };
            left.AddToClassList("interrogation-left");

            var frame = new VisualElement { name = "suspect-portrait-frame" };
            frame.AddToClassList("suspect-portrait-frame");
            frame.AddToClassList("expression-" + expression.ToLowerInvariant());
            frame.Add(PortraitElement(suspect, "suspect-portrait"));
            left.Add(frame);

            var badge = new Label(expression) { name = "expression-badge" };
            badge.AddToClassList("expression-badge");
            left.Add(badge);

            var drawerToggle = ActionButton(_profileOpen ? "Hide Profile & Alibi" : "Profile & Alibi", () =>
            {
                _profileOpen = !_profileOpen;
                _refresh();
            });
            left.Add(drawerToggle);

            if (_profileOpen)
            {
                var drawer = new VisualElement { name = "profile-drawer" };
                drawer.AddToClassList("profile-drawer");
                drawer.Add(Body(DisplayName(suspect) + ", " + (suspect.role ?? "")));
                drawer.Add(Body(string.IsNullOrWhiteSpace(suspect.summary) ? suspect.history : suspect.summary));
                drawer.Add(Body("Alibi: " + (suspect.alibi ?? "")));
                drawer.Add(Body("Motive: " + (string.IsNullOrWhiteSpace(suspect.motiveHint) ? suspect.motive : suspect.motiveHint)));
                left.Add(drawer);
            }

            return left;
        }

        VisualElement RightColumn(SuspectData suspect, DialogueNode node, Action<AppScreen> go)
        {
            var right = new VisualElement { name = "interrogation-right" };
            right.AddToClassList("interrogation-right");

            if (!string.IsNullOrWhiteSpace(_bannerTitle))
            {
                var banner = new VisualElement { name = "contradiction-banner" };
                banner.AddToClassList("contradiction-banner");
                var heading = new Label("CONTRADICTION EXPOSED");
                heading.AddToClassList("contradiction-banner-title");
                banner.Add(heading);
                banner.Add(Body(_bannerTitle));
                banner.Add(Body(_bannerExplanation));
                right.Add(banner);
            }

            var card = new VisualElement { name = "statement-card" };
            card.AddToClassList("statement-card");
            if (node != null && node.isConfrontable)
                card.AddToClassList("statement-confrontable");
            var speaker = new Label(node?.speakerName ?? DisplayName(suspect));
            speaker.AddToClassList("statement-speaker");
            card.Add(speaker);
            card.Add(Body(StatementText(node)));
            if (node != null && node.isConfrontable)
            {
                var mark = new Label("Key claim");
                mark.AddToClassList("key-claim");
                card.Add(mark);
            }
            right.Add(card);

            if (!string.IsNullOrWhiteSpace(_dismissal))
            {
                var dismissal = new Label(_dismissal) { name = "dismissal" };
                dismissal.AddToClassList("dismissal");
                right.Add(dismissal);
            }

            if (node?.choices != null)
            {
                foreach (var state in InterrogationService.GetChoiceStates(_library.ActiveCase, _progress, node))
                {
                    if (state.Choice == null) continue;
                    right.Add(ChoiceButton(state));
                }
            }

            var present = ActionButton("Present Evidence", () =>
            {
                _evidenceOpen = !_evidenceOpen;
                _refresh();
            }, true);
            present.name = "present-evidence";
            right.Add(present);

            if (_evidenceOpen)
                right.Add(EvidenceDrawer());

            return right;
        }

        VisualElement ChoiceButton(DialogueChoiceState state)
        {
            var choice = state.Choice;
            var button = new Button(() => Choose(choice.id)) { text = string.Empty };
            button.AddToClassList("menu-button");
            button.name = "choice-" + choice.id;
            button.AddToClassList("dialogue-choice");
            var row = new VisualElement();
            row.AddToClassList("choice-row");
            row.pickingMode = PickingMode.Ignore;
            var label = new Label(choice.label);
            label.AddToClassList("choice-label");
            label.pickingMode = PickingMode.Ignore;
            row.Add(label);
            if (!string.IsNullOrWhiteSpace(choice.requiredEvidenceId) && state.IsUnlocked)
            {
                button.AddToClassList("dialogue-choice-clue");
                var badge = new Label("Clue");
                badge.AddToClassList("record-pill");
                badge.pickingMode = PickingMode.Ignore;
                row.Add(badge);
            }

            if (!state.IsUnlocked)
            {
                button.SetEnabled(false);
                button.AddToClassList("dialogue-choice-locked");
                var locked = new Label("Requires clue");
                locked.AddToClassList("requires-clue");
                locked.AddToClassList("record-pill");
                locked.pickingMode = PickingMode.Ignore;
                row.Add(locked);
            }

            button.Add(row);
            if (!state.IsUnlocked)
            {
                var guide = new Label(CaseHintService.LockedChoiceGuidance(_library.ActiveCase, choice.requiredEvidenceId));
                guide.AddToClassList("lead-copy");
                guide.pickingMode = PickingMode.Ignore;
                button.Add(guide);
            }

            return button;
        }

        VisualElement EvidenceDrawer()
        {
            var drawer = new VisualElement { name = "evidence-picker" };
            drawer.AddToClassList("evidence-picker");
            drawer.Add(Body("Collected evidence"));
            var any = false;
            foreach (var evidence in _library.ActiveCase?.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null) continue;
                if (evidence.kind != EvidenceKind.Physical && evidence.kind != EvidenceKind.Digital) continue;
                if (!InvestigationRules.Contains(_progress.collectedEvidenceIds, evidence.id)) continue;
                any = true;
                var captured = evidence;
                var button = ActionButton(captured.title, () => PresentEvidence(captured.id));
                button.name = "evidence-" + captured.id;
                drawer.Add(button);
            }

            if (!any)
                drawer.Add(Body("The evidence drawer is empty. Collect a room mark or extract a device record first."));
            return drawer;
        }

        VisualElement PortraitElement(SuspectData suspect, string className)
        {
            var portrait = new VisualElement { name = className };
            portrait.AddToClassList(className);
            portrait.pickingMode = PickingMode.Ignore;
            var texture = LoadPortrait(suspect);
            if (className == "suspect-portrait")
                _portrait = texture;
            if (texture != null)
                ApplyPortraitCover(portrait, texture);
            else
            {
                portrait.style.backgroundColor = new Color(0.09f, 0.11f, 0.14f);
            }

            return portrait;
        }

        static Texture2D LoadPortrait(SuspectData suspect)
        {
            if (suspect == null) return null;
            if (!string.IsNullOrWhiteSpace(suspect.portraitResourcePath))
            {
                var loaded = Resources.Load<Texture2D>(suspect.portraitResourcePath);
                if (loaded != null) return loaded;
            }

            if (!string.IsNullOrWhiteSpace(suspect.portraitKey))
                return Resources.Load<Texture2D>("Portraits/" + suspect.portraitKey);
            return null;
        }

        void EnsureNode(SuspectData suspect)
        {
            if (FindNode(suspect, _progress.currentDialogueNodeId) != null) return;
            _progress.currentDialogueNodeId = suspect.startingNodeId;
            Visit(suspect.startingNodeId);
        }

        void Visit(string nodeId)
        {
            _progress.visitedDialogueNodeIds = InvestigationRules.AddUnique(_progress.visitedDialogueNodeIds, nodeId);
        }

        void ClearInterviewChrome()
        {
            _profileOpen = false;
            _evidenceOpen = false;
            _bannerTitle = null;
            _bannerExplanation = null;
            _dismissal = null;
        }

        string StatusLabel(SuspectData suspect)
        {
            if (ExposedCount(suspect) > 0) return "Contradiction Found";
            if (InvestigationRules.Contains(_progress.interrogatedSuspectIds, suspect.id) || HasVisited(suspect))
                return "In Progress";
            return "Unquestioned";
        }

        bool HasVisited(SuspectData suspect)
        {
            if (suspect?.dialogueNodes == null) return false;
            foreach (var node in suspect.dialogueNodes)
            {
                if (node != null && InvestigationRules.Contains(_progress.visitedDialogueNodeIds, node.id))
                    return true;
            }

            return false;
        }

        int ExposedCount(SuspectData suspect)
        {
            var count = 0;
            foreach (var contradiction in _library.ActiveCase?.contradictions ?? Array.Empty<ContradictionData>())
            {
                if (contradiction == null || contradiction.suspectId != suspect.id) continue;
                if (InvestigationRules.Contains(_progress.discoveredContradictionIds, contradiction.id))
                    count++;
            }

            return count;
        }

        SuspectData FindSuspect(string suspectId)
        {
            if (string.IsNullOrWhiteSpace(suspectId) || _library.ActiveCase?.suspects == null) return null;
            foreach (var suspect in _library.ActiveCase.suspects)
            {
                if (suspect != null && suspect.id == suspectId) return suspect;
            }

            return null;
        }

        static DialogueNode FindNode(SuspectData suspect, string nodeId)
        {
            if (suspect?.dialogueNodes == null || string.IsNullOrWhiteSpace(nodeId)) return null;
            foreach (var node in suspect.dialogueNodes)
            {
                if (node != null && node.id == nodeId) return node;
            }

            return null;
        }

        static string ExpressionName(DialogueNode node)
        {
            if (node == null) return "Neutral";
            if (!string.IsNullOrWhiteSpace(node.expression)) return node.expression;
            return node.expressionKind.ToString();
        }

        static string StatementText(DialogueNode node)
        {
            if (node == null) return string.Empty;
            return string.IsNullOrWhiteSpace(node.statementText) ? node.text : node.statementText;
        }

        static string DisplayName(SuspectData suspect)
        {
            if (suspect == null) return "Suspect";
            return string.IsNullOrWhiteSpace(suspect.fullName) ? suspect.displayName : suspect.fullName;
        }

        static string Snippet(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "No alibi recorded.";
            return text.Length <= 72 ? text : text.Substring(0, 69) + "...";
        }

        static VisualElement Heading(string kicker, string title)
        {
            var wrap = new VisualElement();
            var small = new Label(kicker);
            small.AddToClassList("kicker");
            var large = new Label(title);
            large.AddToClassList("title");
            wrap.Add(small);
            wrap.Add(large);
            return wrap;
        }

        static Label Body(string text)
        {
            var label = new Label(text ?? string.Empty);
            label.AddToClassList("subtitle");
            return label;
        }

        static Button ActionButton(string text, Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("menu-button");
            if (primary) button.AddToClassList("primary-button");
            return button;
        }

        static Button HudPill(string text, Action action)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("hud-pill");
            return button;
        }

        static VisualElement ScreenHud()
        {
            var hud = new VisualElement();
            hud.AddToClassList("screen-hud");
            return hud;
        }

        static void ApplyPortraitCover(VisualElement portrait, Texture2D texture)
        {
            portrait.style.backgroundImage = new StyleBackground(texture);
            portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            portrait.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            portrait.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            portrait.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
            portrait.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
        }
    }
}
