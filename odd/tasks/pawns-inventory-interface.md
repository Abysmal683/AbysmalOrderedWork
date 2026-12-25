# Pawn Equipment: Required / Personal inventory interface

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).

## Specs (proposed, to confirm)

P1. Pawn workspace Addable: category filter buttons use expressive, context-aware text (same logic as the editor Addable per cell/context), e.g. "Hand weapons", "Apparel", "Other items"; localized.

P2. Required view = assembling/arranging interface (comfortable, capable): reorder, override (+/-), add/edit groups, alternatives. Personal (Actual) view = read-only printout of the pawn's current content (no editing).

P3. Required and Personal both use the border-only hover/selected/state language (hover 3px, selected 2px, state color; primary gold), so selection is clear and UI stays homogeneous.

P4. Required selection/click:
- Single click selects a group card (selected border); clicking the selected card again deselects.
- Remove the double-click behaviour in Required (weird interactions).
- A single click on the override/local row opens the group editor (rename "override" to a clearer label, e.g. "Adjust"/"Edit group").

P5. Required panel (next to/below the cards) shows two things depending on situation:
- A group selected: everything that is locked (EquipInHand/forced) + the local list (alternatives with states) of that selected group.
- Nothing selected: the override of all (all group overrides / pawn custom groups), selectable to enter the require group editor.

P6. The Addable list is integrated into that panel when adding options to a group (or while a temporary group is open). Unlike the editor Addable, here all defs are visible in their respective areas (categories), making it easier to create groups.

P7. The "+" cell opens a temporary group until it is filled or the selection changes; its content is evaluated; on save the other (empty/temporary) groups are cleaned up.

## Open questions

Q1. "todo lo que está lock" in P5: does it mean EquipInHand (hand group) + pawn overrides + forced apparel, or only the hand group?
Q2. P7 "on save the others are cleaned": is the temporary group persisted only when it has content when the selection changes, with empty groups removed automatically?
Q3. P4 rename: which label for "override" (e.g. "Adjust count", "Edit group", other)?

## Log

L1. User context for the pawn personal/require inventory interface: Required assembles/arranges; Personal prints current content; both improve hover/selected; reform the override button to show 2 data depending on selection; remove double click; single click opens override (renamed); addable integrated with the panel, + cell opens a temporary group, all defs visible in areas, other groups cleaned on save; Addable filter text more expressive per context.

## Answers to open questions (round 2)

A1 (P5 corrected). The Required panel is NOT two groups of data in one list; it is two views:
- View 1: the Local view of the selected Required cell (its alternatives and states).
- View 2: the Overrides view (correctly titled), showing every override: locks (EquipInHand/primary, forced/locked garments) and pawn overrides / pawn custom groups not coming from a natural tag/set requirement. It allows quickly unlocking and adjusting Required overrides. Entries that are neither modified nor locked are shown clean with the context of why (e.g. "from set: X" / "no override").
A2 (P4 name). "Edit group" acceptable; prefer a clearer name covering the tab's 2 features: showing all overrides (locks + non-natural require) and the local list of the selected required cell.
A3 (P6 corrected). In Required, do NOT open a separate picker panel from "+": use the workspace Addable module adapted to list candidate defs like the editor's Available list. In Personal (Actual) inventory, "+" keeps showing the map-available options as today.
A4 (P7). Repeated clicks on the "+" cell must not create more groups until the newly created group has at least one element.
A5 (Personal view feedback). Personal (Actual) inventory: hover is useful; state is useful to identify primary and carried items; selected has no real use there except on the "+" cell (indicating a new item will be added).

## Status

Complete — implemented and user-confirmed at runtime (2026-12-24; no issues observed).
Audited 2026-12-24 (suite 510, build/localization clean): implementation complete (including rounds 3–9) and user-confirmed at runtime; history preserved.

