---
title: schedule-focus
owner: TBD
sources:
  - docs/reference/schedule-focus.md
verified: 9ba4402
status: stale
---

# Schedule focus reference

Last reviewed: **2026-12-21** (rounds 22-35: zone permissions/preview/interactions, camera wheel, safe-zone threat gating/logging, Work Control zone paint feedback and scrollable picker without default selection, live-area zone identity, per-save safe zones, and Round 35 zone create default naming, rename focus, delete reassign disable, strict threat gating/diagnostics and picker sizing; Round 36: picker standard, rename keys, calm restore and comfort scoring; Round 37: safe-zone master switch default off, draft restore/undraft reactivation, Food-first tie-break and remaining pickers; Round 38: switch as global default, per-pawn Inherit/On/Off override and apply-to-all reset).


## Runtime fields

| Location | Field | Meaning |
|---|---|---|
| `PawnWorkOrder` | `workTypeOrder` | Stored base work order; never modified by focus |
| `PawnWorkOrder` | `hourFocusOverrides` | Sparse hour → ordered defNames; up to 8 stored per hour |
| `PawnHourFocusOverride` | `hour` | Local hour, 0–23 |
| `PawnHourFocusOverride` | `workTypeDefNames` | Ordered focus entries (storage cap, 8) |
| `PawnHourFocusOverride` | `source` | Policy provenance |
| `WorkFocusPreset` | `Slots` | 24 lists of up to 8 defNames |

`HourFocusStack.MaxFocus` is the storage cap (8, equal to `MaxPriorityColumns`).
The applied priority count is `OrderedWorkSettings.FocusPriorityColumns`
(`focusPriorityColumns`, default 3, clamped to 1..8 by `HourFocusStack.ClampPriorityColumns`).

## Priority columns and the remaining area

| Rule | Behavior |
|---|---|
| `PriorityColumns(focus, N)` | One slot per configured priority column; missing columns are empty |
| `OverflowFocus(focus, N)` | Stored entries beyond N; kept in the save, ignored until N grows |
| `RemainingWorks(base, focus, N)` | Base order entries not in the prioritized N, in base order |
| `PaintPriority(focus, i, work, N)` | Core rule for painting priority i+1 (an already focused work moves there; clamped to N); kept for the pure tests after the round 24 Focus UI removed its brush, so the editor only adds, drag-reorders and right-click erases |
| `ErasePriority(focus, i, N)` | Removes priority i+1; later priorities shift up |
| `MovePriority(focus, from, to, N)` | Drag-reorders the applied priority rows; moving into an empty row past the end places the entry last; invalid or no-op moves return the normalized applied list untouched |
| `AddPriority(focus, work, N)` | Appends a WorkType to the next free priority row within N; blank, duplicate or full-column requests return the list untouched |
| Reducing N | Never deletes stored entries: only the first N apply; the UI lists the ignored overflow |

The colonist's vanilla work list (`PawnWorkOrder.workTypeOrder`) is never modified by painting,
erasing, dragging, adding, copying, pasting or loading a focus preset.

## Current-hour indicator

`ScheduleRules.HourColor(float hour)` returns a pure `ScheduleHourColor` (R/G/B in 0..1)
interpolated between fixed stops: night blue/violet at 00 and 24, morning orange at 07,
noon yellow at 12, evening orange at 17 and back to blue/violet at 19. Hours wrap across
24 h and `NaN`/infinite input falls back to midnight.

The Schedule UI uses the color as a marker instead of a translucent overlay:
`ScheduleVisuals.DrawCurrentHourBars(cell, hour)` draws 2 px vertical bars on the left and
right cell edges for the current hour in the timetable row and in the Focus hour row.
The old semi-transparent hour overlay and the `?` hint sign are removed; the Schedule info
tooltip now sits on the Schedule title.

## Effective order

```text
valid focus entries in focus order (first N stored entries)
+ base order entries not already emitted
```

`BuildEffectiveOrder` skips entries outside the base list and entries rejected by the availability predicate. The base list is not mutated. The runtime overlay clamps the stored focus to the configured N before building the effective order.

## Application contract

| Event | Behavior |
|---|---|
| Hour boundary | Resolve the entering hour and apply if the effective signature changed |
| No valid focus | Use the base order |
| Focus removed | Restore the base order at the next boundary |
| Missing WorkType | Skip that entry and continue |
| Per tick | No work |
| Current job | Never stopped |
| N reduced | Overflow stored entries are ignored by runtime and UI until N grows |

## Schedule editor components

