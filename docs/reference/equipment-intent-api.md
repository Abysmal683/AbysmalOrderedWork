---
title: Emergency equipment intent API — reference
owner: TBD
sources:
  - Source/Services/EquipmentEmergencyApi.cs
  - Source/Services/EquipmentEmergencyService.cs
  - Source/AbysmalOrderedWork.Core/EquipmentEmergencyRules.cs
verified: pending
status: current
---

# Emergency equipment intent API — reference

Last reviewed: **2026-12-29** (suite 524).

Abysmal Ordered Work exposes a public, runtime-only API in `AbysmalOrderedWork.Services` that
lets other mods activate a pawn's Emergency ("draft") equipment sets without
vanilla draft. It is API-only plus automatic dressing: there is no new UI, no
localization, no persisted field, no Scribe key and no save schema bump.

## Semantics

- **Effective Emergency active** = vanilla `Pawn.Drafted` OR at least one
  external source holds Emergency intent for the pawn.
- With no external intent set, behavior is identical to `pawn.Drafted`.
- Emergency sets are active while `IsEmergencyActive(pawn)` is true and Paused
  otherwise. The existing resolver priority stays
  `Forced/Locked > Mandatory > Emergency > WorkType > Principal`.
- Intent state is session-only memory keyed per pawn; it is not saved. Mods
  must reapply intent after a game load.
- Invalid inputs (null pawn, null/blank source) are safe no-ops. `source` is
  trimmed and matched case-insensitively.

## Public API (`AbysmalOrderedWork.Services.EquipmentEmergencyApi`)

```csharp
public static bool IsEmergencyActive(Pawn? pawn);
public static bool HasEmergencyIntent(Pawn? pawn);
public static bool SetEmergencyIntent(Pawn? pawn, string? source, bool active);
public static IDisposable RequestEmergencyIntent(Pawn? pawn, string? source);
public static bool ClearEmergencyIntent(Pawn? pawn, string? source);
public static bool ClearAllEmergencyIntents(Pawn? pawn);
public static event Action<EquipmentEmergencyChangedEventArgs>? EmergencyChanged;
```

- `IsEmergencyActive(pawn)` — true when the pawn is drafted or has external
  intent; null pawn is false.
- `HasEmergencyIntent(pawn)` — true only for external intent, not draft.
- `SetEmergencyIntent(pawn, source, active)` — `active: true` ensures that
  source holds at least one request idempotently and returns true only when
  stored state changed; `active: false` removes that source entirely.
- `RequestEmergencyIntent(pawn, source)` — adds one reference-counted request
  and returns a disposable subscription. Disposing releases exactly one
  request; double dispose is safe. Invalid inputs return a safe no-op
  subscription. The subscription holds the pawn through a weak reference so it
  does not keep a pawn alive across saves or map teardown.
- `ClearEmergencyIntent(pawn, source)` — removes all requests for one source
  token; returns true when that source was present.
- `ClearAllEmergencyIntents(pawn)` — removes every external source from the
  pawn; never changes vanilla draft state.
- `EmergencyChanged` — forwards the service change event with error isolation
  (a throwing handler is logged once with `Log.ErrorOnce` and does not affect
  state or other handlers).

### Event payload

```csharp
public sealed class EquipmentEmergencyChangedEventArgs : EventArgs
{
    public Pawn? Pawn { get; internal set; }
    public bool ExternalIntentActive { get; internal set; }
    public bool EmergencyActive { get; internal set; }
}
```

Raised only when the pawn's external intent flips between inactive and active.
Count changes that keep intent active, draft changes, and resets do not raise
it. `Pawn` is non-null when raised; `EmergencyActive` is the effective
`draft || external intent` state at that moment.

## Multiple sources and request tokens

Each pawn keeps a source-keyed reference count (`Dictionary<string, int>`,
case-insensitive, normalized source):

- `Set(..., true)` is idempotent: it does not stack duplicate requests for the
  same source.
- `Set(..., false)`, `Clear(pawn, source)` remove that source's whole count.
- `Request(pawn, source)` increments the count; disposing the returned
  subscription decrements one request and removes the source at zero.
- Different mods should use distinct source tokens (for example `"Security"`)
  so clearing one source never clears another source's intent.
- All intent state lives in `ConditionalWeakTable<Pawn, State>` and is reset on
  game construction, load, new game, save cleanup and component cleanup.

### Request/dispose example

```csharp
using System;
using AbysmalOrderedWork.Services;
using Verse;

public sealed class EmergencyGuard : IDisposable
{
    private IDisposable? subscription;

    public void Begin(Pawn colonist)
    {
        subscription?.Dispose();
        subscription = EquipmentEmergencyApi.RequestEmergencyIntent(
            colonist, "ExampleMod.Security");
    }

    public void Dispose()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
```

### Event usage

```csharp
EquipmentEmergencyApi.EmergencyChanged += args =>
{
    if (args.Pawn == null)
    {
        return;
    }
    // args.ExternalIntentActive: external API intent only.
    // args.EmergencyActive: vanilla draft OR external intent.
};
```

## Auto-dress timing

- `EquipmentAutonomyService` still runs only on its existing 180-tick hash
  interval (`IsHashIntervalTick(180)`); no per-frame work or new tick loop is
  added.
- `EquipmentPreWorkService` still runs when the next allowlisted work job
  starts; emergency WorkGivers (`WorkGiverDef.emergency`) remain excluded.
- `EquipmentPlanBuilder.Build` passes effective Emergency active into both
  `EquipmentResolutionContext.emergencyActive` and
  `EquipmentTagAnalysis.Analyze`'s `emergencyActive` argument.
- `EquipmentDressTracker.EquipmentStateHash` includes an `e|1` or `e|0` token
  from effective Emergency active, so toggling external intent changes the
  plan-cycle state hash and the autonomy/pre-work no-op cache replans.
- `EquipmentActionAvailability.HasAssignedSet` already counts Emergency set
  ids, so an undrafted pawn with assigned Emergency sets is eligible for the
  existing autonomy path and dresses through vanilla jobs.
- Clearing intent returns to normal planning on the next plan cycle. Vanilla
  draft behavior is unchanged.

## Runtime validation (pending)

Automated tests cover pure rules and source/integration guards. In-game runtime
verification still needs a throwaway colony check with a test caller (or the
future Security mod): assign an Emergency set to an undrafted colonist, call
`RequestEmergencyIntent`, confirm the pawn queues and wears the Emergency set on
the 180-tick autonomy path or next work start, confirm the plan-cycle cache
replans after clearing intent, and confirm vanilla draft behavior still works
with no API call.

## Integration example (Security mod)

```csharp
using AbysmalOrderedWork.Services;
using Verse;

public static class SecurityAbysmalOrderedWorkBridge
{
    private const string Source = "Security";

    public static IDisposable Activate(Pawn colonist)
    {
        return EquipmentEmergencyApi.RequestEmergencyIntent(colonist, Source);
    }

    public static bool IsEmergency(Pawn colonist)
    {
        return EquipmentEmergencyApi.IsEmergencyActive(colonist);
    }
}
```

Callers reference `AbysmalOrderedWork.dll` (and `AbysmalOrderedWork.Core.dll` as usual) and
use `AbysmalOrderedWork.Services`; no new hard dependency or reflection bridge is
required beyond the normal mod assembly reference.

## Stability and version note

The type names, method signatures, event name and event-args properties above
are the stable public contract. Future changes will be additive; source tokens
are owned by callers and should be stable, unique strings. State is
runtime/session-only by design and may be cleared on game lifecycle transitions,
so callers must reapply intent after load, new game or cleanup.
