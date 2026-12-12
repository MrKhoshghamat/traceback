using System;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // A card face: name, cost, effect lines and a signed Trace line. Reference size 300x420.
    public sealed class CardView
    {
        public const float CardWidth = 300f;
        public const float CardHeight = 420f;

        private UiContext _ctx;
        private CardDef _card;
        private TMP_Text _name;
        private TMP_Text _cost;
        private TMP_Text _effects;
        private TMP_Text _trace;
        private Outline _outline;
        private CanvasGroup _group;

        private CardView()
        {
        }

        public RectTransform Root { get; private set; }

        public Button Button { get; private set; }

        public static CardView Create(UiContext ctx, RectTransform parent, CardDef card, Action onClick)
        {
            var view = new CardView();
            view._ctx = ctx;
            view._card = card;

            TMP_Text nameLabel;
            Button button = Ui.Button("Card", parent, ctx.Font, Theme.PanelAlt, Theme.Text, 34, onClick, out nameLabel);
            view.Button = button;
            view.Root = (RectTransform)button.transform;
            Ui.Size(view.Root, CardWidth, CardHeight);
            view.Root.GetComponent<LayoutElement>().minHeight = CardHeight;

            view._group = view.Root.gameObject.AddComponent<CanvasGroup>();
            view._outline = view.Root.gameObject.AddComponent<Outline>();
            view._outline.effectColor = Theme.Cyan;
            view._outline.effectDistance = new Vector2(5f, -5f);
            view._outline.enabled = false;

            view._name = nameLabel;
            view._name.fontSize = 30;
            view._cost = Ui.Label("Cost", view.Root, ctx.Font, 30, Theme.Cyan, TextAlignmentOptions.TopRight);
            view._cost.textWrappingMode = TextWrappingModes.NoWrap;
            view._cost.overflowMode = TextOverflowModes.Overflow;
            view._effects = Ui.Label("Effects", view.Root, ctx.Font, 30, Theme.Text, TextAlignmentOptions.TopLeft);
            view._trace = Ui.Label("Trace", view.Root, ctx.Font, 30, Theme.TextDim, TextAlignmentOptions.BottomLeft);

            view.Refresh(ctx.App.Loc, card, ctx.App.Content.Rules);
            return view;
        }

        public void Refresh(Localizer loc, CardDef card, RulesDef rules)
        {
            _card = card;
            bool rtl = loc.IsRtl;

            // Name and cost share the top strip; they swap sides in right-to-left layout.
            PlaceTop(_name.rectTransform, rtl ? 0.32f : 0f, rtl ? 1f : 0.68f);
            PlaceTop(_cost.rectTransform, rtl ? 0f : 0.68f, rtl ? 0.32f : 1f);
            Ui.Anchor(_effects.rectTransform, new Vector2(0f, 0.2f), new Vector2(1f, 0.76f));
            _effects.rectTransform.offsetMin = new Vector2(16f, 0f);
            _effects.rectTransform.offsetMax = new Vector2(-16f, 0f);
            Ui.Anchor(_trace.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.2f));
            _trace.rectTransform.offsetMin = new Vector2(16f, 12f);
            _trace.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _name.alignment = loc.Align(TextAlignmentOptions.TopLeft);
            _cost.alignment = loc.Align(TextAlignmentOptions.TopRight);
            _effects.alignment = loc.Align(TextAlignmentOptions.TopLeft);
            _trace.alignment = loc.Align(TextAlignmentOptions.BottomLeft);

            loc.Apply(_name, loc.Text(card.NameKey));
            loc.Apply(_cost, loc.Text("ui.combat.cost", card.Cost));

            string description = CardText.Describe(card, rules, _ctx.App.Catalog, loc.Lang);
            string effects = description;
            string trace = string.Empty;
            if (card.TraceDelta != 0)
            {
                int cut = description.LastIndexOf('\n');
                effects = cut < 0 ? string.Empty : description.Substring(0, cut);
                trace = cut < 0 ? description : description.Substring(cut + 1);
            }

            loc.Apply(_effects, Digits.Localize(effects, loc.Lang));
            loc.Apply(_trace, Digits.Localize(trace, loc.Lang));
            if (card.TraceDelta > 0)
            {
                _trace.color = Theme.Amber;
            }
            else if (card.TraceDelta < 0)
            {
                _trace.color = Theme.Cyan;
            }
            else
            {
                _trace.color = Theme.TextDim;
            }
        }

        public void SetSelected(bool selected)
        {
            _outline.enabled = selected;
        }

        public void SetDimmed(bool dimmed)
        {
            _group.alpha = dimmed ? 0.45f : 1f;
        }

        private static void PlaceTop(RectTransform rt, float minX, float maxX)
        {
            Ui.Anchor(rt, new Vector2(minX, 0.78f), new Vector2(maxX, 1f));
            rt.offsetMin = new Vector2(16f, 0f);
            rt.offsetMax = new Vector2(-16f, -14f);
        }
    }
}
