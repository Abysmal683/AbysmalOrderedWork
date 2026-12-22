---
title: localization
owner: TBD
sources:
  - docs/reference/localization.md
verified: 9ba4402
status: stale
---

# Localization boundaries

Last reviewed: **2026-12-22** (Zone Manager, Details Zone module, safe-zone layered-override keys; rounds 37-38 switch/override keys plus Round 39 source-map/unique-map/Clipboard/Open-manager keys, Round 40 sentinel/source/candidate/switch keys, Round 41 candidate picker/deselect keys, Round 42 follow/scope/warning/remove keys and Round 43 unified scope/reset keys with dead controls keys removed; Round 44 scope picker/dynamic action keys and reset-pawns keys with dead current-map reset keys removed; Round 45 changed no keys; Round 46 adds normal-zone inheritance/state keys, pawn scope picker keys, Details reset/scope enable keys and Zone Manager map-scoped pawn-reset keys, reworded reset/zone tooltips and removed dead select-area/clear/OpenManager/Inherit-default keys; Round 47 adds linked-map/link-check/normal-link/`Shared`/`Inheriting`/disabled-reset keys, rewrites scope/switch/link tips and removes dead inherited/principal/source-fallback keys; Round 48 adds switch-row keys, global apply-all normal-zone modal keys and removes dead pawn-scope picker/map-link keys; EN/ES/ES-LatAm parity).


User-facing UI text is keyed. Technical identifiers and support data stay fixed.

## Keyed text

| Source | File |
|---|---|
| General UI | `Languages/<locale>/Keyed/OrderedWork.xml` |
| Schedule focus | `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` |
| Config mod | `Languages/<locale>/Keyed/OrderedWork.Config.xml` |

English, Spanish and SpanishLatin must stay synchronized. Logs remain English.

## Deliberately not localized

| Item | Reason |
|---|---|
| Section IDs such as `general-core` | Internal lookup keys, never shown |
| File and directory paths | Filesystem identifiers |
| `defName`, package IDs, keys | Stable game/mod identifiers |
| Harmony and debug logs | Support diagnostics read by developers |
| Symbols and formats (`x`, `≡`, `?`, `+`, `N`, `:00`) | Not language copy |
| Internal default names (`new schedule`, `new focus`) | Editable placeholders; not translated labels |

Do not add keys for these unless the item becomes player-visible copy with a real translation need.

## File encoding

All keyed XML files must be UTF-8 and declare `encoding="utf-8"`. A UTF-16 declaration on a UTF-8 file is a validation error.

## Key namespace

