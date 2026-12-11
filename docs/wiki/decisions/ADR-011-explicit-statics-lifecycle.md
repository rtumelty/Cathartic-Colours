# ADR-011 — Mark types with statics `[NoAutoStaticsCleanup]`

| Field | Value |
|---|---|
| Status | Accepted |
| Date | 2026-12-11 |
| Roadmap id | [CC-072](https://github.com/rtumelty/Cathartic-Colours/issues/172) |
| Supersedes | — |

## Context
Unity 6.7 adds two analysers, UAL0010 and UAL0013. They warn on every type with static fields, automatic properties or events that doesn't carry one of two attributes from `Unity.Scripting.LifecycleManagement`:
- `[AutoStaticsCleanup]`: Unity resets the statics when play mode starts. The type and all its containing types must be `partial`.
- `[NoAutoStaticsCleanup]`: the type manages its own statics, and Unity leaves them alone.

The project already runs the editor with domain reload off (`EditorSettings.asset`: `m_EnterPlayModeOptionsEnabled: 1`, `m_EnterPlayModeOptions: 1`), so statics survive from one play session to the next. Where that matters, the code resets them itself with `[RuntimeInitializeOnLoadMethod]`, as `GameManager` and `PresentationRegistry` do. Other statics are constants, caches that are safe to keep, or test hooks that the tests set and clear.

On 6.7 the analysers flagged 17 of our types: 11 in `Assets/Scripts/` and 6 in `Assets/Tests/`. They were all new warnings, against CC-072's rule of no new warnings and no change in behaviour (D6). FMOD's embedded package gets the same warnings; they're recorded and not fixed ([ADR-003](ADR-003-fmod-embedded-package.md)).

## Options

### Option A — `[NoAutoStaticsCleanup]` on each flagged type
- **Description:** add the attribute, with `using Unity.Scripting.LifecycleManagement;`, to the 17 types.
- **Pros:** no behaviour change, since it states what the code already does. Clears the warnings. A one-line change per type.
- **Cons:** a new attribute to remember. Every new type with statics needs it, or the warning comes back.

### Option B — `[AutoStaticsCleanup]` and `partial` types
- **Description:** let Unity reset the statics on entering play mode, and remove the hand-written resets.
- **Pros:** less hand-written reset code, and fewer bugs from state left over between play sessions in the editor.
- **Cons:** changes behaviour in the editor and the tests (for example, test hooks set before play mode would be cleared). Every type has to become `partial`. That doesn't belong in an editor upgrade.

### Option C — Leave the warnings
- **Description:** record them and change no code.
- **Pros:** no code change.
- **Cons:** 17 warnings on every compile, which hide new ones.

## Decision
**Option A** (Ronan, 2026-12-11). It keeps the upgrade free of behaviour changes and clears the warnings. Moving any type to `[AutoStaticsCleanup]` is a separate choice for later, made type by type.

## Consequences
- **New code:** a type with static fields, automatic properties or events gets `[NoAutoStaticsCleanup]`, plus a reset in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` if its state must not carry over between play sessions. This rule is in [assemblies](../systems/assemblies.md).
- **FMOD:** the package's own UAL0010 and UAL0013 warnings stay (ADR-003).
- **Moving to Option B later** is possible type by type, as a backlog item.

## Status
Accepted, 2026-12-11.
