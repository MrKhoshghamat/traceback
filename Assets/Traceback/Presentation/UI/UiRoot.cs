using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Traceback.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    // Builds the canvas and owns every screen container and overlay. Implements the host interface the app layer talks to.
    public sealed class UiRoot : MonoBehaviour, IUiHost
    {
        private const float ToastSeconds = 2.5f;

        private static readonly IReadOnlyList<GameEvent> NoEvents = new List<GameEvent>().AsReadOnly();

        private readonly Dictionary<AppScreen, IScreenView> _views = new Dictionary<AppScreen, IScreenView>();

        private GameApp _app;
        private UiContext _ctx;
        private RectTransform _screenLayer;
        private RectTransform _overlayLayer;
        private DialogOverlay _confirm;
        private DialogOverlay _error;
        private ToastOverlay _toast;
        private FatalOverlay _fatal;
        private Coroutine _toastRoutine;
        private AppScreen _current = AppScreen.MainMenu;
        private bool _hasCurrent;

        public static UiRoot Create(GameApp app, TMP_FontAsset font)
        {
            var go = new GameObject("TracebackUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            UiRoot root = go.AddComponent<UiRoot>();
            root.Init(app, font);
            return root;
        }

        private void Init(GameApp app, TMP_FontAsset font)
        {
            _app = app;
            _ctx = new UiContext();
            _ctx.App = app;
            _ctx.Font = font;
            _ctx.Root = this;

            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            EnsureEventSystem();

            var canvasRect = (RectTransform)transform;

            // Solid navy, then the gradient and the faint grid, so every screen shows them through its transparent root.
            Image background = Ui.Panel("Background", canvasRect, Theme.Navy);
            Ui.Stretch(background.rectTransform);
            Neon.Backdrop(canvasRect);
            background.rectTransform.SetAsFirstSibling();

            _screenLayer = Ui.Rect("Screens", canvasRect);
            Ui.Stretch(_screenLayer);
            _screenLayer.gameObject.AddComponent<SafeArea>();

            _overlayLayer = Ui.Rect("Overlays", canvasRect);
            Ui.Stretch(_overlayLayer);

            _confirm = new DialogOverlay(_ctx, _overlayLayer, "Confirm");
            _error = new DialogOverlay(_ctx, _overlayLayer, "Error");
            _toast = new ToastOverlay(_ctx, _overlayLayer);
            _fatal = new FatalOverlay(_ctx, _overlayLayer);
        }

        private static void EnsureEventSystem()
        {
            EventSystem system = EventSystem.current;
            if (system == null)
            {
                system = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            if (system == null)
            {
                var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                system = go.GetComponent<EventSystem>();
            }

            // A horizontal scroll gesture must not be taken as a tap.
            system.pixelDragThreshold = Mathf.Max(10, (int)(Screen.dpi / 160f * 10f));
        }

        public void ShowScreen(AppScreen screen, RunState state)
        {
            _confirm.Hide();
            _error.Hide();

            foreach (KeyValuePair<AppScreen, IScreenView> pair in _views)
            {
                if (pair.Key != screen)
                {
                    pair.Value.Root.gameObject.SetActive(false);
                }
            }

            IScreenView view = GetOrBuild(screen);
            view.Root.gameObject.SetActive(true);
            CanvasGroup group = view.Root.GetComponent<CanvasGroup>();
            if (group == null)
            {
                group = view.Root.gameObject.AddComponent<CanvasGroup>();
            }

            Motion.Fade(group, 0f, 1f, 0.2f);
            _current = screen;
            _hasCurrent = true;
            view.Render(state, NoEvents);
        }

        public void Render(RunState state, IReadOnlyList<GameEvent> events)
        {
            IScreenView view;
            if (_hasCurrent && _views.TryGetValue(_current, out view))
            {
                view.Render(state, events ?? NoEvents);
            }
        }

        public void ShowConfirm(string titleKey, string bodyKey, Action onYes)
        {
            _confirm.Show(titleKey, bodyKey, null, "ui.yes", "ui.cancel", false, onYes);
        }

        public void ShowError(string message, Action retry)
        {
            _error.Show("ui.error.title", null, message, "ui.retry", "ui.cancel", true, retry);
        }

        public void ShowToast(string message)
        {
            if (_toastRoutine != null)
            {
                StopCoroutine(_toastRoutine);
            }

            _toast.Show(message);
            _toastRoutine = StartCoroutine(HideToastLater());
        }

        public void Relocalize()
        {
            foreach (KeyValuePair<AppScreen, IScreenView> pair in _views)
            {
                pair.Value.Relocalize(_app.State);
            }

            _confirm.Relocalize();
            _error.Relocalize();
        }

        public void ShowFatal(string message)
        {
            _confirm.Hide();
            _error.Hide();
            _fatal.Show(message);
        }

        private IEnumerator HideToastLater()
        {
            yield return new WaitForSecondsRealtime(ToastSeconds);
            _toast.Hide();
            _toastRoutine = null;
        }

        private IScreenView GetOrBuild(AppScreen screen)
        {
            IScreenView view;
            if (_views.TryGetValue(screen, out view))
            {
                return view;
            }

            view = CreateView(screen);
            view.Build(_ctx, _screenLayer);
            _views[screen] = view;
            return view;
        }

        private static IScreenView CreateView(AppScreen screen)
        {
            switch (screen)
            {
                case AppScreen.MainMenu:
                    return new MainMenuScreen();
                case AppScreen.Map:
                    return new MapScreen();
                case AppScreen.Reward:
                    return new RewardScreen();
                case AppScreen.Victory:
                case AppScreen.Defeat:
                    return new ResultScreen();
                case AppScreen.Combat:
                    if (ScreenRegistry.CombatFactory != null)
                    {
                        return ScreenRegistry.CombatFactory();
                    }

                    return new PlaceholderScreen();
                default:
                    throw new ArgumentOutOfRangeException("screen", "Unknown screen: " + screen);
            }
        }

        // Shown for the combat screen until the combat view registers itself.
        private sealed class PlaceholderScreen : IScreenView
        {
            private UiContext _ctx;
            private TMP_Text _label;

            public RectTransform Root { get; private set; }

            public void Build(UiContext ctx, RectTransform parent)
            {
                _ctx = ctx;
                Root = Ui.Rect("CombatPlaceholder", parent);
                Ui.Stretch(Root);
                _label = Ui.Label("Loading", Root, ctx.Font, 48, Theme.TextDim, TextAlignmentOptions.Center);
                Ui.Stretch(_label.rectTransform, 48, 48, 48, 48);
            }

            public void Render(RunState state, IReadOnlyList<GameEvent> events)
            {
                Refresh();
            }

            public void Relocalize(RunState state)
            {
                Refresh();
            }

            private void Refresh()
            {
                Localizer loc = _ctx.App.Loc;
                loc.Apply(_label, loc.Text("ui.combat.loading"));
            }
        }
    }
}