- Equipment keys use `OrderedWork.Equipment.*`.
- Zone Manager, Details Zone module and safe-zone keys use `OrderedWork.Zone.*` (including `OrderedWork.Zone.Manager.*` and `OrderedWork.Zone.SafeZones.*`); the safe-zone weight settings use `OrderedWork.Config.General.SafeZone*`. Round 37/38 add `OrderedWork.Config.General.SafeZonesEnabled`/`SafeZonesEnabledTip`, `OrderedWork.Zone.Manager.SafeZonesDefaultLabel`/`SafeZonesSwitchOn`/`SafeZonesSwitchOff`/`SafeZonesSwitchTip`/`SafeZonesApplyAll`/`SafeZonesApplyAllConfirm`/`SafeZonesApplyAllTip`/`SafeZonesApplyAllConfirmTip`/`SafeZonesApplyAllNone`/`SafeZonesApplyAllDone`, `OrderedWork.Zone.SafeZones.InheritDefault`/`Enabled`/`Disabled` and their `*Tip` keys, and `OrderedWork.WorkControl.AnyTip`. Round 39 adds `OrderedWork.Zone.Clipboard`/`ClipboardTip`/`CopyConfig`/`PasteConfig`/`CopyDone`/`PasteDone`/`ClipboardEmpty`, `OrderedWork.Zone.Manager.SourceMapLabel`/`SourceMapTip`/`SourceMapFallbackLabel`/`SourceMapFallbackTip`/`SafeZoneUnique`/`SafeZoneUniqueTip`/`SafeZoneScopeMapOverride`/`SafeZoneScopeGlobalDefault`/`SafeZoneScopeInherited`, and `OrderedWork.Zone.SafeZones.OpenManager`/`OpenManagerTip`/`InheritedState`/`InheritedStateTip`; it rewords `Zone.Manager.SafeZonesTip`/`SafeZonesSwitchTip`/`SafeZonesApplyAll*`/`SafeZoneAddTip` and `Zone.SafeZones.TitleTip`/`Inherit`/`Own`/`On`/`Off` (keys `Enabled`/`Disabled` now display `On`/`Off`), and removes dead keys `OrderedWork.Zone.ApplyAll`/`Zone.ApplyAllTip`/`Zone.SafeZones.OwnFirstTip`. Round 40 adds `OrderedWork.Zone.Manager.SafeZoneUniqueSourceTip`, `OrderedWork.Zone.Manager.SafeZonesSwitchTipMap` and `OrderedWork.Zone.SafeZoneCandidateWithMaps` (`{0} ({1})`; removed again in round 41), and rewords `Zone.Manager.SafeZonesDefaultLabel` (`Enable safe zones ({0}): {1}`), `SafeZonesSwitchTip`, `SafeZoneAddTip`, `SafeZoneAllAdded`, `Zone.SafeZones.AddTip` and `Zone.SafeZones.AllAdded` (EN/ES/ES-LatAm parity). Round 41 adds `OrderedWork.Zone.Manager.SourceMapSelfLabel` (`{0} (source · global default)`), `OrderedWork.Zone.Manager.SourceMapInheritLabel` (`{0} · inherits from {1}`), `OrderedWork.Zone.Manager.SafeZoneCandidatePickerTitle`, `OrderedWork.Zone.SafeZoneCandidateSearchTip` and `OrderedWork.Zone.SafeZoneCandidateMapsTip`, removes the dead keys `OrderedWork.Zone.Manager.SourceMapLabel` and `OrderedWork.Zone.SafeZoneCandidateWithMaps`, and rewords `Zone.Manager.SelectTip` (click again / empty area / Esc clears the selection), `SafeZonesTip`, `SourceMapTip`, `SafeZoneUniqueTip`, `SafeZoneScopeMapOverride`, `SafeZoneScopeInherited` (only no-map now), `SafeZonesSwitchTip`, `SafeZonesSwitchTipMap` and `SafeZonesDefaultLabel` (`Enable safe zones: {0}`), all in EN/ES/ES-LatAm parity. Round 48 adds `OrderedWork.Zone.NormalLinkSwitch` (`Unique for this map: {0}`), `OrderedWork.Zone.SafeZones.OwnSwitch`/`OwnSwitchOnTip`/`OwnSwitchOffTip`, and the `OrderedWork.Zone.Manager.ApplyAllNormal*` keys (`ApplyAllNormal`, `ApplyAllNormalTip`, `ApplyAllNormalLinkedTip`, `ApplyAllNormalUnlinkedTip`, `ApplyAllNormalTitle`, `ApplyAllNormalMap`, `ApplyAllNormalLinkedWarning`, `ApplyAllNormalUnlinkedWarning`, `ApplyAllNormalZoneLabel`, `ApplyAllNormalZoneTip`, `ApplyAllNormalPickerTitle`, `ApplyAllNormalAssignShared`, `ApplyAllNormalAssignMap`, `ApplyAllNormalAssignSharedTip`, `ApplyAllNormalAssignMapTip`, `ApplyAllNormalUnlink`, `ApplyAllNormalUnlinkTip`, `ApplyAllNormalUnlinkUnlinkedTip`, `ApplyAllNormalDone`, `ApplyAllNormalNoPawns`); it removes the dead pawn-scope picker and map-link keys (`Zone.PawnScopePickerTitle`, `Manager.MapLinkLinkedTip`/`MapLinkUnlinkedTip`, `Zone.SafeZones.Inheriting`/`InheritingTip`/`Own`/`OwnTip`/`PawnScopeEnable`/`PawnScopeDisable`/`PawnScopeToggleTip`/`Reset`/`ResetConfirm`/`ResetArmed`/`ResetTip`/`ResetDisabledTip`/`PawnScopeReset`/`PawnScopeResetConfirm`/`PawnScopeResetArmed`/`PawnScopeResetTip`/`PawnScopeResetDisabledTip`), and rewords `Zone.SafeZones.TitleTip` (EN/ES/ES-LatAm parity). Round 42 adds `OrderedWork.Zone.Manager.FollowMapLabel` (`Follow map view: {0}`), `FollowMapTip`, `ScopeOriginal` (`Original`), `ScopeOverride` (`Own for this map`), `ScopeSourceTip`, `ScopeOverrideTip`, `ScopeOriginalTip`, `SafeZonesApplyAllArmed` and `SafeZoneRemoveTip`; removes the dead keys `OrderedWork.Zone.Manager.SourceMapSelfLabel`, `SourceMapInheritLabel`, `SourceMapFallbackLabel`, `SafeZoneUnique`, `SafeZoneUniqueTip`, `SafeZoneUniqueSourceTip`, `SafeZonesApplyAllTip` and `SafeZonesApplyAllConfirmTip`; and rewords `SafeZonesTip`, `SourceMapTip`, `SafeZonesSwitchTip`, `SafeZonesSwitchTipMap`, `SafeZonesDefaultLabel` (`Safe zones: {0}`), `SafeZoneAddTip`, `SafeZoneScopeMapOverride`, `SafeZoneScopeGlobalDefault`, `SafeZoneDragTip` and `Zone.SafeZones.DragTip` (right-click or hover × to remove), all in EN/ES/ES-LatAm parity. Round 43 adds `OrderedWork.Zone.Manager.SafeZonesResetCurrent` (`Reset this map's override`), `SafeZonesResetCurrentConfirm`, `SafeZonesResetCurrentArmed`, `SafeZonesResetMaps` (`Reset all map overrides`), `SafeZonesResetMapsConfirm`, `SafeZonesResetMapsArmed`, `SafeZonesResetAll` (`Reset pawn and map overrides`), `SafeZonesResetAllConfirm`, `SafeZonesResetAllArmed`, `SafeZonesResetDone` (`Reset {0} safe-zone override(s) to the global default.`), `ScopeUnavailable` (`No map`), `ScopeInheritTip`, `ScopeEnableOverride` (`Use own override for this map`), `ScopeDisableOverride` (`Disable override (inherit)`), `ScopeSourceOverrideDisabled` (`Source map cannot use an override`) and `ScopeNoMapOption` (`No map selected`); removes the dead keys `SafeZonesApplyAll`, `SafeZonesApplyAllConfirm`, `SafeZonesApplyAllNone`, `SafeZonesApplyAllDone`, `SafeZonesApplyAllArmed`, `SafeZoneRemoveTip`, `ScopeOriginal`, `ScopeOriginalTip` and `SourceMapTip`; and rewords `SafeZonesTip`, `ScopeSourceTip`, `ScopeOverrideTip`, `SafeZoneDragTip` and `Zone.SafeZones.DragTip` (right-click to remove) in EN/ES/ES-LatAm parity. Round 44 adds `OrderedWork.Zone.Manager.ScopePickerTitle` (`Safe zone scope`), `ScopePickerInheritFrom` (`Source map`), `ScopePickerMapTip` (`Inherit safe-zone defaults from this map.`), `ScopePickerResetTip` (`Requires a second click within 5 seconds to confirm.`), `SafeZonesResetPawns` (`Reset pawns`), `SafeZonesResetPawnsConfirm` (`Confirm reset pawns`) and `SafeZonesResetPawnsArmed`; removes the dead keys `SafeZonesResetCurrent`, `SafeZonesResetCurrentConfirm` and `SafeZonesResetCurrentArmed`; and rewords `SafeZonesResetAll` (`Reset all overrides`), `SafeZonesResetAllConfirm`, `SafeZonesResetAllArmed`, `SafeZonesResetMapsArmed`, and `ScopeSourceTip`/`ScopeInheritTip`/`ScopeOverrideTip` (click opens the scope picker) in EN/ES/ES-LatAm parity. Round 45 changes no keys (dead-helper cleanup and the bold title measurement are code/docs only); EN/ES/ES-LatAm parity is unchanged. Round 46 adds `OrderedWork.Zone.InheritedZone` (`Inherited: {0}`), `InheritedZoneTip`, `OverrideZone` (`Own override: {0}`), `OverrideZoneTip`, `PrincipalZone` (`Principal: {0}`), `PrincipalZoneTip`, `NoBindingTip`, `ReturnToInherit`, `ResetAllOverrides` (`Reset overrides`), `ResetAllOverridesConfirm` (`Confirm reset`), `ResetAllOverridesArmed`, `ResetAllOverridesTip`, `ResetDone` (`Reset {0} zone override(s) for {1}.`), `PawnScopePickerTitle` (`Pawn safe-zone scope`); `OrderedWork.Zone.Manager.SafeZonesResetPawnMap` (`Reset pawn overrides on this map`), `SafeZonesResetPawnMapConfirm`, `SafeZonesResetPawnMapArmed`; and `OrderedWork.Zone.SafeZones.EnabledSwitch` (`Safe zones: {0}`), `EnabledSwitchTip`, `PawnScopeToggleTip`, `PawnScopeReset`, `PawnScopeResetConfirm`, `PawnScopeResetArmed`, `PawnScopeResetTip`. It removes dead `OrderedWork.Zone.SelectAreaTip`, `OrderedWork.Zone.Clear`, `OrderedWork.Zone.SafeZones.OpenManager`, `OpenManagerTip`, `InheritDefault`, `InheritDefaultTip`, `EnabledTip` and `DisabledTip`; and rewords `ClipboardTip` (per-map enable overrides), `ScheduleTitleTip` (principal-map normal-zone inheritance), `SafeZonesResetAll` (`Reset everything`), `SafeZonesResetAllConfirm`, `SafeZonesResetPawns` (`Reset all pawn overrides`), `SafeZonesResetPawnsConfirm`, `SafeZonesResetPawnsArmed`, `Zone.SafeZones.TitleTip`, `InheritedStateTip`, `InheritTip` and `OwnTip`, all in EN/ES/ES-LatAm parity. Round 47 adds `OrderedWork.Zone.LinkedZone` (`Linked: {0}`), `LinkedZoneTip`, `NormalLinkLinkedTip`, `NormalLinkUnlinkedTip`, `ReturnToShared` (`Link to shared zone`), `ResetAllOverridesDisabledTip`, `OrderedWork.Zone.Manager.MapLinkLinkedTip`, `MapLinkUnlinkedTip`, `ScopeShared` (`Shared`), `ScopeSharedTip`, `ScopeResetDisabledTip`, `OrderedWork.Zone.SafeZones.Inheriting` (`Inheriting`), `InheritingTip`, `PawnScopeEnable` (`Use own override for this map`), `PawnScopeDisable` (`Disable override (inherit)`), `Reset`/`ResetConfirm`/`ResetArmed`/`ResetTip`/`ResetDisabledTip` and `PawnScopeResetDisabledTip`; removes dead `InheritedZone`, `InheritedZoneTip`, `PrincipalZone`, `PrincipalZoneTip`, `ReturnToInherit`, `Manager.ScopeInheritTip`, `ScopeSourceTip`, `ScopeSourceOverrideDisabled`, `ScopePickerInheritFrom`, `ScopePickerMapTip`, `SourceMapFallbackTip`, `SafeZones.Inherit`, `InheritTip`, `InheritedState` and `InheritedStateTip`; and rewords the linked/shared/unique scope, switch, normal-link and clipboard tooltips (scope labels now `Shared` / `Unique for this map`; scope picker no longer lists source heirs) in EN/ES/ES-LatAm parity.
- Legacy `OrderedWork.Clothing.*` keys were removed with the clothing code.
- Do not reintroduce clothing keys for equipment copy.

Keys are semantic identifiers, not display strings. Never use the English sentence as the key.

## Formatting

- Use complete phrases with placeholders such as `{0}` instead of concatenating translated fragments.
- Do not put punctuation, labels or sentence order in code when a translator may need to change it.
- Reuse `OrderedWorkText.T(key, fallback)` for the English fallback.

## Verification

`scripts/verify-localization.ps1` checks:

- missing and orphaned keys against English;
- duplicate and empty keys;
- XML encoding declarations against the actual bytes;
- code keys that are absent from English;
- possible hardcoded UI strings as warnings.

Run it directly or as part of `scripts/verify.ps1`.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