Implemented (commit 80c322a): Required two-view panel (Group / Local | Overrides), single-click select/deselect, double-click removed, Edit group, "+" draft group + workspace Addable candidate defs, Personal read-only with hover/state, expressive category chips, 36 new keys EN/ES/ES-LatAm. Docs updated (use-pawn-equipment-tab.md, addable.md).

## Round 3 corrections (user after in-game test)

N1. Remove the two-view panel (Group/Local | Overrides) and its 2 buttons from the Required area. Use the Sets module's Override button and area instead:
- The Overrides area in the Sets module becomes a small local/global list module with a search box and a switch button (local list of the selected Required cell / global overrides list), covering edge cases previously handled.
- Selecting any Required card loads its override there and loads Addable for adding elements to that group.

N2. Required group creation:
- The new-group draft must appear at the END of the cells and be selected so the user can keep expanding it; it must be interactive after creation (hover + click + add/remove).
- The "+" candidate list in Required must show ALL defs (e.g. medicine was missing): default the category filter to All in RequiredGroup mode (do not keep a stale category filter), and avoid excluding valid haulable items (check EverHaulable/corpse/take cap, e.g. the 300 Take cap can hide items).

N3. When a Required group is selected, Addable lists candidates for that group without filtering by tag/category (as override it may add anything even if it is in another tag); show a mark on elements already in a group.

N4. Border color code (remove the "G" ghost badge in Required and Personal):
- Equipped (in hand/primary) → yellow border (PrimaryState) — Required and Personal.
- Carried (not equipped) → blue border.
- Forced weapon not equipped but available in inventory → red border.
- Equipped but not the forced one → orange border.
Keep border-only language (no fill).

N5. Override fix: decreasing a set/tag group's target down to 0 must work again (currently negative deltas are blocked when no override exists). Allow negative deltas (creating the override) down to a zero total target; increasing still works.

## Round 4 corrections (user after in-game test)

N6. Personal (Actual) inventory colors: blue border only for items carried in hand (carry tracker), not for inventory items; inventory items stay default gray. Equipped stays yellow as before.

N7. Phantom primary weapon (equipped primary with no tag/group) must remain adjustable: +/- must work by creating a group/override naturally so the player can increase/decrease it. Equipped-in-hand and tools keep working.

N8. Force primary menu: show Force; if a forced weapon exists show Unforce (if this weapon is the forced one show Unforce; if the forced one is a different weapon show both Force and Unforce).

N9. Required: everything must be selectable, including phantom/ghost primary and forced entries.

N10. Addable in Required: a click adds the def to the selected group; a second click removes it (toggle add/remove).

N11. Required Local view (Sets Overrides module Local): make it a drag list of alternatives with priority reorder, one-click delete, icon + name + current count + expected count, source info in rows (multiline, not one line), and +/- buttons like the editor local view.

N12. Overrides view: if nothing is selected in Required, auto-switch to Global (like the editor). Global view becomes defined rows (semi-drag; drag not required but remove-forced with click must work; rows defined, not messy).

N13. Right-click on Required cards: menu limited to Info card, Delete, Open group (equivalent to left click).

N14. Empty/disabled groups must always be selectable to keep adjusting (not blocked).

N15. Simplification review: if a simpler design can keep all functionality, prefer it; list what was simplified so regressions can be reviewed.

## Round 5 corrections (batch 1: border colors + yellow/phantom)

N16. Required border language (precedence high→low): deactivated = DisabledText; yellow (`PrimaryState`) = ONLY the primary actually equipped in hand right now (phantom = pawn.equipment.Primary, even when not in a set/tag group, regardless of plan.PrimaryEquipmentDefName); red (`Forced`) = ANY override of any kind (count override, custom pawn group, primary lock/forced, forced apparel/lock) below yellow, tooltip clarifies which override(s); default gray = pure. Hover/selected unchanged. Remove the rule that colors yellow every hand-equippable (`EquipInHand`/`IsPrimary`) entry.
N17. Phantom entry: always add an entry for the actually equipped primary (pawn.equipment.Primary) when not already present, so an equipped non-forced tool shows as phantom to keep in inventory; base on pawn.equipment.Primary, not plan.PrimaryEquipmentDefName.
N18. Personal border language: yellow (`PrimaryState`) = equipped with lock (is the forced/locked one); orange (`WarningText`) = equipped without lock / mismatch; red (`Forced`) = lock/forced not equipped and available; blue (`CompareBlue`) = carried in hand (carry tracker); dark/black = extra(s) Clean would remove (new near-black border color, user chose black/oscuro); default gray = inventory default. Tooltip clarifies.

