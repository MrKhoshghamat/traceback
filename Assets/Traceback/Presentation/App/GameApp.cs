using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TMPro;
using Traceback.Core;
using UnityEngine;

namespace Traceback.Presentation
{
    // Owns the run state and the single command path. Only this class runs the engine and writes the save.
    public sealed class GameApp : MonoBehaviour
    {
        private const string LanguagePref = "traceback.language";
        private const string SeedOverridePref = "traceback.seed_override";
        private const string SeedEnvironmentVariable = "TRACEBACK_SEED";
        private const string DefaultLanguage = "fa";

        private SaveStore _store;
        private IUiHost _ui;
        private bool _ready;

        public static GameApp Instance { get; private set; }

        public ContentDb Content { get; private set; }

        public TextCatalog Catalog { get; private set; }

        public Localizer Loc { get; private set; }

        // The current committed state; null when there is none.
        public RunState State { get; private set; }

        public AppScreen Screen { get; private set; }

        public bool Busy { get; private set; }

        // Incremented on every screen change and language change. Screens capture it when rendering.
        public int ScreenToken { get; private set; }

        public TMP_FontAsset Font { get; private set; }

        // Raised after every adopted command.
        public event Action<RunState, IReadOnlyList<GameEvent>> Committed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null || UnityEngine.Object.FindFirstObjectByType<GameApp>() != null)
            {
                return;
            }

