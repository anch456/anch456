using System;
using System.Collections.Generic;
using DetectiveFiles.Audio;
using DetectiveFiles.Cases;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using DetectiveFiles.Save;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace DetectiveFiles.UI
{
    public sealed class InvestigationUi
    {
        const int DustColumns = 8;
        const int DustRows = 5;

        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _status;
        readonly Action _refresh;
        readonly Action _persist;

        float _zoom = 1f;
        Vector2 _pan;
        bool _dragging;
        Vector2 _dragStart;
        Vector2 _panStart;
        float _pinchStart;
        float _zoomStart = 1f;
        readonly bool[] _dustCells = new bool[DustColumns * DustRows];
        VisualElement _canvas;
        VisualElement _hotspotLayer;
        Button _forensicCollect;
        bool _locationArtLoaded;
        bool _scanActive;
        bool _leadOpen;
        readonly ObjectInspectorUi _inspector = new ObjectInspectorUi();
        DigitalDevicesUi _devices;

        public InvestigationUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
        }

        public PlayerProgress Progress => _progress;
        public float Zoom => _zoom;
        public bool LocationArtLoaded => _locationArtLoaded;
        public int DustPercent => InvestigationRules.DustCoverage(_dustCells);
        public bool ForensicNoteVisible => _inspector.ForensicNoteVisible;
        public bool ForensicToolOn => _inspector.ToolOn;

        public bool IsHotspotShown(string hotspotId)
        {
            var hotspot = _library.FindHotspot(hotspotId);
            return InvestigationRules.IsHotspotVisible(hotspot, _progress.collectedEvidenceIds, _zoom);
        }

        public void ZoomBy(float delta)
        {
            SetZoom(_zoom + delta, false);
        }

        public void BuildHub(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            var snapshot = CaseHintService.Snapshot(_library.ActiveCase, _progress);
            var header = new VisualElement { name = "desk-header" };
            header.AddToClassList("desk-header");
            var titles = Heading("INVESTIGATION", _library.ActiveCase?.title ?? "Desk overview");
            header.Add(titles);

            var actions = new VisualElement();
            actions.AddToClassList("desk-header-actions");
            var lead = DeskTab("Lead", OpenLead);
            lead.name = "desk-lead";
            lead.AddToClassList("desk-lead-pill");
            actions.Add(lead);
            var deduction = DeskTab("Final Deduction", () => go(AppScreen.Deduction), snapshot.DeductionReady);
            deduction.name = "desk-final-deduction";
            deduction.AddToClassList("desk-final-badge");
            deduction.EnableInClassList("desk-final-ready", snapshot.DeductionReady);
            actions.Add(deduction);
            header.Add(actions);
            root.Add(header);

            var chips = new VisualElement { name = "desk-progress" };
            chips.AddToClassList("desk-progress");
            chips.Add(ProgressChip("desk-clues", "Clues Found " + snapshot.CluesFound + "/" + snapshot.CluesTotal));
            chips.Add(ProgressChip("desk-contradictions", "Contradictions " + snapshot.ContradictionsFound + "/" + snapshot.ContradictionsTotal));
            chips.Add(ProgressChip("desk-board", "Board Links " + snapshot.BoardLinksFound + "/" + snapshot.BoardLinksTotal));
            chips.Add(ProgressChip("desk-timeline", snapshot.TimelineVerified ? "Timeline Verified" : "Timeline Pending"));
            root.Add(chips);
            if (!snapshot.DeductionReady)
                root.Add(Body("Final Deduction stays open if you want to accuse early. The desk will warn you."));

            var nav = new VisualElement();
            nav.AddToClassList("desk-nav");
            nav.Add(DeskTab("Locations", () => OpenFirstLocation(go), true));
            nav.Add(DeskTab("Devices", () => OpenDevice(go, "phone_marcus")));
            nav.Add(InventoryTab(() => go(AppScreen.Inventory), Count(_progress.collectedEvidenceIds)));
            nav.Add(DeskTab("Suspects", () => go(AppScreen.Suspects)));
            nav.Add(DeskTab("Board", () => go(AppScreen.Board)));
            nav.Add(DeskTab("Timeline", () => go(AppScreen.Timeline)));
            root.Add(nav);

            var locations = new VisualElement();
            locations.AddToClassList("location-row");
            if (_library.ActiveCase?.scenes != null)
            {
                foreach (var scene in _library.ActiveCase.scenes)
                {
                    if (scene == null) continue;
                    locations.Add(LocationCard(scene, go));
                }
            }
            root.Add(locations);

            if (_leadOpen)
                root.Add(LeadModal());

            _status("Collected evidence: " + snapshot.CluesFound + "/" + snapshot.CluesTotal);
        }

        public bool OpenLeadForTest()
        {
            OpenLead();
            return _leadOpen;
        }

        public string CurrentLeadText => CaseHintService.NextHint(_library.ActiveCase, _progress).Body;

        void OpenLead()
        {
            _progress.hintsUsedCount++;
            _leadOpen = true;
            _persist();
            _refresh();
        }

        VisualElement LeadModal()
        {
            var hint = CaseHintService.NextHint(_library.ActiveCase, _progress);
            var modal = new VisualElement { name = "lead-modal" };
            modal.AddToClassList("lead-modal");
            var title = new Label(hint.Title ?? "Lead");
            title.AddToClassList("crest");
            modal.Add(title);
            var body = new Label(hint.Body);
            body.name = "lead-copy";
            body.AddToClassList("lead-copy");
            modal.Add(body);
            var close = ActionButton("Continue", () =>
            {
                _leadOpen = false;
                _refresh();
            }, true);
            close.name = "lead-continue";
            modal.Add(close);
            UiTransitionHelper.PlayEnter(modal);
            return modal;
        }

        static Label ProgressChip(string name, string text)
        {
            var chip = new Label(text) { name = name };
            chip.AddToClassList("desk-progress-chip");
            return chip;
        }

        VisualElement LocationCard(SceneData scene, Action<AppScreen> go)
        {
            var captured = scene;
            var card = new Button(() => OpenLocation(go, captured.id));
            card.AddToClassList("location-card");
            card.text = string.Empty;
            card.Add(LocationArt.Thumbnail(captured.id, "location-thumb"));
            var title = new Label(captured.displayName);
            title.AddToClassList("location-card-title");
            title.pickingMode = PickingMode.Ignore;
            var copy = new Label(captured.summary);
            copy.AddToClassList("location-card-copy");
            copy.pickingMode = PickingMode.Ignore;
            var found = CluesFound(captured.id);
            var total = ClueTotal(captured.id);
            var badge = new Label(found + " / " + total + " clues found");
            badge.AddToClassList("clue-badge");
            badge.pickingMode = PickingMode.Ignore;
            var enter = new Label("Enter Room");
            enter.AddToClassList("location-enter");
            enter.pickingMode = PickingMode.Ignore;
            card.Add(title);
            card.Add(copy);
            card.Add(badge);
            card.Add(enter);
            return card;
        }

        int CluesFound(string sceneId)
        {
            var found = 0;
            foreach (var hotspot in HotspotsFor(sceneId))
            {
                if (InvestigationRules.Contains(_progress.collectedEvidenceIds, hotspot.evidenceId))
                    found++;
            }
            return found;
        }

        int ClueTotal(string sceneId)
        {
            var total = 0;
            foreach (var hotspot in HotspotsFor(sceneId))
                total++;
            return total;
        }

        static Button DeskTab(string text, Action action, bool primary = false)
        {
            var button = ActionButton(text, action, primary);
            button.AddToClassList("desk-tab");
            return button;
        }

        static Button InventoryTab(Action action, int count)
        {
            var button = new Button(action) { text = string.Empty };
            button.AddToClassList("menu-button");
            button.AddToClassList("desk-tab");
            var inner = new VisualElement();
            inner.AddToClassList("desk-tab-inner");
            inner.pickingMode = PickingMode.Ignore;
            var label = new Label("Inventory");
            label.pickingMode = PickingMode.Ignore;
            var badge = new Label(count.ToString()) { name = "inventory-count" };
            badge.AddToClassList("inventory-count-pill");
            badge.pickingMode = PickingMode.Ignore;
            inner.Add(label);
            inner.Add(badge);
            button.Add(inner);
            return button;
        }

        public void BuildLocation(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            root.AddToClassList("scene-screen");
            var scene = FindScene(_progress.currentSceneId) ?? FindScene("study");
            _progress.currentSceneId = scene.id;

            var stage = new VisualElement();
            stage.AddToClassList("scene-stage");
            stage.AddToClassList("scene-stage-full");
            _canvas = new VisualElement();
            _canvas.AddToClassList("scene-canvas");
            _locationArtLoaded = LocationArt.Apply(_canvas, scene.id);
            if (!_locationArtLoaded)
                _status("This room has no photograph on file. The marks are still there.");
            _hotspotLayer = new VisualElement();
            _hotspotLayer.AddToClassList("hotspot-layer");
            _canvas.Add(_hotspotLayer);
            RebuildHotspots(go);
            ApplyTransform();

            stage.Add(_canvas);
            stage.RegisterCallback<PointerDownEvent>(evt =>
            {
                _dragging = true;
                _dragStart = evt.position;
                _panStart = _pan;
                stage.CapturePointer(evt.pointerId);
            });
            stage.RegisterCallback<PointerMoveEvent>(evt =>
            {
                UpdatePinch(go);
                if (!_dragging || !stage.HasPointerCapture(evt.pointerId)) return;
                var delta = (Vector2)evt.position - _dragStart;
                if (delta.sqrMagnitude < 16f) return;
                _pan = _panStart + delta;
                ApplyTransform();
            });
            stage.RegisterCallback<PointerUpEvent>(evt =>
            {
                _dragging = false;
                if (stage.HasPointerCapture(evt.pointerId))
                    stage.ReleasePointer(evt.pointerId);
            });
            stage.schedule.Execute(() => UpdatePinch(go)).Every(50);
            stage.Add(BuildHud(scene, go));
            root.Add(stage);
            var gated = GatedHotspotNote(scene.id);
            if (!string.IsNullOrWhiteSpace(gated))
                root.Add(Body(gated));
            if (_locationArtLoaded)
                _status(_zoom < 1.45f ? "Some marks stay hidden until the view is closer." : "Close view. Hidden marks can be tapped.");
            else
                _status("The marks in this room can still be tapped.");
        }

        string GatedHotspotNote(string sceneId)
        {
            foreach (var hotspot in HotspotsFor(sceneId))
            {
                if (hotspot == null || string.IsNullOrWhiteSpace(hotspot.requiredEvidenceId)) continue;
                if (InvestigationRules.Contains(_progress.collectedEvidenceIds, hotspot.requiredEvidenceId)) continue;
                if (InvestigationRules.Contains(_progress.collectedEvidenceIds, hotspot.evidenceId)) continue;
                return "One angle in this room waits on a clue from another floor. Check the study window before the camera line.";
            }

            return null;
        }

        VisualElement BuildHud(SceneData scene, Action<AppScreen> go)
        {
            var hud = new VisualElement { name = "scene-hud" };
            hud.AddToClassList("scene-hud");
            hud.pickingMode = PickingMode.Ignore;

            var top = new VisualElement();
            top.AddToClassList("scene-hud-top");
            var back = HudPill("Back to Desk", () => go(AppScreen.InvestigationHub));
            top.Add(back);
            var title = new Label(scene.displayName);
            title.AddToClassList("scene-hud-title");
            top.Add(title);
            var found = CluesFound(scene.id);
            var total = ClueTotal(scene.id);
            var counter = new Label(found + "/" + total) { name = "scene-clue-count" };
            counter.AddToClassList("scene-hud-count");
            top.Add(counter);
            hud.Add(top);

            var bottom = new VisualElement();
            bottom.AddToClassList("scene-hud-bottom");
            bottom.Add(HudPill("+", () => SetZoom(_zoom + 0.25f, true, go)));
            bottom.Add(HudPill("-", () => SetZoom(_zoom - 0.25f, true, go)));
            bottom.Add(HudPill("Reset", () =>
            {
                _pan = Vector2.zero;
                SetZoom(1f, true, go);
            }));
            bottom.Add(HudPill("Scan", () =>
            {
                AudioService.PlayPinGlint();
                PulseScan();
            }));
            hud.Add(bottom);
            return hud;
        }

        void PulseScan()
        {
            _scanActive = true;
            if (_hotspotLayer != null)
            {
                foreach (var pin in _hotspotLayer.Query(className: "hotspot-pin").ToList())
                {
                    if (pin.ClassListContains("hotspot-pin-collected")) continue;
                    pin.AddToClassList("hotspot-pin-scan");
                }
            }

            if (_canvas != null && !UiTransitionHelper.ReducedMotion)
            {
                var existing = _canvas.Q("scan-sweep-ring");
                existing?.RemoveFromHierarchy();
                var ring = new VisualElement { name = "scan-sweep-ring" };
                ring.AddToClassList("scan-sweep-ring");
                ring.pickingMode = PickingMode.Ignore;
                _canvas.Add(ring);
                ring.schedule.Execute(() => ring.AddToClassList("scan-sweep-on")).StartingIn(16);
                ring.schedule.Execute(() => ring.RemoveFromHierarchy()).StartingIn(1200);
            }

            var delay = UiTransitionHelper.ReducedMotion ? 0 : 1200;
            _hotspotLayer?.schedule.Execute(() =>
            {
                _scanActive = false;
                if (_hotspotLayer == null) return;
                foreach (var pin in _hotspotLayer.Query(className: "hotspot-pin").ToList())
                    pin.RemoveFromClassList("hotspot-pin-scan");
            }).StartingIn(delay);
        }

        public void BuildInspect(VisualElement root, Action<AppScreen> go)
        {
            BuildLocation(root, go);
            var hotspot = _library.FindHotspot(_progress.currentHotspotId);
            var evidence = hotspot == null ? null : _library.FindEvidence(hotspot.evidenceId);
            if (hotspot != null)
                _progress.examinedHotspotIds = InvestigationRules.AddUnique(_progress.examinedHotspotIds, hotspot.id);

            var collected = evidence != null && InvestigationRules.Contains(_progress.collectedEvidenceIds, evidence.id);
            root.Add(_inspector.Build(
                hotspot,
                evidence,
                collected,
                () =>
                {
                    if (evidence != null) Collect(evidence.id);
                },
                () => go(AppScreen.Forensic),
                () => go(AppScreen.Location),
                _refresh));
            _status(evidence != null && evidence.redHerring
                ? "This may be a distraction. Collect it only if you want the record."
                : "Drag the object to turn it. Use Magnifier / UV Light for hidden detail.");
        }

        public bool OpenHotspot(string hotspotId)
        {
            var hotspot = _library.FindHotspot(hotspotId);
            if (hotspot == null) return false;
            _progress.currentSceneId = hotspot.sceneId;
            _progress.currentHotspotId = hotspot.id;
            _inspector.ResetFor(hotspot.id);
            return true;
        }

        public void ToggleForensicTool()
        {
            _inspector.ToggleTool();
        }

        public void BuildForensic(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            root.Add(Heading("FORENSIC", "Dust the latch"));
            root.Add(Body("Drag across the latch until most of the surface is dusted. This examination is optional."));

            var meter = new Label("Dusting " + DustPercent + "%");
            meter.AddToClassList("subtitle");
            var pad = new VisualElement();
            pad.AddToClassList("forensic-pad");
            var cells = new VisualElement[DustColumns * DustRows];
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = new VisualElement();
                cell.AddToClassList("forensic-cell");
                if (_dustCells[i]) cell.AddToClassList("forensic-cell-dusted");
                pad.Add(cell);
                cells[i] = cell;
            }

            pad.RegisterCallback<PointerDownEvent>(evt =>
            {
                pad.CapturePointer(evt.pointerId);
                PaintDust(pad, cells, meter, evt.localPosition);
            });
            pad.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!pad.HasPointerCapture(evt.pointerId)) return;
                PaintDust(pad, cells, meter, evt.localPosition);
            });
            pad.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (pad.HasPointerCapture(evt.pointerId))
                    pad.ReleasePointer(evt.pointerId);
            });
            root.Add(pad);
            root.Add(meter);

            var row = Bar();
            _forensicCollect = ActionButton("Collect print", () => Collect("ev_print"), true);
            _forensicCollect.SetEnabled(DustPercent >= 85);
            var collect = _forensicCollect;
            row.Add(collect);
            row.Add(ActionButton("Back", () => go(AppScreen.Inspect)));
            root.Add(row);
            _status(DustPercent >= 85 ? "The print can be collected." : "Keep dragging across the latch.");
        }

        public void BuildInventory(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            var hud = ScreenHud();
            hud.Add(HudPill("Back to Desk", () => go(AppScreen.InvestigationHub)));
            hud.Add(Heading("INVENTORY", "Collected evidence"));
            root.Add(hud);
            var scroll = new ScrollView();
            scroll.AddToClassList("inventory-scroll");
            if (_progress.collectedEvidenceIds == null || _progress.collectedEvidenceIds.Length == 0)
            {
                scroll.Add(Body("The inventory is empty. Walk the rooms and extract the devices."));
            }
            else
            {
                foreach (var id in _progress.collectedEvidenceIds)
                {
                    var evidence = _library.FindEvidence(id);
                    if (evidence == null) continue;
                    var card = new VisualElement();
                    card.AddToClassList("evidence-card");
                    var row = new VisualElement();
                    row.AddToClassList("evidence-card-row");
                    row.Add(EvidenceArt.Thumbnail(evidence, "inventory-evidence-art"));
                    var copy = new VisualElement();
                    copy.AddToClassList("evidence-card-copy");
                    var title = new Label(evidence.title + (evidence.redHerring ? " · possible distraction" : ""));
                    title.AddToClassList("card-title");
                    var body = new Label(evidence.description);
                    body.AddToClassList("subtitle");
                    copy.Add(CategoryPill(evidence.kind));
                    copy.Add(title);
                    copy.Add(body);
                    row.Add(copy);
                    card.Add(row);
                    scroll.Add(card);
                }
            }

            foreach (var note in InvestigationRules.TimestampNotes(_progress.collectedEvidenceIds))
            {
                var conflict = new Label(note);
                conflict.AddToClassList("conflict-note");
                scroll.Add(conflict);
            }

            root.Add(scroll);
            _status("Inventory stays with the saved investigation.");
        }

        public void BuildDevice(VisualElement root, Action<AppScreen> go)
        {
            EnsureDevices();
            _devices.Build(root, go);
        }

        public bool SubmitDevicePin(string pin)
        {
            EnsureDevices();
            return _devices.SubmitPin(pin);
        }

        public string DevicePinMessage => _devices == null ? string.Empty : _devices.PinMessage;

        void EnsureDevices()
        {
            if (_devices != null) return;
            _devices = new DigitalDevicesUi(_library, _progress, Collect, _refresh, _persist, _status);
        }

        public void SelectRecord(string recordId)
        {
            _progress.currentRecordId = recordId;
            var record = _library.FindRecord(recordId);
            if (record != null)
            {
                _progress.currentDeviceId = record.deviceId;
                _progress.currentDeviceApp = record.app;
            }
        }

        void OpenLocation(Action<AppScreen> go, string sceneId)
        {
            _progress.currentSceneId = sceneId;
            _zoom = 1f;
            _pan = Vector2.zero;
            go(AppScreen.Location);
        }

        void OpenFirstLocation(Action<AppScreen> go) => OpenLocation(go, "study");

        void OpenDevice(Action<AppScreen> go, string deviceId)
        {
            _progress.currentDeviceId = deviceId;
            _progress.currentRecordId = null;
            _progress.currentDeviceApp = deviceId == "security_pc" ? "CCTV Logs" : "Messages";
            go(AppScreen.Device);
        }

        void OpenDeviceId(Action<AppScreen> go, string deviceId)
        {
            OpenDevice(go, deviceId);
            _refresh();
        }

        public void CollectEvidence(string evidenceId)
        {
            Collect(evidenceId);
        }

        void Collect(string evidenceId)
        {
            var before = _progress.collectedEvidenceIds == null ? 0 : _progress.collectedEvidenceIds.Length;
            _progress.collectedEvidenceIds = InvestigationRules.AddUnique(_progress.collectedEvidenceIds, evidenceId);
            if (_progress.collectedEvidenceIds.Length > before)
                AudioService.PlayLogged();
            _persist();
            var evidence = _library.FindEvidence(evidenceId);
            _status(evidence == null ? "Evidence collected." : "Collected: " + evidence.title);
            _refresh();
        }

        void SetZoom(float zoom, bool rebuildHotspots, Action<AppScreen> go = null)
        {
            var previous = _zoom;
            _zoom = Mathf.Clamp(zoom, 1f, 2.4f);
            if (_zoom <= 1f) _pan = Vector2.zero;
            ApplyTransform();
            if (rebuildHotspots && go != null && VisibilityChanged(previous, _zoom))
            {
                AudioService.PlayPinGlint();
                RebuildHotspots(go);
            }
            _status(_zoom < 1.45f ? "Some marks stay hidden until the view is closer." : "Close view. Hidden marks can be tapped.");
        }

        bool VisibilityChanged(float previous, float next)
        {
            foreach (var hotspot in _library.ActiveCase?.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot == null || hotspot.sceneId != _progress.currentSceneId || !hotspot.hidden) continue;
                var before = InvestigationRules.IsHotspotVisible(hotspot, _progress.collectedEvidenceIds, previous);
                var after = InvestigationRules.IsHotspotVisible(hotspot, _progress.collectedEvidenceIds, next);
                if (before != after) return true;
            }
            return false;
        }

        void RebuildHotspots(Action<AppScreen> go)
        {
            if (_hotspotLayer == null) return;
            _hotspotLayer.Clear();
            foreach (var hotspot in HotspotsFor(_progress.currentSceneId))
            {
                if (!InvestigationRules.IsHotspotVisible(hotspot, _progress.collectedEvidenceIds, _zoom))
                    continue;
                _hotspotLayer.Add(CreatePin(hotspot, go));
            }
        }

        public static VisualElement CreateHotspotPin(HotspotData hotspot, bool collected)
        {
            var pin = new VisualElement { name = "pin-" + hotspot.id };
            pin.AddToClassList("hotspot-pin");
            if (hotspot.hidden) pin.AddToClassList("hotspot-pin-glint");
            if (collected) pin.AddToClassList("hotspot-pin-collected");
            pin.style.left = Length.Percent((hotspot.x + hotspot.width * 0.5f) * 100f);
            pin.style.top = Length.Percent((hotspot.y + hotspot.height * 0.5f) * 100f);
            pin.style.width = 52;
            pin.style.height = 52;
            pin.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

            var reticle = new VisualElement();
            reticle.AddToClassList("hotspot-reticle");
            reticle.pickingMode = PickingMode.Ignore;
            if (collected)
            {
                var check = new Label("✓");
                check.AddToClassList("hotspot-check");
                check.pickingMode = PickingMode.Ignore;
                reticle.Add(check);
            }

            pin.Add(reticle);
            return pin;
        }

        VisualElement CreatePin(HotspotData hotspot, Action<AppScreen> go)
        {
            var captured = hotspot;
            var collected = InvestigationRules.Contains(_progress.collectedEvidenceIds, captured.evidenceId);
            var pin = CreateHotspotPin(captured, collected);
            if (_scanActive && !collected) pin.AddToClassList("hotspot-pin-scan");
            pin.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            pin.RegisterCallback<ClickEvent>(_ =>
            {
                _progress.currentHotspotId = captured.id;
                go(AppScreen.Inspect);
            });
            if (!collected && !UiTransitionHelper.ReducedMotion)
            {
                pin.schedule.Execute(() =>
                {
                    pin.ToggleInClassList("hotspot-pin-pulse");
                }).Every(700);
            }

            return pin;
        }

        void UpdatePinch(Action<AppScreen> go)
        {
            if (!EnhancedTouchSupport.enabled || Touch.activeTouches.Count < 2)
            {
                _pinchStart = 0f;
                return;
            }
            var a = Touch.activeTouches[0].screenPosition;
            var b = Touch.activeTouches[1].screenPosition;
            var distance = Vector2.Distance(a, b);
            if (_pinchStart <= 0f)
            {
                _pinchStart = distance;
                _zoomStart = _zoom;
                return;
            }

            var next = Mathf.Clamp(_zoomStart * (distance / Mathf.Max(1f, _pinchStart)), 1f, 2.4f);
            if (Mathf.Abs(next - _zoom) < 0.04f) return;
            SetZoom(next, true, go);
        }

        void ApplyTransform()
        {
            if (_canvas == null) return;
            _canvas.style.scale = new Scale(new Vector3(_zoom, _zoom, 1f));
            _canvas.style.translate = new Translate(_pan.x, _pan.y);
            _canvas.style.transformOrigin = new TransformOrigin(Length.Percent(0), Length.Percent(0));
        }

        void PaintDust(VisualElement pad, VisualElement[] cells, Label meter, Vector2 local)
        {
            var width = Mathf.Max(1f, pad.resolvedStyle.width);
            var height = Mathf.Max(1f, pad.resolvedStyle.height);
            var column = Mathf.Clamp(Mathf.FloorToInt(local.x / width * DustColumns), 0, DustColumns - 1);
            var row = Mathf.Clamp(Mathf.FloorToInt(local.y / height * DustRows), 0, DustRows - 1);
            var index = row * DustColumns + column;
            _dustCells[index] = true;
            cells[index].AddToClassList("forensic-cell-dusted");
            meter.text = "Dusting " + DustPercent + "%";
            if (_forensicCollect != null)
                _forensicCollect.SetEnabled(DustPercent >= 85);
            _status(DustPercent >= 85 ? "The print can be collected." : "Keep dragging across the latch.");
        }

        static bool NoteTouches(string note, DeviceRecord record)
        {
            if (record == null || string.IsNullOrWhiteSpace(note)) return false;
            if (record.evidenceId == "ev_call" || record.evidenceId == "ev_place") return note.Contains("21:18") || note.Contains("21:22");
            if (record.evidenceId == "ev_cctv" || record.evidenceId == "ev_photo" || record.evidenceId == "ev_cctv_note")
                return note.Contains("camera") || note.Contains("21:31") || note.Contains("sill");
            return false;
        }

        IEnumerable<string> AppsFor(DeviceData device)
        {
            var apps = new List<string>();
            foreach (var record in RecordsFor(device.id, null))
            {
                if (!apps.Contains(record.app))
                    apps.Add(record.app);
            }
            return apps;
        }

        IEnumerable<HotspotData> HotspotsFor(string sceneId)
        {
            foreach (var hotspot in _library.ActiveCase?.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot != null && hotspot.sceneId == sceneId)
                    yield return hotspot;
            }
        }

        IEnumerable<DeviceRecord> RecordsFor(string deviceId, string app)
        {
            foreach (var record in _library.ActiveCase?.records ?? Array.Empty<DeviceRecord>())
            {
                if (record == null || record.deviceId != deviceId) continue;
                if (!string.IsNullOrWhiteSpace(app) && record.app != app) continue;
                yield return record;
            }
        }

        SceneData FindScene(string id)
        {
            foreach (var scene in _library.ActiveCase?.scenes ?? Array.Empty<SceneData>())
            {
                if (scene != null && scene.id == id) return scene;
            }
            return null;
        }

        DeviceData FindDevice(string id) => _library.FindDevice(id) ?? _library.FindDevice("phone_marcus");

        static int Count(string[] items) => items == null ? 0 : items.Length;

        static VisualElement Heading(string kicker, string title)
        {
            var box = new VisualElement();
            var k = new Label(kicker);
            k.AddToClassList("kicker");
            var t = new Label(title);
            t.AddToClassList("investigation-title");
            box.Add(k);
            box.Add(t);
            return box;
        }

        static Label Body(string text)
        {
            var label = new Label(text);
            label.AddToClassList("subtitle");
            return label;
        }

        static VisualElement Bar()
        {
            var row = new VisualElement();
            row.AddToClassList("row");
            return row;
        }

        static Button ActionButton(string text, Action action, bool primary = false)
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

        static Button HudPill(string text, Action action)
        {
            var button = new Button(() =>
            {
                AudioService.PlayTap();
                action?.Invoke();
            }) { text = text };
            button.AddToClassList("hud-pill");
            return button;
        }

        static VisualElement ScreenHud()
        {
            var hud = new VisualElement();
            hud.AddToClassList("screen-hud");
            return hud;
        }

        static Label CategoryPill(EvidenceKind kind)
        {
            var label = new Label(CategoryName(kind));
            label.AddToClassList("category-pill");
            return label;
        }

        static string CategoryName(EvidenceKind kind)
        {
            switch (kind)
            {
                case EvidenceKind.Digital:
                    return "Digital";
                case EvidenceKind.Forensic:
                    return "Forensic";
                case EvidenceKind.Document:
                    return "Document";
                case EvidenceKind.Testimony:
                    return "Testimony";
                default:
                    return "Physical";
            }
        }
    }
}