| Component | Responsibility |
|---|---|
| `ScheduleEditorState` | name and one-shot timetable sanitize per pawn |
| `ScheduleBrush` | assignment brush palette and paint/erase |
| `ScheduleApplyController` | load and save presets |
| `ScheduleEditorView` | Schedule hours (`Horario`) module (`UiPanel`) on top of the Schedule tab mosaic; title, `Load`/`Save` and the assignment brush share one title row through `ScheduleTabMetrics.HoursTitleRow` (`ScheduleHoursTitleSlots`), measured 40-120 px label gutter (labels + `UiSpacing.EllipsisSlack`), flexible hour width, brush swatch 96..240 px wide, timetable drawing and current-hour bars; the inline paint hint label is gone (`OrderedWork.Schedule.Info` stays on the title tooltip) |
| `ScheduleVisuals` | assignment labels and colors, current-hour bars from `ScheduleRules.HourColor`; width-aware `ShortLabel(TimeAssignmentDef, float)` only (round 25 removed the single-argument `ShortLabel(TimeAssignmentDef)` overload) |
| `Dialog_WorkControlDetails.Schedule.cs` | Schedule tab mosaic: hours in its own `UiPanel` on top; Priorities and Remaining split below as two separate `UiPanel` modules (`UiFlex.Columns` 1.35:1); Zone in its own panel |
| `Dialog_WorkControlDetails.Zone.cs` | Pawn-only Zone module inside the Schedule mosaic: two `UiFlex.Columns` 1.15:1 columns — left **Zone** (map selector, per-pawn zone selector for Home/player allowed areas with right-click clear, `Apply to all pawns in map`, missing-area warning), right **Safe zones** (per-pawn 3-state `Inherit default`/`Enabled`/`Disabled` override row with tooltips, then Inherit global effective name list including default Home / Own list override up to 5 zone names; label-only rows reordered with the shared `UiDragState("pawn-safe-zone")`/`UiDragGhost` body-gap ghost plus tooltip, right-click or double-click remove, with an `Add (n/5)` row) |
| `Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (`ZoneManagerMetrics` default 560x540, minimum 460x420, resizable/draggable and non-modal via window flags, `UiPresetDialog.DrawFrame`) with map selector, search+`New`, searchable list built live from the map's Home and player allowed areas (`ZonePolicyRules.BuildZoneList`; technical vanilla areas excluded, red only for an existing zero-cell area, same name allowed on other maps), selected/hovered cell preview (`Area.MarkForDraw`), right-click action FloatMenu and double-click safe-zone toggle, global `Safe zones` name list (default Home when unset, explicit empty preserved; label-only rows with shared `UiDragGhost` body-gap ghost + tooltip, default/red borders, right-click/double-click remove, `Add (n/5)` remains; round 38 adds the global default switch beside Add and the two-phase Apply to all pawns row below it), inline rename, live area color picker, delete and the six action buttons, the minimized designator bar, the vanilla `Dialog_ColorPickerBase` subclass `Dialog_ZoneColorPicker`/`ZoneColorUi`, plus the safe-delete `Dialog_ZoneDeleteConfirm` modal |
| `UiPaintGesture` (`Source/UI/Layout/UiPaintBrush.cs`) | shared paint/erase drag gesture over `UiDragState`/`UiDragPaintGesture` |
| `UiPaintPalette` (`Source/UI/Layout/UiPaintBrush.cs`) | shared brush swatch + float-menu picker |

The scheduler hour grid is the only `UiPaintGesture`/`UiPaintPalette` owner since round 24:
the assignment brush still paints with the left button, resets to Anything with the right
button, paints per drag step and cleans up on `MouseUp` plus outside release through
`UiDragState.CancelIfReleased`. The Focus WorkType brush button and its paint path were
removed; Focus priorities are edited with the `Add work` picker, row drag reorder and
right-click erase.

## UI controls

The Schedule tab mosaic is four `UiPanel` modules: **Schedule hours** on top,
**Priorities** and **Remaining** as separate panels below (1.35:1), then
**Zone** (pawn-only, two columns: left **Zone**, right **Safe zones**). The Priorities panel holds the focused rows plus an actions column
(**priorities | actions**). The actions column is 156 px wide and stacks six full-width
`UiSpacing.ControlHeight` buttons (`Add work`, `Clear hour`, `Save preset`, `Load preset`,
`Clipboard`, `Clear all`), which fit `FocusModuleHeight` 212 (`FocusContentHeight(6, 6)`).
`Add work` is the first button; the Priorities header no longer carries its own Add button
and uses the full width for its title/tooltip.

| Control | Effect |
|---|---|
| Focus header | Title `Focus` (tooltip `OrderedWork.ScheduleFocus.Info`; the explanatory text exists only as a tooltip), hour arrows with the `HH:00` label between them spaced by `UiSpacing.Pad`, then one priority-slots label `{available}/{columns} available slots` (`OrderedWork.ScheduleFocus.AvailableSlots`, format `{0}/{1} available slots`, e.g. `2/3 available slots`); every rect is measured with `UiSpacing.FitLabelWidth` and the arrow/hour/counter block is hidden when it no longer fits |
| Focus hour row | Left click selects the hour; right click clears that hour's focus; the current hour shows the gradient bars; the `Focus` label has the `Info` tooltip |
| Hour arrows (`<` / `>`) | Step the selected hour by one |
| Priority rows | Only filled rows are drawn, numbered `1..N` (`FocusRowNumbers.Priority`, Work tab style) with drag handle, WorkType name, skill level and passion icon over `WorkTypeColorRules.CardFill`; drag a row to reorder priorities; right click removes that entry; hover tooltip `OrderedWork.ScheduleFocus.CellTip` (`Priority {0}: {1} · Drag to reorder · Right click: remove`) plus passion and level |
| `Priorities` title | Tooltip `OrderedWork.ScheduleFocus.PrioritiesTip` (`Drag rows to reorder priorities · Right click a row to remove focus · Right click an hour cell: clear hour`) |
| Priority-slots counter | Single label `{available}/{columns} available slots` (`OrderedWork.ScheduleFocus.AvailableSlots`: format `{0}/{1} available slots`, arguments available and total columns; round 26 removed the separate `used/columns` counter) in the Focus header, drawn at the normal row text size with tooltip `OrderedWork.ScheduleFocus.PrioritySlotsTip` (`Priority slots: {0} of {1} used · {2} available`) |
| `Add work` button | First button in the actions column (full column width, `UiSpacing.ControlHeight`, localized key `OrderedWork.ScheduleFocus.AddWork`); opens the searchable WorkType picker panel (search text, tooltips, skill name+level, passion) for the next priority slot |
| Remaining area | Read-only list of the works done after the prioritized N, numbered continuing the priority list (`FocusRowNumbers.Remaining`: numbering starts at the configured priority column count plus one): number, WorkType name taking the full remaining width, passion icon and skill level only (no skill name), filled with `WorkTypeColorRules.CardFill`; hover tooltip lists position and WorkType name, description, `Level: <n> (<skill label>)`, `Passion`, every relevant skill when the type has more than one, and WorkGivers |
| Overflow notice | Shown when stored focus exceeds N; tooltip lists the ignored entries |
| `Clear hour` | Clears all focus for the selected hour (same as right-clicking its hour cell); enabled only while the hour has focus; tooltip `OrderedWork.ScheduleFocus.ClearHourTip` |
| `Clear all` | Remove all per-pawn focus overrides; requires a second click (`Confirm clear all`) within 5 seconds |
| `Clipboard` | Single button (tooltip `OrderedWork.ScheduleFocus.ClipboardTip`) opening a FloatMenu with `Copy hour` (copy the selected hour's focus into local memory; rejected when empty) and `Paste hour` (validate against the pawn's work list and replace the selected hour's focus) |
| `Save preset` | Save 24 hours × up to 8 focus entries to JSON |
| `Load preset` | Load a preset, validating against the current pawn |

The small preview-of-result ("Visible") strip was removed. Editing needs no apply button:
erase/add/reorder in the Focus editor (and the scheduler's paint/erase) writes the hour
override or timetable immediately, and the runtime applies the new focus at the next hour
boundary.

Round 22 removed the empty priority placeholders and their `CellEmptyTip` key (priorities
show only filled rows) and added the Focus `Clear hour` action and the `PrioritySlotsTip`
tooltip. Round 24 removed the Focus WorkType brush button, its paint path and the inline
hint texts: the keys `OrderedWork.Schedule.PaintHint`, `OrderedWork.ScheduleFocus.PaintHint`,
`OrderedWork.ScheduleFocus.InfoShort` and `OrderedWork.ScheduleFocus.BrushTip` are gone,
`PrioritiesTip`, `Clipboard` and `ClipboardTip` were added, and `CellTip` was reworded
(there is no left-click paint). `OrderedWork.Schedule.BrushTip` remains for the scheduler
assignment brush. The explanatory `Info` text lives only in tooltips now (Focus title,
Focus hour-row label); the priority-slots counter moved from the `Priorities` header into
the freed Focus header space at normal row text size.

Round 25 narrowed the shared picker (`AddTypeRowLayout.MinWindowWidth` 340 /
`MaxWindowWidth` 630, ~30% narrower), moved the `Add work` button (`ScheduleFocus.AddWork`)
to the first actions-column slot and added the localized available-slots wording to the
counter (`ScheduleFocus.AvailableSlots`; EN/ES/ES-LatAm parity). `WorkPanel.WorkTypes.cs` was
split into `.Layout.cs` (`AddTypeRowLayout`) and `.Picker.cs` (`WorkPanelAddTypeWindow`), and
`Dialog_WorkControlDetails.Focus.cs` into `.Rows.cs` (priority/remaining rows and tooltips)
with dead code/unused usings removed; `HourFocusStack.PaintPriority` stays because the pure
tests use it (suite 197 at that point).

Round 26 (`dda4fa7`) keeps only the single `{available}/{columns} available slots` label in
the Focus header (the separate `used/columns` counter is gone) and moves the Schedule hours
`Load`/`Save` buttons and assignment brush onto the title row beside the `Schedule` title
(`ScheduleHoursTitleSlots` / `ScheduleTabMetrics.HoursTitleRow`); the hours module height
drops from 164 to 136 px. The parent dialog dimensions are now derived from those metrics:
`DefaultWindowWidth` 1100, `DefaultWindowHeight` 692, `MinWindowWidth` 940,
`MinWindowHeight` 560, with `WindowContentWidth`/`WindowContentHeight` and
`WindowViewportWidth`/`WindowViewportHeight` helpers; the window stays resizable and
draggable. Round 26 also added `TestScheduleHoursTitleRow` and `TestWorkPanelUnableSectionHeight`
(suite 199), and the preset dialog standardization added four `PresetDialog*` tests (suite
203).

The Focus picker is the shared `WorkPanelAddTypeWindow`: it measures the real content row
and clamps its width to 340..630 (`AddTypeRowLayout.WindowWidth`), additionally capped by
the available screen width minus `ScreenMargin` 16 px on each side (`MaxWindowWidthForScreen`),
reserves the scrollbar gutter (`WorkGridScrollView.Thickness`) only when more than 12 rows
can overflow, fits its height to the visible 28 px rows (no forced vertical scrollbar) and
keeps the title-safe background (panel fill starts below the title bar); labels still elide
only at the width cap (`TextWidth`/`IconX`). The Schedule tab panel sizes are pixel constants in `ScheduleTabMetrics`: hours 136, Focus
212, Zone minimum 160 with 148 content, gaps 8 (`UiSpacing.Small`), minimum content
860x524 (`MinContentHeight`), default content height 544 (524 + the 20 px scroll gutter),
which fits the default 1100x692 window without scrolling; the minimum window is 940x560
(shorter windows scroll the Schedule tab). The Schedule hours title shares one row with
`Load`/`Save` and the brush (`ScheduleTabMetrics.HoursTitleRow`, title yields/elides first,
then the brush drops, then the buttons when the row is too narrow); the row label gutter is
measured and clamped to 40-120 px (`MeasureLabelColumn`, including the 13 px ellipsis slack),
and the 24 hour cells share the remaining width proportionally.

## Zone module (Details, Phase A)

- The `a61f614` two-panel **Map zones** / **Assignment** layout was replaced in `e71c2cb`:
  global zone management moved to the dedicated `Dialog_ZoneManager` window (see below) and
  the Schedule tab **Zone** module keeps only pawn-specific data.
- Left column **Zone** (`UiFlex.Columns` 1.15:1): bold `Zone` title with the tooltip that
  global zone management lives in the Zone Manager, map selector button, zone selector
  (color swatch plus area label, or `Unrestricted` when empty; left click opens a FloatMenu
  with `Clear restriction` and only assignable Home/player allowed areas; right click on the
  selector clears the restriction), the one-shot `Apply to all pawns in map` button and the
  missing-area warning (the saved reference is preserved). There is no `Unrestricted`
  button, list, search or create/rename/delete control here.
- Right column **Safe zones**: per-pawn safe-zone configuration (see Safe zone assigner below):
  a 3-state toggle row `Inherit default` / `Enabled` / `Disabled` (round 38 S46, check mark on the
  active choice, buttons disabled without an entry; `Inherit default` tooltip interpolates the
  current global On/Off default, while Enabled/Disabled keep the explicit choice regardless of
  the global switch) sits above the list mode. `Inherit global` displays the save's effective
  safe-zone name list (default `[Home]` when unset, an
  explicit stored empty list stays empty) read-only; `Own list` shows label-only rows up to
  5 zone names with no per-row up/down/remove buttons: reorder uses the shared
  `UiDragState("pawn-safe-zone")`/`UiDragGhost` body-gap ghost plus tooltip and
  `UiDragState.DragThreshold`, and right-click or double-click removes; the `Add (n/5)` row
  is kept (Home and allowed areas of the current map come from `SafeZoneCandidates`).
- `PawnZoneBinding` keeps `mapUniqueId`/`areaId`/`areaUniqueId`/`areaLabel`/`unrestricted`/
  `source` and adds the additive `zoneKey` (empty on legacy saves). `ResolveArea` prefers the
  saved binding's live area `ID`/`GetUniqueLoadID()` first, then a non-empty `zoneKey`
  matched as a zone name or migrated through the legacy definition key (`ResolveBindingZoneLabel`),
  then the saved label as the last fallback.

## Zone Manager window

- `Dialog_ZoneManager` (`Source/UI/Dialogs/Dialog_ZoneManager.cs`, round 29 `814a511`,
  title-safe `UiPresetDialog.DrawFrame`) opens from the Work Control top-bar **Zones** button
  (`OrderedWork.Zone.Open`/`OpenTip`, next to Equipment and still shown when the equipment
  system is disabled) and from the fourth action button **Zones** in the Details Equipment
  tab (preselecting the pawn's map).
- Window: `ZoneManagerMetrics` sets the default size 560x540 and minimum 460x420, 28 px rows
  with a 6 px gap, an 18 px swatch, 64 px inline buttons and a 440x96 minimized bar. The
  window is resizeable and draggable with `absorbInputAroundWindow`, `forcePause`,
  `preventCameraMotion` and `focusWhenOpened` all off, so camera pan/zoom and time keys keep
  working. `PreOpen` clears `GUI.FocusControl(null)` and sets the vanilla
  `Window.resizer.minWindowSize` through reflection (with a rect clamp fallback); Esc cancels
  the designator instead of the window while minimized.
- Layout, top to bottom: map row (`Map` label + map FloatMenu button), search row (search
  field + `New`), searchable zone list, global **Safe zones** section whose height
  follows its entry count (`ZoneManagerMetrics.SafeZoneSectionHeightFor`), then the six
  actions in one row when the content is at least 488 px wide (`ActionButtonMinWidth` 78 ×
  6 + `ActionGap` 4 × 5) and two rows of three otherwise: `Rename`, `Color`, `Delete` / `Expand`, `Reduce`, `Invert`.
- Search + `New`: the search box doubles as the new-zone name and filters the list by label
  or key (round 35 S31). With empty text `New` stays enabled and creates the next free
  vanilla-style default name `Area N` by scanning the current map's allowed-area labels
  (`ZonePolicyRules.CanCreateZoneArea`/`NextDefaultAreaName`,
  `ZoneAssignmentService.DefaultAreaName`); with entered text the zone is created with that
  name when it is free on the current map (`ZoneAssignmentService.TryCreateZoneArea`/
  `IsAreaLabelAvailable`, pure `ZonePolicyRules.IsAreaLabelAvailable`). The `New` tooltip
  explains both paths (`OrderedWork.Zone.NewTip`); disabled tooltips name the reason and
  failures show a transient rejection message. The same name may exist on other maps:
  duplicates are checked only within the current map.
- The list is built live from **Home and player-created allowed areas** of the selected map
  only (`ZoneAssignmentService.DescribeMapAreas`/`CollectMapAreas` filters
  `areaManager.AllAreas` to `Area_Allowed`/`Area_Home` plus the Home fallback;
  `ZonePolicyRules.BuildZoneList` keeps only `ZoneAreaKind.Allowed`/`Home` via
  `IsImportantArea`, sorted by label, unique id and area id with `area:<uniqueLoadId>` (or
  `area:<areaId>`) keys and `#` suffixes on collisions). Technical vanilla areas
  (`BuildRoof`, `NoRoof`, `SnowOrSandClear`, `PollutionClear`, etc.) are excluded from the
  list and never assignable to pawns or safe zones; a separate optional view is deferred.
  Global zone definitions no longer drive the list (this fixes areas such as `Area 2`/`Area 3`
  being hidden or blocked by stale definitions); `ZoneListEntry.Kind` is filled through
  `NormalizeAreaKind`, and a row is drawn red (`UiColors.ConfirmDanger`) only when the area
  exists with zero cells (`ZonePolicyRules.IsZoneEmpty`).
