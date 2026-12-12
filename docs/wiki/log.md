# Wiki log — Cathartic Colours

Append-only. Entry prefix: `## [YYYY-MM-DD] <op> | <id or page> | <summary>`

## [2026-11-18] schema | CLAUDE.md | Workflow split into user-level ~/.claude/CLAUDE.md and project CLAUDE.md
## [2026-11-18] plan | roadmap.md | Roadmap created with CC-001–CC-019 from initial project scan and planning discussion
## [2026-11-18] plan | index.md | Minimal index created (full scaffold under CC-001)
## [2026-11-18] plan | CC-001 | Feature page written: 4 deliverables, routing Haiku/Sonnet/Sonnet/Sonnet+Haiku; awaiting approval
## [2026-11-18] approve | CC-001 | Plan, decisions D1–D3 and model routing approved by Ronan
## [2026-11-18] schema | CLAUDE.md | Hand-off workflow: planning session commits roadmap to develop, creates and pushes the feature branch with the plan, kickoff names the branch; added §6 Sessions and environment
## [2026-11-18] schema | CLAUDE.md | §6: feature sessions run locally only with Remote Control; no cloud sessions
## [2026-11-18] diverge | CC-001 | Branch is feature/CC-001-wiki-setup, not feature/CC-001-wiki-scaffold as planned; references corrected (minor)
## [2026-11-18] implement | CC-001 | Status → In progress; feature session started
## [2026-11-18] implement | CC-001.1 | Wiki structure: features/decisions/systems READMEs, ADR-000 template, docs/raw register, test-plan skeleton (8 areas), index recategorised; 0 broken links
## [2026-11-18] implement | CC-001.2 | System pages ecs-frame-order, merge-rules, configuration; frame order verified against attributes by primary
## [2026-11-18] plan | roadmap.md | Backlog CC-020–CC-027 added from CC-001.2 findings (RNG, spawn, resume, audio, dead code, guards, mode rules, config)
## [2026-11-18] implement | CC-001.3 | System pages save-system, audio-fmod, input, ui-layout, presentation; configuration.md grid-colour claim corrected
## [2026-11-18] plan | roadmap.md | Backlog CC-028–CC-032 added from CC-001.3 findings (UI wiring, restart grid leak, input asset, save robustness, presentation cleanup); CC-003, CC-025 extended
## [2026-11-18] schema | CLAUDE.md | §2 system-page list matches the eight pages in docs/wiki/systems/ (CC-001 D3)
## [2026-11-18] implement | CC-001.4 | test-plan.md seeded with 50 current-behaviour cases (8 areas); system pages' Related test cases filled; configuration.md restart claim corrected (no header restart button)
## [2026-11-18] lint | docs/wiki | Findings: 5 stale "planned page / plain text" claims (systems README, configuration, ecs-frame-order, merge-rules) → replaced with links; CC-030 summary title differed from detail → aligned; TP-ACM-07 roadmap id → CC-032; 2 placeholder links in ADR template / features README → kept as code spans. Accepted: TP-OVER-04 keeps "—" (notes CC-028/029 but isn't expected to fail); D3 wording left as approved. Link check: 0 broken relative links or anchors outside code spans; 0 orphans; statuses consistent
## [2026-11-18] plan | roadmap.md | CC-032 extended: Advanced Color Merge top-tier clear emits transparent particles
## [2026-11-18] implement | CC-001.4 | test-plan.md: TP-OVER-05 added (editor-only grid cell count after restart, CC-029); old TP-OVER-05 renumbered TP-OVER-06; references updated
## [2026-11-18] decision | CC-001 D3 | Wording clarified at Ronan's request: two new system pages (configuration, presentation) plus scoring/spawn/end folded into merge-rules; decision unchanged
## [2026-11-18] approve | CC-001 | CC-001.4 approved; all deliverables Done; CC-001 → In review, PR feature/CC-001-wiki-setup → develop
## [2026-11-18] plan | roadmap.md | CC-006 scope: all simulation systems Burst-compiled; CC-008 scope: swappable spawn/end/scoring rules with a Burst-compatible mechanism (Ronan, from CC-001 quiz)
## [2026-11-18] schema | CLAUDE.md | §3: favour Burst-compatible solutions in ECS code; note that IMergeUtility blocks Burst
## [2026-11-18] implement | CC-001 | PR #1 merged; CC-001 → Done (status batched with CC-006 planning)
## [2026-11-18] plan | roadmap.md | CC-033 added (Unity 6000.6.9f1 upgrade, blocks CC-006); CC-002 rescoped to game-code asmdefs + PlayMode (simulation part moves to CC-006); suggested order updated
## [2026-11-18] plan | CC-006 | Feature page and ADR-001 (Proposed) written: 6 deliverables, absorbs CC-020–CC-024; awaiting approval
## [2026-11-18] plan | CC-034 | GitHub Issues + Projects migration planned from a side-session proposal (id CC-034, ADR-002, since CC-033 and ADR-001 were taken); ordered before CC-033 and CC-006; awaiting approval
## [2026-11-18] approve | CC-034 | Plan, D1–D4 and model routing approved by Ronan
## [2026-11-18] approve | CC-006 | Plan approved; D3 changed: struct rule sets renamed *MergeRules behind IMergeRules (I prefix only on the interface); order CC-034 → CC-033 → CC-006; ADR-001 Accepted
## [2026-11-18] lint | .gitignore | Obsidian ignore rules didn't match docs/.obsidian; fixed to **/.obsidian and docs/.obsidian/workspace.json untracked
## [2026-11-18] implement | develop | 940c674 (Burst guidance, pushed to the CC-001 branch after PR #1 was squash-merged) brought into develop
## [2026-11-18] implement | CC-034 | Status → In progress; feature session started
## [2026-11-18] implement | CC-034.1 | Labels (11), user project #1 with Status/Severity/Size/Phase fields, three views created by API; API cannot set view sort or enable workflows, so Backlog sort and Item closed / PR merged workflows are MANUAL (Ronan)
## [2026-11-18] diverge | CC-034.1 | Views created by agent, not Ronan (API supports it); primary set table visible fields at review; board visibility (private) raised as open question on D4
## [2026-11-18] approve | CC-034.1 | Approved by Ronan; CC-034.2 started
## [2026-11-18] implement | CC-034.2 | tools/roadmap-import.ps1 (dry run by default, -Apply, -Ids, -ShowBodies); primary review fixed phase rule (CC-013), paging and write pacing; dry run: 34 items, 13 sub-issues, 47 creates, 6 closes, 0 errors; live run awaiting Ronan
## [2026-11-18] diverge | CC-034.2 | Minor specifics: phase from heading then suggested order (default Quick fixes); absorbed items get "Part of"; wiki links made absolute
## [2026-11-18] implement | CC-034.2 | Live import (approved by Ronan): 47 issues #3–#49 (34 items, 13 sub-issues), 6 closed, all on project #1; rerun 0 changes; CC-006 = #12 (subs #13–#18), CC-034 = #46
## [2026-11-18] approve | CC-034.2 | Approved by Ronan; #48 closed; CC-034.3 (#49) started
## [2026-11-18] decision | ADR-002 | Hybrid tracking accepted: GitHub issues, sub-issues and project #1 hold status and fields; the wiki keeps knowledge
## [2026-11-18] implement | CC-034.3 | roadmap.md shrunk to strategy page + id-to-issue table; 83 roadmap.md#cc-nnn links → issue URLs; feature headers link issues (status/fields removed); index statuses removed; features/systems READMEs, ADR template, test plan updated
## [2026-11-18] schema | ~/.claude/CLAUDE.md | (not in git) §1.5, §2.1 approval via gh + sub-issues, feature sessions move statuses, Closes #n; §2.2 sub-issue statuses; §3 DoD; §4 status never committed; §5 tree, Roadmap items on GitHub (id rule, sub-issues, new finds, field table), lint checks; duplicate §2.1 bullet removed
## [2026-11-18] schema | CLAUDE.md | §6: planning hand-off via gh, tracking (board #1, fields, labels, views), new-finds commands, status changes via gh, gh on Windows
## [2026-11-18] lint | docs/wiki | 139 relative links, 0 broken by CC-034.3; 2 already broken (index → CC-006 page and ADR-001, which exist only on feature/CC-006-pure-simulation); no status values left in wiki pages; 34/34 ids in the id-to-issue table
## [2026-11-18] diverge | CC-034.3 | CC-006 feature page is not on this branch, so its issue header and link rewrite are left to the planning or CC-006 session (raised with Ronan); feature headers drop status/fields
## [2026-11-18] approve | CC-034.3 | Approved by Ronan; #49 closed; MANUAL steps 2–3 done by Ronan (workflows verified enabled); CC-006 page fix assigned to the planning session
## [2026-11-18] implement | CC-034 | Feature test cases folded into test-plan.md (new area TRACK, 4 cases); #46 → In review; PR to develop opened
## [2026-11-18] lint | CC-006 | Feature page header links issue #12 (status/fields removed), deliverables link sub-issues #13–#18, roadmap.md#cc-nnn links → issue URLs (also ADR-001); Burst-alignment divergence marked approved
## [2026-11-18] implement | CC-034 | PR #50 merged; squash 3096558 matches the branch tip; #46 closed by hand, since "Closes #n" only fires on merges into the default branch (master)
## [2026-11-18] approve | CC-006 | Burst alignment of plan and ADR-001 §5 approved by Ronan
## [2026-11-18] plan | CC-033 | Feature page written: 3 deliverables (strip packages + Android module + editor upgrade; FMOD 2.04 + API fixes; test-runner smoke run + docs), routing Sonnet/primary/Haiku
## [2026-11-18] approve | CC-033 | Plan, D1–D4 and routing approved by Ronan; #45 Approved, sub-issues #51–#53 created
## [2026-11-18] implement | CC-033.1 | Packages stripped (manifest 60 → 17, evidence on the feature page); project upgraded to 6000.6.9f1 in batchmode; resolution clean; URP 17.6 settings migration reviewed; FMOD 2.03 CS0619 left for CC-033.2
## [2026-11-18] diverge | CC-033.1 | Hub CLI headless install gone: Unity CLI installed, elevation refused, Android module via Hub GUI (Ronan); Visual Studio integration removed (Ronan); ugui/physics2d/terrain removed on the 6.6 dependency graph
## [2026-11-18] decision | ADR-003 | FMOD for Unity 2.04 as an embedded UPM package in Packages/com.fmod.fmod-for-unity.v204 (Ronan); settings in Assets/Resources/FMOD
## [2026-11-18] implement | CC-033.2 | FMOD 2.04 embedded, 2.03 Assets/Plugins removed, settings moved with GUIDs intact; batchmode compile 0 errors; no game-code API changes needed; Android module installed by Ronan via Hub
## [2026-11-18] diverge | CC-033.2 | UPM tarball instead of .unitypackage (embedded package, ADR-003); agent imported instead of MANUAL step 1; started before CC-033.1 approval at Ronan's request
## [2026-11-19] implement | CC-033 | Merged develop (saved FMOD Studio project, Mobile banks, Android build profiles, Unity IAP 5.5.1) into the feature branch; FMOD settings now migrated to 2.04; event cache untracked again
## [2026-11-19] implement | CC-033 | 57 .meta files below Unity 6.6's minimum format re-saved (56 in the FMOD package, MainMenu.uxml.meta); plugin platform flags unchanged; local package change recorded in systems/audio-fmod
## [2026-11-19] implement | CC-033.3 | EditMode and PlayMode -runTests on 6000.6.9f1 both exit 0 with a results XML (0 tests); ProjectSettings re-saved in the 6.6 format; test plan area TOOL added (TP-TOOL-01..03)
## [2026-11-19] schema | CLAUDE.md | §1 Unity 6000.6.9f1, Entities 6.6.0, URP 17.6.0, Unity IAP, FMOD for Unity 2.04; §4 editor path and close-the-editor note; §5 FMOD Studio 2.04 migration note replaces the stale .unsaved note
## [2026-11-19] diverge | CC-033.3 | Primary wrote the docs, Haiku ran the tests; corrected the merge note: Unity 6.6 writes a trailing i on integer hex arrays
## [2026-11-18] schema | ~/.claude/CLAUDE.md | (not in git) §4: commit messages and PRs must be readable without knowledge of the project or its plans; ids lead the subject but are never the only explanation
## [2026-11-19] plan | CC-003, CC-004 | Rescoped after Ronan's develop commits (FMOD project saved, Mobile banks, Android build profiles); CC-033 keeps com.unity.purchasing (Ronan)
## [2026-11-19] approve | CC-033 | PR #54 squash-merged into develop as 73ee1cc, identical to the branch tip; #45 and sub-issues #51-#53 Done
## [2026-11-19] plan | roadmap | Review after CC-033: Foundations continues with CC-003, CC-004, CC-005; CC-006 is unblocked (its branch needs develop merged in); audio-fmod hazard marked resolved pending CC-003
## [2026-11-19] plan | CC-035 | New backlog item: spawn colour rubber-banding against board colour imbalance (Ronan); depends on CC-006
## [2026-11-19] schema | CLAUDE.md | §6 two working copies: Cathartic-Colours is the agent sandbox, Cathartic-Colours_2 is Ronan's manual copy; agents ask before switching the manual copy's branch; §4 batchmode note updated
## [2026-11-19] schema | CLAUDE.md | Two-working-copies rule moved out of the project CLAUDE.md into an uncommitted CLAUDE.local.md, since it describes one machine's setup (Ronan); §4 batchmode note restored
## [2026-11-19] implement | CC-006.1 | CatharticColours.Simulation assembly (block, size, tier and mode enums, namespace Simulation) and EditMode test assembly; 4 smoke tests pass from the CLI; assets unchanged; TestResults/ gitignored
## [2026-11-19] schema | CLAUDE.md | §3 Simulation namespace and the ADR-001 pattern (rules in the pure simulation, ECS wraps it); §4 test-run and Assembly-CSharp notes updated for the Simulation tests
## [2026-11-19] approve | CC-006.1 | Approved by Ronan; #13 Done
## [2026-11-19] implement | CC-006.2 | Pure board model (Block, BoardState, SimEvent, StepResult), struct rule sets behind IMergeRules with MergeRulesFactory, BoardSimulation.Step with parity incl. CC-020/CC-021; 200 EditMode tests pass, Burst compile checked
## [2026-11-19] diverge | CC-006.2 | Old IMergeUtility classes removed as planned, so BlockMovementSystem and GameEndConditionSystem now call MergeRulesFactory (name clash on MergeResult); restored-indicator MovingBlockTag slide noted for .3
## [2026-11-19] schema | CLAUDE.md | §3 rules-as-strategies now IMergeRules structs and MergeRulesFactory; Simulation.Block name-clash note
## [2026-11-19] approve | CC-006.2 | Approved by Ronan, including the old-systems adapter divergence; #14 Done
## [2026-11-19] implement | CC-006.3 | BoardStepSystem (Burst) wraps BoardSimulation.Step and replaces five move systems; MergeEffectsSystem for particles; wobble from GameRenderer; ScoringConfigComponent; CC-023 fixed; CC-024 dead code removed; OccupantTracking keeps entity identity; 208 EditMode tests pass, ECS world check passed
## [2026-11-19] diverge | CC-006.3 | Resume no longer replays resolve/spawn (part of CC-022, save fix stays in .5); CC-025 fixed as a side effect; SpawnColorSystemTag also removed; ClearMoveDirectionSystem made Burst
## [2026-11-19] implement | wiki | ecs-frame-order rewritten; merge-rules, presentation, audio-fmod, configuration, input, save-system, ui-layout updated for BoardStepSystem
## [2026-11-19] approve | CC-006.3 | Manual regression pass done by Ronan; approved including the CC-022/CC-025 side effects; #15 Done
## [2026-11-19] implement | CC-006.4 | Colour roll advances the random state (CC-020); spawn picks uniformly from empty cells with one draw, fails only on a full board (CC-021); BoardStepSystem saves such moves; Fixes_ tests replace Pins_; 207 EditMode tests pass
## [2026-11-19] approve | CC-006.4 | Approved by Ronan; #16 Done
## [2026-11-19] implement | CC-006.5 | Save records the idle state after a move; restore always waits for input (older saves too); no format change; TP-SAVE-03 updated, TP-SAVE-07 added; save-system and ecs-frame-order CC-022 items removed
## [2026-11-19] approve | CC-006.5 | Approved by Ronan (TP-SAVE cases pass); #17 Done. ObjectDisposedException in GameRenderer.CleanUp during teardown is pre-existing: added to CC-025 (#37)
## [2026-11-19] implement | CC-006.6 | Test plan cases for CC-021/022/023 updated, TP-OVER-07 added, Regression passes section; #32-#36 closed; CC-002 description confirmed
## [2026-11-19] lint | CC-006 pages | Stale lines fixed in merge-rules, configuration, presentation; ADR-001 Burst set noted; roadmap.md strikethrough status reported to the planning session
## [2026-11-19] approve | CC-006.6 | Approved by Ronan; #18 Done; PR #56 opened to develop, #12 In review
## [2026-11-19] approve | CC-006 | PR #56 squash-merged into develop as 2a4177d, identical to the branch tip; #12, sub-issues #13-#18 and absorbed CC-020 to CC-024 (#32-#36) Done
## [2026-11-19] plan | roadmap | Review after CC-006: CC-025 (#37) narrowed (singleton guard done in CC-006; teardown ObjectDisposedException added); strikethrough removed from the phase order, since status lives on the board
## [2026-11-19] schema | CLAUDE.md, roadmap | roadmap.md holds open work only (Ronan): merged items removed from the phase order and id-to-issue table (CC-001, CC-006, CC-020 to CC-024, CC-033, CC-034); CC-035 placed after CC-008
## [2026-11-19] implement | CC-005 | points_system had no commits outside master (tip bf5152d); remote branch deleted with Ronan's approval, done in the planning session; #11 closed
## [2026-11-19] plan | CC-036 | New backlog item: release signing, keystore and Google Play publishing, split out of CC-004 because the game isn't going to the store yet (Ronan)
## [2026-11-19] implement | CC-003 | Ronan re-saved the FMOD Studio project in 2.04 (96298b1): Mobile platform and encoding now saved in Metadata, .unsaved removed from git; banks rebuilt in 2.04 (576f6cb)
## [2026-11-19] schema | CLAUDE.md, ~/.claude/CLAUDE.md | On plan approval the planning session starts the feature session itself with the kickoff prompt (local, Remote Control on), so Ronan can work away from the machine; user-level §2.1 step 4 (not in git) and project §6
## [2026-11-19] approve | CC-003 | Plan, D1–D3 and routing approved by Ronan; #9 Approved, sub-issues #58–#60; Ronan's 2.04 re-save (96298b1) replaced the MANUAL Save step
## [2026-11-19] implement | CC-003.1 | FMOD Studio per-machine folders .cache/ (233 files) and .user/ (3 files) untracked, kept on disk; .gitignore added for .cache/, .user/, .unsaved/; saved-project checks passed (Desktop + Mobile platforms, 2 encodings, 5 events)
## [2026-11-19] approve | CC-003.1 | Approved by Ronan; #58 Done
## [2026-11-19] implement | CC-003.2 | tools/build-fmod-banks.ps1 wraps fmodstudiocl -build; -diagnostic clean (no errors or warnings); a clean-checkout build rewrote all four banks byte-identical to the committed ones
## [2026-11-19] implement | CC-003 MANUAL 1 | Ronan: manual copy on 442e23b, FMOD Studio 2.04 reopened the project and the editor played all sounds; the pull removed the copy's tracked .user/ files, so its layout was restored from a backup as ignored files
## [2026-11-19] approve | CC-003.2 | Approved by Ronan after the listening check; #59 Done
## [2026-11-19] implement | CC-003.3 | Audio docs updated for the saved 2.04 project: audio-fmod.md (layout, platforms and encodings, rebuilding the banks, Unity platform-to-Build-folder findings; .unsaved hazard section removed), test cases TP-AUDIO-05 rewritten, TP-AUDIO-06 and TP-TOOL-04 added, ADR-003 note, index
## [2026-11-19] schema | CLAUDE.md | §1 FMOD Studio 2.04 with Desktop and Mobile banks committed; §5 FMOD bullet: save, close Studio, rebuild with tools\build-fmod-banks.ps1, commit Build/ with Metadata/; removed the migrate-to-2.04 text
## [2026-11-19] approve | CC-003.3 | Approved by Ronan; #60 Done; feature test plan folded in (TP-TOOL-04, TP-AUDIO-05, TP-AUDIO-06); PR to develop opened, #9 In review
## [2026-11-19] lint | editor log | Editor.log review (manual copy): new CC-037 (#64, up-arrow exception) and CC-038 (#65, per-move save/load logs); CS0414 JellyManager.wobbleActive added to CC-032 (#44); teardown ObjectDisposedException already in CC-025 (#37); URP Deprecated.cs warning and Unity's compile-server pipe error are Unity's own
## [2026-11-19] approve | CC-003 | PR #66 squash-merged into develop as 77cb904, identical to the branch tip; #9 and sub-issues #58-#60 Done; removed from the roadmap
## [2026-11-19] plan | CC-004 | Started after CC-003; CC-003 found that nothing points Android at Build/Mobile banks, so CC-004 checks which banks an Android build packs
## [2026-11-19] approve | CC-004 | Plan, D1–D4 and routing approved by Ronan; #10 Approved, sub-issues #61–#63; signing and store work split out to CC-036
## [2026-11-19] implement | CC-004.1 | Android application id com.catharticcolours.game set in Player Settings; Android Development profile: Build App Bundle and Wait For Managed Debugger off; batchmode open exit 0, no compiler warnings or project errors
## [2026-11-19] implement | CC-004.2 | CatharticColours.Build.Editor assembly (AndroidBuild.Development, AndroidBuildArgs) + 19 EditMode tests (226/226 pass); tools/build-android.ps1; build of commit count 72 succeeded (first build 36 min); aapt: com.catharticcolours.game, versionCode 72, arm64; missing -versionCode exits 2; FMOD: APK packs Build/Desktop banks, fix proposed to Ronan as a divergence
## [2026-11-19] diverge | CC-004.2 | Approved by Ronan: FMOD Android platform set to the Mobile bank folder (was inheriting Desktop); rebuild (version code 73) packs Build/Mobile/Master.bank, verified by MD5
## [2026-11-19] implement | CC-004.3 | New systems/build-android.md; CLAUDE.md §4 build command; test plan area DROID (TP-DROID-01–04); index
## [2026-11-19] schema | CLAUDE.md | §2 test plan area Android build and systems page build-android; §4 Android build command replaces "no build script yet"
## [2026-11-19] implement | CC-004.3 | Device install: adb install -r of version code 73 on Ronan's phone succeeded; app launched, no fatal errors in logcat
## [2026-11-19] implement | CC-004 MANUAL 2 | Ronan: device smoke test passed on version code 73 (three modes, swipes, Mobile-bank sound, resume)
## [2026-11-19] approve | CC-004.3 | Approved by Ronan; #63 Done; feature test plan folded in (TP-DROID-01 to 04); PR to develop opened, #10 In review
## [2026-11-19] approve | CC-004 | PR #67 squash-merged into develop as 74d2f0b, identical to the branch tip; #10 and sub-issues #61-#63 Done; APK installed and launched on a Samsung SM-S911B
## [2026-11-19] plan | roadmap | Review after CC-004: Foundations phase finished and removed from the order (phases renumbered); Core refactor (CC-002) is next
## [2026-11-19] plan | CC-039, CC-040 | Found during CC-004: CC-039 (#68, version codes go backwards between branch and develop builds, filed by the CC-004 session) placed in or before CC-036; CC-040 (#69, commit the settings files Unity 6.6 re-saves on every build) added to Quick fixes; audio-fmod device-test known issue closed (sound confirmed on a device)
## [2026-11-19] plan | CC-041, CC-042 | Quick-fix batch CC-041 (#75) approved by Ronan: ten sub-issues in one branch, one commit each, no approval stops or manual checks, one PR; starts after CC-002. CC-019 and CC-026 moved to Gameplay; bad saves are ignored and kept; CC-042 (#70) for rotating saves and bad-save reporting
## [2026-11-19] approve | CC-002 | Plan approved by Ronan: Core and Presentation assemblies (ADR-004), four deliverables, routing primary/Sonnet/Sonnet/Sonnet; #8 Approved, sub-issues #71-#74
## [2026-11-19] decision | ADR-004 | Game code split into CatharticColours.Core and CatharticColours.Presentation assemblies (Ronan); feature page for CC-002 written
## [2026-11-19] implement | CC-002.1 | Core and Presentation assemblies added (Core via asmrefs on Data/ECS/SaveSystem); GameManager split into GameManager (Core) and PresentationRegistry (Presentation); MergeEffectsSystem moved to Presentation with its order to SaveGameSystem declared from its side; systems pages updated
## [2026-11-19] implement | CC-002.1 | Android development build passed with the split assemblies (version code 74); Ronan approved CC-002.1 without the manual editor check
## [2026-11-19] implement | CC-002.2 | CatharticColours.Core.Tests EditMode assembly: 32 test cases run BoardStepSystem and ClearMoveDirectionSystem in a test ECS world (entity identity, score, move count, audio and merge events, indicators, move command, CC-023, each mode); EditMode suite 258/258
## [2026-11-20] implement | CC-002.3 | Save path override (one owner, SaveGameManager.SaveFilePath; test-only SaveFilePathOverride via InternalsVisibleTo); 30 save and restore test cases; real save untouched (sentinel check); EditMode suite 288/288
## [2026-11-20] plan | CC-044 | Found by CC-002.3: resumed games re-seed the random generator instead of restoring its state (#77, Backlog, Quick fixes); save-system page corrected (currentFrameScore is restored)
## [2026-11-20] approve | CC-002.3 | Approved by Ronan; #73 Done; CC-044 (#77) added to the quick-fix batch CC-041 after CC-031 (Ronan), #77 Approved and a sub-issue of #75
## [2026-11-20] implement | CC-002.4 | CatharticColours.PlayMode.Tests: gameplay scene move test and main menu Start test (temp save folder, no logged errors); EditMode 288/288 and PlayMode 2/2 from the command line; new systems/assemblies.md; project CLAUDE.md sections 2, 3 and 4 updated (where new code goes, known constraint removed); TP-TOOL-02, TP-TOOL-01 and TP-DROID cases extended; real save untouched (sentinel check)
## [2026-11-20] schema | CLAUDE.md | Since CC-002: section 3 says where new code goes (Core or Presentation), section 4 drops the Assembly-CSharp test constraint and describes the EditMode and PlayMode runs; assemblies added to the systems pages list
## [2026-11-20] approve | CC-002.4 | Approved by Ronan; #74 Done; PR #78 to develop opened, #8 In review
## [2026-11-19] plan | CC-043 | New backlog item: an Android dev build took about 21 minutes in CC-002.1 (Ronan expects 1-2)
## [2026-11-20] schema | ~/.claude/CLAUDE.md | (not in git) §2.2: commit and push without waiting for long builds, report the build result afterwards; §2.3 step 5: the planning session archives a feature session once its PR is merged and its quiz answered (Ronan)
## [2026-11-20] approve | CC-002 | PR #78 squash-merged into develop as 3157453, identical to the branch tip; #8 and sub-issues #71-#74 Done; Core refactor phase finished and removed (phases renumbered)
## [2026-11-20] plan | CC-045 | New backlog item from the CC-002.1 reference check: 7 broken references in URP render settings (pre-existing)
## [2026-11-20] plan | CC-041 | Feature page written from the approved plan (eleven fixes including CC-044, no-stops workflow); branch cut from develop after CC-002
## [2026-11-20] implement | CC-041 | Eleven quick fixes committed one per issue (CC-040, CC-037, CC-038, CC-031, CC-044, CC-025, CC-028, CC-029, CC-027, CC-032, CC-030); system pages updated with each
## [2026-11-20] diverge | CC-041 | Implementation specifics recorded on the feature page (save checks, menu configuration slot, jelly runtime material, input direction rule); no scope change
## [2026-11-20] implement | CC-041 | Feature test plan written; new and flipped cases folded into test-plan.md (TP-MENU-07/08, TP-STD-10, TP-HUD-07, TP-SAVE-08/09, TP-TOOL-05)
## [2026-11-20] approve | CC-041 | PR #80 squash-merged into develop as 04f6116, identical to the branch tip; #75 and its eleven sub-issues closed; the batch removed from roadmap.md (CC-043 and CC-045 remain in Quick fixes)
## [2026-11-20] plan | CC-043 | Feature page written: official Unity build tools first, Defender exclusions first, development and release baselines, then one setting at a time (Ronan's review)
## [2026-11-20] approve | CC-043 | Approved by Ronan; #76 Approved; sub-issues #81-#83 created
## [2026-11-20] implement | CC-043.1 | build-android.ps1 -Profile (Development/Release); Defender pair and baselines recorded (dev clean 31:14, unchanged 1:05, one-line 4:33; release 13:52 / 1:19 / 1:57); Gradle 120 s and the 352 MB libil2cpp.so are the main rebuild cost; profile switch costs a clean rebuild
## [2026-11-20] diverge | CC-043.1 | -Profile takes aliases; Build Report Inspector 0.3.0-preview doesn't compile on Unity 6.6 (reverted); no custom summary needed; release one-line/unchanged runs have totals only
## [2026-11-20] implement | CC-043.2 | Experiments: symbol level SymbolTable cuts a one-line dev rebuild 4:33 → 2:46 (target met); script debugging off → 1:49 and libil2cpp.so 352 → 96 MB; profiler off no gain; Engine Diagnostics off saves 9 s but is project-wide and recompiles all C++ (reverted). Profile left unchanged pending Ronan's choices
## [2026-11-20] diverge | CC-043.2 | Stopped after the debug-feature experiments because the target was met; shared player settings, Gradle properties, Mono and a fixed version code were not tried
## [2026-11-20] implement | CC-043.3 | Development profile: symbols Symbol Table, script debugging off, profiler on; new Android™ Development (Debuggable) profile (-Profile Debuggable). Final runs: clean 13:17, unchanged 1:11, one-line 1:49, profile switch 12–28 min. build-android page and TP-DROID-05/06 added; release profile unchanged
## [2026-11-20] schema | ~/.claude/CLAUDE.md | (not in git) §1.4, §2.2 step 5, §2.3 step 1: device builds only when a PR is opened or where the approved plan asks for one, not per deliverable (Ronan, to lower iteration costs)
## [2026-11-20] approve | CC-043 | PR #84 squash-merged into develop as 8289364, identical to the branch tip; #76 and sub-issues #81-#83 Done; removed from roadmap.md
## [2026-11-20] approve | CC-039 | Planned and approved by Ronan with no approval stops; #68 Approved; sub-issues created; feature page committed
## [2026-11-20] implement | CC-039.1 | Version code = develop's commit count at the merge base × 100 + commits ahead (max 99); AndroidBuildArgs composes it from -versionBase/-versionAhead; build-android.ps1 fetches develop and adds -PrintVersionCode. Develop 7900, branch 7901
## [2026-11-20] implement | CC-039.2 | build-android page describes the composed version code; CC-004 D2 marked superseded; TP-DROID-07 and TP-DROID-08 added
## [2026-11-21] approve | CC-039 | PR #90 squash-merged into develop as 3eb0bb7, identical to the branch tip; #68 and sub-issues #85-#86 Done; removed from roadmap.md
## [2026-11-20] approve | CC-042 | Planned and approved by Ronan with no approval stops; #70 Approved; sub-issues created; feature page committed
## [2026-11-20] implement | CC-042.1 | Rotating saves: savegame.json plus savegame.1.json and savegame.2.json, rotated on each save (File.Replace with backup, move fallback); load falls back to the newest usable file and renumbers; a new game's first save clears the backups; game over deletes all; 23 new save tests; EditMode 353/353, PlayMode 2/2; save-system page, TP-SAVE-08/09 updated, TP-SAVE-10/11 added
## [2026-11-20] implement | CC-042.2 | Rejected saves get a SaveRejectReason (Unreadable, Empty, UnknownVersion, InvalidGrid), one fixed-format warning and a static SaveRejected event (hook for CC-015); bad files are timestamped, newest three kept; 14 new tests; EditMode 367/367, PlayMode 2/2; save-system Reporting section, TP-SAVE-08/10/11 updated
## [2026-11-20] implement | CC-042.3 | Feature test plan folded into test-plan.md (TP-SAVE-02/04/10/11, run order note); PR opened; development APK build at the PR
## [2026-11-21] implement | CC-042 | Merged develop (CC-039 version codes); dev builds log SaveTiming per save; device build 8106; save cost on SM-S911B: 2.84 ms median, 3.60 ms p95 per move; device save path in TP-SAVE-10 corrected
## [2026-11-21] approve | CC-042 | PR #91 squash-merged into develop as 7880b5e, identical to the branch tip; #70 and sub-issues #87-#89 Done; removed from roadmap.md
## [2026-11-21] approve | CC-008 | Planned and approved by Ronan with no approval stops; #20 Approved; sub-issues #92-#95 created; feature page and ADR-005 committed on feature/CC-008-rules-framework
## [2026-11-21] decision | ADR-005 | Game modes as composable rule families: generic merge rules, enum-picked spawn, scoring, end, grid-change and timer rules in GameRules
## [2026-11-21] implement | CC-008.1 | Recorded seeded games: 300 games (3 modes x spawn on/off x 50 seeds) hashed per move and committed; replay test passes on unchanged code; recorder needs CC_RECORD_GAMES=1
## [2026-11-21] implement | CC-008.2 | Rule families (spawn, scoring, end condition, grid change, timer) and GameRules in Simulation; Step runs fixed phases; Advance added; MergeRulesFactory removed; tests retargeted with unchanged expected values; recorded hashes identical
## [2026-11-21] schema | CLAUDE.md | Section 3 rules-as-strategies now describes GameRules and rule families (ADR-005) instead of MergeRulesFactory
## [2026-11-21] implement | CC-008.3 | GameRulesComponent singleton replaces ScoringConfigComponent; one builder (GameRulesComponent.From) for new and resumed games; BoardStepSystem steps with it; EditMode 442 passed, PlayMode 2 passed
## [2026-11-21] implement | CC-008.4 | Feature test plan folded into test-plan.md (TP-STD-11, TP-CM-07, TP-ACM-08, TP-SAVE-12, TP-MENU-07 re-run); index updated
## [2026-11-21] approve | CC-008 | PR #96 squash-merged into develop as 85a97ef, identical to the branch tip; #20 and sub-issues #92-#95 Done; removed from roadmap.md
## [2026-11-21] approve | CC-046 | Planned and approved by Ronan with no approval stops; #97 Approved; sub-issues #98-#101 created; feature page committed on feature/CC-046-automated-playthroughs; device follow-up CC-047 (#102) created
## [2026-11-21] plan | CC-047 | Device playthroughs created as #102 (Ronan: device testing is the primary use case); planned in parallel with CC-046; roadmap gains a Foundations step
## [2026-11-21] approve | CC-047 | Approved by Ronan with the development-only state probe (D4 option A) and no approval stops; #102 Approved; sub-issues #103-#107; starts when CC-046 merges
## [2026-11-21] decision | ADR-006 | Playthrough tests use the UI Test Framework (RuntimeUITestFixture on the scenes' UIDocuments) and InputTestFixture devices; gaps named with their fillers
## [2026-11-21] implement | CC-046.1 | Spike answered all four questions; CatharticColours.TestSupport assembly with GameDriver, PlaythroughTest and PlayModeTestSupport; smoke tests moved onto the driver; EditMode 442 passed, PlayMode 7 passed
## [2026-11-21] implement | CC-046.2 | GameDriver gains ResumeWith/WriteSave (known boards through the real Resume button), Swipe, GamepadDpad, GamepadStick, HUD readouts and AssertBoard; TestBoards shares BoardNotation; 28 driver self-tests; test-automation systems page; Sonnet worker, accepted on first review; EditMode 442 passed, PlayMode 35 passed
## [2026-11-21] implement | CC-046.3 | 61 PlayMode case tests across MENU, STD, CM, ACM, HUD, OVER, SAVE and AUDIO (categories TP_<AREA>_<nn>); Automated field on all 83 test-plan cases; no mismatches found, no bugs filed; Sonnet worker, accepted on first review; PlayMode 96 passed in ~95 s, EditMode 442 passed
## [2026-11-21] schema | CLAUDE.md | Section 4 gains the playthrough command (tools/run-playthrough.ps1) and the PlayMode sentence now describes the GameDriver tests (approved with the CC-046 plan)
## [2026-11-21] implement | CC-046.4 | tools/run-playthrough.ps1 (-Case, -Area, -All) writes TestResults/playthrough/<timestamp>/report.md with results, screenshots and log; agent guide on test-automation; feature test plan folded in as TP-TOOL-06 to TP-TOOL-08; Haiku worker, accepted on first review; -All run 61 passed
## [2026-11-21] approve | CC-046 | PR #108 squash-merged into develop as 18b631b, identical to the branch tip; #97 and sub-issues #98-#101 Done; removed from roadmap.md; CC-047 starts
## [2026-11-27] decision | ADR-007 | Device test runs use the Test Framework's build-only route (TestPlayerBuildModifier, PostBuildCleanup, TestRunCallback) with adb for install, launch and results, after the editor connection proved LAN-dependent and hung batch mode for ~3 h; separate test app id; probe requests as files
## [2026-11-27] implement | CC-047.1 | tools/device-tests.ps1 and the test-player modifier and results writer; on the S23 the panel simulator, test input devices and screenshots work; 11 of 11 spike and case tests passed (build 1:08, run 20 s); game and save unchanged; CC-048 (#109) filed for a flaky TP-AUDIO-01; device-only finding (blocks missing on resumed boards) carried to CC-047.2; EditMode 442 passed, PlayMode 95 passed + 1 flaky (CC-048)
## [2026-11-27] implement | CC-047.2 | run-playthrough.ps1 -Device (-Serial, -SkipBuild) runs cases through device-tests.ps1 and reports with a Platform line; Automated field gains editor/device/both and device-skipped formats; all 61 automated cases pass on the S23 (build 1:09, run 3:39), so none is device-skipped; CC-049 (#110) filed for resumed-game screenshots; Sonnet worker, accepted on first review
## [2026-11-28] implement | CC-047.3 | Development-only state probe (Gameplay.Dev.DevStateProbe, request file, state.json with UI rects, board, counters and recent audio); ReleaseBuildProbeTests and tools/check-probe.ps1; probe matches the driver in the editor and on the phone; check-probe finds it in the development test APK and not in the release AAB (0.0.1-8804, whose metadata does contain GameRenderer); EditMode 453 passed + 1 skipped, PlayMode 97 passed; primary
## [2026-11-28] implement | CC-047.4 | tools/device.ps1 (adb driver over the probe, save backup/restore) and tools/device-cases/ TP-DROID-08 to 13 (all pass via run-playthrough -Device -Area DROID; owner's save restored and checked); test plan gains TP-DROID-09 to 13; agent guide with a recorded TP-DROID-04 run; CC-049 confirmed on the real APK and raised to High; CC-050 (#111) and CC-051 (#112) filed; Sonnet workers (driver, case scripts), accepted on first review
## [2026-11-28] schema | CLAUDE.md | Section 4 gains the device commands (run-playthrough -Device, device.ps1, check-probe.ps1), approved with the CC-047 plan
## [2026-11-28] implement | CC-047.5 | Feature test plan folded in as TP-TOOL-09 to TP-TOOL-12; index counts; CLAUDE.md device commands; build-android notes; Haiku worker
## [2026-11-28] approve | CC-047 | PR #113 squash-merged into develop as 86955e1, identical to the branch tip; #102 and sub-issues #103-#107 Done; removed from roadmap.md; CC-049 and CC-051 (resume bugs found on the device) put first in Quick fixes
## [2026-11-28] plan | CC-052 | Quick-fix batch 2 planned: CC-050, CC-051, CC-049, CC-048, CC-045 in that order, one commit each, device-verified with the CC-047 tools, no manual steps
## [2026-11-29] approve | CC-052 | Approved by Ronan with no approval stops; #114 Approved with sub-issues #111, #112, #110, #109, #79; feature page committed on feature/CC-052-quick-fixes
## [2026-11-30] implement | CC-049 | Blocks drew under the grid cells on resume (Android): BlockMaterial render queue 2450 so blocks draw after cells; BlockRenderOrderTests, TP-DROID-15 and the probe's board view; CC-053 and CC-054 filed
## [2026-11-30] implement | CC-045 | Cleared the 7 stale URP 17.6 references in Renderer2D.asset (obsolete probe-volume debug fields, removed falloff texture field) and deleted the unused Lit2DSceneTemplate; 0 broken references; same look on the phone
## [2026-11-30] approve | CC-052 | PR #117 squash-merged into develop as 8fa5e39, identical to the branch tip 1d10ff4; #114 and sub-issues #111, #112, #110, #109, #79 closed; roadmap Quick fixes now CC-053 and CC-054
## [2026-11-30] schema | CLAUDE.md §4 | Hard time limits on every batchmode, build, playthrough and device run (after the CC-047 and CC-052 hangs); the test command's -testResults path is absolute
## [2026-12-01] plan | CC-055 to CC-059 | New backlog items from CC-018 planning: menus and HUD restyle (#118), merge info popup on tap (#119), combo pitch (#120), reduce-motion setting (#121), perspective camera (#122); CC-018 narrowed to the game board and renamed
## [2026-11-30] plan | CC-018 | Neon board plan: seven deliverables, two stops (look, feel), BoardStyle configuration, Bloom, 3D renderer
## [2026-12-01] approve | CC-018 | Approved by Ronan; #30 Approved with sub-issues #123-#129; feature page committed on feature/CC-018-neon-board
## [2026-12-01] decision | ADR-008 | CC-018.1 look-dev spike: Bloom costs about 1.1 ms GPU on the S23 and holds 60 fps; texture copies 0.5 ms and unused; HLSL shaders instead of Shader Graph (divergence, for Ronan's OK); three looks and the shapes sent for Ronan's choice
## [2026-12-01] diverge | CC-018.1 | Ronan chose Look A with Bloom and the neon palette, agreed the shapes and HLSL shaders; asked for size shown by style (Small solid, Medium outline, Large lit) and a slow pulse on all blocks; spiked as looks D and E
## [2026-12-01] decision | ADR-008 | Accepted: Ronan chose size style D (Small solid, Medium outline, Large lit) and the size-aware ping indicator (the incoming tile, dim, with rings spreading out), neutral until CC-007
## [2026-12-01] implement | CC-018.2 | Neon grid quad, background gradient and Bloom from a new BoardStyle asset; Cell prefab and material removed; depth and opaque copies off; TP-OVER-05 and TP-HUD-07 updated
## [2026-12-01] implement | CC-018.3 | Tiles: pooled procedural tile meshes with a shape per colour, size style D, the neon palette, a shared slow pulse and the neutral ping indicator; jelly blocks, animator and global Block MonoBehaviour removed; tiles write depth
## [2026-12-01] implement | CC-018.4 | Motion: in-house easing and per-tile timelines; slide with landing squash, merge into target with pop, clear with shockwave, appear with flip, disappear; a new move finishes running animations at once; MergeEventComponent gains the mover's cell; WaitForVisualsIdle and the probe's animating flag; 60 fps on phones
## [2026-12-01] implement | CC-018.5 | Cascades: tiles that appear with no move (resume, restart, preset board) sweep in diagonally from the bottom-left, 25 ms per step, the whole cascade capped at 0.6 s on any board size; timings in BoardStyle; a move during a cascade finishes it at once
## [2026-12-01] implement | CC-018.6 | Extra juice: grid ripple along the lines (shader, four slots), tier-scaled feedback (ring, more particles, camera shake from Tier3), merge particles in the tile's shape, Android haptics, and the game-over dim and flicker before the panel; all with switches in BoardStyle; the driver's Move waits for the game-over sequence
## [2026-12-01] implement | CC-018.7 | Test plan: HUD, OVER and DROID cases updated for the neon board, motion and juice; feature cases folded in; index updated
## [2026-12-01] diverge | CC-018 | PR review: Small tiles drawn as the dark-glass outline and Medium tiles solid (swapped from size style D, Ronan); the ping core follows the Small style
## [2026-12-01] approve | CC-018 | PR #136 squash-merged into develop as 87d4694, identical to the branch tip d659567; #30 and sub-issues #123-#129 closed; removed from the roadmap; CC-007 starts
## [2026-12-01] plan | CC-060, CC-061 | New backlog items: faster test runs (#134), ignore moves that change nothing (#135)
## [2026-12-01] plan | CC-007 | Next-spawn preview planned, requested by Ronan from the CC-018 look-dev: decide the colour at spawn, store it on the indicator, show it on the CC-018 ghost
## [2026-12-01] approve | CC-007 | Approved with D2 (a wildcard spawn rule kept beside the previewed default); sub-issues #130-#133; the session starts when CC-018 merges
## [2026-12-01] implement | CC-007.1 | PreviewedPrimarySpawn (cell, then colour) is the default in all modes; UniformPrimarySpawn kept as WildcardPrimarySpawn with its 300 recorded-game hashes unchanged; 300 new recorded games for the previewed rule; notation iR/iG/iB
## [2026-12-01] diverge | CC-007 | Implementation specifics: a wildcard stays White (not None) so the wildcard hashes hold, so old saves need no mapping; the first indicator's draw moves to Core as NewGameSetup.PlaceFirstIndicator, called from GameRenderer, since new-game setup has no Core system
## [2026-12-01] implement | CC-007.2 | New game's first indicator decided from the game seed in Core; decided indicators survive save and resume; old White indicators resume as wildcards; probe tokens; TP-SAVE-14
## [2026-12-01] implement | CC-007.3 | The ping indicator shows the incoming tile's shape, colour, size and style; wildcard stays neutral; per-ping property blocks; test plan wording updated
## [2026-12-01] implement | CC-007.4 | Feature test plan folded into the test plan; index and log
## [2026-12-02] approve | CC-007 | PR #137 squash-merged into develop as d0a3bda, identical to the branch tip a37cafb; #19 and sub-issues #130-#133 closed; removed from the roadmap
## [2026-12-02] plan | CC-063 | Quick-fix batch 3 planned: CC-053, CC-054, CC-061; Ronan's review added auto-resolving indicator-only boards, valid-move-only recorded games and invalid-swipe feedback (CC-064, #140)
## [2026-12-02] approve | CC-063 | Approved by Ronan; batch issue #139, sub-issues #115, #116, #135, #140; session starts now
## [2026-12-02] implement | CC-061 | A move counts only when a block slides or merges; a board of only indicators resolves on its own; invalid moves change nothing and count nothing (D2); `BoardSimulation.Settle` resolves a board of only indicators without input (D5). Recorded-game hashes unchanged. Pages: merge-rules, ecs-frame-order, test-plan, CC-063 feature page.
## [2026-12-02] implement | CC-064 | Invalid swipe gives a camera shake along the swipe and event:/SFX/InvalidMove; missing FMOD events skipped with one warning (SafeOneShot); sound waits for MANUAL 1
## [2026-12-03] decision | CC-026 | Closed by Ronan: the Advanced Color Merge pairs that never merge are intended, and Color Merge's size handling is fine with Small-only blocks. Review notes removed from merge-rules and the test plan (TP-ACM); removed from the roadmap. Also dropped merge-rules' stale CC-007 known issue
## [2026-12-03] implement | CC-053, CC-054 | Device proof: STD area on the S23 returns after adb kill-server; TP-SAVE-02 framed correctly in 3 runs, so CC-054 closes without a code change; CC-066 (#142) created for the invalid-move sound
## [2026-12-03] implement | CC-063 | Feature test plan folded in (TP-TOOL-13, TP-SAVE-02, TP-STD-07); development build 9807 made; PR #143 opened
## [2026-12-03] plan | CC-035 | Spawn colour bias planned with Ronan: a colour policy family beside the spawn rules, need from merge potential (whole board or spawn cell's lines), danger from fill and available merges, soft capped weights on a curve above a threshold, optional opposite lean, whole-number draws, per-mode profile assets, a tuning tool. Drought guard logged as CC-067 (#144)
## [2026-12-03] approve | CC-035 | Approved by Ronan; sub-issues #145-#151; starts when CC-063 (PR #143) merges
## [2026-12-03] approve | CC-063 | PR #143 squash-merged into develop as f1694a8, identical to the branch tip 704afde; #139 and sub-issues #115, #116, #135, #140 closed and Done; removed from the roadmap. CC-065 (#141) and CC-067 (#144) added to the id table; CC-066 (#142, the FMOD sound) stays open in Polish
## [2026-12-03] plan | CC-068 | FMOD event path test planned at Ronan's request from the CC-063 session: FMOD Studio API reads every bank in every platform folder; any missing path fails, with no allowed exceptions; stops if CC-066 isn't merged at start
## [2026-12-03] approve | CC-068 | Approved by Ronan, with every platform folder checked; sub-issue #153
## [2026-12-03] implement | CC-035.1 | Colour policy family with `Uniform` only (`SpawnColorPolicies.cs`); `GameRules.SpawnColor` and `Bias`; the four colour draws go through the policy; recorded-game hashes unchanged. ADR-009 (decision). Pages: merge-rules, index, CC-035 feature page
## [2026-12-03] implement | CC-035.2 | Need (`SpawnNeed`: N2 merge potential, N3 local, chain depth 0-2, weights 4/2/1) and danger (`BoardDanger`: whole-number percent, available merges) in Simulation; Burst matches managed; 16x16 at 13.5 us per spawn under Burst against a 200 us budget
## [2026-12-03] diverge | CC-035.2 | Danger's merge term scaled by fill so an empty board is 0 (D4 as written gave 0.5); awaiting Ronan's approval
## [2026-12-03] implement | CC-035.3 | Need-biased colour policy: per-mille help and comfort curves (101 steps, built once), whole-number weights, one draw, even weights identical to Uniform; Burst matches managed. Biased recorded games (150, test profile) added in their own commit, existing 600 unchanged
## [2026-12-04] implement | CC-035.4 | Spawn tuning tool: greedy bot, seeded runner on the pure simulation, profiles file, `tools/run-spawn-tuning.ps1` with a time limit, report per mode with a Uniform baseline. Explicit and env-gated, never in the normal suites. Pages: test-automation, index, CC-035 feature page
## [2026-12-04] implement | CC-035.5 | `SpawnBiasProfile` ScriptableObject and one slot per mode on `GameConfiguration`, read by `GameRulesComponent.From` (never saved); default profile assets for Advanced Color Merge and Color Merge made by a batchmode editor script, no slot set yet; probe reports policy, danger and weights. Pages: configuration, save-system, test-automation, CC-035 feature page
## [2026-12-04] implement | CC-035.6 | Tuning grid (16 profiles, 200 games); Ronan chose Local help 0/1/60 for Advanced Color Merge and whole-board help 20/1/60 for Color Merge, comfort off; both set on `Default.asset`; recorded games unchanged (divergence noted). Pages: configuration, merge-rules, CC-035 feature page
## [2026-12-07] implement | CC-035.7 | Feature test plan folded into the test plan: TP-ACM-09, TP-ACM-10, TP-ACM-11, TP-CM-08, TP-STD-12, TP-SAVE-15. Pages: test-plan, CC-035 feature page
## [2026-12-07] approve | CC-035 | PR #154 merged (squash identical to branch tip); #55 and sub-issues #145-#151 closed. Removed from the roadmap phase order and id table; CC-068 (#152) row added, next in the sandbox
## [2026-12-07] implement | CC-068.1 | `FMODEventPathTests` (EditMode, Presentation.Tests, `FMODUnity` reference): loads every bank in every platform folder with the FMOD Studio API and checks every `FMODEventPaths` property; no allow-list. Fails on InvalidMove until CC-066, as Ronan decided (D3). Pages: audio-fmod, test-plan (TP-AUDIO-07), CC-068 feature page
## [2026-12-07] approve | CC-068 | PR #155 merged (squash identical to branch tip); #152 and #153 closed. Removed from the roadmap; the new test fails on InvalidMove until CC-066 (#142) adds the sound
## [2026-12-07] plan | CC-059 | Tilt camera: perspective camera fitted over a ±10° tilt range, tilt from the phone's movement with a drifting rest angle, FOV chosen from phone screenshots, and the first-frames fix (fit on the first layout pass, hidden until fitted)
## [2026-12-07] approve | CC-059 | Approved as drafted; sub-issues #156-#160
## [2026-12-07] implement | CC-059.1 | The board is never shown unfitted: `CameraFit.Orthographic` (pure, shared with `GameDriver`), `LayoutObserver` reports the first layout pass with no 100 ms wait, the board is hidden (`forceRenderingOff`) until the first fit and then fades in over `BoardStyle.boardFadeInSeconds` (0.15 s), and a 0.5 s fallback fits it with no header or footer. Pages: ui-layout, presentation, test-plan (TP-HUD-02), CC-059 feature page
## [2026-12-07] approve | CC-059.1 | Approved by Ronan; #156 closed
## [2026-12-07] decision | ADR-010 | Perspective camera fitted over the tilt range, turned round the board's centre; tiles 0.15 cells in front of the grid; phone sensors turn it (CC-059)
## [2026-12-07] implement | CC-059.2 | `CameraFit.Perspective` (closed-form distance and offset over a 9x9 tilt sample of ±10°), perspective game camera (FOV 30° placeholder), frustum-sized background, `GameRenderer.FitFor` shared with `GameDriver`, look-dev board perspective. Board 1-7% narrower than the orthographic fit on a phone. Pages: ui-layout, presentation, index, ADR-010, CC-059 feature page
## [2026-12-07] approve | CC-059.2 | Approved by Ronan; #157 closed
## [2026-12-07] implement | CC-059.3 | The phone's tilt turns the camera: pure `CameraTilt` (rest from the first reading, 3 s drift, 0.12 s smoothing, ±10° clamp, override), `TiltSensor` (attitude, else gravity; on only in the gameplay scene), `BoardStyle.tiltEnabled`/`tiltSmoothingSeconds`/`tiltDriftSeconds`, shake on top of the tilted rest pose, probe `tilt` state and `tilt <x> <y>`/`tilt off` requests, `device.ps1 tilt`. Pages: input, presentation, configuration, test-automation, CC-059 feature page
## [2026-12-07] implement | CC-059.4 | FOV comparison sheet from 20 phone shots taken through development-build launch settings (`DevLaunchSettings`, `device.ps1 launch -Fov -TiltArg -NoProbe`); Ronan chose 35°. Pages: ADR-010, configuration, presentation, ui-layout, CC-059 feature page
## [2026-12-07] implement | CC-059.3 fix | Tilt sensor flooded the Input System on the phone: only the attitude sensor on (gravity as fallback), 60 Hz, off while the app is paused. Pages: input, CC-059 feature page

