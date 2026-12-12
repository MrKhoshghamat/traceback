using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Modal dialog with a title, a body and two buttons. Used for both the confirm and the error overlay.
    internal sealed class DialogOverlay
    {
        private readonly UiContext _ctx;
        private readonly RectTransform _root;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly TMP_Text _primaryLabel;
        private readonly TMP_Text _secondaryLabel;
        private readonly Image _edge;
        private readonly Image _glow;

        private string _titleKey;
        private string _bodyKey;
        private string _bodyText;
        private string _primaryKey;
        private string _secondaryKey;
        private bool _danger;
        private Action _onPrimary;
        private int _token;
        private int _generation;

        public DialogOverlay(UiContext ctx, RectTransform parent, string name)
        {
            _ctx = ctx;
            _root = Ui.Rect(name, parent);
            Ui.Stretch(_root);

            Image dimmer = Ui.Panel("Dimmer", _root, new Color(Theme.Navy.r, Theme.Navy.g, Theme.Navy.b, 0.8f));
            Ui.Stretch(dimmer.rectTransform);

            RectTransform safe = Ui.Rect("Safe", _root);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            Image panel = Neon.Panel("Panel", safe, Theme.Panel, Theme.Cyan);
            panel.transform.Find("Edge").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _edge = panel.transform.Find("Edge").GetComponent<Image>();
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0.06f, 0.5f);
            panelRect.anchorMax = new Vector2(0.94f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            Ui.VStack(panelRect, 32, 48);
            ContentSizeFitter fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _glow = Neon.AddGlow(panelRect, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 24f);

            _title = Ui.Label("Title", panelRect, ctx.Font, 52, Theme.Cyan, TextAlignmentOptions.Center);
            _body = Ui.Label("Body", panelRect, ctx.Font, 40, Theme.Text, TextAlignmentOptions.Center);

            RectTransform row = Ui.Rect("Buttons", panelRect);
            Ui.HStack(row, 24, 0);
            Button primary = Ui.Button("Primary", row, ctx.Font, Theme.Cyan, Theme.Navy, 42, OnPrimary, out _primaryLabel);
            Neon.AddGlow((RectTransform)primary.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 12f);
            Button secondary = Ui.Button("Secondary", row, ctx.Font, Theme.PanelAlt, Theme.Text, 42, OnSecondary, out _secondaryLabel);
            RectTransform sideEdge = Ui.Rect("Edge", (RectTransform)secondary.transform);
            Ui.Stretch(sideEdge);
            sideEdge.SetAsFirstSibling();
            Image sideImage = sideEdge.gameObject.AddComponent<Image>();
            sideImage.sprite = Neon.RoundedEdge;
            sideImage.type = Image.Type.Sliced;
            sideImage.color = Theme.Cyan;
            sideImage.raycastTarget = false;
            Ui.Size(primary, -1, -1, 1, -1);
            Ui.Size(secondary, -1, -1, 1, -1);
            primary.GetComponent<LayoutElement>().minHeight = 120;
            secondary.GetComponent<LayoutElement>().minHeight = 120;

            _root.gameObject.SetActive(false);
        }

        public bool IsOpen
        {
            get { return _root.gameObject.activeSelf; }
        }

        // Exactly one of bodyKey and bodyText is used. bodyText is already localized.
        public void Show(string titleKey, string bodyKey, string bodyText, string primaryKey, string secondaryKey, bool danger, Action onPrimary)
        {
            _generation++;
            _titleKey = titleKey;
            _bodyKey = bodyKey;
            _bodyText = bodyText;
            _primaryKey = primaryKey;
            _secondaryKey = secondaryKey;
            _danger = danger;
            _onPrimary = onPrimary;
            _token = _ctx.App.ScreenToken;
            Fill();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
        }

        public void Hide()
        {
            _onPrimary = null;
            _root.gameObject.SetActive(false);
        }

        // The language changed while the dialog was open: refresh the texts and follow the new token.
        public void Relocalize()
        {
            if (!IsOpen)
            {
                return;
            }

            _token = _ctx.App.ScreenToken;
            Fill();
        }

        private void Fill()
        {
            Localizer loc = _ctx.App.Loc;
            Color tone = _danger ? Theme.Danger : Theme.Cyan;
            _title.color = tone;
            _edge.color = tone;
            _glow.color = new Color(tone.r, tone.g, tone.b, 0.4f);
            loc.Apply(_title, loc.Text(_titleKey));
            loc.Apply(_body, _bodyKey != null ? loc.Text(_bodyKey) : _bodyText);
            loc.Apply(_primaryLabel, loc.Text(_primaryKey));
            loc.Apply(_secondaryLabel, loc.Text(_secondaryKey));
        }

        private void OnPrimary()
        {
            if (!_ctx.App.IsCurrent(_token) || _ctx.App.Busy)
            {
                return;
            }

            Action action = _onPrimary;
            int generation = _generation;
            if (action != null)
            {
                action();
            }

            // The action may have opened a new dialog (for example a failed retry); keep that one.
            if (generation == _generation)
            {
                Hide();
            }
        }

        private void OnSecondary()
        {
            if (!_ctx.App.IsCurrent(_token) || _ctx.App.Busy)
            {
                return;
            }

            Hide();
        }
    }

    // Short message at the bottom of the safe area. It never blocks taps.
    internal sealed class ToastOverlay
    {
        private readonly UiContext _ctx;
        private readonly RectTransform _root;
        private readonly TMP_Text _label;
        private readonly CanvasGroup _group;

        public ToastOverlay(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _root = Ui.Rect("Toast", parent);
            Ui.Stretch(_root);
            _root.gameObject.AddComponent<SafeArea>();

            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = false;

            Image panel = Neon.Panel("Panel", _root, Theme.PanelAlt, Theme.Cyan);
            panel.transform.Find("Edge").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            panel.raycastTarget = false;
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0.06f, 0f);
            panelRect.anchorMax = new Vector2(0.94f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 140f);
            Ui.VStack(panelRect, 0, 28);
            ContentSizeFitter fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _label = Ui.Label("Message", panelRect, ctx.Font, 38, Theme.Text, TextAlignmentOptions.Center);
            _root.gameObject.SetActive(false);
        }

        public void Show(string message)
        {
            _ctx.App.Loc.Apply(_label, message);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Motion.Fade(_group, 0f, 1f, 0.2f);
        }

        // Fades out, then switches off. With motion off it switches off at once.
        public void Hide()
        {
            if (!_root.gameObject.activeSelf)
            {
                return;
            }

            Motion.Value(_group, "fade", _group.alpha, 0f, 0.2f, v =>
            {
                _group.alpha = v;
                if (v <= 0f)
                {
                    _root.gameObject.SetActive(false);
                }
            });
        }
    }

    // Full-screen message with no buttons, for unrecoverable startup problems.
    internal sealed class FatalOverlay
    {
        private readonly UiContext _ctx;
        private readonly RectTransform _root;
        private readonly TMP_Text _label;

        public FatalOverlay(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _root = Ui.Rect("Fatal", parent);
            Ui.Stretch(_root);

            Image background = Ui.Panel("Background", _root, new Color(Theme.Navy.r, Theme.Navy.g, Theme.Navy.b, 0.95f));
            Ui.Stretch(background.rectTransform);

            RectTransform safe = Ui.Rect("Safe", _root);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();

            Image panel = Neon.Panel("Panel", safe, Theme.Panel, Theme.Danger);
            panel.transform.Find("Edge").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform panelRect = panel.rectTransform;
            panelRect.anchorMin = new Vector2(0.06f, 0.5f);
            panelRect.anchorMax = new Vector2(0.94f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            Ui.VStack(panelRect, 0, 48);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Neon.AddGlow(panelRect, new Color(Theme.Danger.r, Theme.Danger.g, Theme.Danger.b, 0.35f), 24f);

            _label = Ui.Label("Message", panelRect, ctx.Font, 46, Theme.Text, TextAlignmentOptions.Center);
            _root.gameObject.SetActive(false);
        }

        public void Show(string message)
        {
            Localizer loc = _ctx.App.Loc;
            if (loc != null)
            {
                loc.Apply(_label, message);
            }
            else
            {
                _label.text = message;
            }

            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
        }
    }
}
