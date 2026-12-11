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
        private const float RowHeight = 380f;
        private const float ConnectorHeight = 56f;

        private UiContext _ctx;
        private GameApp _app;
        private int _token;
        private int _revision;

        private TMP_Text _title;
        private TMP_Text _integrity;
        private TMP_Text _hint;
        private readonly List<NodeCard> _cards = new List<NodeCard>();
        private readonly List<Connector> _connectors = new List<Connector>();

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;
            TMP_FontAsset font = ctx.Font;
            ContentDb db = _app.Content;

            Root = Ui.Rect("Map", parent);
            Ui.Stretch(Root);
            Ui.VStack(Root, 20, 40);

            _title = Ui.Label("Title", Root, font, 68, Theme.Cyan, TextAlignmentOptions.Center);
            _integrity = Ui.Label("Integrity", Root, font, 42, Theme.Text, TextAlignmentOptions.Center);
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
            BuildConnector("BossLink", branches);
            BuildRow("BranchRow", branches);
            BuildConnector("StartLink", branches);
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
            row.GetComponent<LayoutElement>().minHeight = RowHeight - 60f;
            foreach (NodeDef node in nodes)
            {
                var card = new NodeCard(this, row, node);
                _cards.Add(card);
            }
        }

        private void BuildConnector(string name, List<NodeDef> branches)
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
                _connectors.Add(new Connector(branch.Id, bar));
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
                NodeStatus status = RunEngine.GetNodeStatus(db, state, connector.NodeId);
                connector.Bar.color = status == NodeStatus.Completed ? Theme.CyanDim
                    : status == NodeStatus.Available ? Theme.Cyan
                    : Theme.Disabled;
            }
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
            public readonly string NodeId;
            public readonly Image Bar;

            public Connector(string nodeId, Image bar)
            {
                NodeId = nodeId;
                Bar = bar;
            }
        }

        private sealed class NodeCard
        {
            private readonly NodeDef _node;
            private readonly Outline _outline;
            private readonly TMP_Text _kind;
            private readonly TMP_Text _name;
            private readonly TMP_Text _enemy;
            private readonly TMP_Text _status;
            private readonly Button _breach;
            private readonly TMP_Text _breachLabel;

            public NodeCard(MapScreen screen, RectTransform row, NodeDef node)
            {
                _node = node;
                TMP_FontAsset font = screen._ctx.Font;

                Image panel = Ui.Panel("Node_" + node.Id, row, Theme.Panel);
                RectTransform rect = panel.rectTransform;
                Ui.Size(rect, 0, -1, 1, 1);
                _outline = panel.gameObject.AddComponent<Outline>();
                _outline.effectColor = Theme.Cyan;
                _outline.effectDistance = new Vector2(4f, -4f);
                _outline.enabled = false;
                Ui.VStack(rect, 6, 20);

                _kind = Ui.Label("Kind", rect, font, 30, Theme.TextDim, TextAlignmentOptions.TopLeft);
                _name = Ui.Label("Name", rect, font, 44, Theme.Text, TextAlignmentOptions.TopLeft);
                _enemy = Ui.Label("Enemy", rect, font, 32, Theme.TextDim, TextAlignmentOptions.TopLeft);
                _status = Ui.Label("Status", rect, font, 34, Theme.TextDim, TextAlignmentOptions.TopLeft);
                RectTransform gap = Ui.Rect("Gap", rect);
                Ui.Size(gap, -1, -1, -1, 1);
                string nodeId = node.Id;
                _breach = Ui.Button("Breach", rect, font, Theme.Cyan, Theme.Background, 42, () => screen.Breach(nodeId), out _breachLabel);
            }

            public string NodeId
            {
                get { return _node.Id; }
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

                loc.Apply(_kind, loc.Text(kindKey));
                loc.Apply(_name, loc.Text(_node.NameKey));
                EnemyDef enemy;
                loc.Apply(_enemy, db.Enemies.TryGetValue(_node.EnemyId ?? string.Empty, out enemy) ? loc.Text(enemy.NameKey) : string.Empty);

                bool locked = status == NodeStatus.Locked;
                _name.color = locked ? Theme.TextDim : Theme.Text;
                switch (status)
                {
                    case NodeStatus.Completed:
                        _status.color = Theme.CyanDim;
                        loc.Apply(_status, loc.Text("ui.node.completed"));
                        break;
                    case NodeStatus.Available:
                        _status.color = Theme.Cyan;
                        loc.Apply(_status, loc.Text("ui.node.available"));
                        break;
                    default:
                        _status.color = Theme.Disabled;
                        loc.Apply(_status, loc.Text("ui.node.locked"));
                        break;
                }

                _outline.enabled = status == NodeStatus.Available;
                _breach.gameObject.SetActive(status == NodeStatus.Available);
                loc.Apply(_breachLabel, loc.Text("ui.map.enter"));
            }
        }
    }
}
