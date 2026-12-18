# Scheduler rework (organic simplification + horizontal focus)

## Specs

S1. Brush view: keep ONLY the editable schedule row; remove the read-only Origin row. No draft/Apply button: every edit (paint/erase/preset load) applies instantly to the pawn's timetable (both directions). Presets can still be saved/loaded; loading a preset replaces all 24 hours and applies instantly.
S2. No empty schedule: every hour must have a non-empty assignment. Empty/unknown/removed time-assignment defs (mods adding/removing assignments) are auto-replaced by "Anything" on view/paint/apply/preset load. Presets store non-empty slots; sanitize on load.
S3. Focus section reorganized horizontally like Work Type: N priority columns side by side (default 3, config mod range 1..8) plus a remaining area on the right showing the works done after the prioritized N. Priority focus updates instantly on add/remove/move work. Do not touch the colonist's vanilla job list.
S4. Shared paint helper (paint/erase gesture + palette + cell painting) reusable by Scheduler and Focus cells; keep behavior.

## Tasks
- T1 | S1-S2 | instant-apply single-row scheduler + Anything sanitize + Core rules/tests
- T2 | S3-S4 | horizontal focus with configurable N + shared paint helper + tests. Done.
  - S3: Focus section is horizontal: N priority columns side by side + remaining area; N=`focusPriorityColumns` (default 3, range 1..8, clamped on load and in `HourFocusStack.ClampPriorityColumns`, General tab slider EN/ES/ES-LatAm). Storage cap raised to 8 (`HourFocusStack.MaxFocus`); runtime overlay and presets clamp applied focus to N, so reducing N ignores overflow without deleting stored entries. Paint/erase writes the hour override instantly, no apply button, and never touches `PawnWorkOrder.workTypeOrder`.
  - S4: `Source/UI/Layout/UiPaintBrush.cs` adds `UiPaintGesture` (paint/erase drag over `UiDragState`/`UiDragPaintGesture`, outside-release poll, cell-change paint) and `UiPaintPalette` (swatch + float-menu picker); scheduler hour grid (`ScheduleEditorView`/`ScheduleBrush`) and Focus priority cells both use them; left paints, right erases, release cleanup intact.
  - Tests: 6 new pure tests (column clamp, priority partition + overflow, remaining list, paint/erase priority, paint gesture, erase/ignore gesture) plus the focus normalize test split into storage cap vs column cap; 185/185 pass.
  - Evidence: build 0 warnings/0 errors; localization 0 errors/0 warnings; `pwsh scripts/verify.ps1` passes.
- T3 | S5-S10 | Scheduler mosaic + priority module + hour gradient. Done (commit `8917264`).
  - S5: Priority rows are drag-reorderable through `HourFocusStack.MovePriority`/`AddPriority`; the `Add` button opens the searchable `WorkPanelAddTypeWindow` picker (search text, tooltip, skill name+level, passion). The shared add-worktype popup also gained a text search box with a `No matches` state for the Work tab.
  - S6: The remaining area rows are enriched with skill name+level, passion and WorkType color; the small preview-of-result (`Visible`) strip was removed.
  - S7: Focus columns are priorities | remaining | actions; `Clear all` is two-phase confirm (`Confirm clear all` within 5 seconds).
  - S8/S9: The Schedule tab is a mosaic of three `UiPanel` modules (Schedule hours, Priority/Focus, Zone) each with its own background, padding and scroll; the separate Zone tab is removed. Tabs are now Work / Schedule (/ Equipment). Zone remains a single module until the 2-panel unification (see `odd/tasks/zones-unification.md`).
  - S10: The current hour is drawn from the pure 24h gradient (`ScheduleHourColor`/`ScheduleRules.HourColor`, night blue/violet → day orange/yellow → night blue/violet) as vertical bars on the timetable and Focus hour cells; the semi-transparent overlay and the `?` hint sign were removed; padding/margins audited. `DetailTab.Zone` wiring removed; keys `OrderedWork.ScheduleFocus.LevelShort` and `OrderedWork.ScheduleFocus.Visible` removed; picker/confirm keys added in `OrderedWork.ScheduleFocus.xml` plus `OrderedWork.WorkTypes.SearchTip` (EN/ES/ES-LatAm).
  - Tests: 3 new pure tests (`TestFocusMoveAndAddPriority`, `TestScheduleHourGradient`, `TestScheduleHourGradientWrapAndInterpolation`); suite 188/188.

