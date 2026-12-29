using System;
using System.Collections.Generic;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public sealed class DeductionResultsUi
    {
        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _status;
        readonly Action _refresh;
        readonly Action _persist;
        readonly Action _replay;
        DeductionEvaluationResult _lastResult;
        bool _showResults;
        bool _confirming;

        public DeductionResultsUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist, Action replay = null)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
            _replay = replay;
        }

        public bool ShowingResults => _showResults;
        public DeductionEvaluationResult LastResult => _lastResult;
        public string SelectedCulpritId => _progress?.selectedCulpritId;
        public string SelectedMotiveId => _progress?.selectedMotiveId;

        public void Build(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            root.AddToClassList("deduction-screen");
            SaveService.Normalize(_progress);
            if (_showResults && _lastResult != null)
                BuildResults(root, go);
            else
                BuildWorksheet(root, go);
        }

        public bool SelectCulprit(string suspectId)
        {
            if (string.IsNullOrWhiteSpace(suspectId)) return false;
            _progress.selectedCulpritId = suspectId;
            _persist();
            _refresh();
            return true;
        }

        public bool SelectMotive(string motiveId)
        {
            if (string.IsNullOrWhiteSpace(motiveId)) return false;
            _progress.selectedMotiveId = motiveId;
            _persist();
            _refresh();
            return true;
        }

        public bool ToggleEvidence(string evidenceId)
        {
            if (string.IsNullOrWhiteSpace(evidenceId)) return false;
            SaveService.Normalize(_progress);
            if (InvestigationRules.Contains(_progress.selectedSupportingEvidenceIds, evidenceId))
            {
                var kept = new List<string>();
                foreach (var id in _progress.selectedSupportingEvidenceIds)
                {
                    if (id != evidenceId) kept.Add(id);
                }

                _progress.selectedSupportingEvidenceIds = kept.ToArray();
            }
            else
            {
                _progress.selectedSupportingEvidenceIds = InvestigationRules.AddUnique(_progress.selectedSupportingEvidenceIds, evidenceId);
            }

            _persist();
            _refresh();
            return true;
        }

        public bool SubmitReport()
        {
            if (!IsReady() && !_confirming)
            {
                _confirming = true;
                _refresh();
                return false;
            }

            _confirming = false;
            _lastResult = TimelineDeductionService.EvaluateFinalDeduction(
                _library.ActiveCase,
                _progress,
                _progress.selectedCulpritId,
                _progress.selectedMotiveId,
                new List<string>(_progress.selectedSupportingEvidenceIds ?? Array.Empty<string>()),
                true);
            _showResults = true;
            _persist();
            _refresh();
            return true;
        }

        public void RetryWorksheet()
        {
            _showResults = false;
            _confirming = false;
            _refresh();
        }

        void BuildWorksheet(VisualElement root, Action<AppScreen> go)
        {
            var hud = new VisualElement { name = "deduction-hud" };
            hud.AddToClassList("timeline-hud");
            hud.Add(ActionButton("Back to Timeline", () => go(AppScreen.Timeline)));
            hud.Add(ActionButton("Back to Desk", () => go(AppScreen.InvestigationHub)));
            root.Add(hud);

            var title = new Label("Final Deduction");
            title.AddToClassList("investigation-title");
            root.Add(title);
            var subtitle = new Label("Name the guest, the reason, and only the proof that holds.");
            subtitle.AddToClassList("subtitle");
            root.Add(subtitle);

            if (_lastResult != null && !_lastResult.Passed)
                root.Add(FeedbackBanner());

            var layout = new VisualElement { name = "deduction-layout" };
            layout.AddToClassList("deduction-layout");
            layout.Add(BuildLeftColumn());
            layout.Add(BuildRightColumn());
            root.Add(layout);

            if (_confirming)
            {
                var confirm = new VisualElement { name = "deduction-confirm" };
                confirm.AddToClassList("deduction-confirm");
                var copy = new Label("Some checks are incomplete. Submit the report anyway?");
                copy.name = "deduction-confirm-copy";
                copy.AddToClassList("subtitle");
                confirm.Add(copy);
                var row = new VisualElement();
                row.AddToClassList("row");
                var yes = ActionButton("Confirm Submit", () => { SubmitReport(); }, true);
                yes.name = "confirm-submit";
                row.Add(yes);
                row.Add(ActionButton("Cancel", () =>
                {
                    _confirming = false;
                    _refresh();
                }));
                confirm.Add(row);
                root.Add(confirm);
            }

            var submit = ActionButton("Submit Final Report", () => { SubmitReport(); }, true);
            submit.name = "submit-report";
            root.Add(submit);
            _status("Draft selections are saved as you tap.");
        }

        void BuildResults(VisualElement root, Action<AppScreen> go)
        {
            var hud = new VisualElement { name = "results-hud" };
            hud.AddToClassList("timeline-hud");
            hud.Add(ActionButton("Review Case", () => go(AppScreen.InvestigationHub)));
            hud.Add(ActionButton("Return to Menu", () => go(AppScreen.MainMenu)));
            if (_replay != null)
            {
                var replay = ActionButton("Replay Case", _replay);
                replay.name = "replay-case";
                hud.Add(replay);
            }
            if (_lastResult != null && !_lastResult.Passed)
            {
                var retry = ActionButton("Retry Deduction", RetryWorksheet);
                retry.name = "retry-deduction";
                hud.Add(retry);
            }

            root.Add(hud);

            var card = new VisualElement { name = "results-card" };
            card.AddToClassList("results-card");
            var crest = new Label("CASE VERDICT");
            crest.AddToClassList("crest");
            card.Add(crest);

            var score = new Label(_lastResult.TotalScore.ToString());
            score.name = "results-score";
            score.AddToClassList("results-score");
            card.Add(score);
            var rating = new Label(_lastResult.Rating ?? "D");
            rating.name = "results-rating";
            rating.AddToClassList("results-rating");
            card.Add(rating);

            card.Add(BreakdownRow("breakdown-suspect", "Suspect", _lastResult.SuspectScore));
            card.Add(BreakdownRow("breakdown-motive", "Motive", _lastResult.MotiveScore));
            card.Add(BreakdownRow("breakdown-evidence", "Supporting Evidence", _lastResult.EvidenceScore));
            card.Add(BreakdownRow("breakdown-timeline", "Timeline", _lastResult.TimelineScore));
            card.Add(BreakdownRow("breakdown-contradictions", "Contradictions", _lastResult.ContradictionScore));
            card.Add(BreakdownRow("breakdown-penalties", "Guessing Penalties", -_lastResult.PenaltyTotal));

            if (_lastResult.Passed)
            {
                var culprit = Culprit();
                var reveal = new Label(culprit == null
                    ? "The desk withholds the name."
                    : "Culprit: " + (string.IsNullOrWhiteSpace(culprit.fullName) ? culprit.displayName : culprit.fullName));
                reveal.name = "results-culprit";
                reveal.AddToClassList("results-reveal");
                card.Add(reveal);

                var summary = _library.ActiveCase?.solution?.ResolvedSummary() ?? string.Empty;
                var explanation = new Label(summary);
                explanation.name = "results-summary";
                explanation.AddToClassList("subtitle");
                card.Add(explanation);
            }
            else
            {
                var withheld = new Label("The desk withholds the answer. Check the marked categories and try again.");
                withheld.name = "results-summary";
                withheld.AddToClassList("subtitle");
                card.Add(withheld);
            }
            if (_progress.hintsUsedCount > 0)
            {
                var leads = new Label("Leads consulted: " + _progress.hintsUsedCount);
                leads.name = "results-hints";
                leads.AddToClassList("subtitle");
                card.Add(leads);
            }

            root.Add(card);
            _status(_lastResult.Passed ? "The desk accepts the accusation." : "The accusation does not hold.");
        }

        VisualElement BuildLeftColumn()
        {
            var column = new VisualElement { name = "deduction-left" };
            column.AddToClassList("deduction-left");
            column.Add(StepLabel("Step 1  Select Culprit"));
            var suspects = new VisualElement { name = "culprit-grid" };
            suspects.AddToClassList("culprit-grid");
            foreach (var suspect in _library.ActiveCase?.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect == null || string.IsNullOrWhiteSpace(suspect.id)) continue;
                suspects.Add(CulpritCard(suspect));
            }

            column.Add(suspects);
            column.Add(StepLabel("Step 2  Select Motive"));
            var motives = new VisualElement { name = "motive-grid" };
            motives.AddToClassList("motive-grid");
            foreach (var motive in _library.ActiveCase?.motiveOptions ?? Array.Empty<MotiveOption>())
            {
                if (motive == null || string.IsNullOrWhiteSpace(motive.id)) continue;
                motives.Add(MotiveCard(motive));
            }

            column.Add(motives);
            return column;
        }

        VisualElement BuildRightColumn()
        {
            var column = new VisualElement { name = "deduction-right" };
            column.AddToClassList("deduction-right");
            column.Add(StepLabel("Step 3  Supporting Evidence"));
            var guide = new Label("Pick only the proof that decides the night. Extra clues cut the score.");
            guide.AddToClassList("subtitle");
            column.Add(guide);

            var selected = _progress.selectedSupportingEvidenceIds?.Length ?? 0;
            var counter = new Label("Selected: " + selected);
            counter.name = "evidence-selected-count";
            counter.AddToClassList("timeline-progress");
            column.Add(counter);

            var grid = new VisualElement { name = "evidence-grid" };
            grid.AddToClassList("evidence-grid");
            var any = false;
            foreach (var evidence in CollectedClues())
            {
                any = true;
                grid.Add(EvidenceChip(evidence));
            }

            if (!any)
            {
                var empty = new Label("No supporting proof is in inventory yet. Collect clues before you accuse.");
                empty.AddToClassList("lead-copy");
                grid.Add(empty);
            }

            column.Add(grid);

            var chips = new VisualElement { name = "readiness-chips" };
            chips.AddToClassList("readiness-row");
            var timelineChip = new Label(_progress.isTimelineVerified ? "Timeline Verified" : "Timeline Unverified");
            timelineChip.name = "chip-timeline";
            timelineChip.AddToClassList("readiness-chip");
            timelineChip.EnableInClassList("readiness-chip-ok", _progress.isTimelineVerified);
            chips.Add(timelineChip);

            var found = _progress.discoveredContradictionIds?.Length ?? 0;
            var needed = RequiredContradictionCount();
            var contradictionChip = new Label("Contradictions Found (" + found + "/" + needed + ")");
            contradictionChip.name = "chip-contradictions";
            contradictionChip.AddToClassList("readiness-chip");
            contradictionChip.EnableInClassList("readiness-chip-ok", needed > 0 && found >= needed);
            chips.Add(contradictionChip);
            column.Add(chips);
            return column;
        }

        VisualElement CulpritCard(SuspectData suspect)
        {
            var captured = suspect;
            var button = new Button(() => SelectCulprit(captured.id));
            button.name = "culprit-" + captured.id;
            button.AddToClassList("culprit-card");
            button.EnableInClassList("deduction-selected", _progress.selectedCulpritId == captured.id);
            var portrait = new VisualElement { name = "culprit-portrait-" + captured.id };
            portrait.AddToClassList("culprit-portrait");
            portrait.pickingMode = PickingMode.Ignore;
            var texture = LoadPortrait(captured);
            if (texture != null)
            {
                portrait.style.backgroundImage = new StyleBackground(texture);
                portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            else
            {
                portrait.style.backgroundColor = new Color(0.09f, 0.11f, 0.14f);
            }

            button.Add(portrait);
            var name = new Label(string.IsNullOrWhiteSpace(captured.displayName) ? captured.fullName : captured.displayName);
            name.AddToClassList("timeline-card-title");
            name.pickingMode = PickingMode.Ignore;
            button.Add(name);
            return button;
        }

        VisualElement MotiveCard(MotiveOption motive)
        {
            var captured = motive;
            var button = new Button(() => SelectMotive(captured.id));
            button.name = "motive-" + captured.id;
            button.AddToClassList("motive-card");
            button.EnableInClassList("deduction-selected", _progress.selectedMotiveId == captured.id);
            var label = new Label(captured.label ?? captured.id);
            label.AddToClassList("timeline-card-title");
            label.pickingMode = PickingMode.Ignore;
            button.Add(label);
            var copy = new Label(captured.description ?? string.Empty);
            copy.AddToClassList("timeline-card-copy");
            copy.pickingMode = PickingMode.Ignore;
            button.Add(copy);
            return button;
        }

        VisualElement EvidenceChip(EvidenceData evidence)
        {
            var captured = evidence;
            var selected = InvestigationRules.Contains(_progress.selectedSupportingEvidenceIds, captured.id);
            var button = new Button(() => ToggleEvidence(captured.id)) { text = captured.title };
            button.name = "evidence-chip-" + captured.id;
            button.AddToClassList("evidence-chip");
            button.EnableInClassList("deduction-selected", selected);
            return button;
        }

        VisualElement FeedbackBanner()
        {
            var banner = new VisualElement { name = "deduction-feedback" };
            banner.AddToClassList("deduction-feedback");
            var title = new Label("The accusation does not hold.");
            title.AddToClassList("timeline-card-title");
            banner.Add(title);
            foreach (var note in _lastResult.CategoryNotes ?? new List<string>())
            {
                var line = new Label(FeedbackLine(note));
                line.AddToClassList("subtitle");
                banner.Add(line);
            }

            return banner;
        }

        static VisualElement BreakdownRow(string name, string label, int value)
        {
            var row = new VisualElement { name = name };
            row.AddToClassList("breakdown-row");
            var caption = new Label(label);
            caption.AddToClassList("breakdown-label");
            var amount = new Label(value.ToString());
            amount.AddToClassList("breakdown-value");
            row.Add(caption);
            row.Add(amount);
            return row;
        }

        static Label StepLabel(string text)
        {
            var label = new Label(text);
            label.AddToClassList("crest");
            return label;
        }

        bool IsReady()
        {
            return !string.IsNullOrWhiteSpace(_progress.selectedCulpritId)
                && !string.IsNullOrWhiteSpace(_progress.selectedMotiveId)
                && (_progress.selectedSupportingEvidenceIds?.Length ?? 0) > 0
                && _progress.isTimelineVerified;
        }

        int RequiredContradictionCount()
        {
            return _library.ActiveCase?.solution?.ResolvedContradictionIds()?.Length ?? 0;
        }

        IEnumerable<EvidenceData> CollectedClues()
        {
            foreach (var evidence in _library.ActiveCase?.evidence ?? Array.Empty<EvidenceData>())
            {
                if (evidence == null || string.IsNullOrWhiteSpace(evidence.id)) continue;
                if (evidence.kind == EvidenceKind.Testimony) continue;
                if (!InvestigationRules.Contains(_progress.collectedEvidenceIds, evidence.id)) continue;
                yield return evidence;
            }
        }

        SuspectData Culprit()
        {
            var id = _library.ActiveCase?.solution?.ResolvedCulpritId();
            foreach (var suspect in _library.ActiveCase?.suspects ?? Array.Empty<SuspectData>())
            {
                if (suspect != null && suspect.id == id) return suspect;
            }

            return null;
        }

        static string FeedbackLine(string note)
        {
            switch (note)
            {
                case "Responsible party":
                    return "Culprit mismatch";
                case "Motive":
                    return "Motive mismatch";
                case "Supporting evidence":
                    return "Supporting proof incomplete";
                case "Timeline":
                    return "Timeline not verified";
                case "Contradictions":
                    return "Contradictions incomplete";
                default:
                    return note;
            }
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

        static Button ActionButton(string text, Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("menu-button");
            button.AddToClassList("timeline-hud-button");
            if (primary) button.AddToClassList("primary-button");
            return button;
        }
    }
}
