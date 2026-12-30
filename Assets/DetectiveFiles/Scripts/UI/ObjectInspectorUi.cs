using System;
using DetectiveFiles.Data;
using DetectiveFiles.Investigation;
using UnityEngine;
using UnityEngine.UIElements;

namespace DetectiveFiles.UI
{
    public sealed class ObjectInspectorUi
    {
        float _angle;
        float _zoom = 1f;
        Vector2 _offset;
        bool _toolOn;
        string _hotspotId;

        public bool ToolOn => _toolOn;
        public bool ForensicNoteVisible { get; private set; }
        public float Zoom => _zoom;

        public void ResetFor(string hotspotId)
        {
            if (_hotspotId == hotspotId) return;
            _hotspotId = hotspotId;
            _angle = 0f;
            _zoom = 1f;
            _offset = Vector2.zero;
            _toolOn = false;
            ForensicNoteVisible = false;
        }

        public void ToggleTool()
        {
            _toolOn = !_toolOn;
        }

        public VisualElement Build(
            HotspotData hotspot,
            EvidenceData evidence,
            bool collected,
            Action collect,
            Action openDusting,
            Action close,
            Action refresh)
        {
            ResetFor(hotspot?.id);
            ForensicNoteVisible = false;

            var overlay = new VisualElement { name = "object-inspector" };
            overlay.AddToClassList("inspector-overlay");

            var modal = new VisualElement();
            modal.AddToClassList("inspector-modal");

            var title = new Label(evidence?.title ?? hotspot?.label ?? "Object");
            title.AddToClassList("investigation-title");
            modal.Add(title);

            var detail = new Label(InspectText(evidence, false));
            detail.AddToClassList("subtitle");
            detail.name = "inspector-detail";
            modal.Add(detail);

            var stage = new VisualElement { name = "inspector-stage" };
            stage.AddToClassList("inspector-stage");
            var card = new VisualElement();
            card.AddToClassList("evidence-inspect-card");
            var category = new Label(CategoryName(evidence));
            category.AddToClassList("evidence-inspect-category");
            var paper = new VisualElement();
            paper.AddToClassList("evidence-inspect-paper");
            var grid = new VisualElement();
            grid.AddToClassList("evidence-inspect-grid");
            grid.pickingMode = PickingMode.Ignore;
            var item = new Label(InspectFace(evidence, false));
            item.AddToClassList("inspector-object");
            item.name = "inspector-object";
            ApplyItemTransform(item);
            BindInspectDrag(item, detail, evidence);
            var glow = new VisualElement { name = "inspector-glow" };
            glow.AddToClassList("inspector-glow");
            if (_toolOn)
                glow.AddToClassList("inspector-glow-on");
            glow.pickingMode = PickingMode.Ignore;
            paper.Add(grid);
            paper.Add(item);
            paper.Add(glow);
            card.Add(category);
            card.Add(paper);
            stage.Add(card);
            modal.Add(stage);

            var note = new Label { name = "forensic-note" };
            note.AddToClassList("forensic-note");
            if (_toolOn)
            {
                var forensicText = InvestigationRules.ForensicNote(evidence);
                if (string.IsNullOrWhiteSpace(forensicText))
                {
                    note.text = "No hidden forensic detail on this item.";
                }
                else
                {
                    note.text = forensicText;
                    ForensicNoteVisible = true;
                }

                note.AddToClassList("forensic-note-visible");
            }

            modal.Add(note);

            var tools = new VisualElement();
            tools.AddToClassList("inspector-tools");
            tools.Add(Pill("Magnifier / UV Light", () =>
            {
                ToggleTool();
                refresh?.Invoke();
            }, _toolOn));
            tools.Add(Pill("Closer", () =>
            {
                _zoom = Mathf.Clamp(_zoom + 0.25f, 1f, 2.2f);
                refresh?.Invoke();
            }));
            tools.Add(Pill("Wider", () =>
            {
                _zoom = Mathf.Clamp(_zoom - 0.25f, 1f, 2.2f);
                refresh?.Invoke();
            }));
            modal.Add(tools);

            if (collected)
            {
                var stamp = new Label("LOGGED") { name = "logged-stamp" };
                stamp.AddToClassList("logged-stamp");
                modal.Add(stamp);
            }
            else if (evidence != null)
            {
                var collectButton = new Button(collect) { text = "Collect as Evidence" };
                collectButton.AddToClassList("menu-button");
                collectButton.AddToClassList("primary-button");
                collectButton.AddToClassList("inspector-collect");
                modal.Add(collectButton);
            }

            if (hotspot != null && hotspot.forensic && openDusting != null)
            {
                var dust = new Button(openDusting) { text = "Forensic dusting" };
                dust.AddToClassList("menu-button");
                modal.Add(dust);
            }

            var back = new Button(close) { text = "Back to location" };
            back.AddToClassList("menu-button");
            modal.Add(back);

            overlay.Add(modal);
            return overlay;
        }

        void BindInspectDrag(Label item, Label detail, EvidenceData evidence)
        {
            var turning = false;
            var start = Vector2.zero;
            var startAngle = 0f;
            var startOffset = Vector2.zero;
            item.RegisterCallback<PointerDownEvent>(evt =>
            {
                turning = true;
                start = evt.position;
                startAngle = _angle;
                startOffset = _offset;
                item.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            item.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!turning) return;
                var delta = (Vector2)evt.position - start;
                _offset = startOffset + new Vector2(delta.x * 0.25f, delta.y * 0.25f);
                _angle = startAngle + delta.x * 0.45f;
                ApplyItemTransform(item);
                var reverse = InvestigationRules.ReverseSideVisible(_angle);
                item.text = InspectFace(evidence, reverse);
                detail.text = InspectText(evidence, reverse);
            });
            item.RegisterCallback<PointerUpEvent>(evt =>
            {
                turning = false;
                if (item.HasPointerCapture(evt.pointerId))
                    item.ReleasePointer(evt.pointerId);
            });
        }

        void ApplyItemTransform(VisualElement item)
        {
            item.style.translate = new Translate(_offset.x, _offset.y);
            item.style.rotate = new Rotate(_angle);
            item.style.scale = new Scale(new Vector3(_zoom, _zoom, 1f));
        }

        static string InspectText(EvidenceData evidence, bool reverse)
        {
            if (evidence == null) return "This object is no longer available.";
            if (reverse && !string.IsNullOrWhiteSpace(evidence.reverseDescription))
                return evidence.reverseDescription;
            return evidence.description ?? "This object is no longer available.";
        }

        static string InspectFace(EvidenceData evidence, bool reverse)
        {
            if (reverse) return "Reverse side";
            return evidence?.title ?? "Object";
        }

        static Button Pill(string text, Action action, bool active = false)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("hud-pill");
            if (active) button.AddToClassList("hud-pill-active");
            return button;
        }

        static string CategoryName(EvidenceData evidence)
        {
            if (evidence == null) return "Physical";
            switch (evidence.kind)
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
