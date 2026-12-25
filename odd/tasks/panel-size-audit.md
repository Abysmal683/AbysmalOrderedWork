# Panel size audit (hardcoded dimensions)

Status: Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed). T4 shared sizing rule (`Source/OrderedWork.Core/PanelSizeRules.cs`) implemented; runtime 1x/2x screen-fit validation confirmed via measures-aesthetics T7.
Audited 2026-12-24 (suite 510, build/localization clean): T4 implemented and user-confirmed at runtime; historical notes preserved.

## Panels / Dialogs with hardcoded sizes

| Panel | File | Hardcoded sizes (px) |
|---|---|---|
| Work Control (MainTab) | MainTabWindow_WorkControl.cs | LeftColumnMin/Max 160/260, TitleHeight 28, PaletteHeight 84, SearchHeight 24, HeaderHeight 18, 330f, 120f, 80f, 98f |
| Filter dropdown | MainTabWindow_WorkControl.Search.cs | 208×(8+2)*28+40, 56, 190, 168, 64, 118, 56, 120 |
| WorkPanel | WorkPanel.cs | RowHeight 24, HeaderHeight 32, Gap 8 |
| Equipment Editor | Dialog_EquipmentEditor.cs | 1040×760-836, bodyTop 124, rowHeight 240-420, metadataHeight 120+ |
| Pawn Equipment | Dialog_WorkControlDetails.Equipment*.cs | various |
| Anchor Config | Dialog_AnchorConfig.cs | 520×640, slider 24, search 26, toggle 86×26, list height -74 |
| Anchor Search | Dialog_AnchorSearch.cs | row 56, icon 40, gap 8 |
| Skill Filter | Dialog_SkillFilter.cs | 270×210, row 24, 8/38/16 |
| Schedule Editor | ScheduleEditorView.cs | panel width/height |
| Work Preset / Focus Preset / Schedule Preset | Dialog_*Preset.cs | various |
| Equipment dialogs | Dialog_Equipment*.cs | various |

## Action items
- Review each panel in-game; adjust base sizes/proportions.
- Migrate repeated literals to UiSpacing constants or UiFlex for dynamic columns.
- Document final values in ui-layout-rules.md.

## Evaluation — measures-aesthetics T4 (S5, documentation only; no resizing code yet)

Appended 2026-12-23. The original audit table above (and its log, moved to the end) is preserved as history.

### Early audit is stale/incomplete

The table above predates the shared picker/preset metrics, the zone/safe-zone metrics, the Schedule tab and Details metrics and the master-switch-aware dynamic heights, mixes "hardcoded" values with metric-driven sizes, and leaves several entries unquantified ("various", "panel width/height"). The catalog below replaces it as the current picture.

### Current sizing systems found in code