## [2026-12-07] approve | CC-059.4 | Approved by Ronan (FOV 35); #159 closed
## [2026-12-07] implement | CC-059.5 | Feature test plan folded into test-plan.md: new Camera tilt subsection in the HUD area, TP-HUD-10 to TP-HUD-13 (tilt and clamp, drift back, swipes while tilted, tilt turned off). Pages: test-plan, CC-059 feature page
## [2026-12-07] plan | roadmap | CC-070 (package id) added to Quick fixes, next after CC-059; CC-069 (#161) row added

## [2026-12-07] plan | CC-070 | Package id com.eggspree.colors (Egg Spree Games), test and look-dev ids, device tools, phone save copied into the new app; starts after CC-059
## [2026-12-07] approve | CC-070 | Approved; issue #162, sub-issue #163

## [2026-12-08] approve | CC-059 | PR #164 merged (squash identical to the branch tip); #122 and #156-#160 Done; removed from the roadmap. CC-070 is next in the sandbox
## [2026-12-08] plan | CC-071 | Issue #165 created (publish each develop merge to the Google Play closed testing track from a self-hosted runner); plan drafted, awaiting approval. Duplicate CC-069 roadmap row removed
## [2026-12-08] implement | CC-070.1 | Package id `com.eggspree.colors`, company `Egg Spree Games`, Standalone id matched; test app `.tests`, look-dev app `.lookdev`; device tools updated; `PackageIdTests` pins the ids. Pages: build-android, test-automation, save-system, test-plan, ADR-007, ADR-008 (dated notes), CC-004 D1 (superseded note), index, CC-070 feature page

