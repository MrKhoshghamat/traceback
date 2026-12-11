using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Traceback.EditorTools
{
    public static class DevTools
    {
        internal const string SeedOverridePref = "traceback.seed_override";
        private static readonly string[] SaveFileNames = { "traceback_run.json", "traceback_run.json.tmp", "traceback_run.json.bak" };

        [MenuItem("Traceback/Dev/Open Save Folder")]
        public static void OpenSaveFolder()
        {
            string folder = Application.persistentDataPath;
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        [MenuItem("Traceback/Dev/Delete Saved Run")]
        public static void DeleteSavedRun()
        {
            if (!EditorUtility.DisplayDialog(
                    "Delete saved run",
                    "Delete the saved Traceback run (traceback_run.json, .tmp and .bak) from " + Application.persistentDataPath + "?",
                    "Delete",
                    "Cancel"))
            {
                return;
            }

            int deleted = 0;
            foreach (string name in SaveFileNames)
            {
                string path = Path.Combine(Application.persistentDataPath, name);
                if (File.Exists(path))
                {
                    File.Delete(path);
                    deleted++;
                }
            }

            Debug.Log("Traceback: deleted " + deleted + " saved-run file(s).");
        }

        [MenuItem("Traceback/Dev/Set Seed Override...")]
        public static void OpenSeedOverrideWindow()
        {
            var window = EditorWindow.GetWindow<SeedOverrideWindow>(true, "Seed Override");
            window.minSize = new Vector2(320f, 110f);
            window.Show();
        }
    }

    // Edits the PlayerPrefs seed override. An empty value clears it.
    internal sealed class SeedOverrideWindow : EditorWindow
    {
        private string _text = string.Empty;

        private void OnEnable()
        {
            _text = PlayerPrefs.GetString(DevTools.SeedOverridePref, string.Empty);
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("PlayerPrefs key: " + DevTools.SeedOverridePref, EditorStyles.miniLabel);
            _text = EditorGUILayout.TextField("Seed", _text);

            string trimmed = (_text ?? string.Empty).Trim();
            ulong parsed;
            bool valid = trimmed.Length == 0
                || ulong.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out parsed);
            if (!valid)
            {
                EditorGUILayout.HelpBox("The seed must be a whole number from 0 to 18446744073709551615, or empty to clear.", MessageType.Warning);
            }

            using (new EditorGUI.DisabledScope(!valid))
            {
                if (GUILayout.Button(trimmed.Length == 0 ? "Clear override" : "Save"))
                {
                    if (trimmed.Length == 0)
                    {
                        PlayerPrefs.DeleteKey(DevTools.SeedOverridePref);
                    }
                    else
                    {
                        PlayerPrefs.SetString(DevTools.SeedOverridePref, trimmed);
                    }

                    PlayerPrefs.Save();
                    Close();
                }
            }
        }
    }
}