- **`PresetDialogMetrics`** (`Source/UI/Layout/UiPresetDialog.cs`): `MaxVisibleRows = UiSpacing.MaxVisibleRows` (10); `RowHeight` 32, `RowGap`/`Gap` 4, `BodyPadding` 10, `EmptyStateHeight` 30, `MinWindowWidth` 414, `MaxWindowWidth` 720, `MinWindowHeight` 150, `PickerWindowWidth` 420, `ScreenMargin` 16, `ScrollbarGutter` 20, `WideActionWidth` 78 / `CompactActionWidth` 62 / `PrimaryButtonWidth`/`FooterButtonWidth` 92, `PickerIconSize` 24 + `PickerIconRowInset` 8 (`PickerIconReserve`). Pure rules: `VisibleRows`, `ListContentHeight`, `ListBodyHeight` (capped at 10 rows), `PickerWindowHeight` (header + padding + search + footer + margin + up to 10 rows), `PickerRowWidth(..., hasIcon)`, `PickerWindowSize` (width capped to the screen through `MaxWindowWidthForScreen`; **height is not capped to the screen height**).
- **`UiPresetDialog`** (`Source/UI/Layout/UiPresetDialog.cs`): shared picker frame/footer/row drawing (`DrawFrame`, `DrawPickerRow` with the icon overload used by PawnPicker, footer button widths, 10-row list with scroll gutter only on overflow, no default selection, zebra/hover).
- **`WorkPanelMetrics`/`WorkPanelLayout`** (`Source/UI/Layout/WorkPanelLayout.cs`): `StackThreshold` 940; column ratios 0.32/0.33 with `LeftColumnMin/Max` 320/420, `MiddleColumnMin/Max` 300/440, `MetadataColumnMin` 260; stacked heights 392/304/372; skills section 160..440; expanded stats 96..180; **`MaxUnableVisibleRows` 5** (the only compact 5-row cap, applied to the Cannot list).
- **`ScheduleTabMetrics`** (same file): `HoursModuleHeight` 136, `FocusModuleHeight` 212, `ZoneMinHeight` 160 (`ZoneContentHeight` 148), `MinContentWidth` 860, window chrome 18/64+28/8/12; `DefaultWindowWidth` 1100, `DefaultWindowHeight` = `MinContentHeightFor(...) + ScrollGutter + WindowChromeHeight`, `MinWindowWidth` = content + gutter + chrome, `MinWindowHeight` 560; `FocusRowHeight` 24, `FocusHeaderHeight` 24, `FocusColumnHeaderHeight` 20; master-switch aware `MinContentHeightFor(focusVisible, zonesVisible)` and `ZoneModuleHeight(...)`.
- **`ZoneManagerMetrics`** (same file): `DefaultWindowWidth/Height` 560/540, `MinWindowWidth/Height` 460/420, `MinimizedWidth/Height` 440/96; `RowHeight` 28, `RowGap` 6, `SwatchSize` 18, `InlineButtonWidth` 64; **`SafeZoneRows` 5** (fixed capacity, not screen-driven), `SafeZoneHeaderHeight` 22, `SafeZoneRowHeight` 20, `SafeZoneRowGap` 1 with `SafeZoneSectionHeightFor(entryCount, safeZoneVisible)`; dynamic `ActionRowCount`/`MapRowFollowWidth`/`MapRowMapButtonWidth`/`DetailsZoneRowWidths`/`ListContentHeight`.
- **`DetailsHeaderMetrics`** (same file): `FindMinWidth` 68, `StepMinWidth` 26, `NavigationHeight` 24, measured `FindButtonWidth`/`StepButtonWidth` (T3).
- **`Dialog_WorkControlDetails`**: `InitialSize` = `ScheduleTabMetrics.DefaultWindowWidth × DefaultWindowHeight` (≈1100 × derived), clamped to `MinWindowWidth`/`MinWindowHeight` 560; inner content min `ScheduleTabMetrics.MinContentWidth` 860 × `MinContentHeight`; Schedule tab heights and the header navigation via `ScheduleTabMetrics`/`DetailsHeaderMetrics`. Fixed default/min sizes do not adapt to the available screen.
- **`MainTabWindow_WorkControl`**: vanilla main-tab rect (`SetInitialSizeAndPosition`, persisted `workControlHeight`); dynamic viewport: left column `Clamp(width * ratio, UiSpacing.LeftColumnMin 120, LeftColumnMax 260)`, zone column from `WorkControlZoneColumnMetrics`, body height from the remaining rect with `UiSpacing.MinBodyHeight` 40, palette height `WorkTypePaletteView.PaletteHeight`, rows `WorkControlMetrics.RowHeight` 42 / card 135×30.
- **`Dialog_EquipmentEditor`**: `InitialSize` = `Min(1040, Max(760, Screen.width - 80)) × Clamp(Screen.height - 120, 620, 836)`, `resizeable = true`; literals `TabBaseY` 116, `bodyTop` 124, row 240..420, metadata 120+. Width adapts to the screen, height clamps to a 620 minimum even when `Screen.height - 120` is smaller.
- **`Dialog_AnchorConfig`**: fixed `InitialSize` **520×640**; `sliderRect` height 24, search row 26, toggle 86×26, list `height - 74`; ignores screen size.
- **`Dialog_AnchorSearch`**: `PresetDialogMetrics.PickerWindowSize(anchors.Count, PickerRowWidth(maxLabel, null), hasSearch: true, footer 0, StandardMargin, UI.screenWidth, RowHeight, RowGap)` — dynamic height from the 10-row cap.
- **`Dialog_SearchableStuff`** (`Source/UI/Equipment/Dialog_SearchableStuff.cs`): fixed **380×520**, search row 26, gap 6, 24 px rows, list height `inRect.height - search - gap - UiSpacing.Medium`; its own scroll code instead of `PresetDialogMetrics`; ignores screen size and the 10-row cap.
- **Preset/picker dialogs on `PresetDialogMetrics`**: `Dialog_WorkPreset`, `Dialog_FocusPreset`, `Dialog_SchedulePreset`, `Dialog_EquipmentSetLoad`, `Dialog_EquipmentSetPicker`, `Dialog_EquipmentInventoryPicker`, `Dialog_PawnPicker`, `Dialog_SafeZoneCandidatePicker`, `Dialog_SafeZoneScopePicker`, `Dialog_EquipmentUnsaved`, `Dialog_EquipmentSetName`, `Dialog_SkillFilter`, `Dialog_ZonePicker`, `Dialog_ZoneManagerApplyAllNormalZone` (computed `InitialSize` from the shared picker metrics; up to 10 rows then scroll).
- **Hardcoded sizes still present**: `Dialog_AnchorConfig` 520×640 and its 24/26/86×26/−74 literals; `Dialog_SearchableStuff` 380×520/26/6/24; `Dialog_EquipmentEditor` 1040/760/80/620/836/120, `TabBaseY` 116, `bodyTop` 124, row 240..420, metadata 120+; `WorkTypeDropdownWindow` 340 × `(MaxVisibleRows 10 + 1) * 24 + 36`; `WorkPanel.WorkTypes.Picker` (`WorkPanelAddTypeWindow`) **`MaxVisibleRows = 12`** with its own header/row math; `WorkTypePaletteView.PaletteHeight` (content-derived constant); `ZoneManagerMetrics`/`ScheduleTabMetrics` default/min window sizes and `ZoneMinHeight` 160; `WorkPanelMetrics` stacked heights 392/304/372.