- Selecting a row or hovering a row (including safe-zone rows) previews that area's cells
  on the map through `Area.MarkForDraw` (the selected area stays previewed while the list
  is drawn and is reset each frame).
- Zone list rows show a color swatch, ellipsized label, used-by pawn count (saved bindings
  plus live map restrictions) and hover/selected border. The tooltip adds the area size in
  cells (`OrderedWork.Zone.Manager.AreaSizeTip`) when the entry has an area, or the
  missing-area message when it does not. Clicking a row only selects it (`Selecting never
  assigns it to a pawn` tooltip). Right-click opens a `FloatMenu` with every applicable
  action (Rename/Color/Delete when the kind allows them, Expand/Reduce/Invert, `Make safe
  zone`/`Remove safe zone`, and `Assign to all pawns in map`); double-click toggles the
  zone's safe-zone membership (promoting an allowed area first when needed).
- Inline rename edits the label in the row (24 px field plus Save/Cancel buttons reaching the
  row edges, no separate name label); `RenameArea` renames the actual `Area_Allowed` on its
  map (`SetLabel`), checking duplicates only on that map and updating stored binding labels
  and the stored safe-zone name (`SafeZoneStore.RenameName`) so name resolution keeps
  working. Starting a rename focuses the inline text field immediately
  (`GUI.SetNextControlName`/`GUI.FocusControl` with a pending-focus flag, round 35 S33), so
  typing needs no extra click. Keyboard handling is pure and focus-scoped (round 36 S38):
  Enter/KeypadEnter accepts the rename and Esc (or the vanilla Cancel key) cancels it only
  while the rename field owns focus (`UiPresetDialog.PresetInlineEditKey`,
  `UiPresetDialog.InlineEditKey(keyDown, focused, acceptKey, cancelKey)`,
  `UiPresetDialog.CancelKeyCancelsInlineEdit(editing, focused)`,
  `Dialog_ZoneManager.IsInlineRenameFocused`/`HandleInlineRenameShortcut`/`CancelInlineRename`/
  `ResolveInlineRenameArea`); when the field has lost focus Esc keeps the window's normal
  cancel behavior and the field tooltip `OrderedWork.Zone.Manager.RenameKeysTip` reads
  `Enter saves the rename; Esc cancels it.` (EN/ES/ES-LatAm). `UiSearchField.ShouldHandleCancel`
  makes the search field yield Esc whenever another named control (the rename field) owns
  keyboard focus, so clearing the search no longer cancels the rename. Zone permissions are
  kind-based (`ZonePolicyRules.CanRenameZone`,
  `CanDeleteZone`, `CanColorZone`, `CanUseAreaActions`): allowed areas allow rename, color,
  delete, expand, reduce and invert; Home allows only expand, reduce and invert (it cannot
  be renamed, deleted or recolored). Vanilla allowed areas such as `Area 1` need no
  promotion: every allowed area is a first-class zone; Delete is available only for allowed
  areas; Home names are reserved.
