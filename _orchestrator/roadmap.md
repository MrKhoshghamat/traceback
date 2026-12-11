# Roadmap - Traceback

Tiers (D4): T1 < T2 < T3 < T4. Scores are R S C V I.

## Locked interfaces (namespace `Traceback.Core`, plain C#, no UnityEngine)

**Rng** `DeterministicRng(ulong seed)`; `ulong State {get;set;}`; `int NextInt(int maxExclusive)` (unbiased); `void Shuffle<T>(IList<T> list)` Fisher–Yates from the last index down. SplitMix64 (F7).

**Json** `JsonNode Json.Parse(string)` (object/array/string/number/bool/null; throws `JsonException`); `string Json.Write(JsonNode)` (stable key order = insertion order). `JsonNode` exposes `Kind`, `this[string]`, `this[int]`, `Count`, `AsString/AsInt/AsLong/AsBool`, `Keys`, `TryGet(string, out JsonNode)`, builders `JsonNode.Obj()/Arr()/Str()/Num()/Bool()`.

**Content** (immutable after load)
- `EffectKind { Damage, DirectDamage, Shield, Draw, Bandwidth }`; `EffectDef(EffectKind Kind, int Amount)`
- `CardDef(string Id, string NameKey, int Cost, IReadOnlyList<EffectDef> Effects, int TraceDelta)`
- `IntentKind { Attack, Shield, Trace }`; `IntentDef(IntentKind Kind, int Amount)`
- `EnemyDef(string Id, string NameKey, int MaxIntegrity, IReadOnlyList<IntentDef> Intents)`
- `NodeKind { Start, Branch, Boss }`; `NodeDef(string Id, string NameKey, NodeKind Kind, string EnemyId, IReadOnlyList<string> Next)`
- `RulesDef`: StartIntegrity 30, TraceMax 100, BaseEndTurnTrace 5, TurnBandwidth 3, BandwidthCap 6, DrawPerTurn 5, HandCap 7, RewardHeal 4, RewardChoiceCount 3
- `ContentDb`: `Rules`, `IReadOnlyDictionary<string,CardDef> Cards`, `Enemies`, `Nodes`, `IReadOnlyList<string> StarterDeck` (template IDs with repeats, in order), `RewardPool`, `string StartNodeId`
- `ContentLoader.Load(string json) -> ContentDb` (throws `ContentException`); `ContentValidator.Validate(ContentDb) -> IReadOnlyList<string>` (empty = valid)
- Data file: `Assets/Traceback/Content/Resources/traceback_content.json`. Template IDs are `card.signal_spike`, `card.mirror_shell`, `card.cold_cache`, `card.pulse_burst`, `card.quiet_pulse`, `card.phase_cut`, `card.cooling_cycle`, `card.overclock`, `card.echo_buffer` and `card.deep_freeze`. Enemy IDs are `enemy.gatekeeper`, `enemy.mirror_daemon`, `enemy.pulse_warden` and `enemy.aegis_core`. Node IDs are `node.relay_gate`, `node.glass_archive`, `node.signal_vault` and `node.mainframe`.

**State** (mutable, deep-cloneable `Clone()`)
- `RunPhase { Map, Combat, Reward, Victory, Defeat }`; `DefeatReason { None, IntegrityDepleted, Lockdown }`
- `CardInstance(int InstanceId, string TemplateId)`
- `CombatState`: `NodeId, EnemyId, EnemyIntegrity, EnemyMaxIntegrity, EnemyShield, IntentIndex, PlayerShield, Bandwidth, Trace, Turn, List<int> DrawPile (top = last element), Hand, DiscardPile`
- `RunState`: `SchemaVersion (=1), Revision, ulong Seed, ulong RngState, RunPhase Phase, DefeatReason DefeatReason, PlayerIntegrity, PlayerMaxIntegrity, List<CardInstance> Deck, NextInstanceId, string CurrentNodeId (null before first selection), List<string> CompletedNodeIds, string ChosenBranchId, CombatState Combat (null outside combat), List<string> PendingRewards, bool TutorialSeen`
- `RunPhase` is a core concept. `MainMenu` is an app screen (`AppScreen { MainMenu, Map, Combat, Reward, Victory, Defeat }`).

**Commands and results**
- `abstract record GameCommand(int ExpectedRevision)` with `SelectNode(rev, nodeId)`, `PlayCard(rev, instanceId)`, `EndTurn(rev)`, `ChooseReward(rev, int index)`, `SkipReward(rev)`, `MarkTutorialSeen(rev)`
- `RunEngine.StartRun(ContentDb, ulong seed) -> CommandResult` and `RunEngine.Execute(ContentDb, RunState, GameCommand) -> CommandResult`. The engine never mutates the input. A rejection returns the input reference unchanged.
- `ErrorCode { None, RunFinished, WrongPhase, StaleRevision, CardNotInHand, InsufficientBandwidth, UnknownNode, NodeUnavailable, InvalidRewardIndex, NoActiveCombat }`
- `CommandResult(bool Ok, ErrorCode Error, RunState State, IReadOnlyList<GameEvent> Events)`
- `GameEvent(EventKind Kind, string Subject, int Amount, int Value)`. `EventKind` covers `RunStarted, NodeSelected, CombatStarted, TurnStarted, CardsDrawn, Reshuffled, CardPlayed, DamageDealt, ShieldAbsorbed, ShieldGained, ShieldCleared, BandwidthGained, TraceChanged, IntentExecuted, IntentRevealed, EnemyDefeated, PlayerDefeated, Lockdown, RewardOffered, RewardChosen, RewardSkipped, Healed, RunWon, TutorialSeen`. Subject is the target (`player`, `enemy`) or a template/node ID. Amount is the delta. Value is the resulting total.
- Each successful command increments `Revision` by 1.

