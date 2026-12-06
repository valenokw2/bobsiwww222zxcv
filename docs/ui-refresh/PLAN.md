# PixelOverlay interface rebuild plan

## Objective

Rebuild the visual interface of the v1.0.5.0 release so it feels like a deliberate, modern Windows utility inside Xbox Game Bar. This phase is about presentation and usability, not new functionality.

## Non-goals

Do not:
- Reintroduce or cherry-pick PR #6.
- Add multi-layer scenes or any other new product capability.
- Change image import, decoding, GIF playback, persistence, hotkeys, opacity semantics or profile behavior.
- Change Game Bar extension identity, registration, activation, widget count or window architecture.
- Migrate to WinUI 3 / Windows App SDK.
- Replace the overlay renderer or add expensive visual effects.
- Add a package dependency before a separate compatibility decision.

## Proposed visual concept

**Direction: Fluent-inspired dark utility panel.**

Principles:
- Compact, calm, purposeful; no gamer RGB aesthetic.
- One primary accent color, neutral surface layers, clear text contrast.
- Sentence-case labels and a small semantic type ramp.
- Consistent spacing and corner radii.
- Clear distinction between primary action, secondary action, destructive action and quiet metadata.
- Native focus and input states preserved.

### Page composition

1. **Header**
   - Compact product identity and short descriptor.
   - Primary Import action with icon + text.
   - Avoid a tall banner.

2. **Preview**
   - Visually important but height-adaptive.
   - Empty state doubles as a clear import/drop target.
   - Selected image gets a subtle boundary/selection treatment; no unnecessary decorative frame.

3. **Primary navigation**
   - Two clear destinations: Adjust and Library.
   - Use a compact tab/segmented pattern that remains understandable at narrow widths.
   - Keep the navigation implementation simple; do not make NavigationView a prerequisite.

4. **Adjust**
   - Group related properties:
     - Appearance: opacity and Game Bar opacity behavior.
     - Transform: scale, rotation, position, center/reset actions.
     - Playback: GIF speed and play/pause, visible only for GIFs.
     - Visibility: hotkey and hide/show actions.
   - Use consistent label/value alignment and compact control spacing.
   - Avoid a single uninterrupted stack of unrelated controls.

5. **Library**
   - Thumbnail-first image collection with filename/format metadata.
   - Clear selected state and visible keyboard focus.
   - Import action remains available.
   - Remove action should be visually secondary/destructive and not dominate every row.

6. **Presets**
   - Distinct subsection within the Library destination, visually subordinate to image selection.
   - Compact list rows with clear Apply action and restrained Delete action.
   - Do not add preset capabilities in this phase.

## Responsive behavior

Use the settings widget's declared 360–700 epx width range and 420–1080 epx height range. Its manifest default is 430×720 epx. Use actual available dimensions and at least two tested layout states:
- **Compact/narrow:** shorter preview, one-column groups, compact labels, no side-by-side controls that cause clipping.
- **Wide:** more breathing room; optionally allow preview and adjustment content to share horizontal space if the host width genuinely supports it.

Do not blindly use desktop app breakpoints. The PixelOverlay settings manifest declares a 430×720 epx default, 360×420 minimum and 700×1080 maximum. General Game Bar desktop/compact recommendations are useful context, but this controller's own manifest and actual host dimensions take precedence.

## Phased implementation

### Phase -1 — Reference and pattern research
- Review the focused reference products in [REFERENCE-ANALYSIS.md](REFERENCE-ANALYSIS.md).
- Inspect actual product screenshots and documented interaction flows, not only marketing pages.
- Map each observed pattern to a specific PixelOverlay problem and record why it does or does not transfer to a Game Bar widget.
- Add further references only when they provide evidence for a concrete task; avoid collecting visual inspiration without an interaction rationale.
- Capture the current PixelOverlay UI in Game Bar so reference patterns can be compared against the real host viewport.
- Revise the proposed visual concept only after this comparison; do not treat the current dark Fluent-inspired direction as final.

Deliverable: approved pattern shortlist and a revised design direction, with links and evidence.

### Phase 0 — Baseline capture
- Install/launch v1.0.5.0 in Xbox Game Bar.
- Capture screenshots of Settings in the smallest practical size and a normal desktop size.
- Capture the overlay in empty, image-loaded and GIF-loaded states.
- Record the actual widget dimensions, theme behavior, and any host chrome that affects available content.
- Confirm the working branch is based on `main` / v1.0.5.0.

Deliverable: baseline screenshots and measured viewport notes.

### Phase 1 — Visual system foundation
- Define semantic color, typography, spacing, radius and control-height tokens.
- Create a small resource dictionary for brushes and styles.
- Apply styles to existing controls before replacing control types.
- Preserve built-in focus visuals and verify resource initialization.
- Build and launch after each small XAML/resource change.

Deliverable: a consistent visual language with no behavior changes.

### Phase 2 — Settings page hierarchy
- Rework header, preview proportions, navigation and section grouping.
- Improve empty/selected/loading/error states.
- Keep the existing bindings and event handlers intact.
- Make compact and wide states deliberate.

Deliverable: redesigned Adjust page with existing controls and behavior.

### Phase 3 — Library and presets presentation
- Replace text-first image rows with a thumbnail-based presentation using existing image records and loading services.
- Clarify selected, hover, focus and empty states.
- Separate presets visually without changing their model or storage behavior.

Deliverable: redesigned Library/Presets UI using existing data.

### Phase 4 — Optional control-library evaluation
- Only if required, create a separate WinUI 2 compatibility spike.
- Check package compatibility with the current UWP target, Game Bar SDK, build pipeline and signing/packaging.
- Test `XamlControlsResources` initialization and representative controls in a disposable branch.
- Do not merge the dependency until the spike is clean and the visual benefit is clear.

Deliverable: a go/no-go note; no automatic migration.

### Phase 5 — Validation and polish
- Test real Game Bar host at compact and desktop sizes.
- Test keyboard-only and gamepad focus navigation where supported.
- Verify touch target sizing and pointer hover/pressed states.
- Verify long filenames, empty library, large library, GIF/non-GIF visibility, disabled controls and error states.
- Confirm no changes to persistence, import, image rendering, hotkeys, click-through, transparency or activation.
- Run the existing Release MSIX/installer workflow.

Deliverable: UI refresh ready for review, with screenshots and a behavior regression checklist.

## Acceptance criteria

- The interface has a coherent visual system rather than unrelated default controls.
- The primary import action and current image state are immediately understandable.
- Adjust controls are grouped by purpose and remain usable without clipping.
- Library items are recognizable without reading every filename.
- Empty, selected, hover, pressed, focus, disabled and error states are visually consistent.
- Compact and wide Game Bar sizes both work.
- Keyboard focus remains visible and follows the visual order.
- Overlay transparency and in-game visual footprint remain unchanged.
- No feature behavior, persistence schema, package identity or Game Bar architecture changes in this phase.
- Release build and live Game Bar smoke test pass.

## First implementation slice

Start with only:
1. Resource tokens and shared styles.
2. Header + preview proportions + primary navigation.
3. Appearance/Transform/Playback/Visibility section grouping.

Do not start thumbnail virtualization, new control packages or a full library redesign until the first slice is running correctly in Game Bar and its visual direction is approved.
