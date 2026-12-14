# UI state standardization: border-only selection/hover/compare

## Specs

S1. All selection/hover/compare/forced states are expressed ONLY by the border (no background fill change). Base fill stays `UiColors.Card` / `UiColors.PanelBody`; zebra stays for row lists.

S2. Border states: normal 1px (`UiBorder.Draw(rect)`); hover 3px bright green on top (`UiBorder.DrawHover`); selected 2px soft green (`SelectionGreen`); compare reference 2px blue (`CompareBlue`); forced/lock 2px red + gold lock icon. Disabled = dim text only.

S3. Equipment editor comparison behavior is preserved: first selection pins the compare reference (blue border), next selection compares against it (green border on selected), clicking again unpins. No blue/green background fills (remove `CompareBlueFill` / `CardSelected` fills).

S4. Preview/status fills (`PreviewFill`, `PreviewWarningFill`, `Disable/EmptyColumn`) are NOT selection and stay as-is.

S5. Work Control row selection and any other selection fill in UI moves to border-only.

## Tasks

T1. Remove selected fill from `UiCard` (always `UiColors.Card` unless explicit fill); rely on `UiBorder`.
T2. Equipment editor: replace `CompareBlueFill` background fills (Cells, Available, Rows) with border-only CompareBlue; keep compare behavior.
T3. Audit remaining selection fills (WorkControl rows, Pawn workspace, Palette) and migrate to border-only.
T4. Verify in game; verify.ps1; sync DLL.

## Log

L1. User: "algunos sistema de seleccion provocan cambio de color en su fondo. conclui que prefiero que solo sea por el borde." Wants comparison behavior preserved: select an element and compare with the next selection.
