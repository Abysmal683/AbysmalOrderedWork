---
title: install
owner: TBD
sources:
  - docs/how-to/install.md
verified: 9ba4402
status: stale
---

# How to install

Last reviewed: **2026-12-25**.

## Requirements

- **Abysmal Framework** (`packageId` `Abysmal683.AbysmalFramework`) is a required dependency. Install it as its own mod folder at `RimWorld/Mods/AbysmalFramework`, including its own `Assemblies/Abysmal.Framework.dll`; do not copy that DLL into Ordered Work's `Assemblies` folder.
- Ordered Work declares the dependency in `About/About.xml` (`modDependencies` plus `loadAfter`), so RimWorld requires and loads Abysmal Framework before Ordered Work.

## Install
1. Install the Abysmal Framework mod at `RimWorld/Mods/AbysmalFramework`.
2. Copy this folder to `RimWorld/Mods/OrderedWork`. Its `Assemblies` folder contains only `OrderedWork.dll` and `OrderedWork.Core.dll`.
3. Enable Abysmal Framework and Ordered Work; enable Ordered Work after work mods (Job Splitter, Some More Jobs, Compact Work Tab, etc.).
4. Back up the save before enabling.
