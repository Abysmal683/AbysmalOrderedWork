# Panel size audit (hardcoded dimensions)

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

## Log
L1. User requested audit of hardcoded panel sizes for proportion adjustment.
