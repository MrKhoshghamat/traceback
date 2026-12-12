TASK: S10.T19
STATUS: DONE
SUMMARY: Combat, CardView and the tutorial overlay are restyled in the neon cyber look: gradient Trace meter with warning glow, magenta enemy panel, icon stats, cyan cost badges, glowing selected card, and a glowing tutorial card over a Navy 0.8 dim. Bars ease with Motion.Value, damage and shield numbers float, the enemy panel pops, and new cards slide in; PlayMode (18 passed, 4 skipped) and all 4 screenshot tests pass.
VALIDATION: cd /home/developer/projects/games && python3 -I -c "...assert both Passed..." ; echo "exit=$?"  -> exit=0
  last lines: "Passed Passed" / "exit=0"
CHECKS:
 pass - PlayMode tests and the 4 screenshot tests pass (the bounds checks for EndTurn, Play, hand viewport and Trace label are unchanged and pass).
 pass - combat and combat-tutorial PNGs at 1080x1920 and 1080x2400, en and fa, were viewed (description below).
 pass - with Motion.Enabled false the bars take their final values at once (Motion.Value applies the end state; the screenshot shows the enemy bar full and the Trace bar at 0% with its final anchors).
 pass - only the three MAY MODIFY files changed (git status; font asset restored).
WHAT I SAW:
 - Combat en: Top panel with the Trace icon beside "Trace 0%", a dark empty meter, and the magenta Attack chevron icon beside "Intent: Attack 6" with "Turn 1" at the far edge. The Gatekeeper panel has a magenta edge, a soft magenta glow, a bold magenta-tinted name, "Gatekeeper: 26/26" in Text colour and a full pink-red bar. The log sits in a subtle dim panel with a TextDim title. Preview panel and the big cyan Play button (Play is active because the first card is selected). Cards have CyanDim edges and dark fills; the selected card has a bright cyan edge and glow (the glow is clipped above and below by the hand viewport, but visible on the sides). Each card has a small cyan badge with a Bandwidth bolt over "1 BW". Stats show the Integrity, Bandwidth and Shield icons; End Turn is a dark button with a cyan edge.
 - Combat fa: everything mirrors. Icons move to the right edge of their labels, the cost badge moves to the top-left of each card with the name on the right, Play moves to the left and the preview to the right, End Turn is on the left. Persian text is right aligned and readable; a long card name ends in an ellipsis (it did before as well).
 - Tutorial en/fa: the background is darkened, the page card is a cyan-edged panel with a cyan glow, the title stays visible in cyan, the three dots show page 1, Skip is dark with a cyan edge, Next is solid cyan. The highlight frame is still drawn around the Bandwidth stat. Persian text is centred and readable.
 - Not visible in screenshots (motion is off): easing, floating numbers, enemy pop and card slide-ins; they are covered by code review only.
FLAGS:
 F1 | Decision: bold enemy name | Chose: bold, but with overflowMode Overflow, because bold with the default Ellipsis mode makes TMP log a missing-glyph warning that fails PlayMode tests | Other options: no bold | If wrong: remove the fontStyle line in CombatScreen.cs
 F2 | Decision: Intent text colour | Chose: icon in Magenta, text stays Text colour for contrast | Other options: magenta text | If wrong: set _intentLabel.color
 F3 | Decision: Trace-kind intents | Chose: Trace icon (Attack icon for attack, Shield for defend) | Other options: Attack icon | If wrong: edit the sprite choice in Refresh
 F4 | Decision: icons on labels | Chose: icons are children of the label, anchored at its start edge with the label margin pushing the text clear (keeps the "Trace" label a direct child of TraceBox, which the tests need); the enemy shield uses a small row of icon plus label because it is centred | Other options: separate icon rows | If wrong: restructure the rows
 F5 | Decision: card layout | Chose: badge 96x76 in the top corner opposite the name (icon over the cost text, cost font 26); the "Cost" label stays a direct child of the card | Other options: bigger badge | If wrong: change BadgeWidth/BadgeHeight in CardView.cs
 F6 | Decision: selected card glow | Chose: glow is a sibling of the card created with Neon.AddGlow and toggled; it is partly clipped by the hand viewport (card 420 vs viewport 430) | Other options: raise the hand height (no room in the bottom band) | If wrong: raise the hand height
 F7 | Decision: Top and Bottom panels | Chose: Neon.Panel with 0.85 alpha fill and a Theme.Edge outline so the grid shows through | Other options: opaque | If wrong: change PanelFill
 F8 | Decision: shared helpers | Chose: an internal CombatKit class at the end of CombatScreen.cs (edge, icon, panel, glow ordering), used by CardView and TutorialOverlay | Other options: private copies | If wrong: n/a
 F9 | Decision: Play and label colours | Chose: Play label is TextDim when not playable (the Disabled fill made dark text unreadable) and the Play glow is off then | Other options: keep dark text | If wrong: edit SetPlayable
 F10 | Decision: Trace bar colour | Chose: continuous Cyan to Amber (0-70%) to Magenta (70-100%) following the bar ratio, while the label, warning text and bar glow keep the existing three levels (Cyan, Amber, Danger) | Other options: stepped colours | If wrong: edit TraceColor
 F11 | Decision: slide-in delay | Chose: cards start 0.04 s late so the layout is settled when Motion.SlideIn reads the home position | Other options: forced layout rebuild (causes TMP warnings) | If wrong: n/a
 F12 | Decision: damage numbers on the player | Chose: float over the whole Stats box, using localized digits with a leading "-" | Other options: over the Integrity label only | If wrong: change the parent in PlayEvents
QUESTIONS: none
SUSPECT: none
FILES:
 Assets/Traceback/Presentation/UI/Combat/CombatScreen.cs (modified)
 Assets/Traceback/Presentation/UI/Combat/TutorialOverlay.cs (modified)
 Assets/Traceback/Presentation/UI/CardView.cs (modified)
 _orchestrator/outputs/S10.T19/return.md (new)
