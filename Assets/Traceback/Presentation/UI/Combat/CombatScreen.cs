using System.Collections.Generic;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Combat: Trace and Intent on top, enemy and log in the middle, preview, hand and stats at the bottom.
    public sealed class CombatScreen : IScreenView
    {
        private const int LogVisible = 6;
        private const int LogHistoryCap = 400;
        private const int WarningPercent = 70;
        private const int DangerPercent = 90;

        private UiContext _ctx;
        private GameApp _app;
        private int _token;
        private int _revision = -1;
        private RunState _state;
        private int _selected = -1;
        private bool _tutorialDismissed;
        private string _logNodeId;
        private int _logTurn;

        private TutorialOverlay _tutorial;
        private readonly List<GameEvent> _history = new List<GameEvent>();
        private readonly List<HandCard> _hand = new List<HandCard>();
        private readonly TMP_Text[] _logLines = new TMP_Text[LogVisible];

        private RectTransform _traceBox;
        private TMP_Text _traceLabel;
        private Bar _traceBar;
        private TMP_Text _traceWarning;
        private RectTransform _intentRow;
        private TMP_Text _intentLabel;
        private TMP_Text _turnLabel;

        private TMP_Text _enemyName;
        private TMP_Text _enemyIntegrity;
        private Bar _enemyBar;
        private TMP_Text _enemyShield;
        private TMP_Text _logTitle;

        private RectTransform _previewRow;
        private RectTransform _previewPanel;
        private TMP_Text _previewEffects;
        private TMP_Text _previewTrace;
        private TMP_Text _previewStatus;
        private Button _play;
        private TMP_Text _playLabel;
        private RectTransform _handContent;
        private RectTransform _statsRow;
        private RectTransform _statsBox;
        private RectTransform _statsTop;
        private RectTransform _statsBottom;
        private TMP_Text _integrityLabel;
        private TMP_Text _shieldLabel;
        private TMP_Text _bandwidthLabel;
        private TMP_Text _pilesLabel;
        private Button _endTurn;
        private TMP_Text _endTurnLabel;

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;

            Root = Ui.Rect("Combat", parent);
            Ui.Stretch(Root);

            BuildTop();
            BuildCenter();
            BuildBottom();
            _tutorial = new TutorialOverlay(ctx, Root, TutorialTarget, OnTutorialFinish);
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            _token = _app.ScreenToken;
            TrackLog(state, events);
            Refresh(state);
        }

        public void Relocalize(RunState state)
        {
            _token = _app.ScreenToken;
            Refresh(state);
        }

        // ---------- build ----------

        private void BuildTop()
        {
            TMP_FontAsset font = _ctx.Font;
            RectTransform top = Ui.Panel("Top", Root, Theme.Panel).rectTransform;
            Ui.Anchor(top, new Vector2(0f, 0.84f), Vector2.one);
            Ui.VStack(top, 8, 24);

            _traceBox = Ui.Rect("TraceBox", top);
            Ui.VStack(_traceBox, 6, 0);
            _traceLabel = Ui.Label("Trace", _traceBox, font, 44, Theme.Cyan, TextAlignmentOptions.Left);
            Ui.Size(_traceLabel, -1, 54);
            _traceBar = NewBar("TraceBar", _traceBox, 28);
            _traceWarning = Ui.Label("TraceWarning", _traceBox, font, 34, Theme.Amber, TextAlignmentOptions.Left);
            Ui.Size(_traceWarning, -1, 44);

            _intentRow = Ui.Rect("IntentRow", top);
            Ui.HStack(_intentRow, 12, 0);
            Ui.Size(_intentRow, -1, 56);
            _intentLabel = Ui.Label("Intent", _intentRow, font, 40, Theme.Text, TextAlignmentOptions.Left);
            Ui.Size(_intentLabel, -1, 52, 1, -1);
            _turnLabel = Ui.Label("Turn", _intentRow, font, 36, Theme.TextDim, TextAlignmentOptions.Right);
            Ui.Size(_turnLabel, 280, 52);
        }

        private void BuildCenter()
        {
            TMP_FontAsset font = _ctx.Font;
            RectTransform center = Ui.Rect("Center", Root);
            Ui.Anchor(center, new Vector2(0f, 0.42f), new Vector2(1f, 0.84f));
            Ui.VStack(center, 10, 24);

            _enemyName = Ui.Label("EnemyName", center, font, 54, Theme.Cyan, TextAlignmentOptions.Center);
            Ui.Size(_enemyName, -1, 66);
            _enemyIntegrity = Ui.Label("EnemyIntegrity", center, font, 38, Theme.Text, TextAlignmentOptions.Center);
            Ui.Size(_enemyIntegrity, -1, 48);
            _enemyBar = NewBar("EnemyBar", center, 26);
            _enemyShield = Ui.Label("EnemyShield", center, font, 36, Theme.Cyan, TextAlignmentOptions.Center);
            Ui.Size(_enemyShield, -1, 46);
            _logTitle = Ui.Label("LogTitle", center, font, 32, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Size(_logTitle, -1, 42);
            for (int i = 0; i < LogVisible; i++)
            {
                TMP_Text line = Ui.Label("Log" + i, center, font, 30, Theme.Text, TextAlignmentOptions.Left);
                line.textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Size(line, -1, 40);
                _logLines[i] = line;
            }
        }

        private void BuildBottom()
        {
            TMP_FontAsset font = _ctx.Font;
            RectTransform bottom = Ui.Panel("Bottom", Root, Theme.Panel).rectTransform;
            Ui.Anchor(bottom, Vector2.zero, new Vector2(1f, 0.42f));
            Ui.VStack(bottom, 10, 12);

            // Preview panel and Play button.
            _previewRow = Ui.Rect("PreviewRow", bottom);
            Ui.HStack(_previewRow, 12, 0);
            Ui.Size(_previewRow, -1, 176);
            _previewPanel = Ui.Panel("Preview", _previewRow, Theme.PanelAlt).rectTransform;
            Ui.Size(_previewPanel, -1, -1, 1, -1);
            Ui.VStack(_previewPanel, 2, 10);
            _previewEffects = Ui.Label("Effects", _previewPanel, font, 28, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Size(_previewEffects, -1, 36);
            _previewTrace = Ui.Label("Trace", _previewPanel, font, 32, Theme.Text, TextAlignmentOptions.Left);
            Ui.Size(_previewTrace, -1, 40);
            _previewStatus = Ui.Label("Status", _previewPanel, font, 28, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Size(_previewStatus, -1, 66);
            _play = Ui.Button("Play", _previewRow, font, Theme.Cyan, Theme.Background, 46, OnPlay, out _playLabel);
            Ui.Size(_play, 300, -1);

            // Hand.
            RectTransform handContent;
            ScrollRect scroll = Ui.HorizontalScroll("Hand", bottom, out handContent);
            _handContent = handContent;
            Ui.Size(scroll, -1, 430);
            HorizontalLayoutGroup handGroup = handContent.GetComponent<HorizontalLayoutGroup>();
            handGroup.spacing = 12;
            handGroup.padding = new RectOffset(12, 12, 0, 0);

            // Stats and End Turn.
            _statsRow = Ui.Rect("StatsRow", bottom);
            Ui.HStack(_statsRow, 12, 0);
            Ui.Size(_statsRow, -1, 120);
            _statsBox = Ui.Rect("Stats", _statsRow);
            Ui.Size(_statsBox, -1, -1, 1, -1);
            Ui.VStack(_statsBox, 0, 0);
            _statsTop = Ui.Rect("StatsTop", _statsBox);
            Ui.HStack(_statsTop, 8, 0);
            _statsBottom = Ui.Rect("StatsBottom", _statsBox);
            Ui.HStack(_statsBottom, 8, 0);
            _integrityLabel = StatLabel("Integrity", _statsTop);
            _shieldLabel = StatLabel("Shield", _statsTop);
            _bandwidthLabel = StatLabel("Bandwidth", _statsBottom);
            _pilesLabel = StatLabel("Piles", _statsBottom);
            _endTurn = Ui.Button("EndTurn", _statsRow, font, Theme.PanelAlt, Theme.Text, 44, OnEndTurn, out _endTurnLabel);
            Ui.Size(_endTurn, 300, -1);
        }

        private TMP_Text StatLabel(string name, RectTransform parent)
        {
            TMP_Text label = Ui.Label(name, parent, _ctx.Font, 30, Theme.Text, TextAlignmentOptions.Left);
            Ui.Size(label, -1, 56, 1, -1);
            return label;
        }

        private static Bar NewBar(string name, RectTransform parent, float height)
        {
            Image back = Ui.Panel(name, parent, Theme.PanelAlt);
            Ui.Size(back.rectTransform, -1, height);
            Image fill = Ui.Panel("Fill", back.rectTransform, Theme.Cyan);
            return new Bar(fill);
        }

        private static void SetBar(Bar bar, float ratio, Color color, bool rtl)
        {
            ratio = Mathf.Clamp01(ratio);
            bar.Fill.color = color;
            RectTransform rt = bar.Fill.rectTransform;
            rt.anchorMin = new Vector2(rtl ? 1f - ratio : 0f, 0f);
            rt.anchorMax = new Vector2(rtl ? 1f : ratio, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // ---------- render ----------

        private void Refresh(RunState state)
        {
            if (state == null || state.Combat == null)
            {
                return;
            }

            _state = state;
            _revision = state.Revision;
            CombatState combat = state.Combat;
            Localizer loc = _app.Loc;
            ContentDb db = _app.Content;
            RulesDef rules = db.Rules;
            bool rtl = loc.IsRtl;

            SyncHand(state);
            if (_selected >= 0 && !combat.Hand.Contains(_selected))
            {
                _selected = -1;
            }

            ApplyDirection(loc);

            // Top: Trace and Intent.
            int level = TraceLevel(combat.Trace, rules.TraceMax);
            Color traceColor = LevelColor(level);
            loc.Apply(_traceLabel, loc.Text("ui.combat.trace", combat.Trace));
            _traceLabel.color = traceColor;
            SetBar(_traceBar, rules.TraceMax > 0 ? (float)combat.Trace / rules.TraceMax : 0f, traceColor, rtl);
            loc.Apply(_traceWarning, level >= 1 ? loc.Text("ui.combat.trace_warning") : string.Empty);
            _traceWarning.color = traceColor;

            IntentDef intent = CombatRules.CurrentIntent(db, state);
            string intentText = intent == null ? string.Empty : IntentText.Describe(intent, _app.Catalog, loc.Lang);
            loc.Apply(_intentLabel, loc.Text("ui.combat.intent", intentText));
            loc.Apply(_turnLabel, loc.Text("ui.combat.turn", combat.Turn));

            // Center: enemy and log.
            EnemyDef enemy;
            string enemyName = db.Enemies.TryGetValue(combat.EnemyId, out enemy) ? loc.Text(enemy.NameKey) : combat.EnemyId;
            loc.Apply(_enemyName, enemyName);
            loc.Apply(_enemyIntegrity, loc.Text("ui.combat.enemy_integrity", enemyName, combat.EnemyIntegrity, combat.EnemyMaxIntegrity));
            SetBar(_enemyBar, combat.EnemyMaxIntegrity > 0 ? (float)combat.EnemyIntegrity / combat.EnemyMaxIntegrity : 0f, Theme.Danger, rtl);
            _enemyShield.gameObject.SetActive(combat.EnemyShield > 0);
            loc.Apply(_enemyShield, combat.EnemyShield > 0 ? loc.Text("ui.combat.enemy_shield", combat.EnemyShield) : string.Empty);
            loc.Apply(_logTitle, loc.Text("ui.combat.log_title"));
            RefreshLog(state);

            // Bottom: stats and buttons.
            loc.Apply(_integrityLabel, loc.Text("ui.combat.integrity", state.PlayerIntegrity, state.PlayerMaxIntegrity));
            loc.Apply(_shieldLabel, loc.Text("ui.combat.shield", combat.PlayerShield));
            loc.Apply(_bandwidthLabel, loc.Text("ui.combat.bandwidth", combat.Bandwidth, rules.BandwidthCap));
            loc.Apply(_pilesLabel, loc.Text("ui.combat.piles", combat.DrawPile.Count, combat.DiscardPile.Count));
            loc.Apply(_playLabel, loc.Text("ui.combat.play"));
            loc.Apply(_endTurnLabel, loc.Text("ui.combat.end_turn"));

            RefreshSelection();

            if (state.TutorialSeen)
            {
                _tutorial.Hide();
            }
            else if (!_tutorialDismissed)
            {
                if (_tutorial.Visible)
                {
                    _tutorial.Refresh();
                }
                else
                {
                    _tutorial.Show();
                }
            }
        }

        private void ApplyDirection(Localizer loc)
        {
            bool rtl = loc.IsRtl;
            _traceLabel.alignment = loc.Align(TextAlignmentOptions.Left);
            _traceWarning.alignment = loc.Align(TextAlignmentOptions.Left);
            _intentLabel.alignment = loc.Align(TextAlignmentOptions.Left);
            _turnLabel.alignment = loc.Align(TextAlignmentOptions.Right);
            _logTitle.alignment = loc.Align(TextAlignmentOptions.Left);
            for (int i = 0; i < _logLines.Length; i++)
            {
                _logLines[i].alignment = loc.Align(TextAlignmentOptions.Left);
            }

            _previewEffects.alignment = loc.Align(TextAlignmentOptions.Left);
            _previewTrace.alignment = loc.Align(TextAlignmentOptions.Left);
            _previewStatus.alignment = loc.Align(TextAlignmentOptions.Left);
            _integrityLabel.alignment = loc.Align(TextAlignmentOptions.Left);
            _shieldLabel.alignment = loc.Align(TextAlignmentOptions.Left);
            _bandwidthLabel.alignment = loc.Align(TextAlignmentOptions.Left);
            _pilesLabel.alignment = loc.Align(TextAlignmentOptions.Left);

            // Rows with two children swap sides in right-to-left layout.
            Mirror(_intentLabel.rectTransform, _turnLabel.rectTransform, rtl);
            Mirror(_previewPanel, (RectTransform)_play.transform, rtl);
            Mirror(_statsBox, (RectTransform)_endTurn.transform, rtl);
            Mirror(_integrityLabel.rectTransform, _shieldLabel.rectTransform, rtl);
            Mirror(_bandwidthLabel.rectTransform, _pilesLabel.rectTransform, rtl);
        }

        private static void Mirror(RectTransform first, RectTransform second, bool rtl)
        {
            first.SetSiblingIndex(rtl ? 1 : 0);
            second.SetSiblingIndex(rtl ? 0 : 1);
        }

        private static int TraceLevel(int trace, int traceMax)
        {
            if (trace * 100 >= DangerPercent * traceMax)
            {
                return 2;
            }

            return trace * 100 >= WarningPercent * traceMax ? 1 : 0;
        }

        private static Color LevelColor(int level)
        {
            if (level >= 2)
            {
                return Theme.Danger;
            }

            return level == 1 ? Theme.Amber : Theme.Cyan;
        }

        // ---------- log ----------

        private void TrackLog(RunState state, IReadOnlyList<GameEvent> events)
        {
            CombatState combat = state == null ? null : state.Combat;
            if (combat != null)
            {
                if (_logNodeId != combat.NodeId || combat.Turn < _logTurn)
                {
                    _history.Clear();
                }

                _logNodeId = combat.NodeId;
                _logTurn = combat.Turn;
            }

            if (events == null)
            {
                return;
            }

            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == EventKind.CombatStarted)
                {
                    _history.Clear();
                }

                _history.Add(events[i]);
            }

            if (_history.Count > LogHistoryCap)
            {
                _history.RemoveRange(0, _history.Count - LogHistoryCap);
            }
        }

        private void RefreshLog(RunState state)
        {
            Localizer loc = _app.Loc;
            List<string> lines = CombatLog.Lines(loc, _app.Content, _app.Catalog, state, _history);
            int start = Mathf.Max(0, lines.Count - LogVisible);
            for (int i = 0; i < LogVisible; i++)
            {
                int index = start + i;
                loc.Apply(_logLines[i], index < lines.Count ? lines[index] : string.Empty);
            }
        }

        // ---------- hand and preview ----------

        private void SyncHand(RunState state)
        {
            List<int> ids = state.Combat.Hand;
            bool same = ids.Count == _hand.Count;
            for (int i = 0; same && i < ids.Count; i++)
            {
                same = _hand[i].InstanceId == ids[i];
            }

            if (same)
            {
                return;
            }

            foreach (HandCard old in _hand)
            {
                old.View.Root.gameObject.SetActive(false);
                Object.Destroy(old.View.Root.gameObject);
            }

            _hand.Clear();
            ContentDb db = _app.Content;
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                string template = CombatRules.TemplateOf(state, id);
                CardDef def;
                if (template == null || !db.Cards.TryGetValue(template, out def))
                {
                    continue;
                }

                CardView view = CardView.Create(_ctx, _handContent, def, () => OnCard(id));
                _hand.Add(new HandCard(id, def, view));
            }
        }

        // Updates card outlines, dimming and the preview panel from the current selection. Pure UI.
        private void RefreshSelection()
        {
            RunState state = _state;
            if (state == null || state.Combat == null)
            {
                return;
            }

            Localizer loc = _app.Loc;
            ContentDb db = _app.Content;
            foreach (HandCard card in _hand)
            {
                card.View.Refresh(loc, card.Def, db.Rules);
                CardPreview preview = RunEngine.Preview(db, state, card.InstanceId);
                card.View.SetSelected(card.InstanceId == _selected);
                card.View.SetDimmed(preview.Error == ErrorCode.InsufficientBandwidth);
            }

            HandCard selected = null;
            foreach (HandCard card in _hand)
            {
                if (card.InstanceId == _selected)
                {
                    selected = card;
                }
            }

            if (selected == null)
            {
                _selected = -1;
                loc.Apply(_previewEffects, string.Empty);
                loc.Apply(_previewTrace, string.Empty);
                loc.Apply(_previewStatus, loc.Text("ui.combat.select_hint"));
                _previewStatus.color = Theme.TextDim;
                _play.interactable = false;
                return;
            }

            CardPreview p = RunEngine.Preview(db, state, selected.InstanceId);
            string effects = CardText.Describe(selected.Def, db.Rules, _app.Catalog, loc.Lang).Replace("\n", " · ");
            loc.Apply(_previewEffects, Digits.Localize(effects, loc.Lang));
            loc.Apply(_previewTrace, loc.Text("ui.combat.preview_trace", p.TraceBefore, p.TraceAfter));
            _previewTrace.color = p.WouldLockdown ? Theme.Danger : LevelColor(TraceLevel(p.TraceAfter, db.Rules.TraceMax));

            if (p.Error == ErrorCode.InsufficientBandwidth)
            {
                loc.Apply(_previewStatus, loc.Text("ui.combat.unaffordable", p.Cost, state.Combat.Bandwidth));
                _previewStatus.color = Theme.Amber;
            }
            else if (p.WouldLockdown)
            {
                loc.Apply(_previewStatus, loc.Text("ui.combat.lockdown_warning", db.Rules.TraceMax));
                _previewStatus.color = Theme.Danger;
            }
            else
            {
                loc.Apply(_previewStatus, string.Empty);
            }

            _play.interactable = p.Playable;
        }

        // ---------- input ----------

        private bool Ready()
        {
            return _app.IsCurrent(_token) && !_app.Busy;
        }

        private void OnCard(int instanceId)
        {
            if (!Ready() || _state == null || _state.Combat == null || !_state.Combat.Hand.Contains(instanceId))
            {
                return;
            }

            _selected = instanceId;
            RefreshSelection();
        }

        private void OnPlay()
        {
            if (!Ready() || _selected < 0 || _state == null)
            {
                return;
            }

            CardPreview preview = RunEngine.Preview(_app.Content, _state, _selected);
            if (!preview.Playable)
            {
                return;
            }

            int id = _selected;
            _selected = -1;
            RefreshSelection();
            _app.Submit(new PlayCard(_revision, id));
        }

        private void OnEndTurn()
        {
            if (!Ready())
            {
                return;
            }

            _selected = -1;
            RefreshSelection();
            _app.Submit(new EndTurn(_revision));
        }

        private void OnTutorialFinish()
        {
            if (!Ready())
            {
                return;
            }

            _tutorialDismissed = true;
            _tutorial.Hide();
            _app.Submit(new MarkTutorialSeen(_revision));
        }

        private RectTransform TutorialTarget(int page)
        {
            switch (page)
            {
                case 0: return _bandwidthLabel.rectTransform;
                case 1: return _traceBox;
                default: return _intentRow;
            }
        }

        private sealed class Bar
        {
            public readonly Image Fill;

            public Bar(Image fill)
            {
                Fill = fill;
            }
        }

        private sealed class HandCard
        {
            public readonly int InstanceId;
            public readonly CardDef Def;
            public readonly CardView View;

            public HandCard(int instanceId, CardDef def, CardView view)
            {
                InstanceId = instanceId;
                Def = def;
                View = view;
            }
        }
    }
}
