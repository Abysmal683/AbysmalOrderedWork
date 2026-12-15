# Pawn Equipment: Required / Personal inventory interface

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

Implemented (commit 80c322a): Required two-view panel (Group / Local | Overrides), single-click select/deselect, double-click removed, Edit group, "+" draft group + workspace Addable candidate defs, Personal read-only with hover/state, expressive category chips, 36 new keys EN/ES/ES-LatAm. Docs updated (use-pawn-equipment-tab.md, addable.md).