## Round 6 (batch 2: local list in Required/Personal + selection + tag override semantics)

N19. Required card selection bug: only the first group in the list was selectable; swapping order changed which one could be selected. Left-click must select the clicked card's own group id/SelectionKey (align with right-click "Open group", which works).
N20. Required red override must also detect a non-pure tag group: any extra def added to the group's alternatives (list differs from the tag/set list), in addition to count overrides.
N21. Tag groups in the Required Local list: tag group elements never disappear from the view; show state per row: red = removed from list or moved; blue = added extra beyond original list; near-black (ExtraDark) = deactivated by another higher-priority group; yellow (PrimaryState) = active/fulfilling the requirement (when there is excess, only the Clean-protected ones light yellow).
N22. Hand group policy: if a tag group is EquipInHand, its Personal Local list respects it: only shows/allows hand-equippable weapons to be added, and allows deactivating the listed ones.
N23. Local list UI (Sets → Overrides → Local):
 - Row content: icon, name, current count only (nothing else).
 - Small informative header: group name + origin (set/tag), Expected/Actual, +/- buttons.
 - Remove the "Edit group" button and its functionality from this tab (editing stays in the Editor; here only overrides via the interface).
 - Single click drags to move (own groups only; tag rows fixed order), without leaving the row selected; drag ghost like the editor tag view shows the drop position.
 - Right-click float menu: Info card of the target def + remove action: tag = Deactivate/Remove (red override, reversible); own group = Delete alternative; tag extra (blue) = Delete removes it from the override.
N24. Addable dots always shown on every candidate: yellow = in its current/tag group; blue = added extra to the group; red = removed from the original tag list (re-addable); gray = in another group with higher priority.

## Verifier findings on round 6 (fix commit after 45f547f)

V1. `HasInventoryGroupOverride` and `RemoveInventoryGroupOverride` ignore list-override kinds (inventoryGroupAdd/inventoryGroupRemove): Global Overrides omits tag groups with only a list override and shows them as "no override"/"from set"; card Delete is disabled and, with count+list overrides, Delete removes only the count. Fix: treat list override kinds as overrides for that group, list them in Global Overrides, allow card Delete, and Delete removes count + list overrides for the group.
V2. Addable gray dot ("in another group with higher priority") currently gray also for lower-priority/inactive defs; gray only when the def is actually claimed/active in another higher-priority group.
V3. Add durable Core-only regression tests in Tests/OrderedWork.Tests/Program.cs: removed-only-def deactivates group + frees later claim; added extra claimed elsewhere inactive; list override accessors tolerate null maps.

## Round 7 (tag group reorder/remove/add overrides, Global redesign, dots/colors)

