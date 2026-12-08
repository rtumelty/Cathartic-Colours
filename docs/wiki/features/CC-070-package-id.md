# CC-070 — Change the app's package id to com.eggspree.colors

| Field | Value |
|---|---|
| Issue | [#162](https://github.com/rtumelty/Cathartic-Colours/issues/162) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-070-package-id` (from `develop`, created by the planning session on approval) |
| PR | — |
| Sub-issue | CC-070.1 [#163](https://github.com/rtumelty/Cathartic-Colours/issues/163) |
| Starts after | [CC-059](https://github.com/rtumelty/Cathartic-Colours/issues/122) merges (one feature session in the sandbox at a time; Ronan, 2026-12-07) |
| Related | [build-android](../systems/build-android.md), [test-automation](../systems/test-automation.md), [ADR-007](../decisions/ADR-007-device-test-automation.md), [CC-004 D1](CC-004-android-dev-builds.md#decisions) (the id this replaces), [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (store release) |

## Goal
Ronan has a Google Play developer account under the name **Egg Spree Games** (2026-12-07). Every build from now on uses the package id **`com.eggspree.colors`** (confirmed, US spelling). This replaces `com.catharticcolours.game` (CC-004 D1). The game is not on Google Play yet, so the id can still change. Once it is uploaded, the id is permanent.

## Today (verified on `develop`, 2026-12-07)
- `ProjectSettings.asset`:
  - `applicationIdentifier.Android: com.catharticcolours.game`;
  - `companyName: Ronan Tumelty`;
  - `productName: Cathartic Colours`;
  - `Standalone` still has Unity's default `com.DefaultCompany.2D-URP`.
- **Test app:** `TestPlayerBuildModifier.TestAppId` = `com.catharticcolours.game.tests`.
- **Look-dev app:** `LookDevBuild.AppId` = `com.catharticcolours.game.lookdev`.
- **Device tools:** `tools/device.ps1` (`$GameId`, `$TestAppId` and the `-Package` default) and `tools/device-tests.ps1` (`$TestAppId`, plus its package check).
- **Wiki:** build-android, test-automation, ADR-007 and the test plan (TP-DROID cases that check the package) name the old id. Feature pages and the log keep it as history.

## Decisions
- **D1 — Ids** (Ronan, 2026-12-07):

  | App | New id |
  |---|---|
  | Game | `com.eggspree.colors` |
  | Test app | `com.eggspree.colors.tests` |
  | Look-dev app | `com.eggspree.colors.lookdev` |

  The `Standalone` id is set to `com.eggspree.colors` too, so no Unity default is left.
- **D2 — Company name** `Egg Spree Games`. The product name stays `Cathartic Colours`.
  - The company name is part of the save folder on Windows and in the editor (`%USERPROFILE%\AppData\LocalLow\<company>\<product>`). Editor saves therefore start fresh. Tests never use that folder, because they override the save path.
  - On Android the save folder follows the package id, so it's covered by D3.
- **D3 — Copy Ronan's phone save into the new app** (Ronan, 2026-12-07). The new id installs as a separate app, and the old app and its save stay as they are.
  1. When the first new development build is installed, the session backs up the old app's save with `device.ps1 save-backup` for the old package.
  2. It restores that save into the new app with `save-restore` for the new package, then launches the game to check the resume works.
  3. The old app is **never uninstalled** (project rule). Ronan removes it himself when he's happy.
- **D4 — One constant per script.** `device.ps1` and `device-tests.ps1` keep one id variable each, with the new value. `device.ps1 -Package` still accepts any id, so the old app can be reached for D3.
- **D5 — Wiki.** The current pages (build-android, test-automation, ADR-007, test plan) say the new id. ADR-007 gets a dated note rather than a rewrite. CC-004's D1 gets a "superseded by CC-070" note. Other feature pages and the log stay as history.

## Deliverable

### CC-070.1 ([#163](https://github.com/rtumelty/Cathartic-Colours/issues/163)) — New package id, company name and save copy
**Risk:** Medium (a permanent store identity; touches the device tools) · **Worker:** Sonnet · **Review:** primary
- D1, D2, D4 and D5.
- **Player settings:** changed through a batchmode editor call (`PlayerSettings.SetApplicationIdentifier`, `PlayerSettings.companyName`), not a hand edit, so Unity serialises the file itself. The diff must show only those fields.
- **Build:** `tools/build-android.ps1`. `aapt` shows `package: name='com.eggspree.colors'`. `tools/check-probe.ps1` runs against the new package.
- **Device:**
  - D3, the save copy;
  - `run-playthrough.ps1 -Device -Case TP-STD-04` installs and runs `com.eggspree.colors.tests`;
  - `device.ps1 state` reads the new app.
- **Tests:** an EditMode check in `CatharticColours.Build.Editor.Tests` that the Android id is `com.eggspree.colors` and that the test and look-dev ids start with it, so it can't drift back. Full EditMode and PlayMode suites.
- **Wrap-up:**
  - PR into `develop` (`Closes` the issue);
  - the development build is installed on the phone with the save copied;
  - quiz.

## Definition of Done (template plus)
- [x] The APK package is `com.eggspree.colors`, and the test app is `com.eggspree.colors.tests`
- [x] Ronan's save resumes in the new app; the old app is untouched
- [x] No other Player setting changes in the diff
- [x] No mention of the old id is left in tools or code (`grep catharticcolours`), only in history pages

## Workflow
- One deliverable, so there's one approval: Ronan's review of the PR.
- **Stop and ask Ronan if:**
  - the save can't be read from, or written to, either app;
  - Unity changes other Player settings when the id is set;
  - anything suggests the id is already registered on Google Play.
- Every batchmode, build and device run gets a hard time limit.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), as the only feature session.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-070.1 | Medium | Sonnet | Settings and script constants; the primary reviews, and checks the id and the save copy itself |

## MANUAL (Ronan)
1. **At PR review, open the new app on the phone.** Check that your game resumed where you left it before you remove the old app. Whether it's your game is something only you can tell.

## Divergences
- **D4, reaching the old app (implementation detail, 2026-12-08).** `device.ps1` refuses any `-Package` other than the game and test ids (a safety guard from CC-047), so it can't name the old app. Rather than add the old id back to the allow list, the D3 backup runs `develop`'s copy of `device.ps1` (`git show <pre-CC-070 commit>:tools/device.ps1`, saved outside the repo), which still targets `com.catharticcolours.game`; the restore uses the new script. The tools keep their guard and no longer name the old id.
- **D5, ADR-008 (implementation detail).** ADR-008 also named the look-dev id, so it gets the same dated note as ADR-007.
- **Leftover sandbox settings (2026-12-08).** The sandbox had uncommitted `ProjectSettings.asset` changes left by an earlier build (`stripEngineCode: 0`, `managedCodeVariant: Android: 3`) and line-ending-only changes in three other assets. They were not committed, and Ronan chose to drop them before the APK build. Builds still rewrite some assets with line-ending-only changes; these are reverted after each build.

## Feature test plan
1. `tools/build-android.ps1`: `aapt` shows `com.eggspree.colors`.
2. Install on the phone: "Cathartic Colours" appears as a second app. It resumes your game, and the old app still opens.
3. `run-playthrough.ps1 -Device -Case TP-STD-04` passes, using `com.eggspree.colors.tests`.

## Status log
- 2026-12-07: Planned. Ronan confirmed the id (US spelling), the save copy, and the start after CC-059
- 2026-12-07: Approved by Ronan; issue #162, sub-issue #163
- 2026-12-08: CC-070.1 implemented: Player settings set through a batchmode `PlayerSettings` call (only `companyName` and the Android and Standalone ids changed), test and look-dev ids, device tools, `PackageIdTests` (5 EditMode tests), wiki pages
- 2026-12-08: Device checks: development APK `0.0.1-11003` is `com.eggspree.colors` and has the state probe; save backed up from `com.catharticcolours.game` (3 files, MD5-checked), restored into the new app, and the game resumed at 48 moves and score 1290 as saved. `TP-STD-04` passed on the phone through `com.eggspree.colors.tests`. Old app and its test app still installed