## [2026-12-08] approve | CC-070 | PR #166 merged (squash identical to the branch tip): package id com.eggspree.colors, company Egg Spree Games; #162 and #163 Done; removed from the roadmap. CC-071 is next once its plan is approved

## [2026-12-10] plan | roadmap | CC-072 (Unity 6.7 LTS upgrade, #172) takes the sandbox now while CC-071 is paused on Google identity verification; CC-071 continues on 6.7 afterwards

## [2026-12-10] approve | CC-072 | Plan approved by Ronan: the newest 6.7 LTS patch, a shared editor-path helper read from ProjectVersion.txt, and it runs now while CC-071 is paused. Sub-issues #173 to #175; feature page added

## [2026-12-11] implement | CC-072.1 | Installed Unity 6000.7.0f1 with Android modules (CLI; Hub for Android Build Support after a 261-character path blocked the installer) and upgraded the project: packages follow the editor, Input System is now builtin, 0 compile errors

## [2026-12-11] decision | ADR-011 | Types with statics carry [NoAutoStaticsCleanup] (Unity 6.7 analysers UAL0010/UAL0013); no behaviour change. Ronan chose this over Unity resetting the statics automatically

## [2026-12-11] implement | CC-072.2 | On Unity 6000.7.0f1: 0 compile errors, no API changes, 17 types marked [NoAutoStaticsCleanup], warnings back to the 6.6 set. EditMode 945/948 (the known InvalidMove failure, 2 by-design skips), PlayMode 151/151, playthroughs 67/67 automated; recorded-game hashes unchanged. Pages: assemblies, input, ADR-011, index