N25. Tag groups are movable/reorderable by per-pawn override (order of alternatives). Removing a def from a tag group: the def disappears from the pawn's Local list and stays deactivated by the pawn (persisted override); Addable shows it red (re-addable). Adding a def to a tag group appends it at the end of the Local list; the group counts as overridden (red card). Prevent nonsensical cases (duplicate defs, removing the last def leaves the group deactivated/selectable, adding already-present def is no-op, non-hand def rejected in hand groups, reorder no-op with one row).
N26. Double click on a Local list row also deactivates/removes (same as right-click action).
N27. Addable dots must refresh after changes in the Editor and in overrides (invalidate scan/cache on override/set/plan change).
N28. Red = deactivated naturally or forcibly. Color hierarchy: red > yellow > blue > gray. Addable dots: red = deactivated by something (removed from tag list by override or deactivated by another higher-priority group/copy), yellow = active in its current group, blue = added extra, gray = default/not in group. Local rows follow the same precedence (red deactivated, yellow active/protected, blue added extra, gray default).
N29. Global overrides view redesign:
 - Interactive list without selected state, hover only; icon, case label, action buttons only where meaningful, tooltip with case detail and consequences; two lines per row when content needs it; better padding.
 - Locks section shows ONLY real user locks (user primary lock, user forced apparel); no tag-derived locks; nothing when none.
 - Pawn overrides: count overrides show +/- buttons; no Delete button anywhere in the list (remove via double click or right-click float menu: Info card + Remove/Unlock). Single click focuses the case (apparel -> cell; require inventory -> open group; primary lock -> weapon/primary focus).
 - "No override" section removed entirely: only real changes shown.

## Round 8 (labels readability + editor inventory cell padding)

N30. Pawn local/Required group labels: long text must stay readable — line break per datum in the local group header (or tooltip for overflow); group card label should show the SET name when the group comes from a set, or a localized "Custom group" label for pawn-owned groups (instead of the first alternative's name); tooltip when the name is long.
N31. Equipment Editor inventory cells: internal padding/margins so hover/selected border does not cover the left priority label ("A/N") nor the right Units counter; the "+" add cell is centered and larger for better aesthetics.

N32. Equipment Editor: the quantity text for each inventory group (Global and Local lists of the Added view) was lost at some point — restore the per-group count text in both lists without changing behavior.

## Round 9

N33. Equipment Editor tag/inventory groups behave like Required: an empty group is deleted automatically only when it is deselected or emptied (or emptied by count to 0), so empty groups do not accumulate.
N34. Mannequin study: evaluate options to make the mannequin more natural (live pawn look) without depending on real pawns in the game or being contaminated by unusual events; report options before implementing.

## Round 8-9 implementation log

- R8-N30 done (`52ce70d`): `ExpectedGroupLabel` returns the owning set name for set/tag groups, `OrderedWork.Equipment.RequiredPanel.CustomGroupLabel` ("Custom group") for pawn-owned groups and the def label for phantom/equipped-primary entries, never the first alternative; `LocalGroupHeaderLines` prints one datum per line and `TipIfTruncated` adds a tooltip when a line or name is ellipsized.
- R8-N31 done (`52ce70d`): editor inventory card content uses a 6px `cardInnerPad`, so the hover/selected border never covers the left priority/alternative label, the top-right count or the bottom-corner `−`/`+` steppers; the `+` add tile draws the glyph centered in `GameFont.Medium` ("larger") with the `Create a new inventory group.` tooltip.
- R8-N32 done (`52ce70d`): shared `DrawGlobalGroupCounter` restores the per-group count in Added Global rows and in the Local group header between `−` and `+`; `CounterDisplayText` keeps the `9999+` cap and both step and count tooltips are present.
- R9-N33 done (`6dc75bb`): Core `EquipmentSetEditing.IsEmptyInventoryGroup` / `RemoveEmptyInventoryGroups` back the editor; empty inventory groups are deleted when deselected or emptied (count to 0), the empty group just created by `+` stays while it is the selected draft, and a second `+` click keeps that draft instead of stacking empty groups. Core tests cover the rules.
- R9-N34 done: study concluded in `mannequin-live-pawn-study.md` (options 1-2 rejected, option A static refinement implemented at `c501c29` and the burqa fix at `644d89c`).
- Docs synced 2026-12-16: `docs/how-to/use-pawn-equipment-tab.md` (round 8 labels/header/drag preview), `docs/how-to/edit-equipment-sets.md` (inventory cells, group count, empty-group rules, drag preview). Suite is 140 tests.
