using System.Collections.Generic;
using System.Globalization;
using TMPro;
using Traceback.Core;
using UnityEngine;

namespace Traceback.Presentation
{
    // Used for both Victory and Defeat.
    public sealed class ResultScreen : IScreenView
    {
        private UiContext _ctx;
        private GameApp _app;
        private int _token;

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

            RectTransform topGap = Ui.Rect("TopGap", Root);
            Ui.Size(topGap, -1, -1, -1, 1);

            _title = Ui.Label("Title", Root, font, 90, Theme.Cyan, TextAlignmentOptions.Center);
            _body = Ui.Label("Body", Root, font, 44, Theme.Text, TextAlignmentOptions.Center);
            _seed = Ui.Label("Seed", Root, font, 34, Theme.TextDim, TextAlignmentOptions.Center);

            RectTransform bottomGap = Ui.Rect("BottomGap", Root);
            Ui.Size(bottomGap, -1, -1, -1, 1);

            Ui.Button("Restart", Root, font, Theme.Cyan, Theme.Background, 50, OnRestart, out _restartLabel);
            Ui.Button("MainMenu", Root, font, Theme.PanelAlt, Theme.Text, 50, OnMainMenu, out _menuLabel);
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
            _title.color = victory ? Theme.Cyan : Theme.Danger;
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

            loc.Apply(_seed, loc.Text("ui.result.seed", state.Seed.ToString(CultureInfo.InvariantCulture)));
            loc.Apply(_restartLabel, loc.Text("ui.result.restart"));
            loc.Apply(_menuLabel, loc.Text("ui.result.main_menu"));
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
