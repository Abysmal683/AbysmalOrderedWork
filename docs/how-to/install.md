---
title: install
owner: TBD
sources:
  - docs/how-to/install.md
verified: 9ba4402
status: stale
---

# How to install

Last reviewed: **2026-12-29**.

## Requirements

- **Abysmal Framework 0.2.0 or later** (`packageId` `Abysmal683.AbysmalFramework`) is a required dependency for Slice 2 (layout/drag/scroll types and startup hooks). Install it as its own mod folder at `RimWorld/Mods/AbysmalFramework`, including its own `Assemblies/Abysmal.Framework.dll`; do not copy that DLL into Abysmal Ordered Work's `Assemblies` folder.
- Abysmal Ordered Work declares the dependency in `About/About.xml` (`modDependencies` plus `loadAfter`), so RimWorld requires and loads Abysmal Framework before Abysmal Ordered Work.

## Install
1. Install the Abysmal Framework mod at `RimWorld/Mods/AbysmalFramework`.
2. Copy this folder to `RimWorld/Mods/AbysmalOrderedWork`. Its `Assemblies` folder contains only `AbysmalOrderedWork.dll` and `AbysmalOrderedWork.Core.dll`.
3. Enable Abysmal Framework and Abysmal Ordered Work; enable Abysmal Ordered Work after work mods (Job Splitter, Some More Jobs, Compact Work Tab, etc.).
4. Back up the save before enabling.
