using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Used for both Victory and Defeat.
    public sealed class ResultScreen : IScreenView
    {
        private UiContext _ctx;
        private GameApp _app;
        private int _token;

        private bool _animate;
        private Image _bannerEdge;
        private Image _bannerGlow;
        private Image _reasonEdge;
        private Image _reasonIcon;

        private TMP_Text _title;
        private TMP_Text _body;
        private TMP_Text _seed;
        private TMP_Text _restartLabel;
        private TMP_Text _menuLabel;

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;
            TMP_FontAsset font = ctx.Font;

            Root = Ui.Rect("Result", parent);
            Ui.Stretch(Root);
            Ui.VStack(Root, 32, 48);
            _animate = true;
            Root.gameObject.AddComponent<ShowHook>().Shown = () => _animate = true;

            RectTransform topGap = Ui.Rect("TopGap", Root);
            Ui.Size(topGap, -1, -1, -1, 1);

            // The title banner, with a glow in the colour of the outcome.
            Image banner = NeonPanel("Banner", Root, Theme.Panel, Theme.Cyan);
            _bannerEdge = banner.rectTransform.Find("Edge").GetComponent<Image>();
            Ui.VStack(banner.rectTransform, 0, 40);
            _bannerGlow = Neon.AddGlow(banner.rectTransform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.5f), 30f);
            _title = Ui.Label("Title", banner.rectTransform, font, 110, Theme.Cyan, TextAlignmentOptions.Center);

            // The reason line, with an icon at its start edge.
            Image reason = NeonPanel("Reason", Root, Theme.Panel, Theme.Cyan);
            _reasonEdge = reason.rectTransform.Find("Edge").GetComponent<Image>();
            Ui.VStack(reason.rectTransform, 0, 36);
            _body = Ui.Label("Body", reason.rectTransform, font, 44, Theme.Text, TextAlignmentOptions.Center);
            RectTransform iconRect = Ui.Rect("Icon", reason.rectTransform);
            iconRect.sizeDelta = new Vector2(64f, 64f);
            iconRect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _reasonIcon = iconRect.gameObject.AddComponent<Image>();
            _reasonIcon.raycastTarget = false;
            _reasonIcon.preserveAspect = true;
            _seed = Ui.Label("Seed", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);

            RectTransform bottomGap = Ui.Rect("BottomGap", Root);
            Ui.Size(bottomGap, -1, -1, -1, 1);

            Button restart = Ui.Button("Restart", Root, font, Theme.Cyan, Theme.Navy, 50, OnRestart, out _restartLabel);
            Neon.AddGlow((RectTransform)restart.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 16f);
            Button menu = Ui.Button("MainMenu", Root, font, Theme.PanelAlt, Theme.Text, 50, OnMainMenu, out _menuLabel);
            RectTransform edge = Ui.Rect("Edge", (RectTransform)menu.transform);
            Ui.Stretch(edge);
            edge.SetAsFirstSibling();
            Image outline = edge.gameObject.AddComponent<Image>();
            outline.sprite = Neon.RoundedEdge;
            outline.type = Image.Type.Sliced;
            outline.color = Theme.Cyan;
            outline.raycastTarget = false;
        }

        // A Neon.Panel whose edge child does not take part in layout.
        private static Image NeonPanel(string name, RectTransform parent, Color fill, Color edge)
        {
            Image panel = Neon.Panel(name, parent, fill, edge);
            panel.transform.Find("Edge").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return panel;
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            Refresh(state);
        }

        public void Relocalize(RunState state)
        {
            Refresh(state);
        }

        private void Refresh(RunState state)
        {
            _token = _app.ScreenToken;
            if (state == null)
            {
                return;
            }

            Localizer loc = _app.Loc;
            bool victory = state.Phase == RunPhase.Victory;
            Color tone = victory ? Theme.Cyan : Theme.Magenta;
            _title.color = tone;
            _bannerEdge.color = tone;
            _reasonEdge.color = tone;
            _bannerGlow.color = new Color(tone.r, tone.g, tone.b, victory ? 0.55f : 0.45f);
            _reasonIcon.color = tone;
            loc.Apply(_title, loc.Text(victory ? "ui.victory.title" : "ui.defeat.title"));

            if (victory)
            {
                loc.Apply(_body, loc.Text("ui.victory.body"));
            }
            else if (state.DefeatReason == DefeatReason.Lockdown)
            {
                loc.Apply(_body, loc.Text("ui.defeat.lockdown", _app.Content.Rules.TraceMax));
            }
            else
            {
                loc.Apply(_body, loc.Text("ui.defeat.integrity"));
            }

            NeonIcon icon = victory ? NeonIcon.Integrity
                : state.DefeatReason == DefeatReason.Lockdown ? NeonIcon.Lock
                : NeonIcon.Integrity;
            _reasonIcon.sprite = Neon.Icon(icon);
            PlaceReasonIcon(loc.IsRtl);

            loc.Apply(_seed, loc.Text("ui.result.seed", state.Seed.ToString(CultureInfo.InvariantCulture)));
            loc.Apply(_restartLabel, loc.Text("ui.result.restart"));
            loc.Apply(_menuLabel, loc.Text("ui.result.main_menu"));

            if (_animate)
            {
                _animate = false;
                Motion.Pop(_title.rectTransform, 1.1f, 0.3f);
            }
        }

        // The icon sits at the start edge of the reason panel; the text keeps clear of it.
        private void PlaceReasonIcon(bool rtl)
        {
            RectTransform rt = _reasonIcon.rectTransform;
            float x = rtl ? 1f : 0f;
            rt.anchorMin = new Vector2(x, 0.5f);
            rt.anchorMax = new Vector2(x, 0.5f);
            rt.pivot = new Vector2(x, 0.5f);
            rt.anchoredPosition = new Vector2(rtl ? -28f : 28f, 0f);
            float inset = 64f + 28f;
            _body.margin = new Vector4(rtl ? 0f : inset, 0f, rtl ? inset : 0f, 0f);
        }

        private void OnRestart()
        {
            if (_app.IsCurrent(_token) && !_app.Busy)
            {
                _app.Restart();
            }
        }

        private void OnMainMenu()
        {
            if (_app.IsCurrent(_token) && !_app.Busy)
            {
                _app.GoToMainMenu();
            }
        }
    }
}