## [2026-12-11] implement | CC-072.3 | tools/unity-editor.ps1 finds the editor and adb from ProjectVersion.txt; the six tools scripts use it (an explicit -UnityExe still wins); build-android, test-automation, merge-rules and test-plan pages name the project version or the helper instead of 6000.6.9f1

## [2026-12-11] schema | CLAUDE.md | §1 Unity 6000.7.0f1 LTS, URP 17.7.0, Entities 6.7.0, Input System 6.7.0 (core package); §4 test command runs the editor through tools/unity-editor.ps1, which reads the version from ProjectVersion.txt

## [2026-12-11] schema | CLAUDE.md §6 | Session roles: the long-running session becomes the coordination session (roadmap, board, hand-off, post-merge review); each item's plan is written in its own planning session after deep exploration, and approved there

## [2026-12-11] plan | roadmap | CC-073 (review the audio events for missing sounds, #176) added to Polish, after CC-055

## [2026-12-11] implement | CC-072.3 | Device check on 6.7: dev build installs over 6.6 keeping the save, tilt reads through the core Input System, TP-STD-04 passes on the phone, the release bundle has no probe. First-build URP settings committed. CC-079 (test build makes a bundle after a release build) logged; TP-TOOL-14 added

## [2026-12-11] approve | CC-072 | PR #183 merged (squash identical to the branch tip): Unity 6000.7.0f1 LTS, tool scripts read the editor path from ProjectVersion.txt; #172-#175 Done; removed from the roadmap. CC-071 can resume once Google's identity check clears

