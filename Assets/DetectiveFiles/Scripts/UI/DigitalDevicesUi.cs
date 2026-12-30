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
    public sealed class DigitalDevicesUi
    {
        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _collect;
        readonly Action _refresh;
        readonly Action _persist;
        readonly Action<string> _status;

        string _pinEntry = string.Empty;
        string _pinMessage = string.Empty;

        public DigitalDevicesUi(
            CaseLibrary library,
            PlayerProgress progress,
            Action<string> collect,
            Action refresh,
            Action persist,
            Action<string> status)
        {
            _library = library;
            _progress = progress;
            _collect = collect;
            _refresh = refresh;
            _persist = persist;
            _status = status;
        }

        public string PinMessage => _pinMessage;

        public void Build(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            var device = FindDevice(_progress.currentDeviceId) ?? FindDevice("phone_marcus");
            _progress.currentDeviceId = device.id;
            if (string.IsNullOrWhiteSpace(_progress.currentDeviceApp))
                _progress.currentDeviceApp = DefaultApp(device);

            var hud = new VisualElement();
            hud.AddToClassList("screen-hud");
            var back = new Button(() => go(AppScreen.InvestigationHub)) { text = "Back to Desk" };
            back.AddToClassList("hud-pill");
            hud.Add(back);
            var selector = new VisualElement { name = "device-selector" };
            selector.AddToClassList("device-selector");
            selector.Add(SelectorButton("Smartphone", "phone_marcus", device.id == "phone_marcus"));
            selector.Add(SelectorButton("Hartwell Security Computer", "security_pc", device.id == "security_pc"));
            hud.Add(selector);
            root.Add(hud);

            if (device.kind == "computer")
                root.Add(BuildComputer(device));
            else
                root.Add(BuildPhone(device));
            _status(device.kind == "computer"
                ? "Compare camera times with the phone records."
                : "Open an app, read a record, and extract it as evidence.");
        }

        public bool SubmitPin(string pin)
        {
            var record = LockedPinRecord();
            _pinEntry = pin ?? string.Empty;
            if (record == null)
            {
                _pinMessage = "No PIN lock is waiting.";
                return false;
            }

            if (!InvestigationRules.PinMatches(record, _pinEntry))
            {
                _pinMessage = "That PIN does not open this file.";
                _pinEntry = string.Empty;
                AudioService.PlayError();
                return false;
            }

            _progress.unlockedRecordIds = InvestigationRules.AddUnique(_progress.unlockedRecordIds, record.id);
            _progress.currentRecordId = record.id;
            _pinMessage = CanonicalApp(record.app) == "Locked Vault" ? "Vault opened." : "File opened.";
            _pinEntry = string.Empty;
            AudioService.PlayUnlock();
            _persist();
            return true;
        }

        VisualElement BuildPhone(DeviceData device)
        {
            var frame = new VisualElement { name = "phone-frame" };
            frame.AddToClassList("phone-frame");

            var status = new Label("Hartwell  ·  21:36  ·  LTE");
            status.AddToClassList("phone-status");
            frame.Add(status);

            var screen = new VisualElement();
            screen.AddToClassList("phone-screen");
            screen.Add(BuildPhoneApp(device));
            frame.Add(screen);

            var tabs = new VisualElement { name = "phone-tabs" };
            tabs.AddToClassList("phone-tabs");
            tabs.AddToClassList("phone-app-grid");
            foreach (var app in PhoneApps)
            {
                var tab = AppTab(app, device);
                tab.AddToClassList("phone-app-cell");
                tabs.Add(tab);
            }
            frame.Add(tabs);
            return frame;
        }

        VisualElement BuildComputer(DeviceData device)
        {
            var frame = new VisualElement { name = "computer-frame" };
            frame.AddToClassList("computer-frame");

            var sidebar = new VisualElement { name = "computer-sidebar" };
            sidebar.AddToClassList("computer-sidebar");
            var brand = new Label("HARTWELL SECURITY");
            brand.AddToClassList("computer-brand");
            sidebar.Add(brand);
            foreach (var app in ComputerApps)
                sidebar.Add(AppTab(app, device));
            frame.Add(sidebar);

            var screen = new VisualElement();
            screen.AddToClassList("computer-screen");
            screen.Add(BuildComputerApp(device));
            frame.Add(screen);
            return frame;
        }

        VisualElement BuildPhoneApp(DeviceData device)
        {
            var app = CanonicalApp(_progress.currentDeviceApp);
            if (app == "Locked Vault")
                return BuildVault(device);
            if (app == "Calls")
                return BuildRecordList(device, app, "call-row");
            if (app == "Emails")
                return BuildReader(device, app);
            if (app == "Gallery")
                return BuildGallery(device);
            if (app == "Location History")
                return BuildRecordList(device, app, "place-row");
            return BuildMessages(device);
        }

        VisualElement BuildComputerApp(DeviceData device)
        {
            var app = CanonicalApp(_progress.currentDeviceApp);
            if (app == "Financial & Access Records")
                return BuildLedger(device);
            if (app == "Encrypted Documents")
                return BuildReader(device, app);
            return BuildCctv(device);
        }

        VisualElement BuildMessages(DeviceData device)
        {
            var list = new ScrollView();
            list.AddToClassList("device-scroll");
            foreach (var record in RecordsFor(device.id, "Messages"))
            {
                var captured = record;
                var bubble = RecordButton(captured, () => Select(captured), Timestamp(captured));
                bubble.AddToClassList("chat-bubble");
                list.Add(bubble);
            }

            list.Add(SelectedDetail(device));
            return list;
        }

        VisualElement BuildRecordList(DeviceData device, string app, string rowClass)
        {
            var list = new ScrollView();
            list.AddToClassList("device-scroll");
            foreach (var record in RecordsFor(device.id, app))
            {
                var captured = record;
                VisualElement extra = Timestamp(captured);
                if (app == "Calls")
                {
                    extra = new Label((string.IsNullOrWhiteSpace(captured.direction) ? "Call" : captured.direction) + "  ·  " + (captured.duration ?? "") + "  ·  " + (captured.timestamp ?? ""));
                    extra.AddToClassList("record-meta");
                    extra.AddToClassList("record-pill");
                }

                var row = RecordButton(captured, () => Select(captured), extra);
                row.AddToClassList(rowClass);
                list.Add(row);
            }

            list.Add(SelectedDetail(device));
            return list;
        }

        VisualElement BuildReader(DeviceData device, string app)
        {
            var body = new VisualElement();
            body.AddToClassList("device-reader");
            var list = new ScrollView();
            list.AddToClassList("device-list");
            foreach (var record in RecordsFor(device.id, app))
            {
                var captured = record;
                VisualElement extra = null;
                if (!Unlocked(captured))
                {
                    extra = new Label("Locked");
                    extra.AddToClassList("record-pill");
                }

                list.Add(RecordButton(captured, () => Select(captured), extra));
            }

            body.Add(list);
            body.Add(SelectedDetail(device));
            return body;
        }

        VisualElement BuildGallery(DeviceData device)
        {
            var wrap = new VisualElement();
            wrap.AddToClassList("gallery-grid");
            foreach (var record in RecordsFor(device.id, "Gallery"))
            {
                var captured = record;
                var meta = new Label(string.IsNullOrWhiteSpace(captured.meta) ? captured.timestamp : captured.meta);
                meta.AddToClassList(captured.contradiction ? "timestamp-conflict" : "record-meta");
                meta.AddToClassList("record-pill");
                var thumb = RecordButton(captured, () => Select(captured), meta);
                thumb.AddToClassList("gallery-thumb");
                wrap.Add(thumb);
            }

            wrap.Add(SelectedDetail(device));
            return wrap;
        }

        VisualElement BuildVault(DeviceData device)
        {
            var vault = new VisualElement { name = "locked-vault" };
            vault.AddToClassList("vault-panel");
            var record = FirstRecord(device.id, "Locked Vault");
            if (record != null && Unlocked(record))
            {
                vault.Add(SelectedDetail(device, record));
                return vault;
            }

            var title = new Label("Locked Vault");
            title.AddToClassList("card-title");
            vault.Add(title);
            var hint = new Label(CaseHintService.PinGuidance(_library.ActiveCase, record));
            hint.AddToClassList("subtitle");
            vault.Add(hint);
            AddPinPad(vault);
            return vault;
        }

        void AddPinPad(VisualElement parent)
        {
            var dots = new Label(PinDots()) { name = "pin-dots" };
            dots.AddToClassList("pin-dots");
            parent.Add(dots);
            if (!string.IsNullOrWhiteSpace(_pinMessage))
            {
                var message = new Label(_pinMessage) { name = "pin-message" };
                message.AddToClassList("conflict-note");
                parent.Add(message);
            }

            var pad = new VisualElement();
            pad.AddToClassList("pin-pad");
            for (var digit = 1; digit <= 9; digit++)
                pad.Add(PinKey(digit.ToString()));
            pad.Add(PinKey("Clear"));
            pad.Add(PinKey("0"));
            pad.Add(PinKey("Enter"));
            parent.Add(pad);
        }

        VisualElement BuildCctv(DeviceData device)
        {
            var list = new ScrollView();
            list.AddToClassList("device-scroll");
            foreach (var record in RecordsFor(device.id, "CCTV Logs"))
            {
                var captured = record;
                var card = RecordButton(captured, () => Select(captured), Timestamp(captured));
                card.AddToClassList(captured.contradiction ? "cctv-card-gap" : "cctv-card");
                list.Add(card);
            }

            list.Add(SelectedDetail(device));
            return list;
        }

        VisualElement BuildLedger(DeviceData device)
        {
            var table = new VisualElement { name = "ledger-table" };
            table.AddToClassList("ledger-table");
            var header = new Label("Time          Record");
            header.AddToClassList("ledger-header");
            table.Add(header);
            foreach (var record in RecordsFor(device.id, "Financial & Access Records"))
            {
                var captured = record;
                var stamp = new Label(captured.timestamp ?? string.Empty);
                stamp.AddToClassList("record-pill");
                var row = RecordButton(captured, () => Select(captured), stamp);
                row.AddToClassList("ledger-row");
                table.Add(row);
            }

            table.Add(SelectedDetail(device));
            return table;
        }

        VisualElement SelectedDetail(DeviceData device, DeviceRecord forced = null)
        {
            var detail = new VisualElement { name = "device-detail" };
            detail.AddToClassList("device-detail");
            var selected = forced ?? _library.FindRecord(_progress.currentRecordId);
            if (selected == null || selected.deviceId != device.id)
            {
                detail.Add(Body("Choose a record to read it, then extract it if it matters."));
                return detail;
            }

            if (!Unlocked(selected))
            {
                detail.Add(Body("This file is locked."));
                if (string.IsNullOrWhiteSpace(selected.pin))
                {
                    detail.Add(Body("Collect the related record before this file opens."));
                }
                else
                {
                    detail.Add(Body(CaseHintService.PinGuidance(_library.ActiveCase, selected)));
                    AddPinPad(detail);
                }

                return detail;
            }

            detail.Add(Body(selected.title));
            detail.Add(Timestamp(selected));
            if (!string.IsNullOrWhiteSpace(selected.meta))
                detail.Add(Body(selected.meta));
            detail.Add(Body(selected.body));

            if (selected.contradiction)
            {
                var conflict = new Label("This timestamp conflicts with another record.");
                conflict.AddToClassList("timestamp-conflict");
                detail.Add(conflict);
            }

            if (!string.IsNullOrWhiteSpace(selected.evidenceId) &&
                !InvestigationRules.Contains(_progress.collectedEvidenceIds, selected.evidenceId))
            {
                var extract = new Button(() => _collect(selected.evidenceId)) { text = "Extract Evidence" };
                extract.AddToClassList("menu-button");
                extract.AddToClassList("primary-button");
                detail.Add(extract);
            }
            else if (!string.IsNullOrWhiteSpace(selected.evidenceId))
            {
                var badge = new Label("EXTRACTED") { name = "extracted-badge" };
                badge.AddToClassList("extracted-badge");
                UiTransitionHelper.PlayStamp(badge);
                detail.Add(badge);
            }

            return detail;
        }

        Button SelectorButton(string text, string deviceId, bool active)
        {
            var button = new Button(() =>
            {
                _progress.currentDeviceId = deviceId;
                _progress.currentRecordId = null;
                _progress.currentDeviceApp = deviceId == "security_pc" ? "CCTV Logs" : "Messages";
                _pinEntry = string.Empty;
                _refresh();
            }) { text = text };
            button.AddToClassList("device-toggle");
            if (active) button.AddToClassList("device-toggle-active");
            return button;
        }

        Button AppTab(string app, DeviceData device)
        {
            var captured = app;
            var button = new Button(() =>
            {
                _progress.currentDeviceApp = captured;
                _progress.currentRecordId = null;
                _refresh();
            }) { text = captured };
            button.AddToClassList("device-app-tab");
            if (CanonicalApp(_progress.currentDeviceApp) == captured)
                button.AddToClassList("device-app-tab-active");
            return button;
        }

        Button RecordButton(DeviceRecord record, Action action, VisualElement extra = null)
        {
            var button = new Button(action) { text = string.Empty };
            button.AddToClassList("record-button");
            if (record.id == _progress.currentRecordId)
                button.AddToClassList("record-selected");
            var row = new VisualElement();
            row.AddToClassList("record-row");
            row.pickingMode = PickingMode.Ignore;
            var title = new Label(record.title);
            title.AddToClassList("record-title");
            title.pickingMode = PickingMode.Ignore;
            row.Add(title);
            if (extra != null)
            {
                extra.pickingMode = PickingMode.Ignore;
                extra.AddToClassList("record-pill");
                row.Add(extra);
            }

            button.Add(row);
            return button;
        }

        Button PinKey(string label)
        {
            var button = new Button(() => PressPin(label)) { text = label };
            button.AddToClassList("pin-key");
            return button;
        }

        void PressPin(string label)
        {
            if (label == "Clear")
            {
                _pinEntry = string.Empty;
                _pinMessage = string.Empty;
                _refresh();
                return;
            }

            if (label == "Enter")
            {
                SubmitPin(_pinEntry);
                _refresh();
                return;
            }

            if (_pinEntry.Length < 4)
            {
                _pinEntry += label;
                AudioService.PlayBeep();
            }
            _refresh();
        }

        void Select(DeviceRecord record)
        {
            _progress.currentRecordId = record.id;
            _progress.currentDeviceApp = CanonicalApp(record.app);
            _refresh();
        }

        bool Unlocked(DeviceRecord record)
        {
            return InvestigationRules.IsRecordUnlocked(record, _progress.collectedEvidenceIds, _progress.unlockedRecordIds);
        }

        DeviceRecord LockedPinRecord()
        {
            var selected = _library.FindRecord(_progress.currentRecordId);
            if (selected != null && !string.IsNullOrWhiteSpace(selected.pin) && !Unlocked(selected))
                return selected;

            var app = CanonicalApp(_progress.currentDeviceApp);
            foreach (var record in _library.ActiveCase?.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || string.IsNullOrWhiteSpace(record.pin) || Unlocked(record)) continue;
                if (record.deviceId == _progress.currentDeviceId && CanonicalApp(record.app) == app)
                    return record;
            }

            foreach (var record in _library.ActiveCase?.records ?? Array.Empty<DeviceRecord>())
            {
                if (record != null && !string.IsNullOrWhiteSpace(record.pin) && !Unlocked(record))
                    return record;
            }

            return null;
        }

        DeviceRecord FirstRecord(string deviceId, string app)
        {
            foreach (var record in RecordsFor(deviceId, app))
                return record;
            return null;
        }

        Label Timestamp(DeviceRecord record)
        {
            var label = new Label(record.timestamp ?? string.Empty);
            label.AddToClassList(record.contradiction ? "timestamp-conflict" : "record-meta");
            return label;
        }

        string PinDots()
        {
            var dots = string.Empty;
            for (var i = 0; i < 4; i++)
                dots += i < _pinEntry.Length ? "● " : "○ ";
            return dots.Trim();
        }

        static Label Body(string text)
        {
            var label = new Label(text);
            label.AddToClassList("subtitle");
            return label;
        }

        static string DefaultApp(DeviceData device)
        {
            return device != null && device.kind == "computer" ? "CCTV Logs" : "Messages";
        }

        public static string CanonicalApp(string app)
        {
            if (app == "Mail") return "Emails";
            if (app == "Photos") return "Gallery";
            if (app == "Places") return "Location History";
            if (app == "CCTV") return "CCTV Logs";
            if (app == "Money") return "Locked Vault";
            if (app == "Files") return "Encrypted Documents";
            return app;
        }

        static readonly string[] PhoneApps =
        {
            "Messages", "Calls", "Emails", "Gallery", "Location History", "Locked Vault"
        };

        static readonly string[] ComputerApps =
        {
            "CCTV Logs", "Financial & Access Records", "Encrypted Documents"
        };

        IEnumerable<DeviceRecord> RecordsFor(string deviceId, string app)
        {
            var wanted = CanonicalApp(app);
            foreach (var record in _library.ActiveCase?.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || record.deviceId != deviceId) continue;
                if (CanonicalApp(record.app) != wanted) continue;
                yield return record;
            }
        }

        DeviceData FindDevice(string id)
        {
            foreach (var device in _library.ActiveCase?.devices ?? Array.Empty<DeviceData>())
            {
                if (device != null && device.id == id) return device;
            }
            return _library.FindDevice("phone_marcus");
        }
    }
}