- `Color` and a click on the row swatch both open `Dialog_ZoneColorPicker`, a
  `Dialog_ColorPickerBase` subclass with the vanilla HSV wheel and the 8-color palette
  (`ZoneColorUi.PaletteColors` from `ZonePolicyRules.ColorPalette`, no darklight or
  temperature bar). The picker starts from the live `area.Color` and saving writes
  `ZoneAssignmentService.SetAreaColor` (`Area_Allowed.SetColor`) directly, so colors stay
  bidirectional with vanilla area editing (`Dialog_ManageAreas`). The panel row, the zone
  column cell and every preview always read the live `area.Color` (never a stored
  definition color). Home is never recolorable (`CanColorZone`).
- `Expand`/`Reduce` do not close the window: they select the vanilla area designators for
  the zone's area when `CanUseAreaActions` is true (allowed or Home area on the current map
  by reference or `uniqueID`). Allowed areas set the public
  `Designator_AreaAllowed.selectedArea` directly and create
  `Designator_AreaAllowedExpand`/`Designator_AreaAllowedClear`; Home clears `selectedArea`
  and creates `Designator_AreaHomeExpand`/`Designator_AreaHomeClear`. The window verifies
  `Find.DesignatorManager.SelectedDesignator` by reference, minimizes to the 440x96 status
  bar and restores the saved rect when the pooled designator ends (right-click or Esc ends
  the designator). `Invert` also requires the current map (`TryInvertArea`), calls
  `Area.Invert()` and `MarkForDraw()` for allowed or Home areas, and keeps the window open
  with refreshed area data. Disabled states explain themselves through tooltips (no
  selection, missing area, not the current map).
- `Delete` opens `Dialog_ZoneDeleteConfirm` (same file) which lists affected pawns, lets the
  player reassign them to `Unrestricted` or another zone, and runs `DeleteAreaSafe` before
  deleting the actual `Area` (`Area.Delete`); `DeleteAreaSafe` requires an `Area_Allowed` and
  no definition store is touched. With zero affected pawns the reassign selector stays
  visible but disabled (`ZonePolicyRules.CanReassignOnDelete`, round 35 S32) with the
  `OrderedWork.Zone.ReassignDisabledTip` tooltip.
- Global zone data: `ZoneDefinitionStore` is retired to a read-only legacy cache
  (`Config/OrderedWork/zones/*.json`, `AtomicJsonRecordStore`, schema 1, fields `Key`,
  `Label`, `ColorHex`, `ModifiedUtc`; 250-tick `LoadCached` cache). Nothing writes new
  definitions; the store only feeds `LegacyKeyToNameMap()` for schema 1/2 safe-zone and
  per-pawn `zoneKey` migration. Live map areas are the only zone identity.

## Safe zone assigner (Phase B)

