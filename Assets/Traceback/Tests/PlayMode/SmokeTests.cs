using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using Traceback.Core;
using Traceback.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Traceback.Tests
{
    public class SmokeTests
    {
        private const string SeedPref = "traceback.seed_override";
        private const string LanguagePref = "traceback.language";
        private const string SeedEnv = "TRACEBACK_SEED";
        private const string SceneName = "Traceback";

        private static readonly string[] GlassArchiveSeed4 =
        {
            "SelectNode node.relay_gate",
            "PlayCard 5 card.mirror_shell",
            "PlayCard 2 card.signal_spike",
            "EndTurn",
            "PlayCard 10 card.pulse_burst",
            "PlayCard 1 card.signal_spike",
            "EndTurn",
            "PlayCard 10 card.pulse_burst",
            "ChooseReward 0",
            "SelectNode node.glass_archive",
            "PlayCard 10 card.pulse_burst",
            "PlayCard 4 card.signal_spike",
            "EndTurn",
            "PlayCard 7 card.mirror_shell",
            "PlayCard 5 card.mirror_shell",
            "EndTurn",
            "PlayCard 11 card.phase_cut",
            "PlayCard 1 card.signal_spike",
            "ChooseReward 0",
            "SelectNode node.mainframe",
            "PlayCard 6 card.mirror_shell",
            "PlayCard 5 card.mirror_shell",
            "EndTurn",
            "PlayCard 10 card.pulse_burst",
            "PlayCard 4 card.signal_spike",
            "EndTurn",
            "PlayCard 2 card.signal_spike",
            "PlayCard 3 card.signal_spike",
            "PlayCard 1 card.signal_spike",
            "EndTurn",
            "PlayCard 6 card.mirror_shell",
            "PlayCard 11 card.phase_cut",
            "EndTurn",
            "PlayCard 12 card.deep_freeze",
            "PlayCard 4 card.signal_spike"
        };

        private static readonly string[] SaveFileNames = { "traceback_run.json", "traceback_run.json.tmp", "traceback_run.json.bak" };

        private readonly Dictionary<string, byte[]> _savedFiles = new Dictionary<string, byte[]>();
        private string _oldSeedPref;
        private string _oldLanguagePref;
        private string _oldSeedEnv;
        private readonly List<AppScreen> _screens = new List<AppScreen>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedFiles.Clear();
            foreach (string name in SaveFileNames)
            {
                string path = SavePath(name);
                if (File.Exists(path))
                {
                    _savedFiles[name] = File.ReadAllBytes(path);
                    File.Delete(path);
                }
            }

            _oldSeedPref = PlayerPrefs.HasKey(SeedPref) ? PlayerPrefs.GetString(SeedPref) : null;
            _oldLanguagePref = PlayerPrefs.HasKey(LanguagePref) ? PlayerPrefs.GetString(LanguagePref) : null;
            _oldSeedEnv = Environment.GetEnvironmentVariable(SeedEnv);
            Environment.SetEnvironmentVariable(SeedEnv, null);
            PlayerPrefs.DeleteKey(SeedPref);
            PlayerPrefs.DeleteKey(LanguagePref);
            _screens.Clear();
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (string name in SaveFileNames)
            {
                string path = SavePath(name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                byte[] bytes;
                if (_savedFiles.TryGetValue(name, out bytes))
                {
                    File.WriteAllBytes(path, bytes);
                }
            }

            RestorePref(SeedPref, _oldSeedPref);
            RestorePref(LanguagePref, _oldLanguagePref);
            PlayerPrefs.Save();
            Environment.SetEnvironmentVariable(SeedEnv, _oldSeedEnv);
            yield break;
        }

        [UnityTest]
        public IEnumerator Victory_Seed4_GlassArchive()
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, "en");
            yield return Boot();

            GameApp app = GameApp.Instance;
            app.RequestNewRun();
            yield return null;
            Assert.AreEqual(AppScreen.Map, app.Screen);
            Assert.AreEqual(1, app.State.Revision);

            int rewardVisits = 0;
            AppScreen last = app.Screen;
            foreach (string line in GlassArchiveSeed4)
            {
                int before = app.State.Revision;
                app.Submit(ToCommand(line, before));
                yield return WaitIdle();
                Assert.AreEqual(before + 1, app.State.Revision, "command rejected: " + line);
                if (app.Screen != last && app.Screen == AppScreen.Reward)
                {
                    rewardVisits++;
                }

                last = app.Screen;
            }

            Assert.AreEqual(AppScreen.Victory, app.Screen);
            Assert.AreEqual(RunPhase.Victory, app.State.Phase);
            Assert.AreEqual(2, rewardVisits);
            ContinueStatus status = app.GetContinueStatus();
            Assert.IsFalse(status.Available);
            Assert.AreEqual("ui.continue.finished", status.ReasonKey);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Lockdown_Reckless()
        {
            PlayerPrefs.SetString(SeedPref, "1");
            PlayerPrefs.SetString(LanguagePref, "en");
            yield return Boot();

            GameApp app = GameApp.Instance;
            app.RequestNewRun();
            yield return null;
            Assert.AreEqual(AppScreen.Map, app.Screen);
            app.Submit(new SelectNode(app.State.Revision, "node.relay_gate"));
            yield return WaitIdle();

            int steps = 0;
            while (steps < 400 && app.State.Phase != RunPhase.Victory && app.State.Phase != RunPhase.Defeat)
            {
                steps++;
                RunState s = app.State;
                int revision = s.Revision;
                GameCommand command;
                if (s.Phase == RunPhase.Reward)
                {
                    command = new ChooseReward(revision, 0);
                }
                else if (s.Phase == RunPhase.Map)
                {
                    command = new SelectNode(revision, RunEngine.AvailableNodes(app.Content, s)[0]);
                }
                else
                {
                    command = new EndTurn(revision);
                    int best = int.MinValue;
                    foreach (int id in s.Combat.Hand)
                    {
                        CardPreview preview = RunEngine.Preview(app.Content, s, id);
                        int delta = preview.TraceAfter - preview.TraceBefore;
                        if (preview.Playable && delta > best)
                        {
                            best = delta;
                            command = new PlayCard(revision, id);
                        }
                    }
                }

                app.Submit(command);
                yield return WaitIdle();
                Assert.AreEqual(revision + 1, app.State.Revision, "command rejected at step " + steps);
            }

            Assert.AreEqual(RunPhase.Defeat, app.State.Phase, "steps: " + steps);
            Assert.AreEqual(DefeatReason.Lockdown, app.State.DefeatReason);
            Assert.AreEqual(AppScreen.Defeat, app.Screen);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Continue_FromMap_Combat_Reward()
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, "en");
            yield return Boot();

            GameApp app = GameApp.Instance;
            app.RequestNewRun();
            yield return null;
            Assert.AreEqual(AppScreen.Map, app.Screen);
            int revision = app.State.Revision;

            // Map.
            yield return Restart();
            app = GameApp.Instance;
            app.ContinueRun();
            yield return null;
            Assert.AreEqual(AppScreen.Map, app.Screen);
            Assert.AreEqual(revision, app.State.Revision);

            // Combat, after one card.
            int index = 0;
            for (; index < 2; index++)
            {
                yield return Run(app, GlassArchiveSeed4[index]);
            }

            Assert.AreEqual(RunPhase.Combat, app.State.Phase);
            revision = app.State.Revision;
            List<int> hand = new List<int>(app.State.Combat.Hand);
            int trace = app.State.Combat.Trace;
            yield return Restart();
            app = GameApp.Instance;
            app.ContinueRun();
            yield return null;
            Assert.AreEqual(AppScreen.Combat, app.Screen);
            Assert.AreEqual(revision, app.State.Revision);
            CollectionAssert.AreEqual(hand, app.State.Combat.Hand);
            Assert.AreEqual(trace, app.State.Combat.Trace);

            // Reward, after winning the first combat.
            while (app.State.Phase != RunPhase.Reward)
            {
                yield return Run(app, GlassArchiveSeed4[index]);
                index++;
                Assert.Less(index, GlassArchiveSeed4.Length);
            }

            revision = app.State.Revision;
            List<string> rewards = new List<string>(app.State.PendingRewards);
            Assert.IsNotEmpty(rewards);
            yield return Restart();
            app = GameApp.Instance;
            app.ContinueRun();
            yield return null;
            Assert.AreEqual(AppScreen.Reward, app.Screen);
            Assert.AreEqual(revision, app.State.Revision);
            CollectionAssert.AreEqual(rewards, app.State.PendingRewards);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NewRun_RequiresConfirmation_WhenActive()
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, "en");
            yield return Boot();

            GameApp app = GameApp.Instance;
            app.RequestNewRun();
            yield return null;
            yield return Run(app, GlassArchiveSeed4[0]);
            RunState before = app.State;
            Assert.AreEqual(RunPhase.Combat, before.Phase);
            Assert.Greater(before.Revision, 1);

            app.RequestNewRun();
            yield return null;
            Assert.AreSame(before, app.State);
            Assert.AreEqual(AppScreen.Combat, app.Screen);

            Button yes = FindConfirmYes();
            Assert.IsNotNull(yes, "confirm dialog not shown");
            yes.onClick.Invoke();
            yield return WaitIdle();

            Assert.AreEqual(1, app.State.Revision);
            Assert.AreEqual(RunPhase.Map, app.State.Phase);
            Assert.AreEqual(AppScreen.Map, app.Screen);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Persian_Labels_NoMissingGlyphs()
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, "fa");
            yield return Boot();

            GameApp app = GameApp.Instance;
            Assert.AreEqual("fa", app.Loc.Lang);
            Assert.AreEqual(AppScreen.MainMenu, app.Screen);
            yield return Settle();
            AssertTexts();

            // Switch away and back through the public API.
            app.SetLanguage("en");
            yield return Settle();
            Assert.AreEqual("en", app.Loc.Lang);
            app.SetLanguage("fa");
            yield return Settle();
            Assert.AreEqual("fa", PlayerPrefs.GetString(LanguagePref));
            AssertTexts();

            app.RequestNewRun();
            yield return Settle();
            Assert.AreEqual(AppScreen.Map, app.Screen);
            AssertTexts();

            yield return Run(app, GlassArchiveSeed4[0]);
            yield return Settle();
            Assert.AreEqual(AppScreen.Combat, app.Screen);
            AssertTexts();

            // Tutorial overlay, every page.
            GameObject tutorial = FindActive("Tutorial");
            Assert.IsNotNull(tutorial, "tutorial overlay not visible");
            for (int page = 0; page < TutorialOverlay.PageCount; page++)
            {
                yield return Settle();
                AssertTexts();
                Button next = FindActiveButton(tutorial, "Next");
                if (next != null)
                {
                    next.onClick.Invoke();
                }
            }

            LogAssert.NoUnexpectedReceived();
        }

        // ---- helpers ----

        private static string SavePath(string name)
        {
            return Path.Combine(Application.persistentDataPath, name);
        }

        private static void RestorePref(string key, string value)
        {
            if (value == null)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetString(key, value);
            }
        }

        private static IEnumerator Boot()
        {
            SceneManager.LoadScene(SceneName);
            yield return null;
            float deadline = Time.realtimeSinceStartup + 30f;
            while ((GameApp.Instance == null || GameApp.Instance.Content == null || GameApp.Instance.Screen != AppScreen.MainMenu)
                && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsNotNull(GameApp.Instance, "GameApp did not start");
            Assert.AreEqual(AppScreen.MainMenu, GameApp.Instance.Screen);
            yield return null;
        }

        // Simulates an app restart: destroy the app objects, then reload the scene.
        private static IEnumerator Restart()
        {
            foreach (GameApp app in UnityEngine.Object.FindObjectsByType<GameApp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(app.gameObject);
            }

            foreach (UiRoot ui in UnityEngine.Object.FindObjectsByType<UiRoot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(ui.gameObject);
            }

            foreach (UnityEngine.EventSystems.EventSystem es in UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                UnityEngine.Object.Destroy(es.gameObject);
            }

            yield return null;
            yield return Boot();
        }

        private static IEnumerator WaitIdle()
        {
            yield return null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (GameApp.Instance.Busy && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsFalse(GameApp.Instance.Busy);
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        private static IEnumerator Run(GameApp app, string line)
        {
            int before = app.State.Revision;
            app.Submit(ToCommand(line, before));
            yield return WaitIdle();
            Assert.AreEqual(before + 1, app.State.Revision, "command rejected: " + line);
        }

        private static GameCommand ToCommand(string line, int revision)
        {
            string[] parts = line.Split(' ');
            switch (parts[0])
            {
                case "SelectNode":
                    return new SelectNode(revision, parts[1]);
                case "PlayCard":
                    return new PlayCard(revision, int.Parse(parts[1]));
                case "EndTurn":
                    return new EndTurn(revision);
                case "ChooseReward":
                    return new ChooseReward(revision, int.Parse(parts[1]));
                default:
                    throw new ArgumentException("Unknown command: " + line);
            }
        }

        private static Button FindConfirmYes()
        {
            foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (button.name != "Primary")
                {
                    continue;
                }

                for (Transform t = button.transform.parent; t != null; t = t.parent)
                {
                    if (t.name == "Confirm")
                    {
                        return button;
                    }
                }
            }

            return null;
        }

        private static GameObject FindActive(string name)
        {
            foreach (RectTransform rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (rt.name == name)
                {
                    return rt.gameObject;
                }
            }

            return null;
        }

        private static Button FindActiveButton(GameObject root, string name)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(false))
            {
                if (button.name == name)
                {
                    return button;
                }
            }

            return null;
        }

        private static void AssertTexts()
        {
            bool anyRtl = false;
            TMP_Text[] texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            Assert.IsNotEmpty(texts);
            foreach (TMP_Text text in texts)
            {
                text.ForceMeshUpdate();
                if (text.isRightToLeftText)
                {
                    anyRtl = true;
                }

                Assert.IsFalse(text.text.Contains("[" + "ui."), "missing key in " + text.name + ": " + text.text);
                foreach (char c in text.text)
                {
                    if (!char.IsControl(c) && !text.font.HasCharacter(c, true, true))
                        Assert.Fail("glyph U+" + ((int)c).ToString("X4") + " missing in " + text.name + ": " + text.text);
                }
            }

            // Guard: the font really lacks U+26A0, so the glyph check above can fail.
            Assert.IsFalse(texts[0].font.HasCharacter('\u26A0', true, true), "glyph check cannot detect missing glyphs");

            Assert.IsTrue(anyRtl, "no right-to-left text found");
        }
    }
}
