# Mannequin preview: live pawn rendering study

## Context
The static mannequin preview (EquipmentMannequinPreview) builds graphics manually from ApparelGraphicRecordGetter and draws body/head/apparel with manual offsets. A full-body garment such as a burqa is drawn too high (head classification). The attempted head-only classification fix broke layering (burqa drawn behind the head) and was reverted.

## Study options
1. Live pawn rendering: spawn a temporary Pawn (or reuse a PawnRenderTree) and draw it with the game's own render tree/offsets (pawns expose PawnRenderTree / Pawn.DrawAt; PortraitsCache.Get renders a real pawn portrait). Risk: side effects of creating/destroying a Pawn; performance; save pollution; need a fake map/location.
2. Reuse `PortraitsCache.Get` with a temporary pawn already dressed with the plan items (the mod already uses PortraitsCache for pawn portraits). Risk: camera/rotation, portrait size limits, dressing/un-dressing recursion.
3. Keep static graphics but derive the correct anchor per garment from the same rule the game uses (body frame vs head node): e.g. draw all apparel in the body frame (bodyCenter) and only use headCenter for garments whose apparel layer is head-only; investigate the game's PawnRenderNode_Apparel anchoring.
4. Hybrid: static for body/apparel, live pawn only for hard cases.

## Tasks
T1. Investigate option 3 first (cheap, no pawn lifecycle) — verify anchor rule with 1.6 render tree.
T2. If not reliable, evaluate option 2 (PortraitsCache with temporary pawn) — check performance and side effects.
T3. Document decision + implement once validated.

## Log
L1. User: burqa drawn too high; the head-only classification broke layering (behind head) and is reverted. Wants to study a live-mannequin approach before trying again.

## Round 9 decision (option A)

S1. Refine the static mannequin preview (no Pawn objects, no map/world lifecycle): use real per-garment anchors (body vs head node from apparel layer/group), apply full wornGraphicData offsets/scales for all apparel (not only pack items), head/hair offsets from HeadTypeDef, body type scale; keep per-Game weak caches; never create Pawn/Thing instances or static Game caches.

## Round 10 burqa fix

S2. Static mannequin: full-body head-covering garments (e.g. burqa: Overhead layer / FullHead apparel covering head+torso) must cover the head on the mannequin; currently the burqa renders without covering the head (appears in front of clothes but head not covered). Head-only garments and elongated garments already align correctly; fix only the full-body/head-covering case without regressing others. No pawn/thing instances.
