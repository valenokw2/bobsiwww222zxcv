# PixelOverlay UI redesign v2 — design direction

Status: proposed implementation direction
Baseline: `main` / v1.0.5.0
Target: Settings extension only; preserve the transparent runtime overlay.

## Why the previous pass failed

The first refresh changed surface colors, padding and grouping, but retained the same stock-form composition: a header, a large preview, a Pivot and a vertical list of settings. It made the existing form more orderly without giving PixelOverlay a recognizable visual identity. Repeating that treatment with more rounded cards or more accent colors would not solve the problem.

## Product-specific design thesis

**PixelOverlay should feel like a precision alignment instrument, not a generic settings dialog.**

The core job is to place and tune a visual element over a running game. The interface should borrow its visual grammar from optical calibration tools and compact studio hardware: a measured preview stage, alignment marks, restrained technical readouts and direct controls. The visual signature belongs in the preview stage and the control geometry; it should not be spread across decorative cards.

This is not a military HUD, RGB gamer skin, or skeuomorphic hardware imitation. No fake telemetry, invented measurements, glow, scanlines or gratuitous grids.

## Visual system

### Palette

| Token | Hex | Use |
|---|---|---|
| Canvas | `#171D24` | Main settings surface |
| Work surface | `#202A34` | Preview stage and selected work area |
| Raised surface | `#293642` | Focused/raised control surfaces only |
| Divider | `#3B4A57` | Structural separators |
| Primary text | `#E8EEF3` | Main labels and values |
| Secondary text | `#A4B2BE` | Helper copy and metadata |
| Calibration accent | `#63D6CC` | Active selection, focus and primary action |
| Destructive | `#E28B83` | Remove/delete only |

The accent is a cool calibration signal, not a broad decorative fill. Use it sparingly.

### Typography

- Segoe UI / Segoe UI Variable where available; retain the Windows-native font stack.
- Page title: 18–20 epx, semibold.
- Section title: 13–14 epx, semibold.
- Control label: 12–13 epx, medium.
- Helper text: 11–12 epx with readable contrast.
- Numeric readouts: Segoe UI with tabular figures if supported by the current XAML target; avoid a global monospace aesthetic.
- Sentence case throughout. No all-caps micro-labels.

### Geometry and surfaces

- Use one main surface, one preview-stage surface and thin separators.
- Do not wrap every group in an identical rounded card.
- Use a small set of radii: 4 epx for controls, 6 epx for the stage, no pill-shaped decoration.
- Use 8/12/16 epx spacing increments.
- Preserve native focus visuals or replace them with an equally visible custom focus state.
- Keep transitions limited to direct feedback from user actions.

## Composition

Default settings widget: 430×720 epx. Supported range: 360×420 to 700×1080 epx.

### Adjust — default/narrow composition

```text
┌────────────────────────────────────┐
│ Pixel Overlay             [Import] │  compact title rail
├────────────────────────────────────┤
│                                    │
│       PREVIEW / ALIGNMENT STAGE    │  ~132–148 epx
│    checkerboard + image + marks   │
│                                    │
├────────────────────────────────────┤
│   Adjust                  Library  │  flat navigation
├────────────────────────────────────┤
│ Opacity                         82%│
│ ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━ │
│                                    │
│ Transform                          │
│ Scale                         100% │
│ ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━ │
│ Rotation                       0°  │
│ ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━ │
│ Position        [ X       ] [ Y   ] │
│ [Center] [Reset transform]         │
│                                    │
│ Visibility                         │
│ [✓] Ctrl+Alt+O to hide/show        │
│ [Hide overlay]       [Show overlay]│
│                                    │
│ GIF playback (GIF only)            │
└────────────────────────────────────┘
```

The preview is the signature element, not a banner. It uses a subtle transparency checkerboard, corner registration marks and a center reference mark. The image remains the dominant content. The marks communicate placement and scale; they must never imply false precision or obstruct the image.

### Library composition

```text
┌────────────────────────────────────┐
│ Pixel Overlay             [Import] │
│ [Adjust]                 Library   │
│                                    │
│ [ thumbnail ] [ thumbnail ] [ + ]  │
│ name.png      name.gif      Import │
│                                    │
│ Presets                            │
│ Default profile       [Apply] [⋯]  │
│ Game profile          [Apply] [⋯]  │
└────────────────────────────────────┘
```

- Image selection is visual and thumbnail-first; avoid text-only rows.
- Use a compact 3-column grid at 430 epx, adapting to 2 columns at the narrowest width if needed.
- Selection is a clear outline and selected marker, not a large colored card.
- Remove is a contextual/secondary action; do not repeat a destructive button on every item.
- Presets are a separate lower section, visually subordinate to image selection.

## Responsive behavior

- At 360–420 epx width: one-column controls, 2-column image grid, compact preview stage, no side-by-side sections.
- At 421–520 epx: default 3-column library grid; controls remain one-column for scanability.
- Above 520 epx: use extra width for a more spacious preview and optionally a two-column control arrangement only when each control retains adequate width.
- At 420 epx height: keep the header, stage and navigation compact; the settings content scrolls. Never compress controls until labels or focus targets become unusable.
- Preserve the manifest sizes and Game Bar host behavior.

## Interaction and state design

- Import is the only primary action.
- Empty preview is an explicit import/drop target with a concise instruction.
- Loaded preview shows the selected image without fake file metadata.
- GIF-only controls appear only for GIF content.
- Sliders keep live value readouts.
- Disabled, hover, pressed, focused and selected states must be distinguishable without relying on color alone.
- Library needs empty, populated, selected and removal-confirmation/error states.
- Keyboard/gamepad focus order follows the visual reading order.

## Rejected directions

1. **More rounded cards:** rejected because it would preserve the same generic settings-form structure.
2. **RGB / neon gaming HUD:** rejected because it distracts from image placement and is not grounded in the product's purpose.
3. **Full desktop sidebar:** rejected because the Game Bar settings viewport is only 430 epx wide by default.
4. **WinUI 2 / WinUI 3 migration:** rejected for this phase; use the existing UWP XAML stack and validate each resource/control change in the real host.
5. **Decorative telemetry:** rejected unless the application has a real value and behavior to display.

## Implementation sequence

1. Replace the cosmetic first-pass direction with this visual system on a clean branch from `main`.
2. Rebuild the Settings shell and Adjust composition; retain every existing control name, binding, event handler and code-behind contract.
3. Add the preview-stage treatment without changing preview image transforms, pointer handling or overlay rendering.
4. Rebuild Library as a thumbnail-first grid using existing image records and loading paths; keep presets as a separate subsection.
5. Run static XAML checks and the existing Windows MSIX/Setup CI workflow.
6. Verify in the actual Xbox Game Bar host at 360×420, 430×720 and a wider size. Do not call the redesign complete based on CI alone.

## Non-negotiable behavior constraints

No changes to import/decoding, GIF playback logic, persistence schema, hotkeys, opacity semantics, transform math, click-through, overlay transparency, Game Bar extension identity, activation, widget count or single-overlay architecture. No new package dependency.
