# Current interface audit — v1.0.5.0

## Scope and inspected files

Baseline: `main` / tag `v1.0.5.0`, commit `539ffc8cd35fba65d0a1b6c014d86034adec44bf`.

Inspected:
- `Views/SettingsPage.xaml`
- `Views/SettingsPage.xaml.cs`
- `Views/OverlayPage.xaml`
- `App.xaml`
- `PixelOverlay.csproj`
- `Package.appxmanifest` — confirmed settings widget default size 430×720 epx, minimum 360×420, maximum 700×1080; resize supported. The separate pinned overlay widget defaults to 300×300 epx, minimum 80×80.
- `docs/ROADMAP.md`
- `RELEASE-NOTES.md` and v1.0.5.0 release metadata

## Existing structure

### Settings/controller page

The page is a single XAML `Grid` with:
- 16 epx outer padding and 12 epx row spacing.
- A header with the all-caps product name, a short subtitle, and an Import image button.
- A fixed-height 190 epx preview surface.
- A two-page `Pivot`: **Adjust** and **Library & presets**.

The Adjust page is a vertical scroll stack containing:
- Opacity slider and value text.
- Ignore Game Bar opacity checkbox and explanatory text.
- Visibility hotkey checkbox and Hide / Show actions.
- Scale and rotation sliders.
- Center, Reset transform and Reset rotation actions.
- X/Y position text boxes.
- GIF playback speed and play/pause controls.

The Library & presets page contains:
- A Recent images heading and a text-first `ListView` with Remove actions.
- Preset name input and Save preset action.
- A text-first preset list with Apply and Delete actions.

### Overlay page

The runtime overlay is intentionally minimal:
- Transparent root surface.
- One stretched image with a `CompositeTransform`.
- A small empty-state hint.
- Pointer hit testing disabled for the overlay image and hint.

This should remain visually unobtrusive and transparent. The main redesign target is the settings/controller UI, not the in-game overlay renderer.

### Shared visual resources

`App.xaml` currently defines:
- `PanelBrush` as a dark translucent brush.
- `AccentBrush` as a blue brush.
- A global TextBlock font family of Segoe UI.

There is no broader resource dictionary, semantic type scale, spacing scale, shared control style system, or explicit light/dark theme strategy in the inspected app resources. Most controls currently use platform defaults.

### Technology baseline

The project is a classic UWP XAML C# project:
- `Windows.UI.Xaml` controls and namespaces.
- `TargetPlatformVersion 10.0.26100.0`.
- `TargetPlatformMinVersion 10.0.19041.0`.
- `Microsoft.NETCore.UniversalWindowsPlatform 6.2.14`.
- `Microsoft.Gaming.XboxGameBar 7.3.2607010`.
- No `Microsoft.UI.Xaml` WinUI 2 package in the inspected project file.

## What already works in the visual structure

- Clear division between the settings/controller surface and the transparent overlay.
- A preview is available before users adjust image properties.
- Existing controls expose the essential image adjustments without a complex navigation tree.
- The page is scrollable, which is safer than forcing every control into a fixed-height widget.
- The runtime overlay has a deliberately small visual footprint.

These are useful foundations; the redesign should not discard them just to look different.

## Main UI problems to solve

1. **Weak hierarchy.** Product title, section titles, helper copy, control labels and actions are mostly plain TextBlocks with limited typographic distinction.
2. **Generic control appearance.** Buttons, checkboxes, sliders, text boxes, Pivot headers and lists mostly inherit default system styling. The app has an accent brush but no coherent component language.
3. **Oversized fixed preview allocation.** A fixed 190 epx preview can consume a substantial portion of a narrow Game Bar controller, leaving the actual controls crowded.
4. **Long, flat Adjust page.** All properties appear in one vertical sequence. Related controls are not visually grouped into compact cards/sections.
5. **Library is text-first.** Image records are represented by names and Remove buttons rather than recognizable thumbnails and clear selection states.
6. **Presets compete with the library.** Images and presets share one page without a strong visual separation or clear hierarchy.
7. **Import is over-prominent and under-integrated.** Import is a header action, while drag/drop is an invisible capability; the empty preview should communicate the drop target and import action more clearly.
8. **Limited feedback states.** Empty, selected, disabled, loading, error and hover/focus states need a consistent visual treatment.
9. **No defined compact/wide composition.** The layout is mostly fixed and vertical rather than deliberately adapting to the actual widget viewport.
10. **Branding is text-only.** The title uses all caps and there is no deliberate product mark, compact icon treatment or cohesive accent system.

## Risks and constraints

- The widget is hosted by Xbox Game Bar. Its available size and input model are not the same as a normal full-window desktop app. The manifest gives the Settings extension a 430×720 epx default, 360×420 minimum and 700×1080 maximum; the separate overlay widget has a 300×300 default and 80×80 minimum.
- General Game Bar guidance describes desktop widget widths of 240–600 epx and compact-mode widths of 464–900 epx, but PixelOverlay's settings extension explicitly declares a narrower 360–700 epx range in its manifest. The app-specific manifest is the immediate implementation constraint; the general guidance is context, not a replacement for it.
- Game Bar supports mouse/keyboard, keyboard-only, gamepad and touch. Focus visibility and predictable focus order are important, not optional polish.
- The app's existing XAML resources have previously been sensitive to resource initialization. Do not introduce a large theme/control framework in one step.
- Do not use the closed PR #6 implementation as the new baseline. It is closed unmerged; this audit is based on the release branch.

## Initial design direction

Aim for a **compact Fluent-inspired utility panel**, not a generic settings form:
- One restrained dark surface with clear surface levels and a single accent.
- A compact header with product identity and a visually clear primary Import action.
- A preview that can collapse or become shorter when the viewport is narrow.
- A clear primary navigation pattern for **Adjust** and **Library**; presets should be visually subordinate to the image library unless product discovery says otherwise.
- Adjustment groups such as Appearance, Transform and Playback, each with consistent labels, value readouts and spacing.
- A thumbnail-based image library with obvious selected, hover, focus and empty states.
- Shared styles and semantic resources so future controls inherit the same visual language.
- No unnecessary animations, gradients, acrylic effects or heavy chrome that would distract during gameplay.