## [2026-12-11] implement | CC-072.3 | Editor-path helper takes the editors folder from UNITY_EDITORS_DIR when set (Hub default otherwise), after the quiz; set for Ronan's user on this machine. CLAUDE.md §4, build-android and TP-TOOL-14 updated (cherry-picked to develop after the PR #183 merge)

## [2026-12-11] approve | CC-072 | PR #185 merged (squash identical to the branch tip): UNITY_EDITORS_DIR override, the commit pushed after #183 merged

## [2026-12-11] plan | roadmap | CC-080 (port the tool scripts to a cross-platform language for macOS/iOS, #184) added to Platform and monetisation

## [2026-12-11] approve | CC-066 | Started on Ronan's request with the plan from the issue: Ronan adds `event:/SFX/InvalidMove` in FMOD Studio, the agent rebuilds the banks and checks the tests; unblocks CC-071's EditMode gate. Sub-issue CC-066.1 #186

## [2026-12-11] diverge | CC-066 | Ronan moved every FMOD event into the `SFX` folder and dropped the underscores (`event:/SFX/BlockMove`, `BlockMergeSmall/Medium/Large`, `GameOver`); `FMODEventPaths`, the PlayMode tests and the wiki follow. `InvalidMoveAudioTests` now uses a test-only missing path, plus a check that InvalidMove is loaded

