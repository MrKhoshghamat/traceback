using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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
    // Opt-in: renders the real screens to PNG files at two aspect ratios and two languages and checks that key controls
    // lie inside the canvas. Run through tools/capture-screenshots.sh. The normal PlayMode run skips it.
    [Explicit]
    [Category("Screenshots")]
    public class LayoutScreenshots
    {
        private const string SeedPref = "traceback.seed_override";
        private const string LanguagePref = "traceback.language";
        private const string SeedEnv = "TRACEBACK_SEED";
        private const string SceneName = "Traceback";
        private const float Tolerance = 0.5f;

        private static readonly string[] Seed4 =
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
        private readonly List<string> _failures = new List<string>();
        private bool _oldMotionEnabled;
        private RenderTexture _rt;
        private GameObject _camGo;
        private Camera _cam;
        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RenderMode _oldMode;
        private Camera _oldWorldCamera;
        private float _oldPlaneDistance;
        private CanvasScaler.ScaleMode _oldScaleMode;
        private float _oldScaleFactor;
        private string _oldSeedPref;
        private string _oldLanguagePref;
        private string _oldSeedEnv;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _oldMotionEnabled = Motion.Enabled;
            Motion.Enabled = false;
            _savedFiles.Clear();
            _failures.Clear();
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
            Motion.Enabled = _oldMotionEnabled;
            yield break;
        }

        [UnityTest]
        public IEnumerator Capture_1080x1920_En()
        {
            yield return CaptureAll(1080, 1920, "en");
        }

        [UnityTest]
        public IEnumerator Capture_1080x1920_Fa()
        {
            yield return CaptureAll(1080, 1920, "fa");
        }

        [UnityTest]
        public IEnumerator Capture_1080x2400_En()
        {
            yield return CaptureAll(1080, 2400, "en");
        }

        [UnityTest]
        public IEnumerator Capture_1080x2400_Fa()
        {
            yield return CaptureAll(1080, 2400, "fa");
        }

        private IEnumerator CaptureAll(int w, int h, string lang)
        {
            PlayerPrefs.SetString(SeedPref, "4");
            PlayerPrefs.SetString(LanguagePref, lang);
            yield return Boot();

            GameApp app = GameApp.Instance;
            Assert.AreEqual(lang, app.Loc.Lang);
            Directory.CreateDirectory(OutputDir());

            yield return Settle();
            BeginRender(w, h);
            try
            {
                yield return CaptureScreens(app, w, h, lang);
            }
            finally
            {
                EndRender();
            }

            if (_failures.Count > 0)
            {
                Assert.Fail(_failures.Count + " layout failure(s):\n" + string.Join("\n", _failures));
            }
        }

        private IEnumerator CaptureScreens(GameApp app, int w, int h, string lang)
        {
            yield return Shoot(w, h, lang, "mainmenu");

            app.RequestNewRun();
            yield return Settle();
            Assert.AreEqual(AppScreen.Map, app.Screen);
            yield return Shoot(w, h, lang, "map");

            yield return Run(app, Seed4[0]);
            yield return Settle();
            Assert.AreEqual(AppScreen.Combat, app.Screen);
            GameObject tutorial = FindActive("Tutorial");
            Assert.IsNotNull(tutorial, "tutorial overlay not visible");
            yield return Shoot(w, h, lang, "combat-tutorial");

            Button skip = FindActiveButton(tutorial, "Skip");
            Assert.IsNotNull(skip, "tutorial Skip button not found");
            skip.onClick.Invoke();
            yield return WaitIdle();
            yield return Settle();
            Assert.IsNull(FindActive("Tutorial"), "tutorial still visible after Skip");

            // Select the first card the player can afford, so the preview panel shows.
            Button play = FindByName("Play");
            Assert.IsNotNull(play, "Play button not found");
            Transform hand = FindActive("Hand").transform;
            bool selected = false;
            foreach (Button card in hand.GetComponentsInChildren<Button>(false))
            {
                if (card.name != "Card")
                {
                    continue;
                }

                card.onClick.Invoke();
                yield return Settle();
                if (play.interactable)
                {
                    selected = true;
                    break;
                }
            }

            Assert.IsTrue(selected, "no affordable card in hand");
            CheckCombat(w, h, lang);
            yield return Shoot(w, h, lang, "combat");

            // Replay the verified list up to the first reward, then to the end.
            int index = 1;
            while (app.State.Phase != RunPhase.Reward)
            {
                Assert.Less(index, Seed4.Length);
                yield return Run(app, Seed4[index]);
                index++;
            }

            yield return Settle();
            Assert.AreEqual(AppScreen.Reward, app.Screen);
            CheckButtons(w, h, lang, "reward", new[] { "Take", "Skip" }, new[] { "ui.reward.pick", "ui.reward.skip" });
            yield return Shoot(w, h, lang, "reward");

            for (; index < Seed4.Length; index++)
            {
                yield return Run(app, Seed4[index]);
            }

            yield return Settle();
            Assert.AreEqual(AppScreen.Victory, app.Screen);
            CheckButtons(w, h, lang, "victory", new[] { "Restart", "MainMenu" }, new[] { "ui.result.restart", "ui.result.main_menu" });
            yield return Shoot(w, h, lang, "victory");
        }

        // ---- rendering ----

        // Points the canvas at a dedicated camera that renders into a RenderTexture of the target size. The CanvasScaler
        // reads the display size, not the texture size, so it is switched to a constant factor equal to what
        // ScaleWithScreenSize with match width would give on a screen of this width.
        private void BeginRender(int w, int h)
        {
            UiRoot root = UnityEngine.Object.FindFirstObjectByType<UiRoot>();
            Assert.IsNotNull(root, "UiRoot not found");
            _canvas = root.GetComponent<Canvas>();
            _scaler = root.GetComponent<CanvasScaler>();

            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            _rt.Create();
            _camGo = new GameObject("ScreenshotCamera", typeof(Camera));
            _cam = _camGo.GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black;
            _cam.nearClipPlane = 0.1f;
            _cam.farClipPlane = 100f;
            _cam.targetTexture = _rt;

            _oldMode = _canvas.renderMode;
            _oldWorldCamera = _canvas.worldCamera;
            _oldPlaneDistance = _canvas.planeDistance;
            _oldScaleMode = _scaler.uiScaleMode;
            _oldScaleFactor = _scaler.scaleFactor;

            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _cam;
            _canvas.planeDistance = 1f;
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = w / _scaler.referenceResolution.x;
        }

        private void EndRender()
        {
            if (_canvas != null)
            {
                _canvas.renderMode = _oldMode;
                _canvas.worldCamera = _oldWorldCamera;
                _canvas.planeDistance = _oldPlaneDistance;
            }

            if (_scaler != null)
            {
                _scaler.uiScaleMode = _oldScaleMode;
                _scaler.scaleFactor = _oldScaleFactor;
            }

            if (_cam != null)
            {
                _cam.targetTexture = null;
            }

            if (_camGo != null)
            {
                UnityEngine.Object.Destroy(_camGo);
            }

            if (_rt != null)
            {
                _rt.Release();
                UnityEngine.Object.Destroy(_rt);
            }

            _canvas = null;
            _scaler = null;
            _cam = null;
            _camGo = null;
            _rt = null;
        }

        private IEnumerator Shoot(int w, int h, string lang, string screen)
        {
            string label = w + "x" + h + "-" + lang + "-" + screen;
            _canvas.planeDistance = 1f;
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();

            Rect pr = _canvas.pixelRect;
            Rect cr = ((RectTransform)_canvas.transform).rect;
            Debug.Log("[shot] " + label + " canvas.pixelRect=" + pr.width + "x" + pr.height + " target=" + w + "x" + h
                + (Mathf.Approximately(pr.width, w) && Mathf.Approximately(pr.height, h) ? " OK" : " MISMATCH")
                + " canvas.rect=" + cr.width + "x" + cr.height);

            CheckTexts(label);
            _cam.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;

            int distinct = DistinctColors(tex);
            byte[] png = EncodePng(tex);
            UnityEngine.Object.Destroy(tex);
            Assert.Greater(distinct, 1, "blank screenshot: " + label);
            File.WriteAllBytes(Path.Combine(OutputDir(), label + ".png"), png);
            yield return null;
        }

        // The image conversion module is not part of this project, so the PNG is written by hand (8-bit RGBA, filter 0).
        // Every label with text must draw at least one character: TextMesh Pro draws nothing when the first line
        // does not fit the label's height. Card costs are short and must never be cut off.
        private void CheckTexts(string label)
        {
            foreach (TMP_Text text in _canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                text.ForceMeshUpdate();
                string where = label + " " + NodePath(text.transform) + " \"" + text.text + "\"";
                int visible = 0;
                for (int i = 0; i < text.textInfo.characterCount; i++)
                {
                    if (text.textInfo.characterInfo[i].isVisible)
                        visible++;
                }

                Debug.Log("[text] " + where + " size=" + text.rectTransform.rect.size + " font=" + text.fontSize + " visible=" + visible);
                if (text.text.Trim().Length > 0 && visible == 0)
                    _failures.Add("draws nothing: " + where);
                if (text.name == "Cost" && text.isTextTruncated)
                    _failures.Add("truncated: " + where);
            }
        }

        private static string NodePath(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent)
                path = p.name + "/" + path;
            return path;
        }

        private static byte[] EncodePng(Texture2D tex)
        {
            int w = tex.width;
            int h = tex.height;
            Color32[] pixels = tex.GetPixels32();
            var raw = new byte[h * (1 + w * 4)];
            int o = 0;
            for (int y = h - 1; y >= 0; y--)
            {
                raw[o++] = 0;
                for (int x = 0; x < w; x++)
                {
                    Color32 c = pixels[y * w + x];
                    raw[o++] = c.r;
                    raw[o++] = c.g;
                    raw[o++] = c.b;
                    raw[o++] = c.a;
                }
            }

            var z = new MemoryStream();
            z.WriteByte(0x78);
            z.WriteByte(0x9C);
            using (var deflate = new DeflateStream(z, System.IO.Compression.CompressionLevel.Fastest, true))
            {
                deflate.Write(raw, 0, raw.Length);
            }

            uint a = 1, b = 0;
            foreach (byte v in raw)
            {
                a = (a + v) % 65521;
                b = (b + a) % 65521;
            }

            WriteBe(z, (b << 16) | a);

            var png = new MemoryStream();
            png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
            var ihdr = new MemoryStream();
            WriteBe(ihdr, (uint)w);
            WriteBe(ihdr, (uint)h);
            ihdr.Write(new byte[] { 8, 6, 0, 0, 0 }, 0, 5);
            WriteChunk(png, "IHDR", ihdr.ToArray());
            WriteChunk(png, "IDAT", z.ToArray());
            WriteChunk(png, "IEND", new byte[0]);
            return png.ToArray();
        }

        private static void WriteBe(Stream s, uint v)
        {
            s.WriteByte((byte)(v >> 24));
            s.WriteByte((byte)(v >> 16));
            s.WriteByte((byte)(v >> 8));
            s.WriteByte((byte)v);
        }

        private static void WriteChunk(Stream s, string type, byte[] data)
        {
            WriteBe(s, (uint)data.Length);
            var body = new byte[4 + data.Length];
            for (int i = 0; i < 4; i++)
            {
                body[i] = (byte)type[i];
            }

            Buffer.BlockCopy(data, 0, body, 4, data.Length);
            s.Write(body, 0, body.Length);
            uint crc = 0xFFFFFFFF;
            foreach (byte v in body)
            {
                crc ^= v;
                for (int k = 0; k < 8; k++)
                {
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
                }
            }

            WriteBe(s, ~crc);
        }

        private static int DistinctColors(Texture2D tex)
        {
            Color32[] pixels = tex.GetPixels32();
            var seen = new HashSet<int>();
            foreach (Color32 c in pixels)
            {
                seen.Add((c.r << 16) | (c.g << 8) | c.b);
                if (seen.Count > 1)
                {
                    break;
                }
            }

            return seen.Count;
        }

        // ---- bounds ----

        private void CheckCombat(int w, int h, string lang)
        {
            string prefix = w + "x" + h + "-" + lang + "-combat";
            Localizer loc = GameApp.Instance.Loc;
            CheckButtons(w, h, lang, "combat", new[] { "EndTurn", "Play" }, new[] { "ui.combat.end_turn", "ui.combat.play" });

            RectTransform viewport = null;
            GameObject hand = FindActive("Hand");
            if (hand != null)
            {
                Transform v = hand.transform.Find("Viewport");
                viewport = v as RectTransform;
            }

            CheckInside(prefix, "hand viewport", viewport);
            GameObject traceBox = FindActive("TraceBox");
            Transform traceLabel = traceBox == null ? null : traceBox.transform.Find("Trace");
            CheckInside(prefix, "Trace label", traceLabel as RectTransform);
            Assert.IsNotNull(loc);
        }

        private void CheckButtons(int w, int h, string lang, string screen, string[] names, string[] keys)
        {
            string prefix = w + "x" + h + "-" + lang + "-" + screen;
            Localizer loc = GameApp.Instance.Loc;
            for (int i = 0; i < names.Length; i++)
            {
                string expected = loc.Text(keys[i]);
                if (PersianShaper.ContainsRtl(expected))
                {
                    expected = PersianShaper.PrepareForRtlText(expected);
                }

                Button found = null;
                foreach (Button b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    TMP_Text text = b.GetComponentInChildren<TMP_Text>();
                    if (text != null && text.text == expected && b.name == names[i])
                    {
                        found = b;
                        break;
                    }
                }

                CheckInside(prefix, names[i] + " button", found == null ? null : (RectTransform)found.transform);
            }
        }

        private void CheckInside(string prefix, string what, RectTransform rt)
        {
            if (rt == null)
            {
                _failures.Add(prefix + " | " + what + " | not found");
                return;
            }

            UiRoot root = UnityEngine.Object.FindFirstObjectByType<UiRoot>();
            var canvasRt = (RectTransform)root.transform;
            Canvas.ForceUpdateCanvases();
            Rect canvasRect = canvasRt.rect;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Vector3 corner in corners)
            {
                Vector3 p = canvasRt.InverseTransformPoint(corner);
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }

            bool inside = minX >= canvasRect.xMin - Tolerance && maxX <= canvasRect.xMax + Tolerance
                && minY >= canvasRect.yMin - Tolerance && maxY <= canvasRect.yMax + Tolerance;
            string line = prefix + " | " + what + " | rect x[" + minX.ToString("F1") + "," + maxX.ToString("F1") + "] y["
                + minY.ToString("F1") + "," + maxY.ToString("F1") + "] canvas x[" + canvasRect.xMin.ToString("F1") + ","
                + canvasRect.xMax.ToString("F1") + "] y[" + canvasRect.yMin.ToString("F1") + "," + canvasRect.yMax.ToString("F1") + "]";
            Debug.Log("[bounds] " + (inside ? "OK   " : "FAIL ") + line);
            if (!inside)
            {
                _failures.Add(line);
            }
        }

        // ---- helpers ----

        private static string OutputDir()
        {
            return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "screenshots");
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

        private static Button FindByName(string name)
        {
            foreach (Button button in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (button.name == name)
                {
                    return button;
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
    }
}