### Requirement evaluation (S5: 10 elements large/wide, 5 small/compact)

- **Current**: pickers/preset lists cap at **10 rows** (`UiSpacing.MaxVisibleRows` → `PresetDialogMetrics.MaxVisibleRows`), but there is **no general 5-row compact rule**: the only 5-row caps are fixed capacities (`WorkPanelMetrics.MaxUnableVisibleRows`, `ZoneManagerMetrics.SafeZoneRows`), not screen-driven.
- **Some panels reserve fixed 10-row/min heights regardless of screen**: `PickerWindowHeight` always returns the 10-row height without clamping to `Screen.height` (only width is screen-capped); `Dialog_AnchorConfig` (520×640), `Dialog_SearchableStuff` (380×520), `Dialog_EquipmentEditor` (minimum height 620), `Dialog_WorkControlDetails` (`MinWindowHeight` 560, `ZoneMinHeight` 160) and `Dialog_ZoneManager` (`MinWindowHeight` 420) use fixed minimums; at 2x UI scale a 10-row picker (32 px rows + 4 gap ≈ 356 px of list plus chrome) can exceed the usable screen height.
- **No shared breakpoint/threshold rule**: `WorkPanelMetrics.StackThreshold` 940 is the only width breakpoint; there is no large/compact classification shared by dialogs and lists and no shared row-cap resolution; the caps disagree (10 pickers/dropdowns, 12 `WorkPanelAddTypeWindow`, 5 safe-zone rows/Cannot list).

### Concrete T4 follow-up actions / decisions

1. **Decide the compact definition**: compact driven by available viewport height (screen height minus margins cannot fit 10 rows + chrome), by width, or by an explicit UI-scale breakpoint; and whether 5/10 applies to vertical rows only or also to column counts (e.g. equipment grid, work panel columns).
2. **Introduce a shared pure `PanelSize`/`RowCapacity` rule** (plain-testable): `LargeRows = 10`, `CompactRows = 5`, `ResolveRows(availableHeight, rowHeight, rowGap, chrome, compact)` returning 10 or 5 with clamping to the available viewport; pickers and lists consume it instead of a bare constant.
3. **Clamp dialog heights to the screen**: add a screen-height cap to `PresetDialogMetrics.PickerWindowHeight`/`PickerWindowSize` symmetric with `MaxWindowWidthForScreen`, and apply it to the compact rule.
4. **Audit each dialog default/min size and migrate the hardcoded literals**: `Dialog_AnchorConfig` (520×640 and 24/26/86×26/−74), `Dialog_SearchableStuff` (380×520, move onto `PresetDialogMetrics`+`UiScrollPane`), `Dialog_EquipmentEditor` (1040/760/620/836/80/120, TabBaseY, bodyTop, rows), `Dialog_WorkControlDetails` (1100/min 560), `Dialog_ZoneManager` (560×540/460×420), `WorkTypeDropdownWindow` (340×300), `WorkPanelAddTypeWindow` (cap 12), `ZoneMinHeight` and the `WorkPanelMetrics` stacked heights; map remaining values to shared metrics/spacing constants.
5. **Add pure tests**: 10 rows large, 5 rows compact, height/width clamped to the screen at representative 1x and 2x resolutions, every dialog's computed size fits inside the screen bounds, and a source guard that no dialog keeps a private row cap or fixed pixel `InitialSize`.
6. **Runtime verification at 1x and 2x UI scale** (default and minimum window sizes): pickers show 10 rows large / 5 compact, no window exceeds the screen, no clipped header/footer, overflow tracks appear only on overflow.
7. **Document** the final rule and values in `docs/reference/ui-layout-rules.md` when implemented.

## Implementation — measures-aesthetics T4 (S5)

Implemented 2026-12-23 (suite 370).

