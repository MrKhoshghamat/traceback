using System.Collections.Generic;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Shows the node graph bottom-to-top: start, branches side by side, boss.
    public sealed class MapScreen : IScreenView
    {
        private const float RowHeight = 430f;
        private const float ConnectorHeight = 56f;

        // The slide reads each node's layout position when it starts, so it waits a frame or two for the layout to settle.
        private const float StartDelay = 0.04f;

        private UiContext _ctx;
        private GameApp _app;
        private int _token;
        private int _revision;

        private TMP_Text _title;
        private TMP_Text _integrity;
        private TMP_Text _hint;
        private readonly List<NodeCard> _cards = new List<NodeCard>();
        private readonly List<Connector> _connectors = new List<Connector>();
        private readonly List<Image> _glows = new List<Image>();
        private bool _animate;
        private RectTransform _integrityRow;
        private Image _integrityIcon;

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;
            TMP_FontAsset font = ctx.Font;
            ContentDb db = _app.Content;

            Root = Ui.Rect("Map", parent);
            Ui.Stretch(Root);
            Ui.VStack(Root, 14, 40);
            _animate = true;
            Root.gameObject.AddComponent<ShowHook>().Shown = () => _animate = true;
            MapPulse pulse = Root.gameObject.AddComponent<MapPulse>();
            pulse.Glows = _glows;

            _title = Ui.Label("Title", Root, font, 68, Theme.Cyan, TextAlignmentOptions.Center);

            _integrityRow = Ui.Rect("IntegrityRow", Root);
            HorizontalLayoutGroup integrityGroup = Ui.HStack(_integrityRow, 16, 0);
            integrityGroup.childForceExpandHeight = false;
            Ui.Size(_integrityRow, -1, 70);
            _integrityIcon = MakeIcon("IntegrityIcon", _integrityRow, NeonIcon.Integrity, 56f, Theme.Cyan);
            _integrity = Ui.Label("Integrity", _integrityRow, font, 42, Theme.Text, TextAlignmentOptions.Center);
            Ui.Size(_integrity, -1, -1, 0, -1);
            _hint = Ui.Label("Hint", Root, font, 34, Theme.Cyan, TextAlignmentOptions.Center);

            var starts = new List<NodeDef>();
            var branches = new List<NodeDef>();
            var bosses = new List<NodeDef>();
            foreach (string id in db.NodeOrder)
            {
                NodeDef node = db.Nodes[id];
                switch (node.Kind)
                {
                    case NodeKind.Start:
                        starts.Add(node);
                        break;
                    case NodeKind.Branch:
                        branches.Add(node);
                        break;
                    default:
                        bosses.Add(node);
                        break;
                }
            }

            // Top to bottom on screen: boss, branches, start.
            BuildRow("BossRow", bosses);
            BuildConnector("BossLink", branches, bosses.Count > 0 ? bosses[0] : null, false);
            BuildRow("BranchRow", branches);
            BuildConnector("StartLink", branches, starts.Count > 0 ? starts[0] : null, true);
            BuildRow("StartRow", starts);
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            Refresh(state);
        }

        public void Relocalize(RunState state)
        {
            Refresh(state);
        }

        private void BuildRow(string name, List<NodeDef> nodes)
        {
            RectTransform row = Ui.Rect(name, Root);
            Ui.HStack(row, 24, 0);
            Ui.Size(row, -1, RowHeight, -1, 1);
            row.GetComponent<LayoutElement>().minHeight = RowHeight - 30f;
            foreach (NodeDef node in nodes)
            {
                var card = new NodeCard(this, row, node);
                _cards.Add(card);
            }
        }

        private void BuildConnector(string name, List<NodeDef> branches, NodeDef other, bool otherIsFrom)
        {
            RectTransform row = Ui.Rect(name, Root);
            Ui.HStack(row, 24, 0);
            Ui.Size(row, -1, ConnectorHeight);
            foreach (NodeDef branch in branches)
            {
                RectTransform slot = Ui.Rect("Slot", row);
                Ui.Size(slot, -1, -1, 1, -1);
                Image bar = Ui.Panel("Bar", slot, Theme.Disabled);
                bar.raycastTarget = false;
                RectTransform barRect = bar.rectTransform;
                barRect.anchorMin = new Vector2(0.5f, 0f);
                barRect.anchorMax = new Vector2(0.5f, 1f);
                barRect.sizeDelta = new Vector2(10f, 0f);
                Image glow = Neon.AddGlow(barRect, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.5f), 12f);
                glow.gameObject.SetActive(false);
                string fromId = otherIsFrom && other != null ? other.Id : branch.Id;
                string toId = otherIsFrom || other == null ? branch.Id : other.Id;
                _connectors.Add(new Connector(fromId, toId, bar, glow));
            }
        }

        private void Refresh(RunState state)
        {
            _token = _app.ScreenToken;
            if (state == null)
            {
                return;
            }

            _revision = state.Revision;
            Localizer loc = _app.Loc;
            ContentDb db = _app.Content;

            loc.Apply(_title, loc.Text("ui.map.title"));
            loc.Apply(_integrity, loc.Text("ui.map.integrity", state.PlayerIntegrity, state.PlayerMaxIntegrity));
            if (loc.IsRtl)
            {
                _integrityIcon.transform.SetAsLastSibling();
            }
            else
            {
                _integrityIcon.transform.SetAsFirstSibling();
            }

            int availableBranches = 0;
            foreach (string id in RunEngine.AvailableNodes(db, state))
            {
                if (db.Nodes[id].Kind == NodeKind.Branch)
                {
                    availableBranches++;
                }
            }

            _hint.gameObject.SetActive(availableBranches >= 2);
            if (availableBranches >= 2)
            {
                loc.Apply(_hint, loc.Text("ui.map.choose_branch"));
            }

            foreach (NodeCard card in _cards)
            {
                card.Refresh(loc, db, RunEngine.GetNodeStatus(db, state, card.NodeId));
            }

            foreach (Connector connector in _connectors)
            {
                NodeStatus from = RunEngine.GetNodeStatus(db, state, connector.FromId);
                NodeStatus to = RunEngine.GetNodeStatus(db, state, connector.ToId);
                bool live = from == NodeStatus.Completed && to == NodeStatus.Available;
                connector.Bar.color = live ? Theme.Cyan
                    : from == NodeStatus.Completed && to == NodeStatus.Completed ? Theme.CyanDim
                    : Theme.Disabled;
                connector.Glow.gameObject.SetActive(live);
            }

            if (_animate)
            {
                _animate = false;
                PlayShowMotion();
            }
        }

        // Nodes rise in from the start node upwards. With motion off this does nothing.
        private void PlayShowMotion()
        {
            if (!Motion.Enabled)
            {
                return;
            }

            for (int i = 0; i < _cards.Count; i++)
            {
                Motion.SlideIn(_cards[_cards.Count - 1 - i].Rect, new Vector2(0f, -70f), 0.3f, StartDelay + 0.05f * i);
            }
        }

        private static Image MakeIcon(string name, RectTransform parent, NeonIcon icon, float size, Color color)
        {
            RectTransform rt = Ui.Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Neon.Icon(icon);
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            Ui.Size(rt, size, size, 0, 0);
            return image;
        }

        private void Breach(string nodeId)
        {
            if (_app.IsCurrent(_token) && !_app.Busy)
            {
                _app.Submit(new SelectNode(_revision, nodeId));
            }
        }

        private sealed class Connector
        {
            public readonly string FromId;
            public readonly string ToId;
            public readonly Image Bar;
            public readonly Image Glow;

            public Connector(string fromId, string toId, Image bar, Image glow)
            {
                FromId = fromId;
                ToId = toId;
                Bar = bar;
                Glow = glow;
            }
        }

        // The only per-frame work on this screen: breathes the glow of the available nodes. It does not run while the screen is hidden.
        private sealed class MapPulse : MonoBehaviour
        {
            private const float Period = 1.6f;
            private const float Low = 0.25f;
            private const float High = 0.6f;

            public List<Image> Glows;

            private void Update()
            {
                if (Glows == null)
                {
                    return;
                }

                float a = Motion.Enabled ? Mathf.Lerp(Low, High, Mathf.PingPong(Time.unscaledTime * 2f / Period, 1f)) : (Low + High) * 0.5f;
                for (int i = 0; i < Glows.Count; i++)
                {
                    Image glow = Glows[i];
                    if (glow != null && glow.gameObject.activeSelf)
                    {
                        Color c = glow.color;
                        c.a = a;
                        glow.color = c;
                    }
                }
            }
        }

        private sealed class NodeCard
        {
            private readonly NodeDef _node;
            private readonly RectTransform _rect;
            private readonly Image _edge;
            private readonly Image _glow;
            private readonly Image _breachGlow;
            private readonly RectTransform _header;
            private readonly Image _icon;
            private readonly TMP_Text _kind;
            private readonly TMP_Text _name;
            private readonly TMP_Text _enemy;
            private readonly RectTransform _statusRow;
            private readonly RectTransform _check;
            private readonly TMP_Text _status;
            private readonly Button _breach;
            private readonly TMP_Text _breachLabel;

            public NodeCard(MapScreen screen, RectTransform row, NodeDef node)
            {
                _node = node;
                TMP_FontAsset font = screen._ctx.Font;

                Image panel = Neon.Panel("Node_" + node.Id, row, Theme.Panel, Theme.Disabled);
                _rect = panel.rectTransform;
                _edge = _rect.Find("Edge").GetComponent<Image>();
                _edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Ui.Size(_rect, 0, -1, 1, 1);
                Ui.VStack(_rect, 4, 20);

                _glow = Neon.AddGlow(_rect, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 22f);
                _glow.gameObject.SetActive(false);
                screen._glows.Add(_glow);

                _header = Ui.Rect("Header", _rect);
                HorizontalLayoutGroup headerGroup = Ui.HStack(_header, 12, 0);
                headerGroup.childForceExpandHeight = false;
                Ui.Size(_header, -1, 56);
                _icon = MakeIcon("Icon", _header, IconFor(node.Kind), 52f, Theme.Cyan);
                _kind = Ui.Label("Kind", _header, font, 30, Theme.TextDim, TextAlignmentOptions.TopLeft);
                Ui.Size(_kind, -1, -1, 1, -1);

                _name = Ui.Label("Name", _rect, font, 44, Theme.Text, TextAlignmentOptions.TopLeft);
                _enemy = Ui.Label("Enemy", _rect, font, 32, Theme.TextDim, TextAlignmentOptions.TopLeft);

                _statusRow = Ui.Rect("StatusRow", _rect);
                HorizontalLayoutGroup statusGroup = Ui.HStack(_statusRow, 12, 0);
                statusGroup.childForceExpandHeight = false;
                Ui.Size(_statusRow, -1, 56);
                _check = BuildCheck(_statusRow);
                _status = Ui.Label("Status", _statusRow, font, 34, Theme.TextDim, TextAlignmentOptions.TopLeft);
                Ui.Size(_status, -1, -1, 1, -1);

                RectTransform gap = Ui.Rect("Gap", _rect);
                Ui.Size(gap, -1, -1, -1, 1);
                string nodeId = node.Id;
                _breach = Ui.Button("Breach", _rect, font, Theme.Cyan, Theme.Navy, 42, () => screen.Breach(nodeId), out _breachLabel);
                _breachGlow = Neon.AddGlow((RectTransform)_breach.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 14f);
            }

            public string NodeId
            {
                get { return _node.Id; }
            }

            public RectTransform Rect
            {
                get { return _rect; }
            }

            // Entry uses Trace (Lock is kept for locked nodes), branches Integrity, the core Attack.
            private static NeonIcon IconFor(NodeKind kind)
            {
                return kind == NodeKind.Start ? NeonIcon.Trace
                    : kind == NodeKind.Branch ? NeonIcon.Integrity
                    : NeonIcon.Attack;
            }

            // A check mark drawn from two bars, so it needs no font glyph.
            private static RectTransform BuildCheck(RectTransform parent)
            {
                RectTransform box = Ui.Rect("Check", parent);
                Ui.Size(box, 40, 40, 0, 0);
                AddBar(box, new Vector2(-8f, -5f), new Vector2(8f, 22f), -45f);
                AddBar(box, new Vector2(7f, 0f), new Vector2(8f, 38f), 45f);
                return box;
            }

            private static void AddBar(RectTransform box, Vector2 position, Vector2 size, float angle)
            {
                RectTransform bar = Ui.Rect("Bar", box);
                bar.anchorMin = new Vector2(0.5f, 0.5f);
                bar.anchorMax = new Vector2(0.5f, 0.5f);
                bar.anchoredPosition = position;
                bar.sizeDelta = size;
                bar.localRotation = Quaternion.Euler(0f, 0f, angle);
                Image image = bar.gameObject.AddComponent<Image>();
                image.color = Theme.Cyan;
                image.raycastTarget = false;
            }

            public void Refresh(Localizer loc, ContentDb db, NodeStatus status)
            {
                string kindKey = _node.Kind == NodeKind.Start ? "ui.node.start"
                    : _node.Kind == NodeKind.Branch ? "ui.node.branch"
                    : "ui.node.boss";
                _kind.alignment = loc.Align(TextAlignmentOptions.TopLeft);
                _name.alignment = loc.Align(TextAlignmentOptions.TopLeft);
                _enemy.alignment = loc.Align(TextAlignmentOptions.TopLeft);
                _status.alignment = loc.Align(TextAlignmentOptions.TopLeft);

                // Icons and check marks sit at the start edge of their row, which is the right edge in right-to-left.
                TextAnchor anchor = loc.IsRtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                _header.GetComponent<HorizontalLayoutGroup>().childAlignment = anchor;
                _statusRow.GetComponent<HorizontalLayoutGroup>().childAlignment = anchor;
                if (loc.IsRtl)
                {
                    _icon.transform.SetAsLastSibling();
                    _check.SetAsLastSibling();
                }
                else
                {
                    _icon.transform.SetAsFirstSibling();
                    _check.SetAsFirstSibling();
                }

                loc.Apply(_kind, loc.Text(kindKey));
                loc.Apply(_name, loc.Text(_node.NameKey));
                EnemyDef enemy;
                loc.Apply(_enemy, db.Enemies.TryGetValue(_node.EnemyId ?? string.Empty, out enemy) ? loc.Text(enemy.NameKey) : string.Empty);

                bool locked = status == NodeStatus.Locked;
                _name.color = locked ? Theme.TextDim : Theme.Text;
                _icon.sprite = Neon.Icon(locked ? NeonIcon.Lock : IconFor(_node.Kind));
                _icon.color = locked ? Theme.TextDim : status == NodeStatus.Completed ? Theme.CyanDim : Theme.Cyan;
                _check.gameObject.SetActive(status == NodeStatus.Completed);
                switch (status)
                {
                    case NodeStatus.Completed:
                        _status.color = Theme.Text;
                        loc.Apply(_status, loc.Text("ui.node.completed"));
                        _edge.color = Theme.CyanDim;
                        break;
                    case NodeStatus.Available:
                        _status.color = Theme.Cyan;
                        loc.Apply(_status, loc.Text("ui.node.available"));
                        _edge.color = Theme.Cyan;
                        break;
                    default:
                        _status.color = Theme.TextDim;
                        loc.Apply(_status, loc.Text("ui.node.locked"));
                        _edge.color = Theme.Disabled;
                        break;
                }

                bool available = status == NodeStatus.Available;
                _glow.gameObject.SetActive(available);
                _breachGlow.gameObject.SetActive(available);
                _breach.gameObject.SetActive(available);
                loc.Apply(_breachLabel, loc.Text("ui.map.enter"));
            }
        }
    }
}
