# Design and platform research

Research date: 2026-12-06.

The recommendations below prioritize official Microsoft guidance. The project is a UWP Xbox Game Bar widget, so general Windows/Fluent guidance must be filtered through Game Bar's widget constraints.

## 1. Game Bar is the primary design constraint

### Game Bar design principles
https://learn.microsoft.com/en-us/xbox/game-bar/designguide/introduction

Microsoft describes Game Bar widgets as glanceable, immediately actionable tools that should help a player act in roughly five seconds, preserve performance, and scale across desktop and compact experiences.

Implications for PixelOverlay:
- Make the primary action and current image state immediately obvious.
- Avoid a settings page that feels like a long desktop preferences dialog.
- Keep the runtime overlay itself minimal and performance-conscious.
- Make the controller usable at compact sizes and at a distance when applicable.

### Desktop and compact modes
https://learn.microsoft.com/en-us/xbox/game-bar/designguide/gamebar-modes

The guidance distinguishes:
- Desktop mode: configurable, multi-widget, mouse/keyboard-oriented.
- Compact mode: focused, linear, controller/touch-oriented.

https://learn.microsoft.com/en-us/gaming/game-bar/designguide/gamebar-modes

The published widget width recommendations are:
- Desktop mode: 240–600 epx.
- Compact mode: 464–900 epx.

Implications:
- Do not design only for a wide Visual Studio preview.
- Establish a compact baseline first, then use extra width for a more spacious composition.
- Avoid a permanent two-column layout unless the minimum supported width makes it genuinely usable.

### Widget UI and input handling
https://learn.microsoft.com/en-us/gaming/game-bar/designguide/widgetui

Microsoft calls out UI scaling between compact and desktop modes and support for gamepad, mouse/keyboard, keyboard-only and touch. Controls should have deliberate rest, hover, press, focus, focus+hover, focus+press and inactive states. Focus should remain visible and predictable.

Implications:
- Every interactive element needs visible keyboard/gamepad focus.
- Do not communicate state by color alone; pair icons/labels with selected/disabled states.
- Keep hit targets and spacing usable for touch/gamepad where the host supports them.
- Verify tab order and controller focus order after changing the layout.

## 2. Fluent visual language

### Windows design guidelines
https://learn.microsoft.com/en-us/windows/apps/design/devices/designing-for-mr

The current Windows design guidance groups the fundamentals into color, commanding, elevation, geometry, iconography, layout, materials, motion, navigation, typography, usability, widgets and writing.

Implications:
- Define a small semantic color palette rather than styling each control independently.
- Use spacing, alignment and typography to communicate hierarchy before adding decoration.
- Reserve accent color for primary actions, selection and meaningful state.
- Use elevation/surface contrast sparingly; the app sits over a game, so the settings panel should remain calm.

### Fluent 2 typography
https://fluent2.microsoft.design/typography

Fluent typography emphasizes readable hierarchy, Segoe as the Windows-native type family, sentence case, consistent baseline alignment and accessible contrast. The page calls for at least 4.5:1 contrast for standard text and 3:1 for large text.

Implications:
- Replace the all-caps header treatment with sentence case or a restrained product wordmark.
- Define named text roles (page title, section title, body, secondary, value/metadata).
- Keep secondary helper copy legible; avoid making it so dim that it disappears on a translucent dark panel.

## 3. UWP XAML styling and layout

### XAML styles
https://learn.microsoft.com/en-us/windows/uwp/controls-and-patterns/xaml-styles

XAML styles allow reusable property sets for controls and can be declared inline, at page scope, in App.xaml, or in shared resource dictionaries.

Implications:
- Start with shared styles for Button, TextBox, Slider, CheckBox, ListViewItem and TextBlock roles.
- Keep style resources small and scoped; avoid rewriting every ControlTemplate before the basic hierarchy is validated.
- Centralize dimensions and colors so visual iteration is cheap.

### ResourceDictionary and resource references
https://learn.microsoft.com/windows/uwp/design/controls-and-patterns/resourcedictionary-and-xaml-resource-references

Resource dictionaries are the standard way to share brushes, styles, templates and animations through `StaticResource` / `ThemeResource`.

