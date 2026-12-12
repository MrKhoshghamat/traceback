using System;
using System.Collections.Generic;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    public sealed class MainMenuScreen : IScreenView
    {
        private UiContext _ctx;
        private GameApp _app;
        private int _token;
        private bool _animate;

        private TMP_Text _title;
        private TMP_Text _story;
        private Button _newRun;
        private Transform _languages;
        private Image _continueEdge;
        private Image _englishEdge;
        private Image _persianEdge;
        private TMP_Text _newRunLabel;
        private Button _continue;
        private TMP_Text _continueLabel;
        private TMP_Text _continueReason;
        private TMP_Text _languageCaption;
        private Button _english;
        private TMP_Text _englishLabel;
        private Button _persian;
        private TMP_Text _persianLabel;

        public RectTransform Root { get; private set; }

        public void Build(UiContext ctx, RectTransform parent)
        {
            _ctx = ctx;
            _app = ctx.App;
            TMP_FontAsset font = ctx.Font;

            Root = Ui.Rect("MainMenu", parent);
            Ui.Stretch(Root);
            Ui.VStack(Root, 28, 48);
            _animate = true;
            Root.gameObject.AddComponent<ShowHook>().Shown = () => _animate = true;

            Spacer(1f);
            _title = Ui.Label("Title", Root, font, 150, Theme.Cyan, TextAlignmentOptions.Center);
            Neon.TextGlow(_title, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.55f));

            RectTransform ruleBox = Ui.Rect("TitleRule", Root);
            Ui.Size(ruleBox, -1, 12);
            RectTransform rule = Ui.Rect("Rule", ruleBox);
            rule.anchorMin = new Vector2(0.5f, 0.5f);
            rule.anchorMax = new Vector2(0.5f, 0.5f);
            rule.sizeDelta = new Vector2(360f, 4f);
            Image ruleImage = rule.gameObject.AddComponent<Image>();
            ruleImage.color = Theme.Cyan;
            ruleImage.raycastTarget = false;

            Image storyPanel = Neon.Panel("StoryPanel", Root, Theme.Panel, Theme.Edge);
            storyPanel.transform.Find("Edge").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.VStack((RectTransform)storyPanel.transform, 0, 36);
            _story = Ui.Label("Story", (RectTransform)storyPanel.transform, font, 40, Theme.TextDim, TextAlignmentOptions.Center);
            Spacer(1f);

            _newRun = Ui.Button("NewRun", Root, font, Theme.Cyan, Theme.Navy, 52, OnNewRun, out _newRunLabel);
            Neon.AddGlow((RectTransform)_newRun.transform, new Color(Theme.Cyan.r, Theme.Cyan.g, Theme.Cyan.b, 0.4f), 20f);
            _continue = Ui.Button("Continue", Root, font, Theme.PanelAlt, Theme.Text, 52, OnContinue, out _continueLabel);
            _continueEdge = AddEdge(_continue, Theme.Cyan);
            _continueReason = Ui.Label("ContinueReason", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);

            Spacer(0.4f);
            _languageCaption = Ui.Label("LanguageCaption", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);
            RectTransform row = Ui.Rect("Languages", Root);
            Ui.HStack(row, 24, 0);
            Ui.Size(row, -1, 120, -1, 0);
            _languages = row;
            _english = Ui.Button("English", row, font, Theme.PanelAlt, Theme.Text, 46, OnEnglish, out _englishLabel);
            _persian = Ui.Button("Persian", row, font, Theme.PanelAlt, Theme.Text, 46, OnPersian, out _persianLabel);
            _englishEdge = AddEdge(_english, Theme.Cyan);
            _persianEdge = AddEdge(_persian, Theme.Cyan);
            Ui.Size(_english, -1, -1, 1, -1);
            Ui.Size(_persian, -1, -1, 1, -1);
            _english.GetComponent<LayoutElement>().minHeight = 120;
            _persian.GetComponent<LayoutElement>().minHeight = 120;
            Spacer(0.2f);
        }

        // A thin outline drawn over the button fill and under its label.
        private static Image AddEdge(Button button, Color color)
        {
            RectTransform rt = Ui.Rect("Edge", (RectTransform)button.transform);
            Ui.Stretch(rt);
            rt.SetAsFirstSibling();
            Image edge = rt.gameObject.AddComponent<Image>();
            edge.sprite = Neon.RoundedEdge;
            edge.type = Image.Type.Sliced;
            edge.color = color;
            edge.raycastTarget = false;
            return edge;
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            Refresh();
            if (_animate)
            {
                _animate = false;
                PlayShowMotion();
            }
        }

        // Title pops once; the buttons rise in with a short stagger. With motion off this does nothing.
        private void PlayShowMotion()
        {
            if (!Motion.Enabled)
            {
                return;
            }

            Motion.Pop(_title.rectTransform, 1.08f, 0.3f);
            Transform[] rises = { _newRun.transform, _continue.transform, _languages };
            for (int i = 0; i < rises.Length; i++)
            {
                Motion.SlideIn((RectTransform)rises[i], new Vector2(0f, -80f), 0.3f, 0.04f + 0.05f * i);
            }
        }

        public void Relocalize(RunState state)
        {
            Refresh();
        }

        private void Spacer(float flexibleHeight)
        {
            RectTransform spacer = Ui.Rect("Spacer", Root);
            Ui.Size(spacer, -1, -1, -1, flexibleHeight);
        }

        private void Refresh()
        {
            _token = _app.ScreenToken;
            Localizer loc = _app.Loc;

            loc.Apply(_title, loc.Text("ui.title"));
            loc.Apply(_story, loc.Text("ui.story"));
            loc.Apply(_newRunLabel, loc.Text("ui.new_run"));
            loc.Apply(_continueLabel, loc.Text("ui.continue"));
            loc.Apply(_languageCaption, loc.Text("ui.language"));
            loc.Apply(_englishLabel, loc.Text("ui.lang.en"));
            loc.Apply(_persianLabel, loc.Text("ui.lang.fa"));

            // Reads the save file; this consumes no RNG and changes no state.
            ContinueStatus status = _app.GetContinueStatus();
            _continue.interactable = status.Available;
            _continueEdge.color = status.Available ? Theme.Cyan : Theme.Disabled;
            _continueLabel.color = status.Available ? Theme.Text : Theme.TextDim;
            _continueReason.gameObject.SetActive(!status.Available);
            if (!status.Available)
            {
                loc.Apply(_continueReason, loc.Text(status.ReasonKey));
            }

            bool english = loc.Lang == "en";
            Ui.Recolor(_english, Theme.PanelAlt);
            _englishLabel.color = english ? Theme.Cyan : Theme.TextDim;
            _englishEdge.color = english ? Theme.Cyan : Theme.Disabled;
            Ui.Recolor(_persian, Theme.PanelAlt);
            _persianLabel.color = english ? Theme.TextDim : Theme.Cyan;
            _persianEdge.color = english ? Theme.Disabled : Theme.Cyan;
        }

        private bool Ready()
        {
            return _app.IsCurrent(_token) && !_app.Busy;
        }

        private void OnNewRun()
        {
            if (Ready())
            {
                _app.RequestNewRun();
            }
        }

        private void OnContinue()
        {
            if (Ready())
            {
                _app.ContinueRun();
            }
        }

        private void OnEnglish()
        {
            if (Ready())
            {
                _app.SetLanguage("en");
            }
        }

        private void OnPersian()
        {
            if (Ready())
            {
                _app.SetLanguage("fa");
            }
        }
    }

    // Tells a screen that its root was switched on again, so it can replay its entrance.
    internal sealed class ShowHook : MonoBehaviour
    {
        public Action Shown;

        private void OnEnable()
        {
            if (Shown != null)
            {
                Shown();
            }
        }
    }
}