- **Pure rule**: `Source/OrderedWork.Core/PanelSizeRules.cs` defines `LargeRows = 10`, `CompactRows = 5`, `ResolveRowCap(availableHeight, rowHeight, rowGap, chromeHeight)` (returns 10 when ten rows + gaps + chrome fit the available height, otherwise 5 and stays 5 when smaller so scrolling handles overflow), `IsCompact`, `ResolveVisibleRows(count, ...)`, `UsableExtent(screenExtent, margin)` and `ClampWindowWidth`/`ClampWindowHeight`/`ClampWindowSize` (never exceed screen minus margin per side; requested minimums are preserved only while they fit and are bounded to the usable screen). No Unity/RimWorld types.
- **Picker/prompt metrics**: `PresetDialogMetrics` keeps the source-compatible no-screen behavior (`MaxVisibleRows` 10) and adds `LargeVisibleRows`/`CompactVisibleRows`, `PickerRowCap(screenHeight, ...)`, screen-height-aware `PickerWindowHeight`/`PickerWindowSize` overloads (10/5 row cap, scrollbar gutter only above the resolved cap, width and height clamped to the usable screen with minimums bounded to it) and `PromptWindowSize(..., screenHeight)`. Actual dialogs pass `Verse.UI.screenHeight`: Work/Focus/Schedule presets, EquipmentSetLoad/Picker/Name/Unsaved, PawnPicker, SafeZoneCandidatePicker, SafeZoneScopePicker, EquipmentInventoryPicker, SkillFilter, ZonePicker, AnchorSearch, WorkTypeComboWindow, ZoneManagerApplyAllNormalZone and ZoneDeleteConfirm (plus Zone Manager/Details/Editor clamps).
- **Migrated fixed caps/dimensions**: `WorkPanelAddTypeWindow` replaces its private 12-row cap with the shared 10/5 rule and screen clamps (preserving measured width/search/scrollbar overflow); `WorkTypeDropdownWindow` drops its fixed 340x300/10-row size for shared 10/5 + clamped width/height; `Dialog_SearchableStuff` drops fixed 380x520 and uses the shared row cap, `ListContentHeight` and screen clamps; `Dialog_AnchorConfig` clamps its default 520x640 (minimum bounded to screen) preserving layout/scroll; `Dialog_EquipmentEditor`, `Dialog_WorkControlDetails` and `Dialog_ZoneManager` clamp `InitialSize` and effective minimum/resizer sizes via `PanelSizeRules` (shrinking below the normal minimum only when the screen requires it); `Dialog_ZonePicker` and `Dialog_SafeZoneScopePicker` clamp width/height to the screen; Zone Manager's minimized bar also clamps.
- **Tests**: `TestPanelSizeRules` (10/5 threshold, count clamping, 1080p/720p/2x-like clamps, bounded minimums), `TestPickerWindowScreenHeightMetrics` (large/compact/clamped picker heights and widths, custom row heights) and `TestPanelSizeMigrationGuards` (pure Core dependency guard, screen-height pass-through across all dialog files, removed private 12-row cap/fixed 520x640/380x520/340x300 sizes, shared clamping in editor/details/zone/anchor). Suite 370/370, build 0/0, localization 0/0 (`pwsh scripts/verify.ps1`). No commit/DLL copy.
- **Remaining runtime check (T7)**: verify in-game at 1x and 2x UI scale (default and minimum sizes) that pickers/sections show 10 rows when large or 5 compact, no dialog exceeds the screen, headers/footers stay usable and overflow scrolls only when needed.

## Log
L1. User requested audit of hardcoded panel sizes for proportion adjustment.

L2. measures-aesthetics T4 evaluation (documentation only, no resizing code): recorded commit state (T1 `ccbc77bf`, T2/T3 `884661b1`, T5 `dd971419`), cataloged the current sizing systems and hardcoded sizes, evaluated the 10-large/5-compact requirement (10-row picker cap only, no compact rule, fixed minimums ignoring screen height, no shared breakpoint), and listed the T4 follow-up decisions/actions.

L3. measures-aesthetics T4 implemented (suite 370): pure `PanelSizeRules`, screen-height aware `PresetDialogMetrics` and prompt clamping, all dialogs passing `Verse.UI.screenHeight`, fixed caps/dimensions migrated (`WorkPanelAddTypeWindow` 12→10/5, `WorkTypeDropdownWindow`, `Dialog_SearchableStuff`, `Dialog_AnchorConfig`, `Dialog_EquipmentEditor`, `Dialog_WorkControlDetails`, `Dialog_ZoneManager`, pickers/scope picker/ZonePicker). Tests `TestPanelSizeRules`, `TestPickerWindowScreenHeightMetrics`, `TestPanelSizeMigrationGuards` written first (RED compile/overload failures) then GREEN; build 0/0, localization 0/0. Runtime 1x/2x check remains in measures-aesthetics T7.
