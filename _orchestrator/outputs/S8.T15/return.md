TASK: S8.T15
STATUS: DONE
SUMMARY: Added the opt-in LayoutScreenshots PlayMode test and tools/capture-screenshots.sh; under Xvfb it rendered all 24 non-blank PNGs and every bounds check (32 in total) passed. The 5 smoke tests still pass and the 4 screenshot tests are skipped in the normal run.
VALIDATION: cd /home/developer/projects/games && test "$(ls Logs/screenshots/*.png 2>/dev/null | wc -l)" -ge 24 ; echo "exit=$?"  -> exit=0 (24 PNGs; capture run exit code 0, 4/4 screenshot tests passed; 4th Unity run)
CHECKS:
  24 non-blank PNGs exist: pass - 24 files in Logs/screenshots; the test asserts more than one distinct colour per image.
  Bounds checks run at both sizes, every failure listed: pass - 32 checks (combat: End Turn, Play, hand viewport, Trace label; reward: Take, Skip; victory: Restart, Main Menu; for 2 sizes x 2 languages). Failures: none. canvas.pixelRect equalled the target size in all 24 shots.
  5 smoke tests pass and the screenshot test is opt-in: pass - tools/run-playmode-tests.sh exit 0, total 9, passed 5, skipped 4 (the 4 LayoutScreenshots tests).
  Observation (not a bounds failure): in 1080x2400-fa-combat.png the top of the combat screen shows a large empty dark area and no readable Trace text, so check it by eye.
FLAGS:
F1 | Decision: how the CanvasScaler scales when the canvas renders to a RenderTexture | Chose: the first run showed the scaler uses the display size, not the texture size (canvas.rect was 1080x810 while pixelRect was 1080x1920); so the test temporarily sets the CanvasScaler to ConstantPixelSize with scaleFactor = width / 1080, which is what match-width gives. canvas.rect then equals 1080 x height. Canvas mode, camera and scaler are restored in a finally block | Other options: change the Xvfb or window size | If wrong: bounds numbers would differ from a real device.
F2 | Decision: PNG encoding | Chose: a small hand-written PNG encoder in the test file, because Texture2D.EncodeToPNG needs the image conversion module, which is not in Packages/manifest.json (adding it would change project files, which are not in MAY MODIFY) | Other options: add com.unity.modules.imageconversion to the manifest | If wrong: swap EncodePng for EncodeToPNG after adding the module.
F3 | Decision: duplicate object name "Trace" (top bar label and preview label) | Chose: the Trace label is "Trace" under "TraceBox" | Other options: preview trace label | If wrong: the check targets the wrong label.
F4 | Decision: buttons are found by object name and by label text equal to the localized (RTL-shaped for fa) catalog text | Chose: both must match | Other options: text only | If wrong: a button could be missed (it would be reported "not found").
F5 | Decision: extra outputs | Chose: the test logs "[shot]" and "[bounds]" lines into Logs/screenshots.log; I also left Logs/screenshots-results.xml | Other options: none | If wrong: none.
F6 | Decision: ProjectSettings/ProjectSettings.asset shows an Android icon-list diff in git status | Chose: left untouched; it is outside this task and a concurrent Android support install may have caused it (not checked). I did not edit it | Other options: git checkout it | If wrong: an unrelated change could be committed by mistake.
QUESTIONS: none
SUSPECT: none
FILES:
  /home/developer/projects/games/Assets/Traceback/Tests/PlayMode/LayoutScreenshots.cs (and .cs.meta)
  /home/developer/projects/games/tools/capture-screenshots.sh
  /home/developer/projects/games/_orchestrator/outputs/S8.T15/return.md
  KEPT (git-ignored): /home/developer/projects/games/Logs/screenshots-results.xml, /home/developer/projects/games/Logs/screenshots.log
  TracebackFont.asset reverted with git checkout.
PNGS (all in /home/developer/projects/games/Logs/screenshots/):
  Logs/screenshots/1080x1920-en-combat.png
  Logs/screenshots/1080x1920-en-combat-tutorial.png
  Logs/screenshots/1080x1920-en-mainmenu.png
  Logs/screenshots/1080x1920-en-map.png
  Logs/screenshots/1080x1920-en-reward.png
  Logs/screenshots/1080x1920-en-victory.png
  Logs/screenshots/1080x1920-fa-combat.png
  Logs/screenshots/1080x1920-fa-combat-tutorial.png
  Logs/screenshots/1080x1920-fa-mainmenu.png
  Logs/screenshots/1080x1920-fa-map.png
  Logs/screenshots/1080x1920-fa-reward.png
  Logs/screenshots/1080x1920-fa-victory.png
  Logs/screenshots/1080x2400-en-combat.png
  Logs/screenshots/1080x2400-en-combat-tutorial.png
  Logs/screenshots/1080x2400-en-mainmenu.png
  Logs/screenshots/1080x2400-en-map.png
  Logs/screenshots/1080x2400-en-reward.png
  Logs/screenshots/1080x2400-en-victory.png
  Logs/screenshots/1080x2400-fa-combat.png
  Logs/screenshots/1080x2400-fa-combat-tutorial.png
  Logs/screenshots/1080x2400-fa-mainmenu.png
  Logs/screenshots/1080x2400-fa-map.png
  Logs/screenshots/1080x2400-fa-reward.png
  Logs/screenshots/1080x2400-fa-victory.png
