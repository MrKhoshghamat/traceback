using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Traceback.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Traceback.Tests
{
    public class MotionTests
    {
        private const string SeedPref = "traceback.seed_override";
        private const string LanguagePref = "traceback.language";
        private const string SeedEnv = "TRACEBACK_SEED";
        private const string SceneName = "Traceback";

        private static readonly string[] SaveFileNames = { "traceback_run.json", "traceback_run.json.tmp", "traceback_run.json.bak" };

        private readonly Dictionary<string, byte[]> _savedFiles = new Dictionary<string, byte[]>();
        private string _oldSeedPref;
        private string _oldLanguagePref;
        private string _oldSeedEnv;
        private bool _oldEnabled;
        private readonly List<GameObject> _made = new List<GameObject>();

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
            _oldEnabled = Motion.Enabled;
            Motion.Enabled = true;
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Motion.Enabled = _oldEnabled;
            foreach (GameObject go in _made)
            {
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }

            _made.Clear();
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
        public IEnumerator Value_ReachesEnd_Monotonic()
        {
            GameObject owner = Make("Owner");
            var values = new List<float>();
            Motion.Value(owner, "v", 10f, 20f, 0.2f, v => values.Add(v));
            float end = Time.unscaledTime + 0.2f;
            while (Time.unscaledTime < end)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            Assert.Greater(values.Count, 2);
            Assert.AreEqual(20f, values[values.Count - 1]);
            for (int i = 1; i < values.Count; i++)
            {
                Assert.GreaterOrEqual(values[i], values[i - 1], "not monotonic at " + i);
            }

            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Disabled_AppliesEndStatesAtOnce()
        {
            Motion.Enabled = false;
            RectTransform canvas = MakeCanvas();
            var group = Make("Group", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
            group.alpha = 0f;
            Motion.Fade(group, 0f, 0.7f, 0.3f);
            Assert.AreEqual(0.7f, group.alpha);

            float last = -1f;
            Motion.Value(group, "v", 0f, 5f, 0.3f, v => last = v);
            Assert.AreEqual(5f, last);

            RectTransform rt = MakeRect("Slide", canvas);
            rt.localPosition = new Vector3(10f, 20f, 0f);
            Motion.SlideIn(rt, new Vector2(100f, 0f), 0.3f, 0f);
            Assert.AreEqual(new Vector3(10f, 20f, 0f), rt.localPosition);

            rt.localScale = new Vector3(2f, 2f, 1f);
            Motion.Pop(rt, 1.5f, 0.3f);
            Assert.AreEqual(Vector3.one, rt.localScale);

            int before = canvas.childCount;
            Motion.FloatText(canvas, null, "+1", Color.white, Vector2.zero, 40f);
            Assert.AreEqual(before, canvas.childCount);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Value_SecondReplacesFirst()
        {
            GameObject owner = Make("Owner");
            int first = 0;
            int second = 0;
            Motion.Value(owner, "c", 0f, 1f, 0.2f, v => first++);
            int firstAtSwitch = first;
            Motion.Value(owner, "c", 0f, 1f, 0.1f, v => second++);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return null;
            Assert.AreEqual(firstAtSwitch, first, "first tween kept running");
            Assert.Greater(second, 0);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DestroyedTarget_LogsNothing()
        {
            GameObject owner = Make("Owner");
            RectTransform canvas = MakeCanvas();
            RectTransform rt = MakeRect("Victim", canvas);
            Motion.Value(owner, "v", 0f, 1f, 0.3f, v => { });
            Motion.Pop(rt, 1.4f, 0.3f);
            Motion.SlideIn(rt, new Vector2(50f, 0f), 0.3f, 0f);
            yield return null;
            UnityEngine.Object.Destroy(owner);
            UnityEngine.Object.Destroy(rt.gameObject);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SlideIn_EndsAtLayoutPosition_PopEndsAtOne()
        {
            RectTransform canvas = MakeCanvas();
            RectTransform row = MakeRect("Row", canvas);
            row.sizeDelta = new Vector2(600f, 100f);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            RectTransform a = MakeRect("A", row);
            RectTransform b = MakeRect("B", row);
            a.gameObject.AddComponent<LayoutElement>().preferredWidth = 100f;
            b.gameObject.AddComponent<LayoutElement>().preferredWidth = 100f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            Vector3 expected = b.localPosition;

            Motion.SlideIn(b, new Vector2(80f, 0f), 0.2f, 0f);
            Motion.Pop(b, 1.3f, 0.2f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return null;
            yield return null;
            Assert.AreEqual(expected, b.localPosition);
            Assert.AreEqual(Vector3.one, b.localScale);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FloatText_RisesAndDestroysItself()
        {
            RectTransform canvas = MakeCanvas();
            Motion.FloatText(canvas, null, "+1", Color.white, Vector2.zero, 40f);
            Assert.AreEqual(1, canvas.childCount);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return null;
            yield return null;
            Assert.AreEqual(0, canvas.childCount);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ScreenFade_KeepsInputOpen_AndCompletes()
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, "en");
            yield return Boot();

            GameApp app = GameApp.Instance;
            app.RequestNewRun();
            RectTransform map = FindMapRoot();
            Assert.IsNotNull(map, "map root not found");
            CanvasGroup group = map.GetComponent<CanvasGroup>();
            Assert.IsNotNull(group);
            Assert.IsTrue(group.blocksRaycasts);
            Assert.IsTrue(group.interactable);
            Assert.Less(group.alpha, 1f);

            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;
            Assert.AreEqual(1f, group.alpha);
            Assert.IsTrue(group.blocksRaycasts);
            Assert.IsTrue(group.interactable);
            LogAssert.NoUnexpectedReceived();
        }

        // ---- helpers ----

        private GameObject Make(string name, params Type[] components)
        {
            var go = new GameObject(name, components);
            _made.Add(go);
            return go;
        }

        private RectTransform MakeCanvas()
        {
            return (RectTransform)Make("MotionTestCanvas", typeof(RectTransform), typeof(Canvas)).transform;
        }

        private RectTransform MakeRect(string name, RectTransform parent)
        {
            GameObject go = Make(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static RectTransform FindMapRoot()
        {
            foreach (RectTransform rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (rt.name == "Map")
                {
                    return rt;
                }
            }

            return null;
        }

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
    }
}
