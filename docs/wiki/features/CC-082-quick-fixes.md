# CC-082 — Quick-fix batch 4: phone build and test fixes

| Field | Value |
|---|---|
| Issue | [#189](https://github.com/rtumelty/Cathartic-Colours/issues/189) (status and fields live on the [board](https://github.com/users/rtumelty/projects/1)); release v0.0.2 |
| Branch | `feature/CC-082-quick-fixes` (from `develop`, created by the coordination session) |
| PR | — |
| Sub-issues | CC-069 [#161](https://github.com/rtumelty/Cathartic-Colours/issues/161), CC-079 [#182](https://github.com/rtumelty/Cathartic-Colours/issues/182), CC-065 [#141](https://github.com/rtumelty/Cathartic-Colours/issues/141), CC-081 [#187](https://github.com/rtumelty/Cathartic-Colours/issues/187) |
| Precedent | [CC-063](CC-063-quick-fixes.md): one branch, one commit per issue, one PR |
| Related | [test-automation](../systems/test-automation.md), [build-android](../systems/build-android.md), [audio-fmod](../systems/audio-fmod.md), [ADR-007](../decisions/ADR-007-device-test-automation.md) |

## Goal
Fix the four open phone build and test items on one branch, one commit each, with one pull request:
- **CC-069:** the device state probe gets no requests on Android 17.
- **CC-079:** the on-phone test build makes an App Bundle after a release build.
- **CC-065:** the device test build leaves project settings changed.
- **CC-081:** audio plays through the speakers when PlayMode tests run headless; mute it.

## Way of working (Ronan, 2026-12-11)
The feature session runs the whole batch **without stopping** for plan or deliverable approval, and without MANUAL steps. It writes its plan here (approach per issue, tests, risk and worker), then implements, tests and commits each fix in turn. Ronan reviews only the final pull request. Anything that would normally need his judgement or a manual step is listed in the PR for him to check, not waited on. Stop rules still apply: if something would change scope or architecture beyond these four issues, or break a safety rule, stop and ask.

## Plan
_Written by the feature session._

## Divergences
—

## Feature test plan
_Written by the feature session._