**Save** `SaveCodec.Serialize(RunState) -> string`; `SaveCodec.TryDeserialize(string, ContentDb, out RunState, out LoadError)`; `LoadError { None, Missing, Malformed, UnsupportedVersion, UnknownContent, InvalidReference }`; `ISaveFileSystem` (Exists, ReadAllText, WriteAllText, Replace(tmp, target, backup), Move, Delete); `SaveStore(string path, ISaveFileSystem fs)` with `SaveResult Commit(RunState)`, `LoadResult Load(ContentDb)` and `bool HasActiveRun(ContentDb)`. Files are `traceback_run.json`, `.tmp` and `.bak` under `Application.persistentDataPath`.

**Localization** `TextCatalog.Load(string json)` reads `{"en":{key:str},"fa":{...}}`; `string Get(string lang, string key, params object[] args)`, which falls back to `en` and then `"[key]"`; `MissingKeys(lang)`. `CardText.Describe(CardDef, TextCatalog, lang)` builds effects from data. `PersianShaper.Shape(string logical) -> string visual`. `Digits.Localize(string, lang)`. The file is `Assets/Traceback/Content/Resources/traceback_text.json`.

## Milestones and tasks

M1 Core and content
- S1.T1 | Project skeleton: ProjectSettings (portrait, Android min 24, IL2CPP ARM64), Packages/manifest.json, asmdefs (Traceback.Core noEngineReferences, Traceback.Presentation, Traceback.Editor, Traceback.Tests.EditMode), .gitignore, dotnet CoreTests harness | - | files above | asmdef names | R1 S1 C1 V0 I2 = 5 | T2 | Ask-first (shared contract)
- S1.T2 | Rng + Json + Content model/loader/validator + content JSON + tests | S1.T1 | Core/Rng, Core/Json, Core/Content, content json, tests | as locked | R1 S0 C1 V0 I2 = 4 | T2 | Flag-and-continue (interfaces locked)
- S1.T3 | TextCatalog, CardText, PersianShaper, Digits, en+fa catalog, tests | S1.T1 | Core/Localization, text json, tests | as locked | R2 S1 C1 V2 I1 = 7 | T3 | Flag-and-continue

M2 Rules
- S2.T4 | Combat resolution (play card, end turn, draw/reshuffle, shield, trace priority, intents) + tests | S1.T2 | Core/Rules/Combat*.cs, CombatTests | as locked | R2 S0 C1 V0 I2 = 5 | T2 | Flag-and-continue
- S2.T5 | Run flow (StartRun, SelectNode, branch lock, rewards, heal, victory/defeat, revision, tutorial flag) + tests | S2.T4 | Core/Rules/RunEngine.cs, RunTests | as locked | R2 S0 C1 V0 I2 = 5 | T2 | Flag-and-continue

M3 Persistence and determinism
- S3.T6 | SaveCodec + SaveStore + atomic commit + validation + tests | S2.T5 | Core/Save, SaveTests | as locked | high-stakes (data integrity) | T3 | Ask-first (save schema)
- S3.T7 | Full-run simulation tests (both branches to victory, lockdown defeat, determinism round-trip) | S2.T5 | SimulationTests | - | R1 S1 C1 V0 I1 = 4 | T2 | Flag-and-continue

M4 Presentation (Unity; can't be compiled here, so V = 2)
- S4.T8 | App layer: GameApp (screen state, command gate, revision check, save-then-adopt, settings/language, content load, UnitySaveFileSystem) | M3 | Presentation/App | - | R2 S1 C2 V2 I2 | T3 | Flag-and-continue
- S4.T9 | UI kit (theme, font/RTL text helper, SafeArea, layout builders) + Main Menu, confirm dialog, Map, Reward, Result screens | S4.T8 | Presentation/UI | - | V2 | T3 | Flag-and-continue
- S4.T10 | Combat screen (Trace/Intent top, enemy and log center, scrollable hand, preview + Play, End Turn) + tutorial overlay | S4.T9 | Presentation/UI/Combat | - | V2 | T3 | Flag-and-continue

M5 Tooling and docs
- S5.T11 | Entry scene YAML + metas, EditorBuildSettings, `Traceback/Setup Project` idempotent menu, font asset creation, `Traceback/Build Android APK` + CLI build method, batchmode test command | M4 | Editor/, Scenes/ | - | V2 | T3 | Ask-first (build settings)
- S5.T12 | README | S5.T11 | README.md | - | R1 S1 C1 V1 I0 = 4 | T2 | Flag-and-continue

M6 Delivery: integration review, traceability, attribution sweep, final report (orchestrator).

## Sprint plan and budget
| Sprint | Tasks | Launches | Higher-tier tasks | Cost |
|---|---|---|---|---|
| 1 | T1 → T2 (T2 chained after T1's runnable `dotnet build`), T3 | 2 (T2, T3) | T3 | Medium |
| 2 | T4 → T5 | 1 (T2) | 0 | Low |
| 3 | T6, T7 | 2 | T6 | Medium |
| 4 | T8 → T9 → T10 | 1 (T3) | 3 | Medium |
| 5 | T11, T12 | 2 | T11 | Medium |

D10 Presentation code isn't routed lower because no Unity compiler is available to check it (V = 2 floor).
