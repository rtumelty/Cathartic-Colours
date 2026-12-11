# Google Play Console setup

> **Draft (CC-071.2).** Every answer on this page is a draft for Ronan to check. He answers for the game legally, so nothing here is final until he has checked it against the game and filled it in himself.

## Overview
This page is the manual setup for Cathartic Colours in Google Play Console: creating the app, the store listing, the app content declarations, the closed testing track, the first upload and the service account that CC-071.4 uses for automatic uploads.

- Issue: [CC-071 (#165)](https://github.com/rtumelty/Cathartic-Colours/issues/165). The setup step is [CC-071.2 (#168)](https://github.com/rtumelty/Cathartic-Colours/issues/168).
- Feature page: [CC-071 Publish to a Google Play test track](../features/CC-071-play-test-track-publishing.md), decisions D2, D3, D6 and D12.
- Developer account: **Egg Spree Games**. Package id `com.eggspree.colors`, which Google Play never lets change once the app exists. Version name `0.0.1`.
- Draft privacy policy: [docs/store/privacy-policy.md](../../store/privacy-policy.md).

Menu names below follow the Play Console as of this draft. Google renames them from time to time, so if a name differs, look for the same section.

## MANUAL (Ronan) steps, in order

### 1. Create the app
Play Console → **All apps** → **Create app**.

| Field | Value | Notes |
|---|---|---|
| App name | Cathartic Colours | |
| Default language | English (United Kingdom) | Confirmed by Ronan, 2026-12-11 |
| App or game | Game | |
| Free or paid | Free | A free app can't later become paid. |
| Declarations | Tick the developer policy and US export law declarations after reading them | |

Play App Signing is the default for new apps. Accept it when the first bundle is uploaded (step 5). See [decision D6](../features/CC-071-play-test-track-publishing.md).

### 2. Store listing
Play Console → **Grow users** → **Store presence** → **Main store listing**.

| Field | Rule | Draft |
|---|---|---|
| Short description | 80 characters or fewer | "Slide coloured blocks and merge matching colours in this puzzle game." |
| Full description | 4000 characters or fewer | See the draft below |
| App icon | 512 × 512 PNG | TODO (Ronan): asset |
| Feature graphic | 1024 × 500 | TODO (Ronan): asset |
| Phone screenshots | At least 2 | TODO (Ronan): screenshots |
| App category | Games → Puzzle | |
| Contact email | privacy@eggspree.com | Ronan, 2026-12-11. Same address as the privacy policy. |
| Privacy policy URL | See section 3 below | |

**Draft full description** (check every claim against the game):

> Cathartic Colours is a casual puzzle game about colour and merging. Slide coloured blocks across the grid. When the right blocks meet, they merge, and your score goes up.
>
> Three modes to try: Standard, Color Merge and Advanced Color Merge. Each mode has its own rules, so you can pick the one that suits you.
>
> Your progress is saved on your device, so you can close the game and carry on later. There are no ads, no accounts and no sign-in.

### 3. App content declarations
Play Console → **Policy and programs** → **App content**. Each item below is a separate declaration. Work through them in this order; Play shows a task list on the Dashboard until each one is complete.

#### 3a. Privacy policy
Use <https://catharticcolours.eggspree.com/privacy-policy/> (see [Privacy policy hosting](#privacy-policy-hosting)). The policy text is in [docs/store/privacy-policy.md](../../store/privacy-policy.md). The URL is needed before the first release.

#### 3b. App access
| Question | Draft answer | Why |
|---|---|---|
| Is any functionality restricted (login, subscription, region)? | No. All functionality is available without special access. | The game has no accounts or sign-in. |

#### 3c. Ads
| Question | Draft answer | Why |
|---|---|---|
| Does the app contain ads? | No | No ad SDK is in the build. |

#### 3d. Content rating (IARC questionnaire)
Play Console → **Policy and programs** → **App content** → **Content rating** → **Start questionnaire**. Category: **Game**, then **Puzzle**.

| Question | Draft answer | Why |
|---|---|---|
| Violence (any kind, including cartoon or fantasy) | No | Abstract coloured blocks only. |
| Blood, gore, or fear | No | |
| Sexual content or nudity | No | |
| Profanity or crude humour | No | No text chat, no user content. |
| Drugs, alcohol or tobacco | No | |
| Gambling or simulated gambling | No | No purchases or wagers. |
| User interaction, or sharing user content | No | No chat, no social features, no user-generated content. |
| Sharing of the user's location | No | |
| Purchase of digital goods | No | No in-app purchases are offered yet. Revisit if IAP is added. |
| Unrestricted internet access | No | Internet is used only for crash diagnostics, not for browsing. |

Expected result: roughly **PEGI 3 / Everyone**. The questionnaire decides, not this draft. Read the result before accepting it.

#### 3e. Target audience and content
| Question | Draft answer | Why |
|---|---|---|
| Target age groups | **13 and over** (or 18+, Ronan's choice) | **Decision for Ronan.** Choosing any age group under 13 brings in Google's Families policy. That policy allows only SDKs on Google's self-certified Families list and adds stricter data rules. TODO (Ronan): if you want under-13s, check whether Unity (and its Engine Diagnostics) is on that list before choosing. |
| Appeals to children? | No, if the age is 13 and over | Must match the age group chosen. |

#### 3f. Data safety
Play Console → **Policy and programs** → **App content** → **Data safety**. **Ronan chose Variant A (2026-12-08): Engine Diagnostics stays on.** Variant B is kept only for reference, in case that changes; the answers must always match the uploaded build.

**Variant A (chosen): Engine Diagnostics ON**

| Question | Draft answer | Why |
|---|---|---|
| Does the app collect or share user data? | Yes, collects | Crash and diagnostic data is sent to Unity. |
| Data types | **App info and performance** → **Crash logs**, and **App info and performance** → **Diagnostics** | Stack traces, device model, OS version, Unity version and app version. |
| Is the data shared with third parties? | No | Unity Technologies acts as our service provider, so the data is not "shared" in Play's sense. |
| Is the data processed ephemerally? | No | |
| Is collection required, or can the user opt out? | Required | The diagnostics are on and the user can't turn them off in the game. |
| Purpose | **Analytics** (crash diagnosis). **App functionality** is an acceptable alternative. | Ronan picks one. Both describe the same use. |
| Is data encrypted in transit? | Yes | Sent over HTTPS. |
| Can users request deletion? | Yes, through Unity's privacy request process (Ronan, 2026-12-11) | The privacy policy points players to Unity's privacy policy at <https://unity.com/legal/privacy-policy>, with privacy@eggspree.com for help. |

Check also whether Play's form asks about device identifiers or device model under **Device or other IDs**. That category is for identifiers (for example an install ID), not the device model. The draft does not select it. TODO (Ronan): check Unity's Engine Diagnostics documentation for whether a report carries an identifier, and select the category if it does.

Local saves are not "collected" in Play's sense. They stay on the device and are deleted on uninstall, and nothing about them is sent to us.

**Variant B: Engine Diagnostics OFF** (only if Ronan turns Engine Diagnostics off before release; see the decision box below)

| Question | Draft answer | Why |
|---|---|---|
| Does the app collect or share user data? | No | With diagnostics off, the game sends nothing to anyone. |
| Is data encrypted in transit? | Not applicable | Nothing is sent. |

> **Decided by Ronan, 2026-12-08: on.** The options were:
>
> - **On (Variant A, the draft as the build stands).** Crashes and ANR reports reach us, so we can find and fix them. Play needs the data safety entries above, and the privacy policy keeps its crash section.
> - **Off (Variant B).** Nothing leaves the device. Play's data safety form is simpler and the privacy policy's crash section is removed. The cost is that we have no crash reports from testers and players. Turning it off is a project-wide change that also affects release builds and forces a full C++ rebuild (see [build-android](build-android.md#running-a-build)). It is the `m_EngineDiagnosticsEnabled` setting in `ProjectSettings/UnityConnectSettings.asset` (in the editor, under Project Settings → Services), and the build profiles also carry `m_BuildProfileEngineDiagnosticsState`. The agent can make and test the change on your word; it should be committed before the first upload.
>
> Either way, the data safety answers must match the build that is uploaded.

#### 3g. Other declarations
| Declaration | Draft answer |
|---|---|
| Government app | No |
| Financial features | None |
| Health | No |
| News app | No |
| In-app purchases | None offered yet, but the game will include them (Ronan, 2026-12-08), so the Unity IAP package and the `com.android.vending.BILLING` permission stay in the build. If Play asks, answer that no purchases are offered yet. When purchases ship, update the content rating (purchase of digital goods), the store listing ("Contains in-app purchases"), data safety (purchase history, if collected) and the privacy policy. |

### 4. Testers and the closed track
Play Console → **Test and release** → **Testing** → **Closed testing**.

1. Create a track, or use the default track (named "Closed testing - Alpha" in the current console).
2. Under the track's **Testers** tab, create a tester list: an email list, or a Google Group that Ronan manages.
3. Add the testers' Google accounts (or the group).
4. Under **Countries / regions**, pick the countries where testers are.
5. Copy the **opt-in link** from the track's Testers tab. Testers open it on their phone and join the test. This is the link CC-071.4 step 2 uses.

Egg Spree Games is an **organisation** account (Ronan, 2026-12-11), so Google's rule of 12 opted-in testers for 14 days before production access doesn't apply.

**Track in use (Ronan, 2026-12-11): internal testing.** The first bundle (11205) went to Test and release → Testing → **Internal testing**, in full rollout, with no Google review. The closed track steps above are kept for when testing widens.

### 5. First upload (D12)
Google's API can't publish the first build of a new app, so this one is by hand. Later uploads are automatic (CC-071.4).

1. Ronan builds the signed bundle by hand: [Signing a build by hand](build-android.md#signing-a-build-by-hand), running `tools\build-android.ps1 -Profile Release`.
2. The agent checks the `.aab`: package id `com.eggspree.colors`, signed with the upload key (not the debug key), no state probe, and the version code. The probe check is `tools\check-probe.ps1 -Expect Absent`.
3. Play Console → **Test and release** → **Testing** → **Closed testing** → the track → **Create new release**.
4. If Play asks, accept **Play App Signing**.
5. Upload the `.aab`.
6. Release notes: `First test build.`
7. Click **Review release**, then **Start rollout to closed testing**. The release goes to Google for review.

A new app may only allow **draft releases** until the setup tasks on the Dashboard are done. If the release can only be saved as a draft, finish the tasks on the Dashboard and try again. CC-071.4 handles a "draft only" reply by uploading as a draft and saying so in the log.

### 6. Service account for CC-071.4
This account lets the GitHub workflow upload to the closed track. Its JSON key is a GitHub secret. It is never committed and never stored in a clone.

1. **Google Cloud console**: create a project, or use the one that Play Console links to (Play Console → **Setup** → **API access**).
2. **APIs & Services** → **Library**: enable **Google Play Android Developer API**.
3. **IAM & Admin** → **Service accounts** → **Create service account**. Give it a name such as `cc-play-upload`. Skip the optional role grants; the Play permissions are set in step 4 below.
4. In Play Console → **Users and permissions** → **Invite new users**: enter the service account email (`…@….iam.gserviceaccount.com`).
5. Under **App permissions**, add **Cathartic Colours** only. Tick only the permissions that manage testing track releases for this app (for example **Release apps to testing tracks**). Do not grant production, store listing or financial rights.
6. Back in Google Cloud console: **IAM & Admin** → **Service accounts** → the account → **Keys** → **Add key** → **Create new key** → **JSON**. Save the file outside every clone, for example `%USERPROFILE%\AndroidKeys\play-service-account.json`.
7. Keep the JSON out of git. Its path and contents go into a GitHub secret in CC-071.4 step 1. Do not paste the key into chat.

Google can take **up to 24 hours** after the invitation before a new service account works. If the workflow reports a permission error before then, wait and try again.

## Privacy policy hosting
Source of truth: [docs/store/privacy-policy.md](../../store/privacy-policy.md). Keep that file as the only copy. Publish it in one of these ways.

**(a) GitHub Pages, recommended.** The repo is public already, and a separate `gh-pages` branch holding only the policy page keeps the wiki out of the published site.
- The policy was filled in on 2026-12-11 (effective date, contact email, deletion through Unity). Its Children section assumes a target age of 13 and over: change it if Play Console's target audience differs. The agent creates and pushes a `gh-pages` branch holding just the policy page. Ronan enables Pages, because that's a repo setting.
- Enable Pages: repo **Settings** → **Pages** → **Source**: deploy from the `gh-pages` branch, root folder.
- **Live URL: <https://catharticcolours.eggspree.com/privacy-policy/>** (2026-12-11). Ronan wanted the eggspree.com domain rather than a github.io address. Squarespace DNS for eggspree.com has a CNAME `catharticcolours` → `rtumelty.github.io`, and a TXT record `_github-pages-challenge-rtumelty` that verifies the domain in Ronan's GitHub account. The repo's Pages custom domain is set (the `CNAME` file on `gh-pages`), with HTTPS enforced. The github.io address redirects to it.
- To update the page: change `docs/store/privacy-policy.md`, then regenerate `privacy-policy/index.html` on `gh-pages` from it by hand (the text is short) and push. Keep the `CNAME` file.

**(b) Another host.** Any HTTPS page that Ronan controls. Use the same text.

Play Console needs the URL in step 3a. Check that the page opens without a login before you enter it.

## Related
- [build-android](build-android.md): build commands, [Release signing (CC-071)](build-android.md#release-signing-cc-071), and [Signing a build by hand](build-android.md#signing-a-build-by-hand).
- [CC-071 feature page](../features/CC-071-play-test-track-publishing.md): the plan and decisions D2, D3, D6 and D12.
- [ADR-007](../decisions/ADR-007-device-test-automation.md): why the state probe must not ship.
- [Privacy policy draft](../../store/privacy-policy.md).