## Log
L1. User: simplify scheduler organically — single edit row, instant apply both ways, no empty schedule, horizontal focus with N priority config, Anything fallback, reusable brush helper.
L2. Decisions: N default 3 range 1..8; preset load replaces all 24 hours and applies instantly; paint helper for Scheduler+Focus.
L3. T2 authorized surfaces extended to HourFocusStack/PolicyModels/PawnWorkOrder/HourFocusService/WorkFocusPreset + focus docs, so N is honored by storage (cap 8), normalization, runtime overlay and presets.
L4. T2 done: horizontal N-column focus + remaining area, `focusPriorityColumns` setting (Scribe key `focusPriorityColumns`), shared `UiPaintGesture`/`UiPaintPalette`, removed dead focus keys (Empty/Add/Max/RightClick/Change/Pick/Removed/Modified/OrderChanged) and added EN/ES/ES-LatAm strings; tests 185/185, build 0/0, localization 0/0.
L5. Round 21 done (commit `8917264`): Schedule tab mosaic (hours / Priority-Focus / Zone modules, Zone tab removed), drag-reorderable priority rows with searchable picker, enriched remaining rows and preview strip removed, two-phase Clear all, hour gradient vertical bars replacing the overlay and `?` sign, search box in the add-worktype popup; tests 188/188. Pending: Zone 2-panel unification.
L6. Round 22 done (commit `71e3bc1`): picker proportions/title-safe background, separate Focus mosaic panels, enriched remaining rows, shared CardFill tints, Focus Clear hour and info tooltips; suite 189. Pending: Zone 2-panel unification, future WorkType color tool (`odd/tasks/worktype-color-tool.md`).

## Round 21 (Scheduler UX mosaic + priority module + hour gradient)

S5. Focus/priority module: worktypes listed as drag-reorderable rows (priority among themselves); button opens a comfortable worktype picker panel with text search + tooltips, skill name+level, passion (like Work tab add panel; also add text search to Work tab add-worktype popup).
S6. Remaining area (right): enrich rows with skill level, passion and other data for easy reading with their colors; remove the small "preview of how it would look" module (wastes space).
S7. Clear-all button is two-phase confirm (avoids accidental wipe). Reorganize modules into columns {priorities | remaining | action buttons} so lower space is free for the Zone module.
S8. Mosaic layout: separate modules (Schedule hours, Priority/Focus, Zone) each with its own panel background + margin/padding (Work tab mosaic style), consistent Ui components and scroll.
S9. Move Zone module inside the Schedule tab as the third mosaic module and remove the separate Zone tab (unification/2-panel rework comes in a following batch).
S10. Current-hour indicator: 24h gradient blue/violet (night) -> orange/yellow (day) -> blue/violet (night) based on game hour (cheap, pure rule tests); remove the semi-transparent overlay ("mesh") above the pointer; show the hour color via vertical bars or box border; remove the "?" tooltip sign; audit padding/margins.

## Round 22 — Scheduler/picker UI refinements

