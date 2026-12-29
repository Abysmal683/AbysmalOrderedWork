# Abysmal683 brand mod icon

Shared brand mod icon for Abysmal683 mods.

## What this is

`abysmal-mod-icon.png` is the shared brand mod icon for Abysmal683 mods: a 32x32 PNG with a limited colour palette. It was copied byte-for-byte from the canonical source `D:/RimWorld_ModProjects/AbysmalFramework/About/ModIcon.png` on 2026-12-29; the bytes are identical to that original.

The canonical original lives in the AbysmalFramework repository. This copy is the reuse stash inside AbysmalOrderedWork so the icon is not lost.

## How to use it in a mod

Copy `abysmal-mod-icon.png` to `<Mod>/About/ModIcon.png`. RimWorld 1.5+ loads `About/ModIcon.png` automatically, and the supported version of this suite is 1.7, so no `<modIconPath>` entry is needed in `About.xml`.

## Rules

- Keep it a 32x32 PNG with limited colours; RimWorld mod icons are shown at 32x32 in the mod list.
- Do not upscale it. Ask for a larger render from the source art if a bigger size is ever needed.
- Do not edit the artwork.

## Current consumers

- Abysmal Framework (`About/ModIcon.png`)
- Abysmal Ordered Work (`About/ModIcon.png`)
