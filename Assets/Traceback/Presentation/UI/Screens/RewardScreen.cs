using System.Collections.Generic;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    public sealed class RewardScreen : IScreenView
    {
        private UiContext _ctx;
        private GameApp _app;
        private int _token;
        private int _revision = -1;
        private int _selected = -1;
        private bool _animate;
        private Image _takeGlow;

        private TMP_Text _title;
        private TMP_Text _subtitle;
        private RectTransform _row;
        private Button _take;
        private TMP_Text _takeLabel;
        private TMP_Text _skipLabel;
        private readonly List<Slot> _slots = new List<Slot>();
        private readonly List<string> _shownIds = new List<string>();

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;
            TMP_FontAsset font = ctx.Font;

            Root = Ui.Rect("Reward", parent);
            Ui.Stretch(Root);
            Ui.VStack(Root, 24, 40);
            _animate = true;
            Root.gameObject.AddComponent<ShowHook>().Shown = () => _animate = true;

            _title = Ui.Label("Title", Root, font, 68, Theme.Cyan, TextAlignmentOptions.Center);
            Neon.TextGlow(_title, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.55f));
            _subtitle = Ui.Label("Subtitle", Root, font, 38, Theme.TextDim, TextAlignmentOptions.Center);

            RectTransform topGap = Ui.Rect("TopGap", Root);
            Ui.Size(topGap, -1, -1, -1, 1);

            _row = Ui.Rect("Cards", Root);
            Ui.HStack(_row, 20, 0);

            RectTransform bottomGap = Ui.Rect("BottomGap", Root);
            Ui.Size(bottomGap, -1, -1, -1, 1);

            _take = Ui.Button("Take", Root, font, Theme.Cyan, Theme.Navy, 50, OnTake, out _takeLabel);
            _takeGlow = Neon.AddGlow((RectTransform)_take.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 16f);
            TMP_Text skipLabel;
            Button skip = Ui.Button("Skip", Root, font, Theme.PanelAlt, Theme.Text, 50, OnSkip, out skipLabel);
            AddEdge(skip, Theme.Cyan);
            _skipLabel = skipLabel;
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            Refresh(state, false);
        }

        public void Relocalize(RunState state)
        {
            Refresh(state, true);
        }

        private void Refresh(RunState state, bool keepSelection)
        {
            _token = _app.ScreenToken;
            if (state == null)
            {
                return;
            }

            if (state.Revision != _revision && !keepSelection)
            {
                _selected = -1;
            }

            _revision = state.Revision;
            Localizer loc = _app.Loc;
            ContentDb db = _app.Content;

            if (!SameIds(state.PendingRewards))
            {
                RebuildSlots(state.PendingRewards, db);
            }

            if (_selected >= _slots.Count)
            {
                _selected = -1;
            }

            loc.Apply(_title, loc.Text("ui.reward.title"));
            loc.Apply(_subtitle, loc.Text("ui.reward.subtitle", db.Rules.RewardHeal));
            loc.Apply(_takeLabel, loc.Text("ui.reward.pick"));
            loc.Apply(_skipLabel, loc.Text("ui.reward.skip"));

            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Card.Refresh(loc, db.Cards[_shownIds[i]], db.Rules);
            }

            ShowSelection();

            if (_animate)
            {
                _animate = false;
                PlayShowMotion();
            }
        }

        // The cards rise in one after another. The slide starts a few frames late so the layout is settled. With motion off this does nothing.
        private void PlayShowMotion()
        {
            if (!Motion.Enabled)
            {
                return;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                Motion.SlideIn(_slots[i].Root, new Vector2(0f, -90f), 0.3f, 0.04f + 0.06f * i);
            }
        }

        // A thin outline over a button's fill and under its label.
        private static void AddEdge(Button button, Color color)
        {
            RectTransform rt = Ui.Rect("Edge", (RectTransform)button.transform);
            Ui.Stretch(rt);
            rt.SetAsFirstSibling();
            Image edge = rt.gameObject.AddComponent<Image>();
            edge.sprite = Neon.RoundedEdge;
            edge.type = Image.Type.Sliced;
            edge.color = color;
            edge.raycastTarget = false;
        }

        private void ShowSelection()
        {
            Localizer loc = _app.Loc;
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].Card.SetSelected(i == _selected);
                loc.Apply(_slots[i].Caption, i == _selected ? loc.Text("ui.reward.selected") : string.Empty);
            }

            _take.interactable = _selected >= 0;
            _takeGlow.gameObject.SetActive(_selected >= 0);
            _takeLabel.color = _selected >= 0 ? Theme.Navy : Theme.TextDim;
        }

        private bool SameIds(List<string> ids)
        {
            if (ids.Count != _shownIds.Count)
            {
                return false;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] != _shownIds[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void RebuildSlots(List<string> ids, ContentDb db)
        {
            foreach (Slot old in _slots)
            {
                old.Root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(old.Root.gameObject);
            }

            _slots.Clear();
            _shownIds.Clear();
            _selected = -1;
            _animate = true;

            for (int i = 0; i < ids.Count; i++)
            {
                int index = i;
                RectTransform slotRoot = Ui.Rect("Slot" + i, _row);
                Ui.VStack(slotRoot, 12, 0).childForceExpandWidth = false;
                CardView card = CardView.Create(_ctx, slotRoot, db.Cards[ids[i]], () => OnCard(index));
                TMP_Text caption = Ui.Label("Selected", slotRoot, _ctx.Font, 34, Theme.Cyan, TextAlignmentOptions.Center);
                Ui.Size(caption, -1, 48);
                _slots.Add(new Slot(slotRoot, card, caption));
                _shownIds.Add(ids[i]);
            }
        }

        private bool Ready()
        {
            return _app.IsCurrent(_token) && !_app.Busy;
        }

        private void OnCard(int index)
        {
            if (!Ready() || index < 0 || index >= _slots.Count)
            {
                return;
            }

            _selected = index;
            ShowSelection();
        }

        private void OnTake()
        {
            if (Ready() && _selected >= 0)
            {
                _app.Submit(new ChooseReward(_revision, _selected));
            }
        }

        private void OnSkip()
        {
            if (Ready())
            {
                _app.Submit(new SkipReward(_revision));
            }
        }

        private sealed class Slot
        {
            public readonly RectTransform Root;
            public readonly CardView Card;
            public readonly TMP_Text Caption;

            public Slot(RectTransform root, CardView card, TMP_Text caption)
            {
                Root = root;
                Card = card;
                Caption = caption;
            }
        }
    }
}
