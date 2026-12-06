# Reference analysis — existing products and interaction patterns

Baseline under study: PixelOverlay v1.0.5.0. This document records product patterns that can be inspected in public product documentation. It is not a visual specification and does not authorize copying another product's complete interface.

## Scope and method

The goal is to reuse established interaction patterns for the actual PixelOverlay tasks: quick overlay adjustments, image selection, transform controls, GIF playback, hotkeys, and presets. The reference products are not direct competitors in every respect. Each is included for a narrow, named reason.

Evidence is strongest where an official handbook or product documentation describes the interaction. A product screenshot gallery is useful for visual inspection but does not, by itself, prove usability. Before implementation, compare these patterns with screenshots captured from PixelOverlay inside the real Xbox Game Bar host.

## Reference products

### 1. Microsoft PowerToys — settings information architecture

Sources:
- [PowerToys General settings](https://learn.microsoft.com/en-us/windows/powertoys/general)
- [PowerToys settings search and results](https://learn.microsoft.com/en-us/windows/powertoys/general#settings-search)

Observed patterns:
- A persistent settings search helps users locate a setting without knowing which module/page owns it.
- Settings are organized into clear sections and pages rather than presented as one undifferentiated form.
- Appearance/behavior and application-wide configuration are separated from feature-specific controls.
- The UI communicates update progress, completion, and error states rather than silently changing state.

Potential PixelOverlay use:
- Borrow the principle of grouping controls by user intent (Appearance, Transform, Playback, Visibility), not PowerToys' full navigation shell.
- Consider search only if the settings surface grows substantially; at the current feature count, a search field would consume scarce space without clear benefit.
- Make import, loading, empty-library and failure states explicit.

Do not copy:
- PowerToys is a large multi-module desktop settings app. Its navigation density and persistent sidebar are not suitable assumptions for a 360–700 epx Game Bar widget.

### 2. PureRef — image-first workspace and contextual actions

Sources:
- [PureRef navigation](https://www.pureref.com/handbook/navigation/)
- [PureRef image selection and operations](https://www.pureref.com/handbook/images/)
- [PureRef keyboard shortcuts](https://www.pureref.com/handbook/shortcuts/)
- [PureRef settings and theme colors](https://www.pureref.com/handbook/settings/)

Observed patterns:
- The image canvas remains the primary content; menus and many commands stay out of the way until requested.
- Right-click menu and keyboard shortcuts provide access to secondary actions.
- Image selection is explicit; multi-select and selection operations are predictable.
- The handbook documents image replacement, relinking missing sources, crop reset, locking, and deletion as distinct actions.
- Theme colors distinguish primary, secondary, success, warning, danger, disabled, selection and input surfaces.

Potential PixelOverlay use:
- Keep the actual overlay preview/image as the visual priority.
- Make Library thumbnail cards image-first; place filename/format as supporting metadata.
- Put less-frequent image actions in a contextual menu or a selected-item action area rather than repeating prominent buttons on every row.
- Use clear selection styling and separate destructive removal from ordinary selection.
- Reuse semantic color roles for selection, focus, disabled and destructive states.

Do not copy:
- PureRef is a large canvas application. Its global context-menu/shortcut-first interaction is not a replacement for visible controls in a small Game Bar settings widget, where discoverability matters.

### 3. EarTrumpet — compact flyout and expanded control surface

Source:
- [EarTrumpet usage guide](https://thedocs.io/eartrumpet/usage_guide/)

Observed patterns:
- A compact flyout surfaces the high-frequency controls first.
- The flyout groups active applications by output device and keeps each item's slider and mute action adjacent.
- A separate standalone mixer provides a larger workspace for users who need more detail.
- Drag/drop and context-menu routes coexist for moving an app between devices.

Potential PixelOverlay use:
- Separate frequent operations from detailed configuration: quick visibility/playback actions should be easy to reach, while less frequent transform details can live in grouped sections.
- Keep a control and its immediate action visually adjacent (for example, numeric value next to slider; play/pause next to GIF speed).
- Avoid making the small Game Bar widget behave like a full desktop settings window.

Do not copy:
- EarTrumpet's flyout is optimized for a list of active audio sessions, not a visual editor. Its row layout should not be transplanted wholesale.

### 4. DisplayFusion — profiles as saved configurations

Sources:
- [DisplayFusion screenshots](https://www.displayfusion.com/screenshots/)
- [Monitor profile workflow](https://www.displayfusion.com/HelpGuide/WorkingWithDisplayFusionMonitorProfiles/)
- [DisplayFusion beginner's guide](https://www.displayfusion.com/HelpGuide/DisplayFusionBeginnersGuide/)

Observed patterns:
- Profile creation, applying, overwriting, renaming and deleting are distinct operations.
- Profiles can be loaded through the main configuration surface and through shortcuts/quick-access routes.
- The monitor configuration view combines a visual representation with structured settings.
- The screenshot gallery provides concrete examples of profile management and advanced settings layouts.

Potential PixelOverlay use:
- Give presets a clear lifecycle: name and save; select and apply; rename/delete only through an intentional management action.
- Keep Apply as the primary action for a selected preset and Delete as a quiet destructive action.
- Distinguish the current live adjustment state from the saved preset list.
- If preset count grows, use compact rows with name and clear action affordances.

Do not copy:
- DisplayFusion is a broad multi-monitor desktop utility with many tabs and dialogs. Its density is not appropriate for PixelOverlay's constrained widget.

## Cross-product findings

| PixelOverlay problem | Reusable pattern | Best reference |
|---|---|---|
| Long, flat Adjust page | Group settings by user intent | PowerToys |
| Image library is text-first | Image-first content, clear selection, contextual secondary actions | PureRef |
| Preview competes with settings | Keep primary visual content dominant; expose secondary actions on demand | PureRef |
| Too many controls visible at once | Compact high-frequency surface, detailed controls grouped separately | EarTrumpet |
| Presets compete with image library | Explicit save/apply/manage lifecycle; apply is primary | DisplayFusion |
| Weak UI state feedback | Semantic status colors and explicit progress/error states | PowerToys, PureRef |
| Inconsistent action importance | Distinguish primary, secondary and destructive actions | PureRef, DisplayFusion |

## Proposed pattern decisions for PixelOverlay

These are hypotheses to validate against the real Game Bar viewport, not final design decisions:

1. Keep Import as the single primary action in the header or empty preview state.
2. Keep preview visually prominent, but allow its height to shrink at the 360 epx minimum width / constrained height.
3. Keep Adjust and Library as the two main destinations; do not add a sidebar.
4. Group Adjust controls by intent. Within a group, align labels, values and controls consistently.
5. Show GIF-only controls only when a GIF is selected, preserving current behavior.
6. Use thumbnail-first Library items with a clear selected state. Keep removal secondary and destructive.
7. Keep Presets within Library for now. Give Save and Apply clear prominence; place Rename/Delete in a restrained management affordance if supported by the existing model.
8. Keep common overlay actions visible; move genuinely secondary actions to a context menu only where keyboard and gamepad discoverability remain acceptable.
9. Define semantic states (normal, hover, pressed, focus, selected, disabled, warning/error) before styling individual controls.
10. Prefer the current UWP XAML control stack initially. Do not introduce a new UI framework merely to reproduce patterns that can be implemented with existing controls.

## Constraints and validation questions

- Settings extension manifest: default 430×720 epx; minimum 360×420 epx; maximum 700×1080 epx. The actual host viewport and chrome must be measured in Game Bar.
- The overlay widget itself is a separate surface. Keep it transparent, lightweight and visually unobtrusive.
- Validate mouse, keyboard and gamepad focus behavior; do not rely on hover or right-click as the only discovery mechanism.
- Verify whether the Game Bar host exposes theme changes to the UWP page as expected.
- Compare empty, image-selected, GIF-selected, empty-library, populated-library and preset states.
- Capture real screenshots before choosing exact density, spacing, preview height, or color values.

## Gaps in this research

- No live PixelOverlay screenshots were available in this pass.
- ShareX was considered as a possible image/history reference, but a sufficiently reliable official UI source was not confirmed in this pass; it is intentionally not used as evidence here.
- The EarTrumpet guide is a third-party documentation mirror, not a primary project design specification.
- This is a pattern audit, not moderated user research or usability testing.

## Decision

Use PowerToys, PureRef, EarTrumpet and DisplayFusion as focused references for different problems. Do not select one product as the overall visual template. The PixelOverlay design should combine only the patterns that solve its specific tasks and survive the Game Bar size/input constraints.
