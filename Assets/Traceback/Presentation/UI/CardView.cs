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

        private const float BadgeWidth = 96f;
        private const float BadgeHeight = 76f;
        private const float BadgeSpace = 12f + BadgeWidth + 8f;

        private UiContext _ctx;
        private CardDef _card;
        private TMP_Text _name;
        private TMP_Text _cost;
        private TMP_Text _effects;
        private TMP_Text _trace;
        private Image _edge;
        private Image _glow;
        private Image _badge;
        private Image _badgeIcon;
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

            Ui.Recolor(button, Theme.Panel);
            view._group = view.Root.gameObject.AddComponent<CanvasGroup>();
            view._edge = CombatKit.Edge(button, Theme.CyanDim);
            view._glow = Neon.AddGlow(view.Root, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.55f), 14f);
            view._glow.gameObject.SetActive(false);

            view._name = nameLabel;
            view._name.fontSize = 30;
            view._badge = CombatKit.Panel("CostBadge", view.Root, new Color(Theme.CyanDim.r, Theme.CyanDim.g, Theme.CyanDim.b, 0.35f), Theme.Cyan);
            view._badge.raycastTarget = false;
            view._badgeIcon = CombatKit.Icon(view._badge.rectTransform, NeonIcon.Bandwidth, 28f, Theme.Cyan);
            view._cost = Ui.Label("Cost", view.Root, ctx.Font, 26, Theme.Cyan, TextAlignmentOptions.Center);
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
            Ui.Anchor(_name.rectTransform, new Vector2(0f, 0.78f), Vector2.one);
            _name.rectTransform.offsetMin = new Vector2(rtl ? BadgeSpace : 16f, 0f);
            _name.rectTransform.offsetMax = new Vector2(rtl ? -16f : -BadgeSpace, -14f);
            PlaceBadge(_badge.rectTransform, rtl, BadgeHeight, 0f);
            PlaceBadge(_cost.rectTransform, rtl, BadgeHeight - 34f, 34f);
            RectTransform icon = _badgeIcon.rectTransform;
            icon.anchorMin = new Vector2(0.5f, 1f);
            icon.anchorMax = new Vector2(0.5f, 1f);
            icon.pivot = new Vector2(0.5f, 1f);
            icon.anchoredPosition = new Vector2(0f, -6f);
            Ui.Anchor(_effects.rectTransform, new Vector2(0f, 0.2f), new Vector2(1f, 0.76f));
            _effects.rectTransform.offsetMin = new Vector2(16f, 0f);
            _effects.rectTransform.offsetMax = new Vector2(-16f, 0f);
            Ui.Anchor(_trace.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.2f));
            _trace.rectTransform.offsetMin = new Vector2(16f, 12f);
            _trace.rectTransform.offsetMax = new Vector2(-16f, 0f);

            _name.alignment = loc.Align(TextAlignmentOptions.TopLeft);
            _cost.alignment = TextAlignmentOptions.Center;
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
            _glow.gameObject.SetActive(selected);
            _edge.color = selected ? Theme.Cyan : Theme.CyanDim;
        }

        public void SetDimmed(bool dimmed)
        {
            _group.alpha = dimmed ? 0.45f : 1f;
        }

        // The cost badge sits in the top corner opposite the name; it moves to the left in right-to-left layout.
        private static void PlaceBadge(RectTransform rt, bool rtl, float height, float topInset)
        {
            float x = rtl ? 0f : 1f;
            rt.anchorMin = new Vector2(x, 1f);
            rt.anchorMax = new Vector2(x, 1f);
            rt.pivot = new Vector2(x, 1f);
            rt.sizeDelta = new Vector2(BadgeWidth, height);
            rt.anchoredPosition = new Vector2(rtl ? 12f : -12f, -(12f + topInset));
        }
    }
}
