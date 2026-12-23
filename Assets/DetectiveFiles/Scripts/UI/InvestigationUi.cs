using System;
using System.Collections.Generic;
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
        float _inspectAngle;
        float _dust;

        public InvestigationUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
        }

        public void BuildHub(VisualElement root, Action<AppScreen> go)
        {
            root.Add(Heading("INVESTIGATION", _library.ActiveCase?.title ?? "Desk overview"));
            root.Add(Body("Search the three locations, inspect objects, and extract records from the phone and security computer. Suspect interviews, the evidence board, and the timeline stay closed until those phases."));
            var row = Bar();
            row.Add(ActionButton("Locations", () => OpenFirstLocation(go), true));
            row.Add(ActionButton("Inventory", () => go(AppScreen.Inventory)));
            row.Add(ActionButton("Devices", () => OpenDevice(go, "phone_marcus")));
            root.Add(row);

            if (_library.ActiveCase?.scenes != null)
            {
                foreach (var scene in _library.ActiveCase.scenes)
                {
                    if (scene == null) continue;
                    var captured = scene;
                    root.Add(ActionButton(captured.displayName, () =>
                    {
                        _progress.currentSceneId = captured.id;
                        _zoom = 1f;
                        _pan = Vector2.zero;
                        go(AppScreen.Location);
                    }));
                }
            }

            root.Add(Locked("Suspects — locked until interrogation is installed"));
            root.Add(Locked("Evidence board — locked until board review is installed"));
            root.Add(Locked("Timeline — locked until reconstruction is installed"));
            _status("Collected evidence: " + Count(_progress.collectedEvidenceIds));
        }

        public void BuildLocation(VisualElement root, Action<AppScreen> go)
        {
            var scene = FindScene(_progress.currentSceneId) ?? FindScene("study");
            _progress.currentSceneId = scene.id;
            root.Add(Heading("LOCATION", scene.displayName));
            root.Add(Body(scene.summary + " Drag to pan. Pinch or use the zoom buttons. Hidden marks appear when you look closer."));

            var stage = new VisualElement();
            stage.AddToClassList("scene-stage");
            var canvas = new VisualElement();
            canvas.AddToClassList("scene-canvas");
            canvas.style.backgroundColor = SceneColor(scene.id);
            ApplyTransform(canvas);

            foreach (var hotspot in HotspotsFor(scene.id))
            {
                if (!InvestigationRules.IsHotspotVisible(hotspot, _progress.collectedEvidenceIds, _zoom))
                    continue;
                var captured = hotspot;
                var mark = new Label(captured.label);
                mark.AddToClassList("hotspot");
                if (captured.hidden) mark.AddToClassList("hotspot-hidden");
                mark.style.left = captured.x * 1400f;
                mark.style.top = captured.y * 780f;
                mark.style.width = captured.width * 1400f;
                mark.style.height = captured.height * 780f;
                mark.RegisterCallback<ClickEvent>(_ =>
                {
                    _progress.currentHotspotId = captured.id;
                    go(AppScreen.Inspect);
                });
                canvas.Add(mark);
            }

            stage.Add(canvas);
            stage.RegisterCallback<PointerDownEvent>(evt =>
            {
                _dragging = true;
                _dragStart = evt.position;
                _panStart = _pan;
                stage.CapturePointer(evt.pointerId);
            });
            stage.RegisterCallback<PointerMoveEvent>(evt =>
            {
                UpdatePinch();
                if (!_dragging || !stage.HasPointerCapture(evt.pointerId)) return;
                var delta = (Vector2)evt.position - _dragStart;
                if (delta.sqrMagnitude < 16f) return;
                _pan = _panStart + delta;
                ApplyTransform(canvas);
            });
            stage.RegisterCallback<PointerUpEvent>(evt =>
            {
                _dragging = false;
                if (stage.HasPointerCapture(evt.pointerId))
                    stage.ReleasePointer(evt.pointerId);
            });
            stage.schedule.Execute(UpdatePinch).Every(50);
            root.Add(stage);

            var zoomRow = Bar();
            zoomRow.Add(ActionButton("Zoom in", () => { _zoom = Mathf.Min(2.4f, _zoom + 0.25f); _refresh(); }));
            zoomRow.Add(ActionButton("Zoom out", () => { _zoom = Mathf.Max(1f, _zoom - 0.25f); if (_zoom <= 1f) _pan = Vector2.zero; _refresh(); }));
            zoomRow.Add(ActionButton("Desk", () => go(AppScreen.InvestigationHub)));
            root.Add(zoomRow);
            _status(_zoom < 1.45f ? "Some marks stay hidden until the view is closer." : "Close view. Hidden marks can be tapped.");
        }

        public void BuildInspect(VisualElement root, Action<AppScreen> go)
        {
            var hotspot = _library.FindHotspot(_progress.currentHotspotId);
            var evidence = hotspot == null ? null : _library.FindEvidence(hotspot.evidenceId);
            root.Add(Heading("INSPECT", evidence?.title ?? "Object"));
            root.Add(Body(evidence?.description ?? "This object is no longer available."));
            root.Add(Body("Drag sideways on the object to turn it."));

            var item = new Label(evidence?.title ?? "Object");
            item.AddToClassList("inspect-object");
            item.style.rotate = new Rotate(_inspectAngle);
            var turning = false;
            var startX = 0f;
            var startAngle = 0f;
            item.RegisterCallback<PointerDownEvent>(evt =>
            {
                turning = true;
                startX = evt.position.x;
                startAngle = _inspectAngle;
                item.CapturePointer(evt.pointerId);
            });
            item.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!turning) return;
                _inspectAngle = startAngle + (evt.position.x - startX) * 0.4f;
                item.style.rotate = new Rotate(_inspectAngle);
            });
            item.RegisterCallback<PointerUpEvent>(evt =>
            {
                turning = false;
                if (item.HasPointerCapture(evt.pointerId))
                    item.ReleasePointer(evt.pointerId);
            });
            root.Add(item);

            var row = Bar();
            if (evidence != null && !InvestigationRules.Contains(_progress.collectedEvidenceIds, evidence.id))
                row.Add(ActionButton("Collect evidence", () => Collect(evidence.id), true));
            if (hotspot != null && hotspot.forensic)
                row.Add(ActionButton("Forensic dusting", () => go(AppScreen.Forensic)));
            row.Add(ActionButton("Back to location", () => go(AppScreen.Location)));
            root.Add(row);
            _status(evidence != null && evidence.redHerring
                ? "This may be a distraction. Collect it only if you want the record."
                : "Collected items go to the inventory.");
        }

        public void BuildForensic(VisualElement root, Action<AppScreen> go)
        {
            root.Add(Heading("FORENSIC", "Dust the latch"));
            root.Add(Body("Drag across the latch until the dusting is complete. This examination is optional."));
            var meter = new Label("Dusting " + Mathf.RoundToInt(_dust) + "%");
            meter.AddToClassList("inspect-object");
            var start = 0f;
            meter.RegisterCallback<PointerDownEvent>(evt =>
            {
                start = evt.position.x;
                meter.CapturePointer(evt.pointerId);
            });
            meter.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!meter.HasPointerCapture(evt.pointerId)) return;
                _dust = Mathf.Clamp(_dust + Mathf.Abs(evt.position.x - start) * 0.15f, 0f, 100f);
                start = evt.position.x;
                meter.text = "Dusting " + Mathf.RoundToInt(_dust) + "%";
            });
            meter.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (meter.HasPointerCapture(evt.pointerId))
                    meter.ReleasePointer(evt.pointerId);
            });
            root.Add(meter);
            var row = Bar();
            var collect = ActionButton("Collect print", () => Collect("ev_print"), true);
            collect.SetEnabled(_dust >= 100f);
            row.Add(collect);
            row.Add(ActionButton("Back", () => go(AppScreen.Inspect)));
            root.Add(row);
            _status(_dust >= 100f ? "The print can be collected." : "Keep dragging to finish the dusting.");
        }

        public void BuildInventory(VisualElement root, Action<AppScreen> go)
        {
            root.Add(Heading("INVENTORY", "Collected evidence"));
            if (_progress.collectedEvidenceIds == null || _progress.collectedEvidenceIds.Length == 0)
                root.Add(Body("Nothing has been collected yet."));
            else
            {
                foreach (var id in _progress.collectedEvidenceIds)
                {
                    var evidence = _library.FindEvidence(id);
                    if (evidence == null) continue;
                    root.Add(Body(evidence.title + " — " + evidence.description));
                }
            }
            root.Add(ActionButton("Back to desk", () => go(AppScreen.InvestigationHub), true));
            _status("Inventory stays with the saved investigation.");
        }

        public void BuildDevice(VisualElement root, Action<AppScreen> go)
        {
            var device = FindDevice(_progress.currentDeviceId) ?? FindDevice("phone_marcus");
            _progress.currentDeviceId = device.id;
            root.Add(Heading(device.kind == "computer" ? "COMPUTER" : "PHONE", device.displayName));
            root.Add(Body("Open a record, then extract it if it matters. Some files stay locked until another record is collected."));

            var switcher = Bar();
            switcher.Add(ActionButton("Phone", () => OpenDeviceId(go, "phone_marcus")));
            switcher.Add(ActionButton("Computer", () => OpenDeviceId(go, "security_pc")));
            root.Add(switcher);

            foreach (var record in RecordsFor(device.id))
            {
                var captured = record;
                var unlocked = InvestigationRules.IsRecordUnlocked(captured, _progress.collectedEvidenceIds);
                var label = unlocked
                    ? captured.app + " · " + captured.timestamp + " · " + captured.title
                    : captured.app + " · Locked · " + captured.title;
                var button = ActionButton(label, () =>
                {
                    if (!unlocked)
                    {
                        _status("This record unlocks after the related evidence is collected.");
                        return;
                    }
                    _status(captured.timestamp + " — " + captured.body);
                    _progress.currentHotspotId = captured.id;
                });
                button.AddToClassList("record-button");
                root.Add(button);
            }

            var selected = _library.FindRecord(_progress.currentHotspotId);
            if (selected != null && selected.deviceId == device.id && InvestigationRules.IsRecordUnlocked(selected, _progress.collectedEvidenceIds))
            {
                root.Add(Body(selected.timestamp + " — " + selected.body));
                if (!string.IsNullOrWhiteSpace(selected.evidenceId) &&
                    !InvestigationRules.Contains(_progress.collectedEvidenceIds, selected.evidenceId))
                {
                    root.Add(ActionButton("Extract as evidence", () => Collect(selected.evidenceId), true));
                }
            }

            root.Add(ActionButton("Back to desk", () => go(AppScreen.InvestigationHub)));
        }

        void OpenFirstLocation(Action<AppScreen> go)
        {
            _progress.currentSceneId = "study";
            _zoom = 1f;
            _pan = Vector2.zero;
            go(AppScreen.Location);
        }

        void OpenDevice(Action<AppScreen> go, string deviceId)
        {
            _progress.currentDeviceId = deviceId;
            _progress.currentHotspotId = null;
            go(AppScreen.Device);
        }

        void OpenDeviceId(Action<AppScreen> go, string deviceId)
        {
            OpenDevice(go, deviceId);
            _refresh();
        }

        void Collect(string evidenceId)
        {
            _progress.collectedEvidenceIds = InvestigationRules.AddUnique(_progress.collectedEvidenceIds, evidenceId);
            _persist();
            var evidence = _library.FindEvidence(evidenceId);
            _status(evidence == null ? "Evidence collected." : "Collected: " + evidence.title);
            _refresh();
        }

        void UpdatePinch()
        {
            if (!EnhancedTouchSupport.enabled || Touch.activeTouches.Count < 2) return;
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
            if (Mathf.Abs(next - _zoom) < 0.08f) return;
            _zoom = next;
            _refresh();
        }

        void ApplyTransform(VisualElement canvas)
        {
            canvas.style.scale = new Scale(new Vector3(_zoom, _zoom, 1f));
            canvas.style.translate = new Translate(_pan.x, _pan.y);
        }

        IEnumerable<HotspotData> HotspotsFor(string sceneId)
        {
            foreach (var hotspot in _library.ActiveCase?.hotspots ?? Array.Empty<HotspotData>())
            {
                if (hotspot != null && hotspot.sceneId == sceneId)
                    yield return hotspot;
            }
        }

        IEnumerable<DeviceRecord> RecordsFor(string deviceId)
        {
            foreach (var record in _library.ActiveCase?.records ?? Array.Empty<DeviceRecord>())
            {
                if (record != null && record.deviceId == deviceId)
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

        DeviceData FindDevice(string id)
        {
            foreach (var device in _library.ActiveCase?.devices ?? Array.Empty<DeviceData>())
            {
                if (device != null && device.id == id) return device;
            }
            return null;
        }

        static Color SceneColor(string sceneId)
        {
            if (sceneId == "corridor") return new Color(0.16f, 0.18f, 0.2f);
            if (sceneId == "terrace") return new Color(0.12f, 0.17f, 0.2f);
            return new Color(0.15f, 0.14f, 0.13f);
        }

        static int Count(string[] items) => items == null ? 0 : items.Length;

        static VisualElement Heading(string kicker, string title)
        {
            var box = new VisualElement();
            var k = new Label(kicker);
            k.AddToClassList("kicker");
            var t = new Label(title);
            t.AddToClassList("title");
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

        static Label Locked(string text)
        {
            var label = new Label(text);
            label.AddToClassList("locked");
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
            var button = new Button(action) { text = text };
            button.AddToClassList("menu-button");
            if (primary) button.AddToClassList("primary-button");
            return button;
        }
    }
}
