using System;
using System.Collections.Generic;
using DetectiveFiles.Audio;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public sealed class TimelineUi
    {
        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _status;
        readonly Action _refresh;
        readonly Action _persist;
        string _banner;
        string _flashId;

        public TimelineUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
        }

        public int UnlockedCount => Unlocked().Events.Count;
        public int TotalCount => Unlocked().TotalCount;
        public bool IsVerified => _progress != null && _progress.isTimelineVerified;
        public int WrongAttemptCount => _progress == null ? 0 : _progress.wrongTimelineAttemptCount;
        public string BannerText => _banner;

        public void Build(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            root.AddToClassList("timeline-screen");
            SaveService.Normalize(_progress);
            SyncOrder();

            var hud = new VisualElement { name = "timeline-hud" };
            hud.AddToClassList("timeline-hud");
            hud.Add(ActionButton("Back to Desk", () => go(AppScreen.InvestigationHub)));

            var progress = new Label(UnlockedCount + " / " + TotalCount + " Events Uncovered");
            progress.name = "timeline-progress";
            progress.AddToClassList("timeline-progress");
            hud.Add(progress);

            var status = new Label(IsVerified ? "Verified" : "Unverified");
            status.name = "timeline-status";
            status.AddToClassList("timeline-status");
            status.EnableInClassList("timeline-status-verified", IsVerified);
            hud.Add(status);

            var verify = ActionButton("Verify Sequence", () => VerifySequence(), true);
            verify.name = "verify-sequence";
            hud.Add(verify);
            root.Add(hud);

            if (IsVerified)
            {
                var stamp = new Label("TIMELINE VERIFIED");
                stamp.name = "timeline-verified-stamp";
                stamp.AddToClassList("timeline-verified-stamp");
                UiTransitionHelper.PlayStamp(stamp);
                root.Add(stamp);
            }

            if (!string.IsNullOrWhiteSpace(_banner))
            {
                var banner = new Label(_banner);
                banner.name = "timeline-banner";
                banner.AddToClassList("timeline-banner");
                banner.EnableInClassList("timeline-banner-ok", IsVerified);
                root.Add(banner);
            }

            var rail = new ScrollView { name = "timeline-rail" };
            rail.AddToClassList("timeline-rail");
            var order = CurrentOrder();
            for (var i = 0; i < order.Count; i++)
            {
                var item = FindEvent(order[i]);
                if (item == null) continue;
                rail.Add(BuildCard(item, i, order.Count));
            }

            if (order.Count == 0)
            {
                var empty = new Label("No hours sit on this table yet. Collect clues, expose contradictions, and pin board strings to uncover events.");
                empty.AddToClassList("subtitle");
                rail.Add(empty);
            }
            else if (UnlockedCount < TotalCount)
            {
                var locked = new Label((TotalCount - UnlockedCount) + " hours are still locked. Break the remaining claims and pin the board strings they need.");
                locked.AddToClassList("lead-copy");
                rail.Add(locked);
            }

            root.Add(rail);

            var footer = new VisualElement { name = "timeline-footer" };
            footer.AddToClassList("timeline-footer");
            var proceed = ActionButton(IsVerified ? "Proceed to Final Deduction" : "Final Deduction", () => go(AppScreen.Deduction), IsVerified);
            proceed.name = "proceed-deduction";
            proceed.EnableInClassList("timeline-proceed-ready", IsVerified);
            footer.Add(proceed);
            root.Add(footer);

            _status(IsVerified
                ? "The hours line up. Proceed to the final report."
                : "Place the uncovered hours, then verify the sequence.");
        }

        public bool MoveEvent(string eventId, int delta)
        {
            if (string.IsNullOrWhiteSpace(eventId) || delta == 0) return false;
            SyncOrder();
            var order = new List<string>(_progress.playerTimelineOrder ?? Array.Empty<string>());
            var index = order.IndexOf(eventId);
            var next = index + delta;
            if (index < 0 || next < 0 || next >= order.Count) return false;

            var swap = order[next];
            order[next] = order[index];
            order[index] = swap;
            _progress.playerTimelineOrder = order.ToArray();
            _progress.isTimelineVerified = false;
            _flashId = eventId;
            _banner = null;
            _persist();
            _refresh();
            return true;
        }

        public bool VerifySequence()
        {
            SyncOrder();
            var result = TimelineDeductionService.VerifyTimeline(
                _library.ActiveCase,
                _progress,
                new List<string>(_progress.playerTimelineOrder ?? Array.Empty<string>()));
            _banner = result.Success
                ? result.Response
                : result.Response + " A wrong guess on this table costs points later.";
            if (result.Success)
                AudioService.PlayTimeline();
            else
                AudioService.PlayLinkInvalid();
            _persist();
            _refresh();
            return result.Success;
        }

        VisualElement BuildCard(TimelineEvent item, int index, int total)
        {
            var card = new VisualElement { name = "timeline-card-" + item.id };
            card.AddToClassList("timeline-card");
            if (_flashId == item.id)
                card.AddToClassList("timeline-card-flash");

            var number = new Label((index + 1).ToString());
            number.AddToClassList("timeline-number");
            card.Add(number);

            var body = new VisualElement();
            body.AddToClassList("timeline-card-body");
            var title = new Label(item.title ?? string.Empty);
            title.AddToClassList("timeline-card-title");
            body.Add(title);
            var copy = new Label(item.description ?? string.Empty);
            copy.AddToClassList("timeline-card-copy");
            body.Add(copy);
            var time = new Label(IsVerified ? item.ResolvedTimeLabel() : "?");
            time.name = "timeline-time-" + item.id;
            time.AddToClassList("timeline-time");
            time.EnableInClassList("timeline-time-hidden", !IsVerified);
            body.Add(time);
            card.Add(body);

            var moves = new VisualElement();
            moves.AddToClassList("timeline-moves");
            var up = ActionButton("▲", () => MoveEvent(item.id, -1));
            up.name = "timeline-up-" + item.id;
            up.SetEnabled(index > 0 && !IsVerified);
            var down = ActionButton("▼", () => MoveEvent(item.id, 1));
            down.name = "timeline-down-" + item.id;
            down.SetEnabled(index < total - 1 && !IsVerified);
            moves.Add(up);
            moves.Add(down);
            card.Add(moves);
            return card;
        }

        void SyncOrder()
        {
            SaveService.Normalize(_progress);
            var unlocked = Unlocked();
            var next = new List<string>();
            foreach (var id in _progress.playerTimelineOrder ?? Array.Empty<string>())
            {
                if (ContainsUnlocked(unlocked, id) && !next.Contains(id))
                    next.Add(id);
            }

            foreach (var item in unlocked.Events)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                if (!next.Contains(item.id))
                    next.Add(item.id);
            }

            _progress.playerTimelineOrder = next.ToArray();
        }

        List<string> CurrentOrder()
        {
            SyncOrder();
            return new List<string>(_progress.playerTimelineOrder ?? Array.Empty<string>());
        }

        TimelineUnlockResult Unlocked()
        {
            return TimelineDeductionService.GetUnlockedTimelineEvents(_library.ActiveCase, _progress);
        }

        TimelineEvent FindEvent(string id)
        {
            foreach (var item in Unlocked().Events)
            {
                if (item != null && item.id == id) return item;
            }

            return null;
        }

        static bool ContainsUnlocked(TimelineUnlockResult unlocked, string id)
        {
            foreach (var item in unlocked.Events)
            {
                if (item != null && item.id == id) return true;
            }

            return false;
        }

        static Button ActionButton(string text, Action action, bool primary = false)
        {
            var button = new Button(() =>
            {
                AudioService.PlayTap();
                action?.Invoke();
            }) { text = text };
            button.AddToClassList("menu-button");
            button.AddToClassList("timeline-hud-button");
            if (primary) button.AddToClassList("primary-button");
            return button;
        }
    }
}
