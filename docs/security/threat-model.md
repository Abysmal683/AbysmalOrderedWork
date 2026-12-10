---
title: Threat model
owner: nightmare123487
sources:
  - docs/security/data-classification.md
verified: db7006b
status: current
---

# Threat model

STRIDE review is not applicable for a single-player local mod. Main risks are save corruption from malformed profile JSON and mod incompatibility. Mitigations: profile validation in WorkConfigReconciler, restart boundary for generated definitions.
