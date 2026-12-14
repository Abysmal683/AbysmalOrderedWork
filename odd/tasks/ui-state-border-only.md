# UI visual language: 4 border layers (default, hover, selected, state)

## Specs

S1. Four visual layers expressed by border only (no background fill change):
- **default**: 1px base border (`UiBorder.Draw(rect)`).
- **hover**: 3px bright green, drawn on top (passing the mouse without selecting).
- **selected**: 2px soft green (selecting an element, one or many).
- **state**: 2px status border for non-default status (forced/lock = red + gold lock icon; compare = blue). A visual language, not behavior.

S2. Base fill stays `UiColors.Card` / `UiColors.PanelBody`; zebra stays for row lists. Selection/hover/state never change the background, so modules like Work Control keep their internal element colors.

S3. Equipment editor comparison behavior is preserved: first selection pins the compare reference (state = blue), next selection compares against it (selected = green), clicking the reference again unpins. No `CompareBlueFill`/`CardSelected` background fills.

S4. Preview/status fills (`PreviewFill`, `PreviewWarningFill`, `EmptyColumn`) are NOT selection and stay.

S5. Remove selection background fills in editor, work panel and clothes/pawn workspace; keep only borders. If a module needs to distinguish elements internally it relies on fill for content, not selection.

## Tasks

T1. Remove selected fill from `UiCard` (always `UiColors.Card` unless explicit fill); rely on `UiBorder`.
T2. Equipment editor: replace `CompareBlueFill` background fills (Cells, Available, Rows) with state border only; keep compare behavior.
T3. Audit remaining selection fills (WorkControl rows, Pawn workspace, Palette, WorkPanel) and migrate to border-only.
T4. Verify in game; verify.ps1; sync DLL.

## Log

L1. User defined 4 layers: hover = pasar mouse sin seleccionar; selected = seleccionar el elemento sea 1 o muchos; state = estado del elemento que no sea default (locks, compare); default = color basico del borde. Compare y forced son lenguaje visual, no comportamiento. Prefiere seleccion solo por borde para dejar el fondo al contenido.