S11. Focus picker & Work tab add-worktype picker: fix proportions (labels don't fit; measure properly and use more of the area); keep grayish panel background but remove the background from the TITLE BAR area (title sits on normal panel background) so the default X close icon is never covered; apply to both pickers.
S12. Mosaic layout: each module gets its own separate background (Horario on top; Prioridades and Restantes each with own background below, not one background wrapping several). Priorities: remove empty placeholder bodies; instead a small counter next to the Priorities label with tooltip showing available slots. Focus hour label between the arrows; arrows near the edge beside the Focus label. Horario title lacks space: audit measurements/flexibility for compression. Remaining module rows standard info: icon, skill lvl, skill name, worktype name, tooltip with worktype + givers.
S13. Worktype cards: paint card background/color fill (replace left "lenguita" accent) using the worktype/passion color; plan a future tool to customize that color globally (save as future task note). Focus: add quick-clear button for the current hour (same as right-click erase on focus selector); add clearer text description/tooltip explaining Focus utility.

### Round 22 status

- S11 done (`71e3bc1`): both pickers are the shared `WorkPanelAddTypeWindow` (Work tab add-worktype and Focus priority picker). Width is measured once in the small font from the widest row label (`ComputeInitialSize`) and clamped by the pure `AddTypeRowLayout.WindowWidth(maxLabelWidth, chrome)` (min 460, max 760); rows are `UiSpacing.RowHeight` (28 px) with a 12-row cap. The gray `UiColors.PanelBody` fill starts below the title bar (title drawn with `GameFont.Medium` on the normal window background) so the vanilla close X is never covered. Removed the fixed narrow `UiSpacing.DropdownMaxWidth + 60f` size and the 10-row/`ControlHeight` rows.
- S12 done (`71e3bc1`): `Dialog_WorkControlDetails.Schedule.cs` splits the bottom area with `UiFlex.Columns(focusRect, gap, 1.35f, 1f)` into separate `DrawFocusPrioritiesModule` and `DrawFocusRemainingModule` `UiPanel`s (Horario stays on top; no wrapping focus background). Priorities draw only filled rows (`focusPriorityList.Draw(listRect, used, ...)`) and a small `used/columns` counter next to the `Priorities` title with `OrderedWork.ScheduleFocus.PrioritySlotsTip` tooltip; empty placeholders and `CellEmptyTip` are gone. The Focus header places the `HH:00` label between the `<` / `>` arrows and the `InfoShort` description beside them (`Info` tooltip on header, description and the Focus hour-row label). `ScheduleEditorView` measures the title height (medium font, full width, ellipsis) and the row label gutter (`MeasureLabelColumn`, clamped 40-80 px) and lets the 24 hour cells take the remaining width. Remaining rows draw passion icon, skill level, skill name and WorkType name over `WorkTypeColorRules.CardFill`, with a hover tooltip listing WorkType info and WorkGivers.
- S13 done (`71e3bc1`): `WorkTypeColorRules.CardFill(workType, lifted)`/`CardFill(defName, lifted)` paints a translucent WorkType fill across the whole surface (`CardFillAlpha` 0.28, `LiftedFillAlpha` 0.55) and replaces the left accent strip on Work Control cards, palette chips, Work Panel rows and Focus priority/remaining rows; the future global WorkType color tool is recorded in `odd/tasks/worktype-color-tool.md`. Focus actions gain `Clear hour` (`ClearHour`/`ClearHourTip`, enabled only when the selected hour has focus, same effect as right-clicking the hour cell) and new keys `ScheduleFocus.Info`/`InfoShort`/`PrioritySlotsTip`/`ClearHour`/`ClearHourTip`; `ScheduleFocus.CellEmptyTip` removed (EN/ES/ES-LatAm parity).
- Tests: 1 new pure test (`TestAddTypeWindowWidth`); suite 189/189 (later 192 after round 23).

## Round 24 — Scheduler/Work tab text fitting + cleanup

S14. Picker text still cut with "..." prematurely and space wasted: measure real content (icon+label+skill/passsion) and allow full text; ellipsize only when truly out of space.
S15. Scheduler: remove the nonsensical worktype brush button (acts like work brush) and clean it; move info text into tooltip on title, space arrows/hour out (no squeezed text); add priority enumeration (1..N) in Focus.
S16. Copy/Paste two buttons -> one button with FloatMenu (like Work tab).
S17. Remaining module: stop summarizing text while space is available — use available width, ellipsize only when it truly runs out; reorder; add priority numbering like Work tab; remove skill name (leave only skill level); richer tooltip.
S18. Scheduler module: text at the schedule area got covered — remove it or fix the space. Since priority info text is removed, move the priority-slots counter into that space (same text size). Review parent panel dimensions (px) — it is resizable/draggable.
S19. Work tab worktype rows: include the colored background+border look (as stated) so selection doesn't lose the color context (state+selected keeps state color border thickness).
