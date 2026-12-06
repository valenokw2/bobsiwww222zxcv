# PixelOverlay UI refresh research

Baseline: release **v1.0.5.0**, tag `v1.0.5.0`, commit `539ffc8cd35fba65d0a1b6c014d86034adec44bf` (same commit as `main` at the time of research).

This folder documents a visual redesign of the existing PixelOverlay interface. It is research and planning only: no application XAML, C#, project dependencies, package identity, Game Bar registration, or runtime behavior is changed here.

## Documents

- [Current UI audit](AUDIT.md) — source-level review of the release UI, strengths, constraints, and pain points.
- [Design and platform research](RESEARCH.md) — Microsoft Fluent, Game Bar widget guidance, UWP XAML and WinUI 2 references.
- [Reference product analysis](REFERENCE-ANALYSIS.md) — practical interaction patterns from PowerToys, PureRef, EarTrumpet and DisplayFusion, mapped to PixelOverlay tasks.
- [Implementation plan](PLAN.md) — proposed visual direction, phases, acceptance criteria, and explicit non-goals.

## Ground rules

1. Start from the released `main` / `v1.0.5.0` baseline, not the closed PR #6 branch.
2. Keep the existing UWP Xbox Game Bar extension and its single-widget architecture.
3. Prioritize the settings/controller interface; preserve the transparent overlay surface unless a visual change is explicitly needed.
4. Treat this as a UI-only project first. Do not expand features or redesign persistence, image decoding, import, hotkeys, or Game Bar lifecycle.
5. Do not add WinUI 2 or other packages until a small compatibility spike proves that the dependency and resource setup work in this exact project.
6. Validate at real Game Bar widget sizes, not only in the Visual Studio designer.
7. Reuse proven interaction patterns selectively; do not copy another application's complete layout without validating the Game Bar constraints.

## Research status

The audit is based on the release XAML, code-behind, project file, app resources, release notes, and roadmap. Reference analysis uses public product handbooks and documentation. No live screenshot or runtime capture of the installed v1.0.5.0 UI was available during this pass, so pixel-level judgments remain provisional until a screenshot is compared against the source-level findings.
