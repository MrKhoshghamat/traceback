TASK: S1.T3
STATUS: DONE
SUMMARY: Added the Core localization code (TextCatalog, CardText, IntentText, Digits, PersianShaper), the bilingual catalog with 123 keys in both languages, the Vazirmatn Regular and Bold fonts with OFL.txt, and 24 new NUnit tests. All 57 tests pass, and the Persian translations are drafts that need native-speaker review.
VALIDATION: cd /home/developer/projects/games && set -o pipefail && ~/.dotnet/dotnet test tools/CoreTests/CoreTests.csproj 2>&1 | tail -3 ; echo "exit=$?" ; ls Assets/Traceback/Fonts/... ; echo "fonts=$?"
  exit=0 (Passed! - Failed: 0, Passed: 57, Skipped: 0, Total: 57); fonts=0
  last 2 lines: "Passed!  - Failed:     0, Passed:    57, Skipped:     0, Total:    57, Duration: 111 ms - CoreTests.dll (net10.0)" and "exit=0" (fonts=0 after the ls)
CHECKS:
  all INTERFACES exist with exact signatures: pass - implemented as specified, compiled under LangVersion 9
  every listed key in en and fa with matching placeholders: pass - MissingKeys("fa") is empty, placeholder test passes
  all required tests pass: pass - 57/57
  three font files exist and license is SIL OFL: pass - OFL.txt contains "SIL Open Font License, Version 1.1", fonts taken from fonts/ttf/ in the v33.003 zip
  no UnityEngine reference in Core: pass - grep count 0
FLAGS:
  F1 | Decision: Persian term for "Integrity" | Chose: سلامت (health) | Other options: یکپارچگی, پایداری | If wrong: change fa text values only
  F2 | Decision: Persian for "Run" | Chose: عملیات (operation) | Other options: دور, ماموریت | If wrong: change fa text values only
  F3 | Decision: Persian for "Lockdown" | Chose: لاک‌داون (loanword) | Other options: قفل‌سازی, قفل کامل | If wrong: change fa text values only
  F4 | Decision: ui.combat.cost "{0} BW" in Persian | Chose: "{0} پهنا" (short form) | Other options: keep "BW", "{0} پهنای باند" | If wrong: change fa value
  F5 | Decision: ASCII digits and % kept in catalog text (both languages) | Chose: UI calls Digits.Localize afterwards for fa | Other options: write Persian digits in catalog | If wrong: edit fa values
  F6 | Decision: CardText and IntentText do not call Digits or PersianShaper | Chose: the UI applies Digits.Localize then PersianShaper.PrepareForRtlText | Other options: apply inside | If wrong: wrap Describe results
  F7 | Decision: marks between lam and alef are emitted after the ligature; ZWNJ removed before direction analysis | Chose: as stated | Other options: keep marks before | If wrong: edit ShapeLetters
  F8 | Decision: non-presentation letters such as ٱ (U+0671) and ى (U+0649) have no table entry | Chose: copied unchanged per step 2 | Other options: add forms | If wrong: add to Forms table
  F9 | Decision: Persian arrow in preview/log kept as "→" | Chose: arrow stays inside the LTR number run | Other options: "←" | If wrong: edit fa values
  F10 | Decision: tools/CoreTests/bin and obj existed before this task; removed as the brief requires | Chose: removed | Other options: keep | If wrong: they regenerate on the next dotnet test
QUESTIONS: none
SUSPECT: none
FILES:
  Assets/Traceback/Core/Localization/TextCatalog.cs
  Assets/Traceback/Core/Localization/CardText.cs
  Assets/Traceback/Core/Localization/IntentText.cs
  Assets/Traceback/Core/Localization/Digits.cs
  Assets/Traceback/Core/Localization/PersianShaper.cs
  Assets/Traceback/Content/Resources/traceback_text.json
  Assets/Traceback/Fonts/Vazirmatn-Regular.ttf
  Assets/Traceback/Fonts/Vazirmatn-Bold.ttf
  Assets/Traceback/Fonts/OFL.txt
  Assets/Traceback/Tests/EditMode/LocalizationTests.cs
  Assets/Traceback/Tests/EditMode/PersianShaperTests.cs
  _orchestrator/outputs/S1.T3/return.md
  Temporary font folder and generator script were removed from the scratchpad; tools/CoreTests/bin and obj removed.
GLOSSARY (Persian, draft for native review):
  Trace = ردیابی; Integrity = سلامت; Shield = سپر; Bandwidth = پهنای باند (card cost: پهنا); Intent = قصد; Lockdown = لاک‌داون; Run = عملیات (New Run = عملیات جدید); Deck = دسته‌ی کارت (Draw pile = دسته‌ی برداشت, Discard = دورریز); Core = هسته; Breach = نفوذ; AEGIS stays in Latin letters.