            var go = new GameObject("TracebackApp");
            go.AddComponent<GameApp>();
        }

        public static AppScreen ScreenFor(RunPhase phase)
        {
            switch (phase)
            {
                case RunPhase.Map:
                    return AppScreen.Map;
                case RunPhase.Combat:
                    return AppScreen.Combat;
                case RunPhase.Reward:
                    return AppScreen.Reward;
                case RunPhase.Victory:
                    return AppScreen.Victory;
                case RunPhase.Defeat:
                    return AppScreen.Defeat;
                default:
                    throw new ArgumentOutOfRangeException("phase", "Unknown phase: " + phase);
            }
        }

        // "InsufficientBandwidth" becomes "insufficient_bandwidth".
        public static string SnakeCase(ErrorCode code)
        {
            string name = code.ToString();
            var sb = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsUpper(c))
                {
                    if (i > 0)
                    {
                        sb.Append('_');
                    }

                    sb.Append(char.ToLowerInvariant(c));
                }
                else
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        public bool IsCurrent(int screenToken)
        {
            return screenToken == ScreenToken;
        }

        /// <summary>
        /// The one way to change the run. The engine runs on the current state and produces a candidate state.
        /// The candidate is saved first; only when the save succeeds does it become State and get announced.
        /// A rejected command or a failed save therefore leaves State, and the save file, exactly as they were,
        /// and a retry runs against that same unchanged state.
        /// </summary>
        public void Submit(GameCommand command)
        {
            if (Busy || State == null || command == null || !_ready)
            {
                return;
            }

            Busy = true;
            CommandResult result;
            bool saved = false;
            try
            {
                result = RunEngine.Execute(Content, State, command);
                if (result.Ok)
                {
                    SaveResult save = _store.Commit(result.State);
                    if (save.Ok)
                    {
                        State = result.State;
                        saved = true;
                    }
                    else
                    {
                        Debug.LogWarning("Traceback save failed: " + save.Error);
                    }
                }
            }
            finally
            {
                Busy = false;
            }

            if (!result.Ok)
            {
                _ui.ShowToast(Loc.Text("error." + SnakeCase(result.Error)));
                return;
            }

            if (!saved)
            {
                _ui.ShowError(Loc.Text("error.save_failed"), () => Submit(command));
                return;
            }

            Action<RunState, IReadOnlyList<GameEvent>> handler = Committed;
            if (handler != null)
            {
                handler(State, result.Events);
            }

            AppScreen target = ScreenFor(State.Phase);
            if (target != Screen)
            {
                ChangeScreen(target);
            }
            else
            {
                _ui.Render(State, result.Events);
            }
        }

        public void RequestNewRun()
        {
            if (Busy || !_ready)
            {
                return;
            }

            if (_store.HasActiveRun(Content))
            {
                _ui.ShowConfirm("ui.confirm_new_run.title", "ui.confirm_new_run.body", StartNewRun);
            }
            else
            {
                StartNewRun();
            }
        }

        public void Restart()
        {
            if (State == null || State.Phase == RunPhase.Victory || State.Phase == RunPhase.Defeat)
            {
                StartNewRun();
            }
            else
            {
                RequestNewRun();
            }
        }

        // Reads the save file. Consumes no RNG and does not change State.
        public ContinueStatus GetContinueStatus()
        {
            if (!_ready)
            {
                return new ContinueStatus(false, "ui.continue.none");
            }

            return StatusOf(_store.Load(Content));
        }

        public void ContinueRun()
        {
            if (Busy || !_ready)
            {
                return;
            }

            LoadResult load = _store.Load(Content);
            ContinueStatus status = StatusOf(load);
            if (!status.Available)
            {
                _ui.ShowToast(Loc.Text(status.ReasonKey));
                return;
            }

            State = load.State;
            ChangeScreen(ScreenFor(State.Phase));
        }

        // Leaves the saved run untouched.
        public void GoToMainMenu()
        {
            if (!_ready)
            {
                return;
            }

            ChangeScreen(AppScreen.MainMenu);
        }

        public void SetLanguage(string lang)
        {
            if (Catalog == null || (lang != "en" && lang != "fa"))
            {
                return;
            }

            PlayerPrefs.SetString(LanguagePref, lang);
            PlayerPrefs.Save();
            Loc = new Localizer(Catalog, lang);
            ScreenToken++;
            if (_ui != null)
            {
                _ui.Relocalize();
            }
        }

        // The seed comes from TRACEBACK_SEED, then the PlayerPrefs override, then the clock.
        public ulong ChooseSeed()
        {
            ulong value;
            string fromEnvironment = Environment.GetEnvironmentVariable(SeedEnvironmentVariable);
            if (TryParseSeed(fromEnvironment, out value))
            {
                return value;
            }

            if (TryParseSeed(PlayerPrefs.GetString(SeedOverridePref, string.Empty), out value))
            {
                return value;
            }

            unchecked
            {
                ulong ticks = (ulong)DateTime.UtcNow.Ticks;
                ulong tick = (ulong)(uint)Environment.TickCount;
                return (ticks * 6364136223846793005UL) ^ (tick * 1442695040888963407UL) ^ (ticks >> 17);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Application.targetFrameRate = 60;
            UnityEngine.Screen.orientation = ScreenOrientation.Portrait;

            string failure = LoadCatalogAndContent();
            string lang = PlayerPrefs.GetString(LanguagePref, DefaultLanguage);
            if (lang != "en" && lang != "fa")
            {
                lang = DefaultLanguage;
            }

            if (Catalog != null)
            {
                Loc = new Localizer(Catalog, lang);
            }

            Font = Resources.Load<TMP_FontAsset>("Fonts/TracebackFont");
            if (Font == null)
            {
                Font = TMP_Settings.defaultFontAsset;
                Debug.LogError("Traceback font missing: run Traceback/Setup Project");
            }

            _store = new SaveStore(Path.Combine(Application.persistentDataPath, "traceback_run.json"), new SystemSaveFileSystem());
            _ui = UiRoot.Create(this, Font);

            if (failure != null)
            {
                Debug.LogError("Traceback content failed: " + failure);
                _ui.ShowFatal(Loc != null ? Loc.Text("ui.fatal.content", failure) : failure);
                return;
            }

            _ready = true;
            ChangeScreen(AppScreen.MainMenu);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Returns null on success, otherwise the first problem found.
        private string LoadCatalogAndContent()
        {
            var textAsset = Resources.Load<TextAsset>("traceback_text");
            var contentAsset = Resources.Load<TextAsset>("traceback_content");
            if (textAsset == null)
            {
                return "traceback_text.json is missing";
            }

            try
            {
                Catalog = TextCatalog.Load(textAsset.text);
            }
            catch (Exception ex)
            {
                return ex.Message;
            }

            if (contentAsset == null)
            {
                return "traceback_content.json is missing";
            }

            try
            {
                ContentDb db = ContentLoader.Load(contentAsset.text);
                IReadOnlyList<string> problems = ContentValidator.Validate(db);
                if (problems.Count > 0)
                {
                    return problems[0];
                }

                Content = db;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }

            return null;
        }

        private void StartNewRun()
        {
            if (Busy || !_ready)
            {
                return;
            }

            Busy = true;
            CommandResult result;
            SaveResult save = null;
            try
            {
                result = RunEngine.StartRun(Content, ChooseSeed());
                if (result.Ok)
                {
                    save = _store.Commit(result.State);
                    if (save.Ok)
                    {
                        State = result.State;
                    }
                }
            }
            finally
            {
                Busy = false;
            }

            if (!result.Ok)
            {
                _ui.ShowToast(Loc.Text("error." + SnakeCase(result.Error)));
                return;
            }

            if (!save.Ok)
            {
                Debug.LogWarning("Traceback save failed: " + save.Error);
                _ui.ShowError(Loc.Text("error.save_failed"), StartNewRun);
                return;
            }

            ChangeScreen(ScreenFor(State.Phase));
        }

        private void ChangeScreen(AppScreen screen)
        {
            Screen = screen;
            ScreenToken++;
            _ui.ShowScreen(screen, State);
        }

        private static ContinueStatus StatusOf(LoadResult load)
        {
            switch (load.Error)
            {
                case LoadError.None:
                    if (load.State.Phase == RunPhase.Victory || load.State.Phase == RunPhase.Defeat)
                    {
                        return new ContinueStatus(false, "ui.continue.finished");
                    }

                    return new ContinueStatus(true, null);
                case LoadError.Missing:
                    return new ContinueStatus(false, "ui.continue.none");
                case LoadError.UnsupportedVersion:
                    return new ContinueStatus(false, "ui.continue.version");
                case LoadError.UnknownContent:
                    return new ContinueStatus(false, "ui.continue.unknown_content");
                default:
                    return new ContinueStatus(false, "ui.continue.corrupt");
            }
        }

        private static bool TryParseSeed(string text, out ulong value)
        {
            value = 0;
            return !string.IsNullOrEmpty(text)
                && ulong.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }
    }
}
