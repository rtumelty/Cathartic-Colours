# CC-071 — Publish the release build to a Google Play test track on every merge to develop

| Field | Value |
|---|---|
| Issue | [#165](https://github.com/rtumelty/Cathartic-Colours/issues/165) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)) |
| Branch | `feature/CC-071-play-test-track-publishing` (from `develop`, created by the planning session on approval) |
| PR | — |
| Sub-issues | CC-071.1 [#167](https://github.com/rtumelty/Cathartic-Colours/issues/167) · CC-071.2 [#168](https://github.com/rtumelty/Cathartic-Colours/issues/168) · CC-071.3 [#169](https://github.com/rtumelty/Cathartic-Colours/issues/169) · CC-071.4 [#170](https://github.com/rtumelty/Cathartic-Colours/issues/170) · CC-071.5 [#171](https://github.com/rtumelty/Cathartic-Colours/issues/171) |
| Starts after | [CC-070](https://github.com/rtumelty/Cathartic-Colours/issues/162), merged 2026-12-08 (PR #166): the package id is final before the first upload, which matters because Google Play never lets it change. |
| Also needs | [CC-066](https://github.com/rtumelty/Cathartic-Colours/issues/142) merged before the first *automatic* upload, because of the EditMode gate (D4). Work can start without it. |
| Machine setup | A third clone, `E:\Projects\Cathartic-Colours_ci`, used only by the runner. `CLAUDE.local.md`'s "Two working copies" section gains it on approval (agents never edit or build there by hand). |
| Related | [build-android](../systems/build-android.md), [CC-039 version codes](CC-039-version-codes.md), [CC-036](https://github.com/rtumelty/Cathartic-Colours/issues/57) (store release), [ADR-007](../decisions/ADR-007-device-test-automation.md) (the state probe must not ship) |

## Goal
Every merge into `develop` builds the signed release App Bundle and publishes it to a Google Play test track. Testers then get the latest `develop` from the Play Store, with no USB cable or sideloading (Ronan, 2026-12-07).

## Today (verified on `develop`, 2026-12-07)
- **No CI:** the repo has no `.github/` folder. All builds run by hand on Ronan's PC with `tools/build-android.ps1`.
- **Release profile:** the `Android™` build profile already makes an App Bundle (`-Profile Release`), but it's debug-signed, because no keystore exists. The wiki says it's "for timing comparisons only".
- **Version codes** ([CC-039](CC-039-version-codes.md)) are `base × 100 + ahead`, where `base` is the commit count on `develop`. On `develop`, `ahead` is 0, so each squash merge raises the code by 100. That suits Play, which refuses any upload whose code isn't higher than every earlier one.
- **Version name:** `0.0.1`, bumped by hand.
- **Build time:** a clean IL2CPP release build takes about 14 to 30 minutes on Ronan's PC. The Unity `Library/` folder is 15 GB.
- **Repo:** public on GitHub, so GitHub-hosted Actions minutes are free. Workflow logs are public, and secrets are masked.
- **CC-036 (#57):** covers release signing, the release App Bundle, Play Console setup (listing, Play App Signing, internal track, content rating, data safety, privacy policy) and confirming the version scheme. Most of this item depends on that work.
- **Package id:** becomes `com.eggspree.colors` in CC-070. Ronan has a new Google Play developer account, **Egg Spree Games**.

## Decisions (D1 to D4 answered by Ronan, 2026-12-07)
- **D1 — A self-hosted GitHub Actions runner on Ronan's PC** (Ronan, 2026-12-07).
  - **Its own clone:** the runner works in a third clone, `E:\Projects\Cathartic-Colours_ci`, never in the sandbox or the manual copy. That clone keeps its own `Library/`, so after the first import, builds are warm, at about the same 5 to 30 minutes as local builds.
  - **The existing tools:** the workflow calls the same `tools/build-android.ps1`, using the Unity editor, Android SDK and Unity licence already on the PC. GameCI isn't used, and no Unity licence goes into GitHub.
  - **Runs as Ronan's user:** the Unity licence is per user. The runner runs as a Windows service under Ronan's account, or from `run.cmd` at logon, which Ronan picks in CC-071.3.
  - **Keeping `Library/`:** checkout uses `clean: false`, because the default `git clean -ffdx` would delete the ignored `Library/` folder and force a full re-import on every run.
  - **When the PC is off:** the job waits in the queue and runs when the runner comes back. GitHub fails a job that waits more than 24 hours.
  - **Public repo safety:** GitHub warns that a self-hosted runner on a public repo can be made to run a fork's code. The guards:
    1. The workflow triggers only on `push` to `develop` and on `workflow_dispatch`. No workflow in the repo uses `pull_request` or `pull_request_target`.
    2. The runner has its own label (`cc-release`), and only this workflow asks for it.
    3. The repo setting **Require approval for all outside collaborators** is on for fork PR workflows.
    4. The runner's account has no admin rights it doesn't need.
- **D2 — Closed testing** (Ronan, 2026-12-07). **Changed to internal testing, 2026-12-11: see Divergences.** Each merge's bundle is sent to the closed testing track with `status: completed`, which submits it for Google review.
  - **Reviews:** they take hours to days, and are usually quicker after the first. A newer upload replaces one still in review, so a burst of merges only waits on the latest.
  - **Before the first closed release:** Google requires the store listing, content rating, target audience, data safety form, privacy policy URL and app access declarations. These move into CC-071.2 (D3).
  - **Testers:** an email list or a Google Group, set up by Ronan.
  - **Personal accounts:** if Egg Spree Games is a personal account, this closed test also counts towards Google's production rule of 12 opted-in testers for 14 days.
- **D3 — CC-071 absorbs CC-036's setup** (Ronan, 2026-12-07). CC-071 takes on:
  - signing;
  - the release build;
  - Play App Signing;
  - the closed track;
  - the app content declarations that closed testing needs.

  CC-036 shrinks to the production launch: applying for production access if the account needs it, store listing polish, and the production rollout. Its issue body is updated to match.
- **D4 — EditMode gate** (Ronan, 2026-12-07). The workflow runs the EditMode suite before building, and doesn't publish if it fails.
  - develop's EditMode suite is red on `event:/SFX/InvalidMove` until [CC-066](https://github.com/rtumelty/Cathartic-Colours/issues/142) lands. That's intended, so the gate blocks publishing until then. No test is skipped to get round it.
  - PlayMode tests stay out of CI. They're slower, and they're covered before each PR.
- **D5 — Signing secrets.** Ronan creates the upload keystore himself (`keytool`) and keeps it on the PC outside every clone, with an off-machine backup.
  - Its path, its passwords and the key alias go into GitHub Actions secrets. The workflow passes them to the build as environment variables, so nothing is written into a clone or printed to the public log.
  - Locally, the same environment variables let `build-android.ps1 -Profile Release` sign a build by hand.
  - Agents never see or type the passwords.
- **D6 — Play App Signing.** Google holds the app signing key, and our key is only the upload key. A lost upload key can then be reset through Play support. It's the default for new apps.
- **D7 — Upload.** Recommended: the `r0adkll/upload-google-play` action, pinned to a commit SHA, with a Google Cloud service account. The account's JSON key is a GitHub secret, and in Play Console the account has release rights for this app only.
  - Release notes come from the squash commit's subject, which already reads as plain English (`CC-nnn: …`).
- **D8 — Version codes are unchanged.** The workflow builds at the merge commit, with `ahead` = 0, so the code is `base × 100` and rises on every merge.
  - A full fetch (`fetch-depth: 0`) is needed, because the count needs the whole history.
  - A re-run of the same commit uploads the same code, which Play refuses. The workflow treats that as "already published", not as a failure.
- **D9 — Probe check.** Before uploading, the workflow runs `tools/check-probe.ps1 -Expect Absent` against the `.aab`, and stops if the state probe is present (ADR-007).
- **D10 — One run at a time.** A `concurrency` group on `develop`: a newer merge cancels a queued run, but a run that's already uploading finishes. Every job has `timeout-minutes` (about the expected time plus 50%).
- **D10a — Sharing the PC.** The CI clone and the sandbox are separate Unity projects, so a CI build and a feature session's batchmode run can run together. Both slow down, so time limits on local runs allow for that.
- **D11 — Failure reporting.** A failed run emails Ronan (GitHub's default for the person who pushed), and its log names the failing step.
  - The planning session's merge watcher also reports the run's result in its post-merge review.
- **D12 — First upload is manual.** Google Play's API can't publish the first build of a new app. Ronan uploads one signed `.aab` by hand in Play Console, and every upload after that is automatic.
  - A new app may also accept only draft releases until its setup tasks are done. The workflow handles a "draft only" reply by uploading as draft and saying so in the log, until Ronan completes those tasks.

## Deliverables (in order)

### CC-071.1 ([#167](https://github.com/rtumelty/Cathartic-Colours/issues/167)) — Release signing from environment variables
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- `AndroidBuild` reads the keystore path, the passwords and the alias from environment variables for the release profile, and fails clearly if any is missing (exit 2). Development builds are unchanged.
- `build-android.ps1 -Profile Release` passes them through, and the signing values never reach the log.
- A release entry point that refuses to build with the probe present.
- **Tests:** EditMode tests for the argument and environment parsing (present, missing, empty), and that a development build ignores them.
- **MANUAL (Ronan):** create the upload keystore and store it and its passwords outside the repo (exact `keytool` command in the wiki). Only you can hold the key that proves future uploads are yours.

### CC-071.2 ([#168](https://github.com/rtumelty/Cathartic-Colours/issues/168)) — Play Console setup, app content and the first closed release
**Risk:** Low · **Worker:** Haiku (instructions and draft texts), primary checks · **Review:** primary
- **The agent writes:**
  - exact click-path instructions;
  - draft answers for the content rating questionnaire, data safety form and app access declaration, from what the game actually collects (saves are local, and there are no ads or accounts yet);
  - a draft privacy policy page, to be hosted on GitHub Pages from this repo, or wherever Ronan prefers;
  - a first signed `.aab`, built locally and checked: package `com.eggspree.colors`, signed with the upload key, no probe.
- **MANUAL (Ronan), all needing your Google account or your judgement:**
  1. Create the app in Play Console and accept Play App Signing.
  2. Fill in the store listing, content rating, target audience, data safety and privacy policy, using the drafts. You answer for the game legally, so you check every answer.
  3. Create the closed testing track and its tester list (an email list or a Google Group).
  4. Upload the first `.aab` by hand to the closed track and send it for review.
  5. Create the Google Cloud service account and its JSON key, and invite it in Play Console with release rights for this app only.

### CC-071.3 ([#169](https://github.com/rtumelty/Cathartic-Colours/issues/169)) — The self-hosted runner and the release build in GitHub Actions
**Risk:** High (a runner on a public repo, security settings, a long first import) · **Worker:** primary
- **The CI clone:** the agent creates `E:\Projects\Cathartic-Colours_ci` and does its first Unity import in batchmode, with a time limit.
- **A workflow** (`.github/workflows/release-closed-track.yml`) on push to `develop` and on `workflow_dispatch`, on `runs-on: [self-hosted, cc-release]`:
  1. check out with full history (`fetch-depth: 0`) and `clean: false`;
  2. run the EditMode gate (D4);
  3. run `tools/build-android.ps1 -Profile Release`, signed (D5);
  4. check the probe (D9);
  5. keep the `.aab` and the IL2CPP symbols as run artifacts (symbols kept for crash reports, never shipped).
- No upload yet.
- **MANUAL (Ronan):**
  1. Register the runner. Download it from the repo's Settings → Actions → Runners → New self-hosted runner, and run `config.cmd` with the label `cc-release` in a folder outside every clone. Only you hold the repo's admin rights to mint the registration token.
  2. Choose a service under your account, or `run.cmd` at logon. A service needs your Windows password, which only you may type.
  3. Turn on **Require approval for all outside collaborators** under Settings → Actions → General.
  4. Add the signing secrets: the keystore path, both passwords and the alias.
- **Stop and ask Ronan if:**
  - the build fails under the runner's account but passes for Ronan by hand (licence or path differences);
  - a warm build takes more than 45 minutes.
- **Check:** a `workflow_dispatch` on this branch builds a signed `.aab` with no probe. A dry run shows nothing secret in the public log.

### CC-071.4 ([#170](https://github.com/rtumelty/Cathartic-Colours/issues/170)) — Upload and submit to the closed track
**Risk:** Medium · **Worker:** Sonnet · **Review:** primary
- The upload step (D7, D8, D12), concurrency (D10) and release notes.
- **Check:**
  1. A `workflow_dispatch` on this branch uploads to the closed track and sends it for review. The Play Console shows the new version code in review.
  2. After approval, it installs from the Play Store on the phone.
- **MANUAL (Ronan):**
  1. Add the service account JSON key as a GitHub secret.
  2. On the phone, join the closed test with the opt-in link, and install from the Play Store once Google approves the build. Whether the store install works on your account is something only you can see.

### CC-071.5 ([#171](https://github.com/rtumelty/Cathartic-Colours/issues/171)) — Wiki and wrap-up
**Risk:** Low · **Worker:** Haiku · **Review:** primary
- build-android: a new section, "Release builds and Play publishing". A new systems page, `ci-publishing.md`, covering the workflow, secrets (names, not values), how to re-run, and what to do when an upload is refused.
- Test plan: a new area, **Play publishing** (TP-PLAY cases).
- CC-036's issue body is narrowed (D3).
- **Wrap-up:** PR, quiz. The device check is the Play Store install from CC-071.4, so no extra development build is needed.

## Definition of Done (template plus)
- [ ] A merge to `develop` sends a new version to the closed test track for review without any manual step (while the PC is on)
- [ ] The uploaded bundle is `com.eggspree.colors`, signed with the upload key, with no state probe
- [ ] No secret is committed or printed in a public workflow log (checked by searching a run's log for the alias and the key file name)
- [ ] A failed build or upload is visible in GitHub and reported by the planning session
- [ ] Local development builds work as before

## Risks
- **A self-hosted runner on a public repo.** This is the main security risk, and it's guarded by D1's trigger rules and the approval setting. Any future workflow that adds a `pull_request` trigger must not use the `cc-release` runner.
- **The PC must be on.** Merges made while it's off publish when it's back, within 24 hours. After that the job fails and needs a manual re-run (documented).
- **Google review time.** Closed testing reviews add hours to days between a merge and testers getting it. That's accepted as part of choosing closed testing (D2).
- **Disk:** a third clone with its own `Library/` (about 15 GB) and build outputs.
- **Public logs.** Every step that touches secrets must not echo them.

## Workflow
- One approval stop after each deliverable. CC-071.2 and CC-071.4 wait on Ronan's manual steps.
- Runs in the sandbox (`E:\Projects\Cathartic-Colours`), as the only feature session.
- Every local build and test run gets a hard time limit. Every CI job gets `timeout-minutes`.

## Risk and model routing
| Deliverable | Risk | Worker | Notes |
|---|---|---|---|
| CC-071.1 | Medium | Sonnet | Signing inputs; the primary reviews for leaks |
| CC-071.2 | Low | Haiku + primary | Instructions; the primary checks the bundle |
| CC-071.3 | High | Primary | Self-hosted runner security and the workflow |
| CC-071.4 | Medium | Sonnet | Upload step against a clear spec |
| CC-071.5 | Low | Haiku | Wiki and test plan |

## Divergences
- **CC-071.1 specifics (minor, recorded here):**
  - The variable names are `CC_ANDROID_KEYSTORE_PATH`, `CC_ANDROID_KEYSTORE_PASS`, `CC_ANDROID_KEY_ALIAS` and `CC_ANDROID_KEY_ALIAS_PASS`. CC-071.3 uses the same names for the GitHub secrets.
  - The probe and signing checks apply to every non-development build, through `AndroidBuild.CommandLine` as well as the new `AndroidBuild.Release`, so no route builds an unsigned or probe-carrying release bundle.
  - `build-android.ps1 -Profile Release` also runs `check-probe.ps1 -Expect Absent` on the bundle itself, so a hand-built release is checked the same way as CI's (D9).
  - Unity writes the signing values into its generated Gradle project under `Library/Bee/` for the build. That folder is git-ignored and stays on the PC, and on the runner it's in the CI clone.
  - **CC-071.2, who builds the first signed bundle (minor):** the plan had the agent build it, but agents never handle the real upload key (D5). Ronan builds it with the hand-signing steps in [build-android](../systems/build-android.md#signing-a-build-by-hand), and the agent checks it: package id, not debug-signed, no state probe, version code.
  - **CC-071.2 findings for the declarations:** Unity Engine Diagnostics is on and the project is linked to Unity Cloud, so release builds send crash and diagnostic data to Unity. The data safety draft declares it, with an "off" variant if Ronan turns it off. The release manifest also has `com.android.vending.BILLING`, from the installed Unity IAP package, though no purchases are offered. Details in [play-console](../systems/play-console.md). **Ronan, 2026-12-08:** keep Engine Diagnostics on (data safety declares crash logs and diagnostics), and keep billing, because the game will include in-app purchases.
  - Restoring an empty keystore name after a release build makes Unity save `AndroidKeystoreName: '{inproject}: '` (its own form of "none"), which left `ProjectSettings.asset` changed after every release build. That normalised value is committed, so the restore writes back what's in git. Confirmed 2026-12-09 by a throwaway-key release build from a clean tree: only line-ending changes remained.
- **D2 changed: internal testing, not closed testing (Ronan, 2026-12-11; scope, approved by Ronan).** Ronan put the first bundle (11205) on the **internal testing** track in full rollout, and chose internal testing for now. Internal releases reach testers within minutes without a Google review, for up to 100 testers. Effects:
  - CC-071.3 names the workflow `.github/workflows/release-test-track.yml` (track-neutral), and CC-071.4 uploads to the `internal` track with the track name in one place, so moving to closed testing later is a one-line change.
  - CC-071.4's check becomes "the new version code appears on the internal track", and the phone check installs through the internal test's opt-in link. No Google review step.
  - The account is an **organisation** account, so Google's 12-testers-for-14-days rule for personal accounts doesn't apply, and choosing internal testing costs nothing towards production access.
  - The closed track, its tester list and its content requirements are not needed now; the app content declarations were done anyway.
- **CC-071.3 specifics (2026-12-11):**
  - **Build output stays on the PC (Ronan, scope).** The repo is public, so run artifacts could be downloaded by any signed-in GitHub user. The workflow therefore copies each `.aab`, its IL2CPP debug folder (`*_BackUpThisFolder_ButDontShipItWithYourGame`), the Unity build log and a `build-info.txt` (commit, run link, bundle SHA-256) to `E:\Projects\Cathartic-Colours_ci-builds\<bundle name>\`, outside every clone. Nothing is uploaded as a run artifact.
  - **Temporary push trigger (Ronan).** GitHub only offers `workflow_dispatch` for a workflow that is on the default branch (`develop`), so the planned dispatch test on this branch isn't possible. The workflow also runs on pushes to `feature/CC-071-play-test-track-publishing` while CC-071.3 and CC-071.4 are tested. That trigger is removed, and its removal checked, in the last commit before the PR. A push needs write access, so forks still can't reach the runner.
  - **Checkout in the CI clone (minor).** `actions/checkout` always works inside the runner's own `_work` folder, so it can't use `E:\Projects\Cathartic-Colours_ci` (D1). The first step runs `git fetch`, `git checkout --force --detach <sha>` and `git reset --hard <sha>` in the clone instead. That keeps the ignored `Library/` (the same effect as `clean: false`) and has the full history the version code needs (the same effect as `fetch-depth: 0`). The workflow uses no third-party actions. The clone's remote is the HTTPS URL, so the runner needs no SSH key.
  - **Stale lock file (minor).** A stopped run can leave `Temp/UnityLockfile`, which makes `build-android.ps1` refuse to build. The checkout step removes it, but only when no Unity process has the CI clone open.
  - **New script `tools/run-editmode-tests.ps1` (minor).** It runs the EditMode gate (D4) with a hard time limit, prints the failed tests, and exits 0 (all passed), 1 (tests failed) or 2 (the suite couldn't run). It can also be run by hand.
  - **Workflow name.** `.github/workflows/release-test-track.yml`, so the name doesn't depend on the track (see the D2 change above).
  - The CI clone's first import took about 4 minutes on Unity 6000.7.0f1. `develop`, with the Unity 6.7 upgrade (CC-072), was merged into this branch first.
- **Service account moved to CC-071.4 (minor, 2026-12-11).** It wasn't created in CC-071.2. Only the upload needs it, so creating it becomes CC-071.4's first MANUAL step, before the JSON secret is added.
- **Privacy policy hosting (minor, 2026-12-11).** Ronan wanted the studio's domain rather than a github.io address. The policy is served by GitHub Pages from a `gh-pages` branch at <https://catharticcolours.eggspree.com/privacy-policy/>; see [play-console](../systems/play-console.md#privacy-policy-hosting). A project rule now requires disclosure updates for features that need them (CLAUDE.md §3).

## Status log
- 2026-12-07: Requested by Ronan; issue #165 created; plan drafted
- 2026-12-07: Ronan's answers: a self-hosted runner on his PC, the closed testing track, CC-071 absorbs CC-036's setup, and an EditMode gate
- 2026-12-08: Approved by Ronan; sub-issues #167 to #171
- 2026-12-08: CC-071.1 implemented (Sonnet worker, reviewed by the primary). EditMode 966 passed, 2 skipped, 1 failed (the known `event:/SFX/InvalidMove` bank test, red until CC-066); PlayMode 151 of 151 passed
- 2026-12-08: CC-071.1 follow-up: signed release build with a throwaway keystore (11:48, code 11202). Signed with the test certificate, no state probe, the test password, alias and keystore name absent from the Unity log and script output. The password is in `Library/Bee/` Gradle files only (git-ignored), as expected
- 2026-12-09: First signed bundle (built by Ronan from the Unity editor) checked by the agent: package `com.eggspree.colors`, signed with the Egg Spree Games upload key (certificate SHA-256 `FE:87:89:F8:…:9E:F6:E4`, valid to 2054), not debuggable, no state probe. Ready for the manual first upload. The editor build saved the keystore location, alias and custom-keystore flag into `ProjectSettings.asset` (no passwords); not committed
- 2026-12-09: Ronan rebuilt the first bundle with `build-android.ps1 -Profile Release` (version code 11205): same upload-key certificate, `com.eggspree.colors`, not debuggable, no state probe. This is the bundle for the manual first upload; the editor-built one is not used. The editor's leftover keystore settings were reverted
- 2026-12-11: Privacy policy filled in and published at catharticcolours.eggspree.com. Ronan uploaded bundle 11205 by hand to the internal testing track (full rollout), and chose internal testing over closed testing for now. Organisation account. Service account moved to CC-071.4