## [2026-12-11] implement | CC-066.1 | `event:/SFX/InvalidMove` in the Master bank (Desktop and Mobile); EditMode FMOD event-path test green; audio-fmod, ecs-frame-order and TP-AUDIO-05/07 updated

## [2026-12-11] approve | CC-066 | PR #188 merged (squash identical to the branch tip): `event:/SFX/InvalidMove` added and every FMOD event moved into an SFX folder; the FMOD event-path test is green, so develop's EditMode suite passes again; #142 and #186 Done; removed from the roadmap

## [2026-12-11] plan | roadmap | Releases as GitHub milestones: v0.0.1 = everything merged to date (127 closed items); v0.0.2 = CC-071, then the phone build and test batch (CC-069, CC-079, CC-065, CC-081), then CC-075 → CC-076 → CC-078. Added CC-074 to CC-078 and CC-081 to the roadmap

## [2026-12-11] approve | CC-082 | Quick-fix batch 4 (CC-069, CC-079, CC-065, CC-081) started on Ronan's request: one session, no approval stops or manual steps, Ronan reviews the final PR; it takes the sandbox while CC-071 is paused

## [2026-12-11] plan | CC-082 | Plan written on the feature page: probe to internal storage via run-as (CC-069), test build forces an APK (CC-079), byte-for-byte settings snapshot (CC-065), FMOD master mute for unattended test runs (CC-081); all primary model, no sub-agents

