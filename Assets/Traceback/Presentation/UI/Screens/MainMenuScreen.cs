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

        private TMP_Text _title;
        private TMP_Text _story;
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

            Spacer(1f);
            _title = Ui.Label("Title", Root, font, 130, Theme.Cyan, TextAlignmentOptions.Center);
            _story = Ui.Label("Story", Root, font, 40, Theme.TextDim, TextAlignmentOptions.Center);
            Spacer(1f);

            Ui.Button("NewRun", Root, font, Theme.Cyan, Theme.Background, 52, OnNewRun, out _newRunLabel);
            _continue = Ui.Button("Continue", Root, font, Theme.PanelAlt, Theme.Text, 52, OnContinue, out _continueLabel);
            _continueReason = Ui.Label("ContinueReason", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);

            Spacer(0.4f);
            _languageCaption = Ui.Label("LanguageCaption", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);
            RectTransform row = Ui.Rect("Languages", Root);
            Ui.HStack(row, 24, 0);
            _english = Ui.Button("English", row, font, Theme.PanelAlt, Theme.Text, 46, OnEnglish, out _englishLabel);
            _persian = Ui.Button("Persian", row, font, Theme.PanelAlt, Theme.Text, 46, OnPersian, out _persianLabel);
            Ui.Size(_english, -1, -1, 1, -1);
            Ui.Size(_persian, -1, -1, 1, -1);
            _english.GetComponent<LayoutElement>().minHeight = 120;
            _persian.GetComponent<LayoutElement>().minHeight = 120;
            Spacer(0.2f);
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            Refresh();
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
            _continueReason.gameObject.SetActive(!status.Available);
            if (!status.Available)
            {
                loc.Apply(_continueReason, loc.Text(status.ReasonKey));
            }

            bool english = loc.Lang == "en";
            Ui.Recolor(_english, english ? Theme.Cyan : Theme.PanelAlt);
            _englishLabel.color = english ? Theme.Background : Theme.Text;
            Ui.Recolor(_persian, english ? Theme.PanelAlt : Theme.Cyan);
            _persianLabel.color = english ? Theme.Text : Theme.Background;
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
}
