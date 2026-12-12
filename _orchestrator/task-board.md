# Task board - Traceback

| Task | Name | Status | Level planned / actual | Output |
|---|---|---|---|---|
| S1.T1 | Project skeleton | Accepted (first try) | T2 / T2 | repo root |
| S1.T2 | Core foundations | Accepted (first try) | T2 / T2 | Assets/Traceback/Core |
| S1.T3 | Localization + Persian shaper | Accepted (first try) | T3 / T3 | Assets/Traceback/Core/Localization |
| S2.T4 | Combat resolution | Accepted (first try) | T2 / T2 | Core/Rules |
| S2.T5 | Run flow | Accepted with minor fix (first try) | T2 / T2 | Core/Rules |
| S3.T6 | Save system | Accepted (first try; review 0H/0M/4L, F1 fixed) | T3 / T3 | Core/Save |
| S3.T7 | Simulation tests | Accepted (first try) | T2 / T2 | Tests |
| S4.T8 | App layer | Accepted (first try; not compiled, no Unity) | T3 / T3 | Presentation/App |
| S4.T9 | UI kit + screens | Accepted (first try; not compiled, no Unity) | T3 / T3 | Presentation/UI |
| S4.T10 | Combat screen + tutorial | Accepted (first try; not compiled, no Unity) | T3 / T3 | Presentation/UI |
| S5.T11 | Scene + editor tooling | Accepted (first try; not compiled, no Unity) | T3 / T3 | Editor, Scenes |
| S5.T12 | README | Accepted (first try) | T2 / T2 | README.md |

## Launches
(none yet)

| s1-a | S1.T1, S1.T2 | T2 | done | 115,000 tokens, 240 s |
| s1-b | S1.T3 | T3 | done | 87,968 tokens, 199 s |
| s2-a | S2.T4, S2.T5 | T2 | done | 138,279 tokens, 317 s |
| s3-a | S3.T6 | T3 | done | 81,496 tokens, 132 s |
| s3-b | S3.T7 | T2 | done | 94,901 tokens, 122 s |
| s4-a | S4.T9, S4.T8 | T3 | done | 144,940 tokens, 432 s |
| s4-b | S4.T10 | T3 | done | 99,628 tokens, 224 s |
| rev-s3 | save review | T3 | done | 78,613 tokens, 75 s |
| s5-a | S5.T11 | T3 | done | 67,605 tokens, 103 s |
| s5-b | S5.T12 | T2 | done | 123,627 tokens, 186 s |
| S6.T13 | Save review follow-ups | Accepted (first try; 63,562 tokens, 52 s) | T3 / T3 | Core/Save, SaveTests |
| S7.T14 | PlayMode smoke tests | Accepted (first try; 82,168 tokens, 114 s; orchestrator added a direct glyph check) | T3 / T3 | Tests/PlayMode |
| S8.T15 | Layout screenshots | Accepted (94,496 tokens, 305 s; orchestrator review of the images found a label bug its checks missed; check added, bug fixed) | T3 / T3 | Tests/PlayMode |
| S9.T16 | Neon kit | Accepted (first try; flags F1-F4 to confirm) | Sonnet Medium / Sonnet Medium | UI/Neon.cs |
| S9.T17 | Motion kit | Accepted (first try; flags F1-F5 to confirm) | Sonnet Medium / Sonnet Medium | UI/Motion.cs |

Launch s9: S9.T16+S9.T17, Sonnet Medium, 95,723 tokens, 284 s. Orchestrator rerun: Edit Mode 141, PlayMode 18 (+4 skipped), screenshots 4/4 (24 PNGs).
| S10.T18 | Menu+map restyle | Accepted (first try; flags confirmed by review) | Sonnet Medium / Sonnet Medium | Screens |
| S10.T19 | Combat+tutorial restyle | Accepted (first try; flags confirmed by review) | Sonnet Medium / Sonnet Medium | Combat, CardView |
| S10.T20 | Reward+result+overlays restyle | Accepted (first try; flags confirmed by review) | Sonnet Medium / Sonnet Medium | Screens, Overlays |

Launch s10: S10.T18-T20, Sonnet Medium, one agent (interrupted by a session end, then resumed), 228,314 tokens. Orchestrator rerun: Edit Mode 141, PlayMode 18 (+4 skipped), screenshots 4/4; the 24 PNGs were reviewed by eye.
