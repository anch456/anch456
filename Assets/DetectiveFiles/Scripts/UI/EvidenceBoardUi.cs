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
    public sealed class EvidenceBoardUi
    {
        const float CardWidth = 0.18f;
        const float CardHeight = 0.22f;
        const float MinZoom = 0.7f;
        const float MaxZoom = 1.8f;

        readonly CaseLibrary _library;
        readonly PlayerProgress _progress;
        readonly Action<string> _status;
        readonly Action _refresh;
        readonly Action _persist;

        readonly Dictionary<string, VisualElement> _cards = new Dictionary<string, VisualElement>();
        VisualElement _surface;
        VisualElement _lineLayer;
        VisualElement _cardLayer;
        Label _progressPill;
        Button _connectToggle;
        string _selectedNodeId;
        string _inspectNodeId;
        bool _connectMode;
        string _bannerText;
        string _dismissal;
        float _zoom = 1f;
        Vector2 _pan;
        bool _panning;
        Vector2 _panPointerStart;
        Vector2 _panStart;
        string _draggingNodeId;
        Vector2 _dragPointerStart;
        Vector2 _dragNodeStart;
        int _dragPointerId = -1;

        public EvidenceBoardUi(CaseLibrary library, PlayerProgress progress, Action<string> status, Action refresh, Action persist)
        {
            _library = library;
            _progress = progress;
            _status = status;
            _refresh = refresh;
            _persist = persist;
        }

        public int VerifiedCount => _progress?.verifiedBoardConnectionIds?.Length ?? 0;
        public int WrongLinkCount => _progress == null ? 0 : _progress.wrongBoardLinkCount;
        public bool ConnectMode => _connectMode;
        public string SelectedNodeId => _selectedNodeId;
        public string InspectedNodeId => _inspectNodeId;
        public int VisibleCardCount => _cards.Count;
        public bool HasVerifiedLine(string connectionId) => InvestigationRules.Contains(_progress?.verifiedBoardConnectionIds, connectionId);

        public void Build(VisualElement root, Action<AppScreen> go)
        {
            root.AddToClassList("investigation-screen");
            root.AddToClassList("board-screen");
            SaveService.Normalize(_progress);

            var hud = new VisualElement { name = "board-hud" };
            hud.AddToClassList("board-hud");
            hud.Add(ActionButton("Back to Desk", () =>
            {
                ClearTransient();
                go(AppScreen.InvestigationHub);
            }));

            _progressPill = new Label(ProgressText());
            _progressPill.name = "board-progress";
            _progressPill.AddToClassList("board-progress");
            hud.Add(_progressPill);

            _connectToggle = ActionButton(_connectMode ? "Connect Mode On" : "Connect Mode", ToggleConnectMode);
            _connectToggle.name = "connect-mode";
            _connectToggle.EnableInClassList("board-connect-on", _connectMode);
            hud.Add(_connectToggle);
            hud.Add(ActionButton("Auto-Arrange", AutoArrange));
            hud.Add(ActionButton("+", () => SetZoom(_zoom + 0.15f)));
            hud.Add(ActionButton("-", () => SetZoom(_zoom - 0.15f)));
            hud.Add(ActionButton("Reset View", ResetView));
            root.Add(hud);

            var viewport = new VisualElement { name = "board-viewport" };
            viewport.AddToClassList("board-viewport");
            viewport.RegisterCallback<PointerDownEvent>(OnViewportDown);
            viewport.RegisterCallback<PointerMoveEvent>(OnViewportMove);
            viewport.RegisterCallback<PointerUpEvent>(OnViewportUp);
            viewport.RegisterCallback<PointerCancelEvent>(evt => EndPan());
            viewport.RegisterCallback<WheelEvent>(OnWheel);

            _surface = new VisualElement { name = "board-surface" };
            _surface.AddToClassList("board-surface");
            _surface.pickingMode = PickingMode.Ignore;
            var grid = new VisualElement { name = "board-grid" };
            grid.AddToClassList("board-grid");
            grid.pickingMode = PickingMode.Ignore;
            grid.generateVisualContent += DrawGrid;
            _surface.Add(grid);

            _lineLayer = new VisualElement { name = "board-lines" };
            _lineLayer.AddToClassList("board-lines");
            _lineLayer.pickingMode = PickingMode.Ignore;
            _lineLayer.style.position = Position.Absolute;
            _lineLayer.style.left = 0;
            _lineLayer.style.top = 0;
            _lineLayer.style.right = 0;
            _lineLayer.style.bottom = 0;
            _lineLayer.generateVisualContent += DrawLines;
            _surface.Add(_lineLayer);

            _cardLayer = new VisualElement { name = "board-cards" };
            _cardLayer.AddToClassList("board-cards");
            _cardLayer.pickingMode = PickingMode.Ignore;
            _surface.Add(_cardLayer);
            viewport.Add(_surface);
            root.Add(viewport);

            if (!string.IsNullOrWhiteSpace(_bannerText))
            {
                var banner = new VisualElement { name = "board-banner" };
                banner.AddToClassList("board-banner");
                var title = new Label("CONNECTION VERIFIED");
                title.AddToClassList("board-banner-title");
                var copy = new Label(_bannerText) { name = "board-banner-copy" };
                copy.AddToClassList("board-banner-copy");
                banner.Add(title);
                banner.Add(copy);
                root.Add(banner);
            }

            if (!string.IsNullOrWhiteSpace(_dismissal))
            {
                var dismissal = new Label(_dismissal) { name = "board-dismissal" };
                dismissal.AddToClassList("board-dismissal");
                root.Add(dismissal);
            }

            if (!string.IsNullOrWhiteSpace(_inspectNodeId))
                root.Add(Inspector());

            viewport.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                LayoutCards();
                _lineLayer.MarkDirtyRepaint();
            });
            LayoutCards();
            var visible = EvidenceBoardService.GetVisibleNodes(_library.ActiveCase, _progress).Count;
            var total = _library.ActiveCase?.boardNodes?.Length ?? 0;
            if (visible < total)
            {
                var guide = new Label("Some pins stay in the drawer until you collect the matching clue or break the matching claim.");
                guide.AddToClassList("lead-copy");
                root.Add(guide);
            }
            else if (VerifiedCount == 0)
            {
                var guide = new Label("Turn on Connect Mode and pin two cards that belong to the same hour.");
                guide.AddToClassList("lead-copy");
                root.Add(guide);
            }

            _status(ProgressText());
        }

        public bool TryConnectForTest(string nodeAId, string nodeBId)
        {
            return ApplyConnection(nodeAId, nodeBId);
        }

        public bool SelectCardForTest(string nodeId)
        {
            var node = FindNode(nodeId);
            if (node == null) return false;
            HandleCardTap(node);
            return true;
        }

        public void SetConnectModeForTest(bool enabled)
        {
            _connectMode = enabled;
            _selectedNodeId = null;
        }

        void ToggleConnectMode()
        {
            _connectMode = !_connectMode;
            _selectedNodeId = null;
            _inspectNodeId = null;
            _dismissal = null;
            _refresh();
        }

        void AutoArrange()
        {
            EvidenceBoardService.ResetNodePositions(_progress);
            foreach (var node in VisibleNodes())
            {
                if (node == null) continue;
                EvidenceBoardService.SetNodePosition(_progress, node.id, node.defaultX, node.defaultY);
            }

            _persist();
            LayoutCards();
            _lineLayer.MarkDirtyRepaint();
            _status("Cards returned to the printed layout.");
        }

        void ResetView()
        {
            _zoom = 1f;
            _pan = Vector2.zero;
            ApplySurfaceTransform();
        }

        void SetZoom(float value)
        {
            _zoom = Mathf.Clamp(value, MinZoom, MaxZoom);
            ApplySurfaceTransform();
        }

        void ApplySurfaceTransform()
        {
            if (_surface == null) return;
            _surface.style.translate = new Translate(_pan.x, _pan.y);
            _surface.style.scale = new Scale(new Vector2(_zoom, _zoom));
            _lineLayer?.MarkDirtyRepaint();
        }

        void LayoutCards()
        {
            _cardLayer.Clear();
            _cards.Clear();
            var size = SurfaceSize();
            foreach (var node in VisibleNodes())
            {
                if (node == null) continue;
                var card = BuildCard(node, size);
                _cards[node.id] = card;
                _cardLayer.Add(card);
            }

            PlaceLineLabels(size);
            _lineLayer.MarkDirtyRepaint();
        }

        void RebuildLineLabels()
        {
            if (_lineLayer == null) return;
            var stale = new List<VisualElement>();
            foreach (var child in _lineLayer.Children())
            {
                if (child.name != null && child.name.StartsWith("board-line-label-"))
                    stale.Add(child);
            }
            foreach (var child in stale)
                child.RemoveFromHierarchy();
            PlaceLineLabels(SurfaceSize());
        }

        VisualElement BuildCard(BoardNodeData node, Vector2 size)
        {
            var captured = node;
            var card = new VisualElement { name = "board-card-" + node.id };
            card.AddToClassList("board-card");
            card.AddToClassList(CardClass(node.nodeType));
            if (_selectedNodeId == node.id)
                card.AddToClassList("board-card-selected");
            if (_inspectNodeId == node.id)
                card.AddToClassList("board-card-open");

            var pin = new VisualElement();
            pin.AddToClassList("board-pin");
            card.Add(pin);

            if (node.nodeType == BoardNodeType.Suspect)
            {
                var portrait = new VisualElement { name = "board-portrait-" + node.id };
                portrait.AddToClassList("board-portrait");
                portrait.pickingMode = PickingMode.Ignore;
                var texture = LoadPortrait(FindSuspect(node.referenceId));
                if (texture != null)
                {
                    portrait.style.backgroundImage = new StyleBackground(texture);
                    portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                    portrait.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
                    portrait.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                    portrait.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top);
                    portrait.style.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
                }
                card.Add(portrait);
            }
            else
            {
                var badge = new Label(BadgeText(node));
                badge.AddToClassList("board-badge");
                badge.pickingMode = PickingMode.Ignore;
                card.Add(badge);
            }

            var title = new Label(CardTitle(node));
            title.AddToClassList("board-card-title");
            title.pickingMode = PickingMode.Ignore;
            card.Add(title);

            var summary = new Label(CardSummary(node));
            summary.AddToClassList("board-card-summary");
            summary.pickingMode = PickingMode.Ignore;
            card.Add(summary);

            var link = new Button(() => BeginLink(captured)) { text = "Link", name = "board-link-" + node.id };
            link.AddToClassList("board-link");
            card.Add(link);

            PlaceCard(card, node, size);
            card.RegisterCallback<PointerDownEvent>(evt => OnCardDown(evt, captured));
            card.RegisterCallback<PointerMoveEvent>(evt => OnCardMove(evt, captured));
            card.RegisterCallback<PointerUpEvent>(evt => OnCardUp(evt, captured));
            return card;
        }

        void PlaceCard(VisualElement card, BoardNodeData node, Vector2 size)
        {
            var position = PositionOf(node);
            card.style.left = position.x * size.x;
            card.style.top = position.y * size.y;
            card.style.width = CardWidth * size.x;
            card.style.height = CardHeight * size.y;
        }

        void PlaceLineLabels(Vector2 size)
        {
            foreach (var connection in VerifiedConnections())
            {
                var a = PositionOf(FindNode(connection.nodeAId));
                var b = PositionOf(FindNode(connection.nodeBId));
                var pill = new Label(connection.label) { name = "board-line-label-" + connection.id };
                pill.AddToClassList("board-line-label");
                pill.pickingMode = PickingMode.Ignore;
                pill.style.left = ((a.x + b.x) * 0.5f) * size.x - 54;
                pill.style.top = ((a.y + b.y) * 0.5f) * size.y - 12;
                _lineLayer.Add(pill);
            }
        }

        void DrawGrid(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var size = SurfaceSize();
            painter.strokeColor = new Color(0.32f, 0.26f, 0.20f, 0.45f);
            painter.lineWidth = 1f;
            const float step = 48f;
            for (var x = 0f; x <= size.x; x += step)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, 0f));
                painter.LineTo(new Vector2(x, size.y));
                painter.Stroke();
            }

            for (var y = 0f; y <= size.y; y += step)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(0f, y));
                painter.LineTo(new Vector2(size.x, y));
                painter.Stroke();
            }
        }

        void DrawLines(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            var size = SurfaceSize();
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            foreach (var connection in VerifiedConnections())
            {
                var a = PositionOf(FindNode(connection.nodeAId));
                var b = PositionOf(FindNode(connection.nodeBId));
                var start = Center(a, size);
                var end = Center(b, size);
                painter.strokeColor = new Color(0.64f, 0.33f, 0.30f, 0.95f);
                painter.lineWidth = 5f;
                painter.BeginPath();
                painter.MoveTo(start);
                painter.LineTo(end);
                painter.Stroke();
                painter.strokeColor = new Color(0.83f, 0.66f, 0.34f, 0.85f);
                painter.lineWidth = 1.6f;
                painter.BeginPath();
                painter.MoveTo(start);
                painter.LineTo(end);
                painter.Stroke();
            }
        }

        static Vector2 Center(Vector2 normalized, Vector2 size)
        {
            return new Vector2((normalized.x + CardWidth * 0.5f) * size.x, (normalized.y + CardHeight * 0.5f) * size.y);
        }

        void OnCardDown(PointerDownEvent evt, BoardNodeData node)
        {
            if (evt.button != 0) return;
            _draggingNodeId = node.id;
            _dragPointerId = evt.pointerId;
            _dragPointerStart = evt.position;
            _dragNodeStart = PositionOf(node);
            evt.currentTarget.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        void OnCardMove(PointerMoveEvent evt, BoardNodeData node)
        {
            if (_draggingNodeId != node.id || _dragPointerId != evt.pointerId) return;
            var size = SurfaceSize();
            if (size.x <= 1f || size.y <= 1f) return;
            var delta = ((Vector2)evt.position - _dragPointerStart) / (_zoom <= 0.01f ? 1f : _zoom);
            var next = new Vector2(
                Mathf.Clamp(_dragNodeStart.x + delta.x / size.x, 0.02f, 0.80f),
                Mathf.Clamp(_dragNodeStart.y + delta.y / size.y, 0.02f, 0.76f));
            EvidenceBoardService.SetNodePosition(_progress, node.id, next.x, next.y);
            if (_cards.TryGetValue(node.id, out var card))
                PlaceCard(card, node, size);
            RebuildLineLabels();
            _lineLayer.MarkDirtyRepaint();
            evt.StopPropagation();
        }

        void OnCardUp(PointerUpEvent evt, BoardNodeData node)
        {
            if (_draggingNodeId != node.id) return;
            var moved = Vector2.Distance((Vector2)evt.position, _dragPointerStart) > 8f;
            evt.currentTarget.ReleasePointer(evt.pointerId);
            _draggingNodeId = null;
            _dragPointerId = -1;
            if (moved)
            {
                _persist();
            }
            else
            {
                HandleCardTap(node);
            }

            evt.StopPropagation();
        }

        void BeginLink(BoardNodeData node)
        {
            _connectMode = true;
            HandleCardTap(node);
        }

        void HandleCardTap(BoardNodeData node)
        {
            if (_connectMode)
            {
                if (string.IsNullOrWhiteSpace(_selectedNodeId) || _selectedNodeId == node.id)
                {
                    _selectedNodeId = node.id;
                    _inspectNodeId = null;
                    _dismissal = null;
                    _refresh();
                    return;
                }

                ApplyConnection(_selectedNodeId, node.id);
                return;
            }

            _inspectNodeId = node.id;
            _selectedNodeId = null;
            _refresh();
        }

        bool ApplyConnection(string nodeAId, string nodeBId)
        {
            var result = EvidenceBoardService.TryConnectNodes(_library.ActiveCase, _progress, nodeAId, nodeBId);
            _selectedNodeId = null;
            if (result.Success)
            {
                _dismissal = null;
                _bannerText = result.Response;
                _inspectNodeId = null;
                _status(result.Connection?.label ?? "Connection verified.");
            }
            else
            {
                _bannerText = null;
                _dismissal = result.Response;
                if (_cards.TryGetValue(nodeAId, out var a))
                    a.AddToClassList("board-card-flash");
                if (_cards.TryGetValue(nodeBId, out var b))
                    b.AddToClassList("board-card-flash");
                _status(result.Response);
            }

            _persist();
            _refresh();
            return result.Success;
        }

        void OnViewportDown(PointerDownEvent evt)
        {
            if (evt.button != 0 || _draggingNodeId != null) return;
            _panning = true;
            _panPointerStart = evt.position;
            _panStart = _pan;
            evt.currentTarget.CapturePointer(evt.pointerId);
        }

        void OnViewportMove(PointerMoveEvent evt)
        {
            if (!_panning) return;
            _pan = _panStart + ((Vector2)evt.position - _panPointerStart);
            ApplySurfaceTransform();
        }

        void OnViewportUp(PointerUpEvent evt)
        {
            if (!_panning) return;
            evt.currentTarget.ReleasePointer(evt.pointerId);
            EndPan();
        }

        void EndPan()
        {
            _panning = false;
        }

        void OnWheel(WheelEvent evt)
        {
            SetZoom(_zoom + (evt.delta.y < 0 ? 0.08f : -0.08f));
            evt.StopPropagation();
        }

        VisualElement Inspector()
        {
            var node = FindNode(_inspectNodeId);
            var wrap = new VisualElement { name = "board-inspector" };
            wrap.AddToClassList("board-inspector");
            wrap.Add(new Label(CardTitle(node)) { name = "board-inspector-title" });
            var notes = new Label(InspectorNotes(node));
            notes.AddToClassList("board-inspector-notes");
            wrap.Add(notes);

            var links = VerifiedLinksFor(_inspectNodeId);
            if (links.Count == 0)
            {
                wrap.Add(new Label("No verified strings on this card yet."));
            }
            else
            {
                foreach (var connection in links)
                {
                    var line = new Label(connection.label + " — " + connection.explanation);
                    line.AddToClassList("board-inspector-link");
                    wrap.Add(line);
                }
            }

            return wrap;
        }

        string InspectorNotes(BoardNodeData node)
        {
            if (node == null) return "No notes.";
            var suspect = FindSuspect(node.referenceId);
            if (suspect != null)
                return (suspect.role ?? "Suspect") + ". " + (suspect.alibi ?? suspect.summary ?? string.Empty);
            var evidence = _library.FindEvidence(node.referenceId);
            if (evidence != null)
                return evidence.description ?? evidence.title;
            return string.IsNullOrWhiteSpace(node.subtitle) ? "Insight from the interview." : node.subtitle;
        }

        List<BoardConnectionRule> VerifiedLinksFor(string nodeId)
        {
            var list = new List<BoardConnectionRule>();
            foreach (var connection in VerifiedConnections())
            {
                if (connection.nodeAId == nodeId || connection.nodeBId == nodeId)
                    list.Add(connection);
            }

            return list;
        }

        IEnumerable<BoardConnectionRule> VerifiedConnections()
        {
            foreach (var connection in _library.ActiveCase?.boardConnections ?? Array.Empty<BoardConnectionRule>())
            {
                if (connection == null) continue;
                if (InvestigationRules.Contains(_progress.verifiedBoardConnectionIds, connection.id))
                    yield return connection;
            }
        }

        IEnumerable<BoardNodeData> VisibleNodes()
        {
            return EvidenceBoardService.GetVisibleNodes(_library.ActiveCase, _progress);
        }

        Vector2 PositionOf(BoardNodeData node)
        {
            if (node == null) return Vector2.zero;
            foreach (var saved in _progress.boardNodePositions ?? Array.Empty<BoardNodePosition>())
            {
                if (saved != null && saved.nodeId == node.id)
                    return new Vector2(saved.x, saved.y);
            }

            return new Vector2(node.defaultX, node.defaultY);
        }

        BoardNodeData FindNode(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId) || _library.ActiveCase?.boardNodes == null) return null;
            foreach (var node in _library.ActiveCase.boardNodes)
            {
                if (node != null && node.id == nodeId) return node;
            }

            return null;
        }

        SuspectData FindSuspect(string suspectId)
        {
            if (string.IsNullOrWhiteSpace(suspectId) || _library.ActiveCase?.suspects == null) return null;
            foreach (var suspect in _library.ActiveCase.suspects)
            {
                if (suspect != null && (suspect.id == suspectId)) return suspect;
            }

            return null;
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

        string CardTitle(BoardNodeData node)
        {
            if (node == null) return "Card";
            var suspect = FindSuspect(node.referenceId);
            if (suspect != null)
                return string.IsNullOrWhiteSpace(suspect.fullName) ? suspect.displayName : suspect.fullName;
            if (!string.IsNullOrWhiteSpace(node.title)) return node.title;
            var evidence = _library.FindEvidence(node.referenceId);
            return evidence?.title ?? node.id;
        }

        string CardSummary(BoardNodeData node)
        {
            if (node == null) return string.Empty;
            var suspect = FindSuspect(node.referenceId);
            if (suspect != null) return suspect.role ?? "Suspect";
            if (!string.IsNullOrWhiteSpace(node.subtitle)) return node.subtitle;
            var evidence = _library.FindEvidence(node.referenceId);
            return evidence == null ? string.Empty : Snippet(evidence.description);
        }

        string BadgeText(BoardNodeData node)
        {
            if (node == null) return "Note";
            switch (node.nodeType)
            {
                case BoardNodeType.Evidence:
                    return EvidenceKindName(node);
                case BoardNodeType.Document:
                    return "Document";
                case BoardNodeType.Motive:
                    return "Motive";
                case BoardNodeType.TimelineClue:
                    return "Timeline";
                default:
                    return "Suspect";
            }
        }

        string EvidenceKindName(BoardNodeData node)
        {
            var evidence = _library.FindEvidence(node.referenceId);
            if (evidence == null) return "Evidence";
            switch (evidence.kind)
            {
                case EvidenceKind.Digital:
                    return "Digital";
                case EvidenceKind.Document:
                    return "Document";
                default:
                    return "Physical";
            }
        }

        static string CardClass(BoardNodeType type)
        {
            switch (type)
            {
                case BoardNodeType.Suspect:
                    return "board-card-suspect";
                case BoardNodeType.Document:
                    return "board-card-document";
                case BoardNodeType.Motive:
                    return "board-card-motive";
                case BoardNodeType.TimelineClue:
                    return "board-card-timeline";
                default:
                    return "board-card-evidence";
            }
        }

        Vector2 SurfaceSize()
        {
            if (_surface == null) return new Vector2(1600f, 900f);
            var rect = _surface.contentRect;
            if (rect.width > 8f && rect.height > 8f) return rect.size;
            var parent = _surface.parent?.contentRect ?? default;
            if (parent.width > 8f && parent.height > 8f) return parent.size;
            return new Vector2(1600f, 900f);
        }

        string ProgressText()
        {
            var total = _library.ActiveCase?.boardConnections?.Length ?? 0;
            return VerifiedCount + " / " + total + " Connections Verified";
        }

        static string Snippet(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            return text.Length <= 56 ? text : text.Substring(0, 53) + "...";
        }

        void ClearTransient()
        {
            _selectedNodeId = null;
            _inspectNodeId = null;
            _bannerText = null;
            _dismissal = null;
            _connectMode = false;
        }

        static Button ActionButton(string text, Action action)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("menu-button");
            button.AddToClassList("board-hud-button");
            return button;
        }
    }
}