## [2026-12-11] implement | CC-069 | The development state probe lives in the app's internal files folder on Android; `device.ps1` reaches it with `run-as` and copies answers out through `/data/local/tmp`. ADR-007 amended; test-automation updated

## [2026-12-11] implement | CC-079 | `TestPlayerBuildModifier` turns "Build App Bundle" off for the test build and restores it; `device-tests.ps1` refuses a bundle with a clear message

## [2026-12-11] implement | CC-065 | `device-tests.ps1` snapshots every ProjectSettings, build profile and URP asset and writes back changes byte for byte; the build-only exit waits for the managed code variant. ADR-007 and build-android updated

## [2026-12-11] implement | CC-081 | `AudioMute` mutes FMOD's master channel group in unattended test runs (editor batch mode, on-phone test app), from a hook in TestSupport; events still play. audio-fmod updated

## [2026-12-11] diverge | CC-082 | Implementation specifics only (feature page): no `#if` in the probe file, bundle setting only written when on (it lives in the active build profile), script snapshot checked on a copy instead of an EditMode test. Test-plan cases TP-TOOL-15 to 18 added

## [2026-12-11] diverge | CC-079 | Revised after Ronan's PR review: the test app is built with the Android Development build profile (named by `TestPlayerBuildModifier` through the Test Framework's profile overload) instead of swapping "Build App Bundle" off and back

