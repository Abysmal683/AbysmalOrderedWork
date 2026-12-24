# UI visual language: border precedence (hover > state+selected > selected > state > default)

## Status

Complete — implemented in code/tests; no pending implementation or runtime requirement recorded.
Audited 2026-12-24 (current suite 370, build/localization clean): complete; no pending implementation or runtime requirement.

## Specs

S1. Border-only visual language, drawn in precedence order (highest wins):
1. **hover** — 3px bright green, drawn on top (last). Passing the mouse without selecting.
2. **state + selected** — state color with selected thickness: 2px state color (e.g. forced red / compare blue).
3. **selected** (no state) — 2px soft green.
4. **state** (not selected) — 1px state color (thin colored line; e.g. forced red, compare blue).
5. **default** — 1px base gray border.

S2. Colors are not hardcoded in the visual layer: a module passes its own `UiBorderStyle` (Default, Hover, Selected) and a state color; two modules may use different colors with the same precedence and the behavior must be identical. Standard colors: default = base gray; hover = bright green (`AvailableHighlight`); selected = soft green (`SelectionGreen`); state: forced/lock = red (`Forced`) + gold lock icon, compare = blue (`CompareBlue`). Combined state+selected keeps the state color with selected thickness (2px).

S2b. Thickness: default 1, state 1, selected 2, state+selected 2, hover 3.

S3. Background is aesthetics only, never visual language. It does not change by state/selection/hover. Modules may use fixed internal fill colors (e.g. Work Control rows) or user personalization colors; those are constant and not state-driven. Preview/status fills (`PreviewFill`, `PreviewWarningFill`, `EmptyColumn`) are status previews and stay as they are.

S4. Equipment editor comparison behavior preserved: first selection pins the compare reference (state = blue), next selection compares against it (selected green; if the compared element is also a state, state+selected wins), clicking the reference again unpins. No `CompareBlueFill`/`CardSelected` background fills.

S5. Remove selection background fills in editor, work panel and clothes/pawn workspace; keep only borders.

## Tasks

T1. Implement precedence in `UiBorder` with a style parameter (colors passed by the caller, not hardcoded): explicit API for default / state / selected / state+selected / hover; thickness 1/1/2/2/3.
T2. Remove selected fill from `UiCard` (always `UiColors.Card` unless explicit fill); rely on `UiBorder`.
T3. Equipment editor: replace `CompareBlueFill` background fills (Cells, Available, Rows) with state border only; keep compare behavior.
T4. Audit remaining selection fills (WorkControl rows, Pawn workspace, Palette, WorkPanel) and migrate to border-only.
T5. Verify in game; verify.ps1; sync DLL.

## Log

L1. User defined 4 layers: hover = pasar mouse sin seleccionar; selected = seleccionar el elemento sea 1 o muchos; state = estado del elemento que no sea default (locks, compare); default = color basico del borde. Prefiere seleccion solo por borde para dejar el fondo al contenido.
L2. Precedence: hover > state+selected > selected (if no state) > state (not selected) > default. state+selected = state color with selected thickness.
L3. Background owns aesthetics only, not visual language (constant; changes by aesthetics/personalization, not by state).
