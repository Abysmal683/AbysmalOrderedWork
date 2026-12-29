# Contributing to Abysmal Ordered Work

Thanks for wanting to improve Abysmal Ordered Work. This project is released under the MIT License; see [`LICENSE`](LICENSE).

## Issues and pull requests

- Open an **issue** to report a bug or propose an idea.
- Open a focused **pull request** for a change. Keep it to **one behavior per PR** so it can be reviewed and reverted cleanly.

## Before requesting review

A pull request is ready for review when:

- The project builds and `pwsh scripts/verify.ps1` passes.
- Keyed localization stays at parity across **English**, **Spanish** and **Spanish (Latin America)**.
- **Tests accompany behavior changes**; a behavior change without test coverage is not ready.
- The change reuses the existing UI helpers and layout rules. Start with [`docs/how-to/prepare-change.md`](docs/how-to/prepare-change.md), [`docs/how-to/develop.md`](docs/how-to/develop.md) and [`docs/reference/verification.md`](docs/reference/verification.md) instead of restating or bypassing them.

## Clean-room rule

Do not paste code or assets from mods with restrictive, non-commercial or unknown licenses. If you used a reference mod to understand behavior or UX, cite it in the PR and say what you consulted (for example, a capability check or a UI pattern). Concepts and public API behavior are fine; copied implementation or art is not.

## AI assistance

If AI assistance was used to prepare the PR, declare it in the PR body and describe what it helped with.

## Licensing of contributions

By submitting a contribution you agree that it is accepted under the repository's [MIT License](LICENSE). The maintainer reviews every change, may restructure it, and has the last word on whether and how it is merged.

## Do not include

Do not attach or commit saves, `Config/AbysmalOrderedWork` user data, or any private data (personal information, tokens, credentials, or logs containing them).