## [2026-12-11] approve | CC-082 | PR #190 merged (squash identical to the branch tip): probe in internal storage via run-as (CC-069), test app built with the Development profile (CC-079), settings files restored byte-for-byte (CC-065), FMOD master muted in headless tests and the test app (CC-081); #189, #161, #182, #141, #187 Done; phone checks accepted unverified by Ronan. CC-071 takes the sandbox back

## [2026-12-11] approve | CC-075 | Plan approved by Ronan (planning session): five deliverables (rename to paint names, rainbow tile, paint palette from phone screenshots, on-screen names and test plan, wrap-up); ADR-012 proposed, ADR-008 to be amended for the rainbow tile; sub-issues #191-#195

## [2026-12-12] implement | CC-075.1 | Block colours renamed to paint names in code and tests, no visible change (ADR-012 accepted): enum Red 1, Yellow 2, Blue 4, Orange 3, Purple 5, Green 6, Rainbow 7; notation and probe letters R Y B O P G A; BoardStyle shape fields and asset keys by number; probe `spawnWeights.green` is now `yellow`; tests pin names, letters, shapes and an old save; recorded-game hashes unchanged. The planning session implements the feature itself (Ronan, 2026-12-11).

## [2026-12-12] implement | CC-075.2 | Rainbow tile: value 7 draws as drifting hue bands on its tile and halo (a `_Rainbow` mode in NeonTile/NeonHalo, settings in `BoardStyle`), rainbow bursts give each particle its own hue, and a Rainbow merge or clear sends a near-white ring; the wildcard indicator stays the neutral ping. ADR-008 amended.

## [2026-12-12] decision | CC-075 | Ronan picked palette C and asked for paint or light colours as a setting: ADR-013 (neutral colour names in code, a palette map per scheme, paint default; toggle UI in CC-055) supersedes ADR-012's naming. Deliverables CC-075.3 to .5 revised, CC-075.6 added (#197).

## [2026-12-12] implement | CC-083 | The on-phone test app is built with an in-memory copy of the Development profile that lists the game's scenes; the Test Framework had built it with the test scene only since CC-079. Fixed on the CC-075 branch (#196).

## [2026-12-12] implement | CC-075.3 | Block colours renamed to neutral names (PrimaryA 1, PrimaryB 2, PrimaryC 4, MixAB 3, MixAC 5, MixBC 6, All 7) by a value-keyed script, with BoardStyle shape fields and the probe's spawn weights; notation letters unchanged; no visible change, hashes unchanged (ADR-013).

## [2026-12-12] implement | CC-075.4 | Paint and light palette maps in the one colour profile (paint: candidate C; light: the pre-CC-075 colours), each with display names, and a colour scheme setting in GameManager (default Paint) that restyles the board at once; no menu control yet (CC-055).

## [2026-12-12] implement | CC-075.5 | Help text and menu descriptions name the active palette's colours (paint by default; light reads Red+Green=Yellow …) and refresh when the scheme changes mid-game; test plan moved to paint names and shapes, with TP-HUD-14, TP-HUD-15 and TP-SAVE-16 added.