Implications:
- Introduce a small `Styles/ThemeResources.xaml` and `Styles/ControlStyles.xaml` only after verifying resource loading in the existing UWP app.
- Keep the app's existing resources intact while adding dictionaries incrementally.
- Do not repeat the previous resource-initialization failure mode: add one dictionary, build, launch the Game Bar widget, then proceed.

### Responsive XAML layout
https://learn.microsoft.com/en-us/windows/apps/develop/ui/layouts-with-xaml

XAML visual states and adaptive triggers can change layout when the available effective width/height crosses a breakpoint.

https://learn.microsoft.com/en-us/windows/apps/design/layout/responsive-design

Microsoft distinguishes responsive reflow/reposition/resize/show-hide from fully adaptive replacement layouts.

Implications:
- Use the actual widget viewport dimensions, not assumptions about device model.
- Consider at least compact and wide controller states.
- At narrow sizes, reduce preview height and stack groups; at wider sizes, consider a side-by-side preview and controls only if the actual host width allows it.
- Test resizing continuously; avoid layout jumps and clipped controls.

### Keyboard accessibility
https://learn.microsoft.com/en-us/windows/apps/design/accessibility/keyboard-accessibility

Keyboard access is a primary interaction model. Tab order should match the visual reading order, and every interactive control must be reachable and have a visible focus treatment.

Implications:
- Define and test TabIndex / focus traversal after visual reordering.
- Ensure custom tab buttons and icon buttons expose accessible names.
- Do not remove built-in focus visuals without replacing them.

## 4. Technology options

### WinUI 2 for UWP
https://learn.microsoft.com/en-us/windows/apps/winui/winui2/

WinUI 2 provides official Fluent controls for UWP applications. Microsoft documents WinUI 2.8 as the latest stable WinUI 2 version for production UWP apps.

### Getting started with WinUI 2
https://learn.microsoft.com/en-us/windows/apps/winui/winui2/getting-started

The documented integration path adds the `Microsoft.UI.Xaml` NuGet package, `XamlControlsResources`, and `Microsoft.UI.Xaml.Controls` namespaces.

Implications:
- WinUI 2 is a possible control-library upgrade while remaining in UWP; it is not the same as migrating the app to WinUI 3.
- The current PixelOverlay project does not reference `Microsoft.UI.Xaml`.
- Do not add WinUI 2 automatically. First create a disposable compatibility spike against the exact project/SDK/Game Bar package and verify startup, settings-page navigation, packaging and Game Bar activation.
- The prior project history includes a XAML resource initialization failure around a NavigationView experiment. Treat resource dictionaries and NavigationView as high-risk until reproduced and tested in isolation.
- A full WinUI 3 / Windows App SDK migration is outside this UI-only effort. UWP remains supported, while Microsoft recommends WinUI/Windows App SDK for new Windows apps; that broader platform decision needs a separate architecture review.

### WinUI 2 release notes
https://learn.microsoft.com/en-us/windows/apps/winui/winui2/release-notes/

Use the official release notes to check current package guidance before selecting a version. Do not copy a package version from an old sample without verifying it against the current project toolchain.

## 5. Suggested implementation strategy

1. **Stay on the existing UWP XAML stack for the first visual prototype.** Build a cohesive style system with current `Windows.UI.Xaml` controls.
2. **Keep the first pass structural and visual.** Improve spacing, typography, grouping, preview proportions, library presentation and state visuals without changing the view-model/service contracts.
3. **Use resource dictionaries incrementally.** Keep the initial palette and control styles small; validate the resource load in the real Game Bar host after each step.
4. **Evaluate WinUI 2 only if native controls materially improve the design.** A separate spike should prove compatibility before any package is added to the actual app.
5. **Do not migrate to WinUI 3 as part of this task.** It is a separate platform/host architecture decision, not a styling update.

## 6. Reference checklist

- [ ] Game Bar design principles
- [ ] Desktop and compact mode sizing
- [ ] Game Bar input and focus states
- [ ] Fluent color, geometry, layout and typography
- [ ] UWP XAML styles and resource dictionaries
- [ ] Responsive XAML visual states
- [ ] Keyboard accessibility
- [ ] WinUI 2 integration compatibility spike (optional; not yet approved)