- Stored list (Round 34 S27, Round 35 S34): the safe-zone list lives in the save's
  `OrderedWorkGameComponent` (`safeZoneNames` list plus `safeZoneNamesInitialized` flag,
  scribed with `Scribe_Collections`/`Scribe_Values`), not in a shared file, so different
  saves no longer share the list; `SafeZoneStore` reads and writes only that component. It
  holds one ordered list of up to 5 logical zone names, normalized on load and save (trimmed,
  deduped case-insensitively, capped at 5, first casing/order kept, `home`/`Home`
  canonicalized to `Home`; `SafeZoneRules.NormalizeNames`) with an in-memory
  `SafeZoneStore.Version` that increments on `SaveNames` and migration. The legacy shared
  file `Config/OrderedWork/safe-zones.json` (schema 3 `Names[]`, schema 2 `Maps[] { MapName,
  Entries[] }`, schema 1 `Entries[]` keys) is read-only: `SafeZoneStore.EnsureInitialized`
  reads it once per save while `safeZoneNamesInitialized` is false and copies the resolved
  names into the component (`SafeZoneRules.ResolveSavedNames`; legacy schemas migrate through
  `SafeZoneRules.MigrateLegacyNames`/`MigrateMapLists` with
  `ZoneDefinitionStore.LegacyKeyToNameMap`, legacy definition key → label, `home` → `Home`,
  unknown key kept as-is), then sets the flag so the migration never repeats and later saves
  never see another save's names. An unset list resolves to the default `[Home]`
  (`SafeZoneRules.EffectiveNames`/`DefaultNames`, `SafeZoneStore.CopyEffectiveNames`); an
  explicit stored empty list stays empty. `SafeZoneStore.RenameName` follows an area rename
  and writes only when the old name was stored. Names are resolved on the current map by
  trimmed case-insensitive area label (`SafeZoneRules.MatchesAreaName`,
  `ZoneAssignmentService.ResolveSafeZoneArea`; the reserved Home name/key also matches the
  map's `Area_Home`); technical vanilla areas are never offered or resolved.
- Per-pawn override: `PawnWorkOrder.safeZoneMode` (`Inherit` default / `Own`) and
  `safeZoneKeys` (max 5 normalized zone names, additive Scribe fields). `Inherit` uses the
  save's effective safe-zone name list (default Home when unset); `Own` replaces it with the
  pawn's own name list. Per-pawn `Own` names are unchanged by Round 35 and stay in the save. Policy schema is now 5 (`PawnWorkOrder.CurrentPolicySchemaVersion`); older
  pawn records migrate `safeZoneKeys` from legacy definition keys to zone names once and then
  normalize through `PolicyValidation.NormalizeSafeZoneNames`. Round 38 S46 adds the additive
  scribed `PawnWorkOrder.safeZoneEnabledOverride` (`SafeZoneEnabledOverride` enum `Inherit`
  default / `On` / `Off`, normalized by `SafeZoneRules.NormalizeEnabledOverride`):
  `SafeZoneRules.IsEnabled(globalDefault, pawnOverride)` resolves the effective enabled state
  as the explicit override unless `Inherit` → the global setting, so an explicit `On` works
  even with the global off and explicit choices persist across global toggles. Only the
  explicit apply-to-all action resets overrides (`ShouldResetOverrideForApplyToAll`).
- Weights: `OrderedWorkSettings.safeZoneDangerWeight` 40, `safeZoneTemperatureWeight` 25,
  `safeZoneEnvironmentWeight` 15, `safeZoneDistanceWeight` 20 and (round 36 S40)
  `safeZoneComfortWeight` 15 (`SafeZoneWeights.DefaultComfort`), each clamped 0..100 by
  `SafeZoneWeights.Clamp`/`Clamped(danger, temperature, environment, distance, comfort)` and
  read through `OrderedWorkSettings.CurrentSafeZoneWeights`. `SafeZoneWeights.Total` is now
  `BaseTotal` (danger + temperature + environment + distance) plus comfort = 115 by default;
  the legacy four-component `WeightedScore(danger, temperature, environment, distance, ...)`
  overload keeps dividing by `BaseTotal` so callers without comfort input keep their scores.
- Pure rules (`SafeZoneRules`): normalized 0..1 component scores, `WeightedScore` divided by
  the weight total (all-zero weights return the external bonus), `IsSafe` = score ≥ 0.5 and
  danger ≥ 0.5 and never true for a candidate with `EnemyInside`, `Select` keeps a safe
  current zone, otherwise picks the highest score and falls back to `BestScore` or
  `KeepCurrent` (`SafeZoneFallbackPolicy`). Round 36 S40 adds `Comfort`/`Food`/`EnemyInside`
  to `SafeZoneCandidate`: the five-component `WeightedScore(..., comfort, weights,
  externalBonus, enemyInside)` divides by the full total (115 by default) and multiplies the
  score by `EnemyInsideScoreMultiplier` 0.25 when an enemy is inside the area.
  `ComfortScore(cells, buildings, items, food, beds)` = 0.30 × cells/120 + 0.25 ×
  buildings/12 + 0.15 × items/24 + 0.20 × `FoodScore(food, 24)` + 0.10 × beds/6 (each term
  clamped 0..1, monotonic in every count; `DefaultAreaCapacity` 120, `DefaultBuildingCapacity`
  12, `DefaultItemCapacity` 24, `DefaultFoodCapacity` 24, `DefaultBedCapacity` 6). `Select`
  breaks an equal score (`ScoreTieEpsilon` 0.0001) by higher Food, then higher Comfort, then
  list order (round 37 S43 changed the order to Food first). Round 36 S39 adds calm/memory rules: `IsCalmTransition(initialized,
  previousThreatPresent, currentThreatPresent)` (falling edge only),
  `ShouldRememberPreviousArea(hasMemory)` (first assignment only),
  `ShouldRestoreRememberedArea(hasMemory, threatPresent)` (calm only) and
  `ResolveRestoreTarget(hadArea, areaResolved)` returning `SafeZoneRestoreTarget`
  `Area`/`Unrestricted`/`MissingArea`. `CanAutoAssign` requires an undrafted, spawned,
  non-prisoner, non-world free colonist without a mental state; `ShouldSkipDraft` mirrors
  the draft skip. `SafeZoneDecision` reports `CurrentMatched`/`CurrentSafe`, and `ShouldAssign`
  requires a genuine threat need for every automatic case: with no candidate list or no threat
  need it returns false; a matched safe current zone is a no-op; a matched unsafe current
  zone falls back only when a real threat need exists (`SafeZoneService.ThreatPresent` from
  the fresh threat snapshot, or an explicit `SafeZoneApi.ApplySafeZone` call passing
  `explicitApply`), and a pawn with no current safe-zone match only enters a safe zone with
  that same threat need, so calm periodic/load checks never reassign pawns in bulk.
  Round 37/38 switch and draft rules: `IsEnabled(masterEnabled, pawnEnabled = true)` (combined
  master and already-resolved pawn flag), `NormalizeEnabledOverride`,
  `IsEnabled(globalDefault, pawnOverride)`, `ShouldResetOverrideForApplyToAll`,
  `ShouldRestoreForDraft(masterEnabled, drafted, hasMemory)`,
  `ShouldReactivateAfterDraft(masterEnabled, drafted, hasMemory, threatPresent)` and
  `ShouldClearMemoryAfterRestore(draftRestore)` (calm clears, draft restore keeps the memory).
  Name-list helpers: `NormalizeNames`/`EffectiveNames`/`DefaultNames`/`ContainsName`,
  `ToggleName` (present names removed, missing names appended up to the 5-zone cap, order and
  normalization preserved), `RenameName`, `MatchesAreaName`, `IsHomeKey`/`HomeName`/`HomeKey`,
  `MigrateLegacyNames`/`MigrateMapLists`/`ResolveLegacyName`. `ResolveEntryState(hasArea,
  cellCount)` returns `Ok`/`MissingZone` (no area with that name on this map)/`NoSpace`
  (area exists with zero cells).
- Service (`SafeZoneService`): candidate lists come from the resolved named areas of the
  current map (`SafeZoneRules.EffectiveNames` + `ZoneAssignmentService.ResolveSafeZoneArea`,
  names absent from the map skipped). `SafeZoneTrigger` kinds `Manual`, `Draft`/`Undraft`,
  `Threat`/`ThreatChanged`/`HostileChange`, `MapChange`/`MapChanged`, `Spawn`/`Spawned`,
  `Load`/`Loaded`, `Periodic`; public `SafeZoneTriggers.Notify(kind, map?)`. Threat
  snapshots are cached per map (`ConditionalWeakTable<Map, …>`). Round 35 S35 tightened
  `BuildThreatPoints` to live hostile enemy pawns and manhunter pawns only (weights 1.5/1.0;
  `SafeZoneRules.IsRealThreat` requires a spawned, non-dead pawn; map fires and non-pawn
  colony-hostile attack targets no longer count), invalidates the snapshot on every trigger
  (`HandleTrigger` → `InvalidateThreatSnapshot`, so a previous window's points never leak
  into calm periods), rebuilds stale snapshots through the TTL/tick sanity check
  (`SafeZoneRules.IsThreatSnapshotFresh`), and forces a rebuild on explicit apply
  (`EvaluateInternal(pawn, true)`/`ApplySafeZone`). Zone danger samples up to 16 cells and
  counts threats inside the area or within 12 cells.
  Temperature compares sampled cells with `GenTemperature.ComfortableTemperatureRange(pawn)`,
  environment blends roof (0.4), light (0.3) and standable terrain (0.3), and distance uses
  the nearest sampled cell. External rule bonuses are clamped to -1..1 through `SafeZoneApi`.
  `ShouldApply` (round 29, tightened in Round 32) only applies when `SafeZoneRules.ShouldAssign`
  allows it, using `ThreatPresent || explicitApply` so `SafeZoneApi.ApplySafeZone` still
  applies explicitly. `IsEligiblePawn` also rejects downed pawns (alongside dead,
  drafted/mental/world/caravan/ineligible pawns). Round 37/38 gating: `MasterEnabled` reads
  `OrderedWorkSettings.safeZonesEnabled` (default off) and `IsPawnEnabled(entry)` resolves
  `SafeZoneRules.IsEnabled(MasterEnabled, entry.safeZoneEnabledOverride)`. `HandleTrigger`
  skips everything (logging `trigger=… disabled=true reason=global_default`) only when the
  global is off and `HasExplicitEnabledOverride()` finds no pawn with an explicit `On`
  override; otherwise it runs and each pawn with effective enabled false is skipped with
  `skip=disabled` (`SafeZoneEvaluation.Disabled = true`; `Evaluate`/`ApplySafeZone` no longer
  early-return on the switch, and explicit apply on a disabled pawn logs `skip=disabled
  source=explicit`). `SafeZoneService.HasPawnOverrides()` and `ResetAllPawnOverrides()` back
  the Zone Manager apply-to-all action. Draft restore runs before the eligibility check for an
  effectively enabled drafted pawn with a remembered area (`ShouldRestoreForDraft`):
  `RestorePawn(..., draftRestore: true)` restores the remembered area or unrestricted, keeps
  the memory, raises `SafeZoneChanged` with `Restored = true` and logs `trigger=… draft=true
  draft_restore=true … memoryKept=true`; on `Undraft` with a present threat
  `ShouldReactivateAfterDraft` logs `trigger=Undraft reactivate pawn=… remembered=…
  threatNeed=true` before the normal evaluation/apply. Logging runs only when
  `OrderedWorkLogCategory.SafeZone` (bit 128, included in `All`) is enabled in General →
  Diagnostics (`OrderedWork.Config.General.LogSafeZone`); `SafeZoneService` logs `[SafeZone]`
  trigger/evaluate/assign/skip details (pawn, trigger, source, current/target, selection/
  score/fallback/threat flags, eligibility state) plus Round 35 diagnostics: threat counts
  (`threatNeed`/`threats`/`hostile`/`manhunter`), cache age (`cacheTick`/`cacheAge`),
  configured weights (`weights`), candidate scores (`scores`) and the decision inputs, and a
  per-trigger summary (`pawns`/`eligible`/`assigned`/`restored`/`skipped`/`ineligible`/
  `threats`/`hostile`/`manhunter`/`snapshotTick`/`cacheAge`/`threatNeed`).
- Calm detonator and remembered area (round 36 S39): a per-map `MapThreatState`
  (`ConditionalWeakTable<Map, …>`, reset by `SafeZoneService.Reset`) tracks whether the map
  was initialized and whether the previous evaluation saw a threat. A falling edge
  (`SafeZoneRules.IsCalmTransition`) switches the effective trigger to the new
  `SafeZoneTrigger.Calm` (= 8) for that pass. Before the first safe-mode assignment for a
  pawn+map, `RememberPreviousArea` stores the pawn's current
  `playerSettings.AreaRestrictionInPawnCurrentMap` (or `hadArea = false` for unrestricted)
  in the additive `PawnWorkOrder.safeZoneRestore` list of `PawnSafeZoneMemory`
  `{ mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }` (Scribe key
  `safeZoneRestore`, normalized per map by `PolicyValidation.NormalizeSafeZoneMemories`);
  later assignments keep the original record. `threatSeen` is set while a threat is present,
  and only a memory with `threatSeen` restores when the map is calm
  (`SafeZoneRules.ShouldRestoreRememberedArea`), so an explicit calm
  `SafeZoneApi.ApplySafeZone` is not undone by the next periodic tick. `RestorePawn` writes
  the remembered area (`ZoneAssignmentService.ResolveRememberedArea` matches by area ID or
  unique load ID against the live map areas), or `null` (unrestricted) when there was no
  previous area or the remembered area is gone (`SafeZoneRules.ResolveRestoreTarget`), clears
  the memory, raises `SafeZoneChanged` with `Restored = true` and logs `restore from=… to=…
  hadArea=… rememberedArea=… missingArea=… changed=…`. Ineligible pawns keep their memory and
  log `restore_ineligible`; memories are pruned on dead/destroyed pawns
  (`OrderedWorkGameComponent`) and removed maps (`PruneSafeZoneMemories`). Vanilla area
  semantics are mirrored: `Area.Delete` → `AreaManager.Remove` →
  `NotifyEveryoneAreaRemoved` → `Pawn_PlayerSettings.Notify_AreaRemoved` clears the pawn's
  per-map allowed area, so `ZoneAssignmentService.DeleteAreaSafe` neutralizes any remembered
  record for the deleted area (`ClearSafeZoneMemoryForArea`, `hadArea = false`) instead of
  pointing at a dead area. Logs also add `threat_start`, assign `previous`/`remembered` and
  `calm` lines, and candidate scores now include `comfort`/`food`/`enemyInside`.
- Scoring inputs (round 36 S40): per area the service caches `AreaContentStats` inside the
  per-map threat snapshot (`GetAreaContentStats`): cells from `area.TrueCount`, then one pass
  over `map.listerThings.AllThings` (skipping pawns, destroyed things and things outside the
  area) counting buildings, beds (`Building_Bed`), ingestible stacks as food and other
  `ThingCategory.Item` stacks as items. `EnemyInside` is true when any threat point of the
  snapshot lies inside the area. The candidate carries `Comfort`, `Food` and `EnemyInside`
  into `SafeZoneCandidate`, and `SafeZoneRuleContext`/`SafeZoneApi` expose `Comfort`,
  `Food`, `EnemyInside`, `AreaSize`, `BuildingCount`, `ItemCount`, `FoodCount` and
  `BedCount`.
- Application writes `pawn.playerSettings.AreaRestrictionInPawnCurrentMap` only for eligible
  pawns and raises `SafeZoneApi.SafeZoneChanged` when the area actually changes. There is no
  per-frame work: `OrderedWorkGameComponent.GameComponentTick` calls `SafeZoneService.Tick()`
  every 250 ticks (which also detects map signature and draft changes), and `LoadedGame` /
  `StartedNewGame` reset the service and notify `Load` / `Spawn`.
- API (`SafeZoneApi`): `Evaluate(pawn, force)`, `ApplySafeZone(pawn)`, `EffectiveKeys(pawn)`,
  `RegisterRule` / `RegisterEvaluator` (both return an `IDisposable` subscription),
  `UnregisterRule`, `ClearRules` and the `SafeZoneChanged` event with
  `SafeZoneChangedEventArgs { Pawn, Map, OldKey, NewKey, Score, Fallback, Restored }`; rule
  and handler exceptions are logged once. `SafeZoneRuleContext` (round 36 S40) adds `Comfort`,
  `Food`, `EnemyInside`, `AreaSize`, `BuildingCount`, `ItemCount`, `FoodCount` and
  `BedCount` for external rules.
- UI: the Zone Manager **Safe zones** section is the save's ordered list shared by all maps,
  sizes its height to the entry count (`ZoneManagerMetrics.SafeZoneSectionHeightFor`, max 5
  rows) and lists the effective global names (default Home when unset; explicit empty stays
  empty). Each 20 px row is hover-only (no checkbox, no selected state) with a single label
  and a default border when the named zone resolves to an area on the current map or a red
  `UiColors.SafeZoneInvalid` border when it is missing there; the tooltip names the missing
  zone (`SafeZoneStateMissingZone`: `Missing zone: no area named "{0}" exists on this map.`)
  and hovering previews the resolved area on the map through `Area.MarkForDraw`. There are no
  per-row picker or remove buttons: rows reorder through the shared
  `UiDragState("safe-zone")`/`UiDragGhost` body-gap ghost with the dragged row label and
  tooltip (`UiDragState.DragThreshold`), and right-click or double-click removes; hovering or
  dragging a row blocks parent window dragging (`blockWindowDrag`, `draggable =
  !blockWindowDrag`). The `Add (n/5)` row remains and opens a FloatMenu with Home when
  missing plus the allowed areas of the current map (`SafeZoneCandidates`); technical vanilla
  areas are never offered. The section cache refreshes on store-version changes and map
  switches (`EnsureSafeZoneEntries`). Its tooltip shows the stored name and state detail
  (`SafeZoneStateOk`/`SafeZoneStateMissingZone`/`SafeZoneStateNoSpace`).
  Round 38 adds the safe-zone control area: the global **Enable safe zones: On/Off** switch
  sits beside `Add (n/5)` (`OrderedWork.Zone.Manager.SafeZonesDefaultLabel`,
  `SafeZonesSwitchOn`/`Off`/`SwitchTip`, green `UiColors.SelectionGreen` tint while on;
  toggling writes `OrderedWorkMod.Settings.safeZonesEnabled` and notifies
  `SafeZoneTrigger.Manual` for the selected map) and an **Apply to all pawns** row sits below
  it (two-phase confirm within `SafeZoneApplyAllConfirmSeconds` 5 seconds, red
  `UiColors.ConfirmDanger` tint while armed, enabled only while `HasPawnOverrides()` or armed,
  tooltip `SafeZonesApplyAllNone` otherwise; confirming calls `ResetAllPawnOverrides()`, notifies
  the service and reports the reset count). `ZoneManagerMetrics.SafeZoneControlsHeight`
  reserves both 20 px control rows. The Details Zone tab shows the per-pawn 3-state override
  (`Inherit default`/`Enabled`/`Disabled`, tooltips `OrderedWork.Zone.SafeZones.InheritDefaultTip`
  interpolating the current global On/Off value, `EnabledTip`/`DisabledTip`), then the list
  override (`Inherit global` reads the same effective name list/empty state; `Own list` rows
  are label-only with the shared body-gap ghost reorder, right-click or double-click remove,
  plus `Add (n/5)`); changing the override normalizes the value and notifies the service for
  the pawn's map. Mod Settings → General → **Safe zones** holds the bound checkbox `Enable
  safe zones (global default)` (`safeZonesEnabled`, default off, notifies the service on
  change) and the five weight sliders (danger, temperature, environment, comfort and
  distance).
- Pure test coverage: `TestSafeZoneWeights`, `TestSafeZoneWeightedScore`,
  `TestSafeZoneScoreHelpers`, `TestSafeZoneSelectionKeepsSafeCurrent`,
  `TestSafeZoneSelectionBestAndTieBreak`, `TestSafeZoneSelectionFallback`,
  `TestSafeZoneGuards`, `TestSafeZoneEffectiveList`, `TestSafeZoneKeyNormalization` (suite 222
  at `e666693`), plus round 29 `TestSafeZoneMapStorage`, `TestSafeZoneEntryState`,
  `TestSafeZoneAssignmentDecision` and `TestSafeZoneSelectionStableAfterSwitch` (suite 229 at
  `bc9dcd4`), plus Round 31 `TestZoneTechnicalFilter`, `TestWorkControlZoneColumnDefault` and
  `TestSafeZoneHomeDefault` (suite 234 at `425ef4a`), plus Round 32 `TestZonePermissions`,
  `TestZoneEmptyState`, `TestSafeZoneToggle` and `TestSafeZoneLogCategory` and Round 33
  `TestWorkControlZoneColumnPaintRowHit`/`TestWorkControlZonePaintTraversal` and
  `TestZonePickerSearch` (suite 241 at `60c22ed`), plus Round 34 `TestZoneLegacyBindingLabel`,
  `TestZoneAreaList`, `TestZoneAreaLabelRules`, `TestZoneColorSourceLive`,
  `TestSafeZoneNameResolution`, `TestSafeZoneRenameName` and `TestZonePickerSelection`
  (suite 246 at `f06e2cb`), plus Round 35 `TestZoneDefaultAreaName`,
  `TestZoneCreateAvailability`, `TestZoneDeleteReassignState`, `TestSafeZonePerSaveMigration`,
  `TestSafeZoneThreatRules` and `TestZonePickerWindowHeight` (suite 252 at `e5097ab`), plus
  Round 36 `TestSafeZoneComfortScore`, `TestSafeZoneComfortTieBreak`,
  `TestSafeZoneCalmRestoreRules` and `TestSafeZoneEnemyInsideRules` (suite 258 at
  `a490e1b`), plus Round 37 `TestSafeZoneMasterSwitch`, `TestSafeZoneDraftRestoreRules`
  and `TestMigratedPickerMetrics` (suite 261 at `5696f71`) and Round 38
  `TestSafeZoneEnabledOverrideRules`, `TestSafeZoneOverridePersistence` and
  `TestSafeZoneApplyToAllRule` (suite 264 at `da46410`), with
  `TestZoneDefinitionKeyAndColor`, `TestSafeZoneEffectiveList`,
  `TestSafeZoneKeyNormalization`, `TestSafeZoneMapStorage`, `TestSafeZoneHomeDefault`,
  `TestSafeZoneEntryState` and `TestSafeZoneToggle` updated for names.

## Files

| Path | Role |
|---|---|
| `Source/OrderedWork.Core/HourFocusStack.cs` | Pure normalization, column partitioning, remaining list, `PaintPriority` (kept for pure tests)/`ErasePriority`, `MovePriority`/`AddPriority` and effective order |
| `Source/OrderedWork.Core/ScheduleRules.cs` | Pure 24-hour slot sanitize rules and `ScheduleHourColor`/`HourColor` gradient |
| `Source/Config/WorkFocusPreset.cs` | Portable 24-hour preset model (storage cap 8) |
| `Source/Config/WorkFocusPresetStore.cs` | Atomic JSON store |
| `Source/Services/HourFocusService.cs` | Hour-boundary runtime overlay clamped to the configured N |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.cs` | Focus editor state, hour row, Focus header (measured title, hour arrows, `HH:00`, single `available/columns available slots` label), Priorities/Remaining module composition and actions column (`Add work` first) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Rows.cs` | Priority rows and remaining rows plus their tooltips |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Actions.cs` | Right-click erase (`EraseFocusPriority`), `MovePriority`/`AddPriority`, searchable picker over the pawn's work list, copy/paste hour for the Clipboard menu, two-phase clear |
| `Source/UI/Dialogs/ScheduleVisuals.cs` | Assignment labels/colors and current-hour bars; width-aware `ShortLabel(TimeAssignmentDef, float)` only (single-argument overload removed in round 25) |
| `Source/UI/Dialogs/Dialog_WorkControlDetails.Focus.Presets.cs` | Preset capture/apply |
| `Source/UI/Layout/UiPaintBrush.cs` | Shared paint gesture and brush palette (round 24: only the scheduler assignment brush uses them) |
| `Source/UI/Dialogs/Dialog_FocusPreset.cs` | Preset load/save dialog on the shared `UiPresetDialog` (measured compact size, title-safe frame, row hints, double-click/Enter/Esc, delete confirm bar, empty state) |
| `Source/UI/Dialogs/Dialog_ZoneManager.cs` | `Dialog_ZoneManager` window (map selector, search+New with empty-text `Area N` default naming, live Home/player allowed-area list, the save's Safe zones name section with default Home and label-only drag-ghost/right-click rows, auto-focused inline rename, action buttons, minimized designator bar), `Dialog_ZoneColorPicker`/`ZoneColorUi` (vanilla `Dialog_ColorPickerBase` subclass) and `Dialog_ZoneDeleteConfirm` (reassign selector disabled with zero affected pawns) |
| `Source/OrderedWork.Core/ZonePolicyRules.cs` | Pure zone rules: `CanCreateZoneArea`/`NextDefaultAreaName` (Area N default naming), `CanReassignOnDelete` (safe-delete selector disable), legacy `ZoneDefinition` (read only for migration), `ZoneAreaKind`/`ZoneAreaInfo` (`Allowed`/`Home`/`Technical`), `IsImportantArea`, `IsValidAreaLabel`, per-map `IsAreaLabelAvailable`, per-kind permissions (`CanRenameZone`/`CanDeleteZone`/`CanColorZone`/`CanUseAreaActions`), `ZoneListEntry` + `BuildZoneList`/`FindListEntry`/`AreaEntryKey`/`IsZoneEmpty` (live Home and player allowed areas only, technical excluded, sorted by label/unique id/area id, red only for existing zero-cell areas), color hex formatting, `ZoneColumnCell`/`ColumnCellForArea` helpers (live area label and color), `ZonePickerMatches`, `ZonePickerSelection`, `ResolveBindingZoneLabel`, area id/unique id/key matching, binding upsert, effective target, bulk assign, used-by count, affected pawns and safe-delete reassignment |
| `Source/OrderedWork.Core/SafeZoneRules.cs` | Pure safe-zone evaluator: `SafeZoneMode`/`SafeZoneEnabledOverride`/`SafeZoneEntry`/`SafeZoneMapList` (legacy read-only migration shapes)/`SafeZoneEntryState`/`SafeZoneRestoreTarget`/`SafeZoneWeights`/`SafeZoneCandidate`/`SafeZoneDecision`, switch/override/draft rules (`IsEnabled`, `NormalizeEnabledOverride`, `ShouldResetOverrideForApplyToAll`, `ShouldRestoreForDraft`, `ShouldReactivateAfterDraft`, `ShouldClearMemoryAfterRestore`), name normalization (max 5, `Home` canonical), `EffectiveNames`/`DefaultNames`/`ContainsName`/`ToggleName`/`RenameName`/`MatchesAreaName`, legacy migrations (`MigrateLegacyNames`/`MigrateMapLists`/`ResolveLegacyName`), reserved `HomeKey`/`HomeName`/`IsHomeKey`, threat-gated `ShouldAssign`, weighted score (legacy 4-component overload over `BaseTotal` and the 5-component overload with comfort/enemy-inside penalty), safe threshold, selection with score → food → comfort → list-order tie-break and fallback, draft/map guards, `ResolveEntryState`, calm/memory rules (`IsCalmTransition`/`ShouldRememberPreviousArea`/`ShouldRestoreRememberedArea`/`ResolveRestoreTarget`), danger/temperature/distance/environment score helpers and `ComfortScore`/`FoodScore` |
| `Source/Config/ZoneDefinitionStore.cs` | Read-only legacy zone definition cache (`Config/OrderedWork/zones/<key>.json` via `AtomicJsonRecordStore`, 250-tick `LoadCached`); only `LegacyKeyToNameMap()` feeds schema 1/2 and `zoneKey` migration; nothing writes definitions |
| `Source/Config/SafeZoneStore.cs` | Per-save safe-zone name list backed by `OrderedWorkGameComponent.safeZoneNames` (up to 5 logical zone names, explicit empty preserved, default Home via `CopyEffectiveNames`, `EnsureInitialized` one-time read-only migration of the legacy `Config/OrderedWork/safe-zones.json` schemas 1/2/3, `Version`, `SaveNames`, `RenameName`) |
| `Source/Game/OrderedWorkGameComponent.cs` | Save-scoped `GameComponent`: per-pawn entries, dressing anchors and the Round 35 safe-zone name list (`safeZoneNames` + `safeZoneNamesInitialized`, scribed; `EnsureInitialized` runs once on load/new game); clears `safeZoneRestore` of dead/destroyed pawns during prune |
| `Source/Game/PolicyModels.cs` | Per-pawn policy records including `PawnSafeZoneMemory` `{ mapUniqueId, hadArea, areaId, areaUniqueId, areaLabel, threatSeen }` (round 36 S39) and `PolicyValidation.NormalizeSafeZoneMemories` (one record per map, cleared area fields when `hadArea` is false) |
| `Source/Game/PawnWorkOrder.cs` | Per-pawn save record; round 36 S39 adds the additive scribed `safeZoneRestore` (`List<PawnSafeZoneMemory>`, `LookMode.Deep`); round 38 S46 adds the additive scribed `safeZoneEnabledOverride` (`SafeZoneEnabledOverride`, default `Inherit`, normalized on load) |
| `Source/Services/ZoneAssignmentService.cs` | RimWorld zone adapter: live map areas only (Home + player allowed), `KindOf`/`IsImportantArea` filtering, `DescribeMapAreas`/`CollectMapAreas`/`DescribeArea`, area create/rename/delete (`TryCreateZoneArea`/`DefaultAreaName`/`RenameArea`/`DeleteAreaSafe`, per-map duplicate checks; round 36 S39 `DeleteAreaSafe` neutralizes any `safeZoneRestore` record for the deleted area through `ClearSafeZoneMemoryForArea`), live color (`SetAreaColor`/`ToColorHex`), `ResolveEntryArea`, `ResolveSafeZoneArea` (safe-zone names resolved by trimmed case-insensitive area label; Home name matches `Area_Home`), `ResolveRememberedArea` (live-only match by area ID or unique load ID; deleted area returns null), `SafeZoneCandidates`, binding resolution `ResolveArea` (area id/unique id, zone name/legacy key, saved label), assign/bulk apply, usages/labels, expand/reduce activation through `CanUseAreaActions` and public `Designator_AreaAllowed.selectedArea` (`TryActivateAreaDesignator(..., out designator)`) and `Area.Invert()` (`TryInvertArea`) |
| `Source/Services/SafeZoneService.cs` | Safe-zone assigner adapter: triggers (including `Calm = 8` from per-map `MapThreatState` falling-edge detection and `Draft`/`Undraft`), per-map threat snapshot built only from live hostile/manhunter pawns and invalidated on every trigger (`InvalidateThreatSnapshot`) with cached per-area `AreaContentStats`, candidate scoring from resolved named areas of the current map (comfort/food/enemy-inside), threat-gated `ShouldApply`/`ApplySafeZone` (explicit apply forces a rebuild), allowed-area application, calm restore of `safeZoneRestore` memory for eligible pawns, Round 37/38 per-pawn gating (`MasterEnabled`, `HasExplicitEnabledOverride`, `IsPawnEnabled`, trigger skip `reason=global_default`, skip `disabled`, `HasPawnOverrides`/`ResetAllPawnOverrides`) and draft restore (`draft_restore`, keeps memory) with undraft reactivation (`reactivate`), memory pruning, `OrderedWorkLogCategory.SafeZone` logging with trigger/threat counts/cache age/weights/scores/decision inputs plus `threat_start`/`calm`/`restore`/`reactivate`, 250-tick periodic tick |
| `Source/Services/SafeZoneApi.cs` | Public safe-zone API: `Evaluate`/`ApplySafeZone`/`EffectiveKeys`/`RegisterRule`/`RegisterEvaluator`/`UnregisterRule`/`ClearRules` and the `SafeZoneChanged` event; round 36 S40 adds `Comfort`/`Food`/`EnemyInside`/`AreaSize`/`BuildingCount`/`ItemCount`/`FoodCount`/`BedCount` to the rule context and `Restored` to the event args |
| `Languages/<locale>/Keyed/OrderedWork.ScheduleFocus.xml` | UI strings |

## Storage

- Zone bindings: per-pawn `PawnWorkOrder.zones` in the colony save (one `PawnZoneBinding` per map, with the additive `zoneKey`); live zone identity is the map's RimWorld areas (no new global zone definition files; the old `Config/OrderedWork/zones/*.json` files are read-only legacy data). Safe zones are one ordered name list per save in `OrderedWorkGameComponent` (`safeZoneNames`/`safeZoneNamesInitialized`, up to 5 names; unset defaults to Home, explicit empty stays empty; the legacy shared `Config/OrderedWork/safe-zones.json` is read-only and migrated once into the save); per-pawn safe-zone override lives in `PawnWorkOrder.safeZoneMode`/`safeZoneKeys` (names since policy schema 5) plus the additive `safeZoneEnabledOverride` enum `Inherit`/`On`/`Off` (round 38 S46), and the per-pawn remembered previous area while safe mode owns the restriction lives in `PawnWorkOrder.safeZoneRestore` (one `PawnSafeZoneMemory` per map, round 36 S39). The global safe-zone default lives in ModSettings XML (`safeZonesEnabled`, `false` by default, round 37/38). The Work Control quick zone column toggle is the scribed mod setting `workControlZoneColumn` (default true; older configs migrate to on; explicit off preserved).
- Focus presets: one JSON file per preset under `Config/OrderedWork/focus`.
- Save path: temp file, then `File.Replace`; existing files get `.bak`.
- Schema and normalization run on load and save.
- `focusPriorityColumns` lives in the mod settings (Scribe key `focusPriorityColumns`);
  loading clamps it to 1..8.
- Presets contain no pawn, map, colony or timetable data.
- Per-pawn focus lives in the save; it is not duplicated in JSON.

## Related documents

- `docs/explanation/schedule-focus.md` — rationale and boundaries.
- `docs/how-to/schedule-focus.md` — user workflow.
- `docs/reference/ui-layout-rules.md` — layout constraints.

> Migrated content: see the corresponding feature/operations doc; this reference is retained for lookup.
