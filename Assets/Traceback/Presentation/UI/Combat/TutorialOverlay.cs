using System;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Three-page first-combat tutorial drawn over the combat screen. Built and driven by CombatScreen.
    public sealed class TutorialOverlay
    {
        public const int PageCount = 3;

        private const float Edge = 6f;

        private readonly UiContext _ctx;
        private readonly Func<int, RectTransform> _targetOf;
        private readonly Action _onFinish;
        private readonly RectTransform _root;
        private readonly RectTransform _frame;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly Image[] _dots = new Image[PageCount];
        private readonly Button _skip;
        private readonly TMP_Text _skipLabel;
        private readonly Button _next;
        private readonly TMP_Text _nextLabel;
        private readonly Button _done;
        private readonly TMP_Text _doneLabel;
        private readonly Image _nextGlow;
        private readonly Image _doneGlow;
        private int _page;

        public TutorialOverlay(UiContext ctx, RectTransform parent, Func<int, RectTransform> targetOf, Action onFinish)
        {
            _ctx = ctx;
            _targetOf = targetOf;
            _onFinish = onFinish;
            TMP_FontAsset font = ctx.Font;

            // Full-screen dim that also blocks taps on the combat screen underneath.
            Image dim = Ui.Panel("Tutorial", parent, new Color(Theme.Navy.r, Theme.Navy.g, Theme.Navy.b, 0.8f));
            dim.sprite = null;
            dim.raycastTarget = true;
            _root = dim.rectTransform;
            Ui.Stretch(_root);

            // Cyan outline around the area the current page talks about.
            _frame = Ui.Rect("Highlight", _root);
            _frame.anchorMin = new Vector2(0.5f, 0.5f);
            _frame.anchorMax = new Vector2(0.5f, 0.5f);
            BuildEdge("Top", 0f, 1f, 1f, 1f, new Vector2(-Edge, 0f), new Vector2(Edge, Edge));
            BuildEdge("Bottom", 0f, 0f, 1f, 0f, new Vector2(-Edge, -Edge), new Vector2(Edge, 0f));
            BuildEdge("Left", 0f, 0f, 0f, 1f, new Vector2(-Edge, 0f), new Vector2(0f, 0f));
            BuildEdge("Right", 1f, 0f, 1f, 1f, new Vector2(0f, 0f), new Vector2(Edge, 0f));

            // Text card sits in the middle band so it never covers the highlighted areas.
            Image card = CombatKit.Panel("Card", _root, Theme.Panel, Theme.Cyan);
            Ui.Anchor(card.rectTransform, new Vector2(0.05f, 0.46f), new Vector2(0.95f, 0.80f));
            Neon.AddGlow(card.rectTransform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.35f), 22f);
            Ui.VStack(card.rectTransform, 16, 32);

            _title = Ui.Label("Title", card.rectTransform, font, 56, Theme.Cyan, TextAlignmentOptions.Center);
            Ui.Size(_title, -1, 70);
            _body = Ui.Label("Body", card.rectTransform, font, 38, Theme.Text, TextAlignmentOptions.Center);
            Ui.Size(_body, -1, -1, -1, 1);

            RectTransform dotRow = Ui.Rect("Dots", card.rectTransform);
            Ui.HStack(dotRow, 14, 0);
            Ui.Size(dotRow, -1, 24);
            for (int i = 0; i < PageCount; i++)
            {
                Image dot = Ui.Panel("Dot" + i, dotRow, Theme.Disabled);
                Ui.Size(dot.rectTransform, 24, 24);
                _dots[i] = dot;
            }

            RectTransform buttons = Ui.Rect("Buttons", card.rectTransform);
            Ui.HStack(buttons, 16, 0);
            Ui.Size(buttons, -1, 120);
            _skip = Ui.Button("Skip", buttons, font, Theme.PanelAlt, Theme.Text, 44, OnSkip, out _skipLabel);
            CombatKit.Edge(_skip, Theme.Cyan);
            Ui.Size(_skip, -1, -1, 1, -1);
            _next = Ui.Button("Next", buttons, font, Theme.Cyan, Theme.Navy, 44, OnNext, out _nextLabel);
            _nextGlow = Neon.AddGlow((RectTransform)_next.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 12f);
            Ui.Size(_next, -1, -1, 1, -1);
            _done = Ui.Button("Done", buttons, font, Theme.Cyan, Theme.Navy, 44, OnDone, out _doneLabel);
            _doneGlow = Neon.AddGlow((RectTransform)_done.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 12f);
            Ui.Size(_done, -1, -1, 1, -1);

            _root.gameObject.SetActive(false);
        }

        public bool Visible
        {
            get { return _root.gameObject.activeSelf; }
        }

        public int Page
        {
            get { return _page; }
        }

        public void Show()
        {
            _page = 0;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Refresh();
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }

        // Rebuilds every text from the current language and repositions the highlight.
        public void Refresh()
        {
            if (!Visible)
            {
                return;
            }

            Localizer loc = _ctx.App.Loc;
            RulesDef rules = _ctx.App.Content.Rules;
            bool last = _page == PageCount - 1;

            switch (_page)
            {
                case 0:
                    loc.Apply(_title, loc.Text("tutorial.bandwidth.title"));
                    loc.Apply(_body, loc.Text("tutorial.bandwidth.body", rules.TurnBandwidth, rules.BandwidthCap));
                    break;
                case 1:
                    loc.Apply(_title, loc.Text("tutorial.trace.title"));
                    loc.Apply(_body, loc.Text("tutorial.trace.body", rules.TraceMax, rules.BaseEndTurnTrace));
                    break;
                default:
                    loc.Apply(_title, loc.Text("tutorial.intent.title"));
                    loc.Apply(_body, loc.Text("tutorial.intent.body"));
                    break;
            }

            loc.Apply(_skipLabel, loc.Text("tutorial.skip"));
            loc.Apply(_nextLabel, loc.Text("tutorial.next"));
            loc.Apply(_doneLabel, loc.Text("tutorial.done"));
            _next.gameObject.SetActive(!last);
            _done.gameObject.SetActive(last);
            _nextGlow.gameObject.SetActive(!last);
            _doneGlow.gameObject.SetActive(last);
            for (int i = 0; i < PageCount; i++)
            {
                _dots[i].color = i == _page ? Theme.Cyan : Theme.Disabled;
            }

            PlaceHighlight();
        }

        private void OnSkip()
        {
            if (_onFinish != null)
            {
                _onFinish();
            }
        }

        private void OnDone()
        {
            if (_onFinish != null)
            {
                _onFinish();
            }
        }

        private void OnNext()
        {
            if (_page < PageCount - 1)
            {
                _page++;
                Refresh();
            }
        }

        private void BuildEdge(string name, float minX, float minY, float maxX, float maxY, Vector2 offsetMin, Vector2 offsetMax)
        {
            Image edge = Ui.Panel(name, _frame, Theme.Cyan);
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = new Vector2(minX, minY);
            edge.rectTransform.anchorMax = new Vector2(maxX, maxY);
            edge.rectTransform.offsetMin = offsetMin;
            edge.rectTransform.offsetMax = offsetMax;
        }

        private void PlaceHighlight()
        {
            RectTransform target = _targetOf == null ? null : _targetOf(_page);
            if (target == null)
            {
                _frame.gameObject.SetActive(false);
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
            RectTransform screen = (RectTransform)_root.parent;
            LayoutRebuilder.ForceRebuildLayoutImmediate(screen);

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 low = _root.InverseTransformPoint(corners[0]);
            Vector3 high = _root.InverseTransformPoint(corners[2]);
            Vector2 center = new Vector2((low.x + high.x) * 0.5f, (low.y + high.y) * 0.5f) - (Vector2)_root.rect.center;

            _frame.pivot = new Vector2(0.5f, 0.5f);
            _frame.sizeDelta = new Vector2(Mathf.Abs(high.x - low.x), Mathf.Abs(high.y - low.y));
            _frame.anchoredPosition = center;
            _frame.gameObject.SetActive(true);
        }
    }
}
