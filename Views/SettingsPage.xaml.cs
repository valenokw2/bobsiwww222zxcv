using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Gaming.XboxGameBar;
using PixelOverlay.Models;
using PixelOverlay.Services;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace PixelOverlay.Views
{
    public sealed partial class SettingsPage : Page
    {
        private readonly ImageLibraryService _images = new ImageLibraryService();
        private readonly ObservableCollection<ImageRecord> _library = new ObservableCollection<ImageRecord>();
        private readonly ObservableCollection<OverlayProfile> _profiles = new ObservableCollection<OverlayProfile>();
        private readonly Dictionary<string, BitmapImage> _thumbnailCache = new Dictionary<string, BitmapImage>();
        private readonly Queue<string> _thumbnailCacheOrder = new Queue<string>();
        private XboxGameBarWidget _widget;
        private XboxGameBarWidgetControl _widgetControl;
        private OverlayState _state = new OverlayState();
        private ImageRecord _selected;
        private bool _dragging;
        private Windows.Foundation.Point _dragStart;
        private double _originX, _originY;
        private int _previewLoadGeneration;
        private bool _restoringSelection;
        private bool _applyingStoreSnapshot;
        private bool _cleanedUp;
        private bool _dialogOpen;
        private bool _compactMode;
        private bool _overlayVisible = true;
        private string _stageBackground = "Checker";

        public SettingsPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        protected override void OnNavigatedTo(Windows.UI.Xaml.Navigation.NavigationEventArgs e)
        {
            _widget = e.Parameter as XboxGameBarWidget;
            _widgetControl = _widget == null ? null : new XboxGameBarWidgetControl(_widget);
            base.OnNavigatedTo(e);
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await SettingsStore.Current.LoadAsync();
                if (_cleanedUp) return;
                DataContext = _state;
                LibraryList.ItemsSource = _library;
                ProfileList.ItemsSource = _profiles;
                _state.PropertyChanged += LocalState_PropertyChanged;
                SettingsStore.Current.StateChanged += Store_StateChanged;
                await ApplyStoreSnapshotAsync(SettingsStore.Current.GetSnapshot(), true);
                UpdateControls();
            }
            catch (Exception ex)
            {
                AppDiagnostics.Log("Settings page load", ex);
                ShowError("Settings could not be loaded. See pixel-overlay-diagnostics.log.");
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e) => Cleanup();
        public void OnWindowClosed() => Cleanup();

        private void Cleanup()
        {
            if (_cleanedUp) return;
            _cleanedUp = true;
            SettingsStore.Current.StateChanged -= Store_StateChanged;
            _state.PropertyChanged -= LocalState_PropertyChanged;
            _previewLoadGeneration++;
            _dragging = false;
            _thumbnailCache.Clear();
            _thumbnailCacheOrder.Clear();
        }

        private void LocalState_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (_cleanedUp || _applyingStoreSnapshot) return;
            if (e.PropertyName == nameof(OverlayState.OpacityText) ||
                e.PropertyName == nameof(OverlayState.ScaleText) ||
                e.PropertyName == nameof(OverlayState.RotationText) ||
                e.PropertyName == nameof(OverlayState.GifSpeedText))
                return;
            try
            {
                SettingsStore.Current.UpdateState(_state);
                UpdatePreviewTransform();
                UpdateControls();
            }
            catch (Exception ex) { AppDiagnostics.Log("Settings local state update", ex); }
        }

        private void Store_StateChanged(object sender, EventArgs e)
        {
            if (_cleanedUp) return;
            try
            {
                _ = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    if (!_cleanedUp)
                        _ = ApplyStoreSnapshotSafelyAsync(SettingsStore.Current.GetSnapshot());
                });
            }
            catch (Exception ex) { AppDiagnostics.Log("Settings state dispatch", ex); }
        }

        private async Task ApplyStoreSnapshotSafelyAsync(PersistedSettings snapshot)
        {
            try { await ApplyStoreSnapshotAsync(snapshot, false); }
            catch (Exception ex) { AppDiagnostics.Log("Settings snapshot UI update", ex); }
        }

        private async Task ApplyStoreSnapshotAsync(PersistedSettings snapshot, bool forcePreviewReload)
        {
            if (_cleanedUp || snapshot == null) return;
            var previousId = _selected?.Id;
            _applyingStoreSnapshot = true;
            try
            {
                _state.CopyFrom(snapshot.State ?? new OverlayState());
                if (!LibraryMatches(snapshot.Library))
                {
                    var oldIds = new HashSet<string>(_library.Select(x => x.Id), StringComparer.Ordinal);
                    _library.Clear();
                    if (snapshot.Library != null)
                        foreach (var item in snapshot.Library)
                            if (item != null) _library.Add(item.Clone());
                    var currentIds = new HashSet<string>(_library.Select(x => x.Id), StringComparer.Ordinal);
                    foreach (var removed in oldIds.Where(id => !currentIds.Contains(id)))
                        _thumbnailCache.Remove(removed);
                }

                if (!ProfilesMatch(snapshot.Profiles))
                {
                    _profiles.Clear();
                    if (snapshot.Profiles != null)
                        foreach (var profile in snapshot.Profiles)
                            if (profile != null) _profiles.Add(profile.Clone());
                }

                _selected = _library.FirstOrDefault(x =>
                    string.Equals(x.Id, _state.SelectedImageId, StringComparison.Ordinal));
            }
            finally { _applyingStoreSnapshot = false; }

            UpdatePreviewTransform();
            UpdateControls();
            if (forcePreviewReload || !string.Equals(previousId, _selected?.Id, StringComparison.Ordinal))
                await LoadPreviewAsync();
        }

        private bool LibraryMatches(IList<ImageRecord> source)
        {
            int count = source == null ? 0 : source.Count;
            if (_library.Count != count) return false;
            for (int i = 0; i < count; i++)
            {
                var a = _library[i]; var b = source[i];
                if (a == null || b == null ||
                    !string.Equals(a.Id, b.Id, StringComparison.Ordinal) ||
                    !string.Equals(a.StoredName, b.StoredName, StringComparison.Ordinal) ||
                    !string.Equals(a.DisplayName, b.DisplayName, StringComparison.Ordinal) ||
                    !string.Equals(a.Extension, b.Extension, StringComparison.OrdinalIgnoreCase) ||
                    a.AddedAt != b.AddedAt) return false;
            }
            return true;
        }

        private bool ProfilesMatch(IList<OverlayProfile> source)
        {
            int count = source == null ? 0 : source.Count;
            if (_profiles.Count != count) return false;
            for (int i = 0; i < count; i++)
            {
                var a = _profiles[i]; var b = source[i];
                if (a == null || b == null ||
                    !string.Equals(a.Name, b.Name, StringComparison.Ordinal) ||
                    a.Opacity != b.Opacity || a.Scale != b.Scale ||
                    a.PositionX != b.PositionX || a.PositionY != b.PositionY ||
                    a.Rotation != b.Rotation || a.GifSpeed != b.GifSpeed ||
                    a.GifPlaying != b.GifPlaying) return false;
            }
            return true;
        }

        private async Task LoadPreviewAsync()
        {
            var item = _selected;
            var generation = ++_previewLoadGeneration;
            PreviewImage.Source = null;
            if (item == null)
            {
                EmptyPreview.Text = "Drop an image here or use Import";
                EmptyPreview.Visibility = Visibility.Visible;
                UpdatePreviewTransform();
                UpdateControls();
                return;
            }

            try
            {
                var bitmap = await _images.LoadBitmapAsync(item, 1280);
                if (_cleanedUp || generation != _previewLoadGeneration ||
                    !string.Equals(_selected?.Id, item.Id, StringComparison.Ordinal)) return;
                PreviewImage.Source = bitmap;
                EmptyPreview.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                AppDiagnostics.Log("Settings image preview", ex);
                if (_cleanedUp || generation != _previewLoadGeneration ||
                    !string.Equals(_selected?.Id, item.Id, StringComparison.Ordinal)) return;
                PreviewImage.Source = null;
                EmptyPreview.Text = "Image could not be opened";
                EmptyPreview.Visibility = Visibility.Visible;
            }
            UpdatePreviewTransform();
            UpdateControls();
        }

        private void UpdatePreviewTransform()
        {
            if (PreviewTransform == null || PreviewSurface == null) return;
            PreviewTransform.CenterX = PreviewSurface.ActualWidth / 2d;
            PreviewTransform.CenterY = PreviewSurface.ActualHeight / 2d;
            PreviewImage.Opacity = _state.Opacity / 100d;
            PreviewTransform.ScaleX = PreviewTransform.ScaleY = _state.Scale / 100d;
            PreviewTransform.TranslateX = _state.PositionX;
            PreviewTransform.TranslateY = _state.PositionY;
            PreviewTransform.Rotation = _state.Rotation;
            if (StagePositionText != null)
                StagePositionText.Text = "X: " + _state.PositionX.ToString("0") + "  Y: " + _state.PositionY.ToString("0");
            if (StageScaleText != null)
                StageScaleText.Text = _state.Scale.ToString("0") + "%";
            if (CenterVerticalGuide != null) CenterVerticalGuide.Opacity = Math.Abs(_state.PositionX) <= 0.5 ? 0.9 : 0.20;
            if (CenterHorizontalGuide != null) CenterHorizontalGuide.Opacity = Math.Abs(_state.PositionY) <= 0.5 ? 0.9 : 0.20;
        }

        private void PreviewSurface_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
        {
            var delta = e.GetCurrentPoint(PreviewSurface).Properties.MouseWheelDelta;
            if (delta == 0) return;
            var control = (Window.Current.CoreWindow.GetKeyState(VirtualKey.Control) & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
            if (control)
            {
                var rotation = _state.Rotation + (delta > 0 ? 5d : -5d);
                _state.Rotation = ((rotation % 360d) + 360d) % 360d;
            }
            else
            {
                var factor = delta > 0 ? 1.05d : (1d / 1.05d);
                _state.Scale = Math.Max(10d, Math.Min(500d, _state.Scale * factor));
            }
            e.Handled = true;
        }

        private void StageBackground_Click(object sender, RoutedEventArgs e)
        {
            var mode = (sender as FrameworkElement)?.Tag as string;
            if (mode != "Dark" && mode != "Light" && mode != "Checker") return;
            _stageBackground = mode;
            PreviewSurface.Background = mode == "Light"
                ? (Brush)Application.Current.Resources["StageLightBrush"]
                : (Brush)Application.Current.Resources["StageBrush"];
            var checkerVisible = mode == "Checker";
            foreach (var tile in new[] { CheckerTile1, CheckerTile2, CheckerTile3, CheckerTile4,
                                         CheckerTile5, CheckerTile6, CheckerTile7, CheckerTile8, CheckerTile9 })
                tile.Visibility = checkerVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PreviewSurface_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            PreviewSurface.Clip = new RectangleGeometry
            {
                Rect = new Windows.Foundation.Rect(0, 0, e.NewSize.Width, e.NewSize.Height)
            };
            UpdatePreviewTransform();
        }

        private void UpdateControls()
        {
            if (GifControls == null || PlayPauseButton == null) return;
            GifControls.Visibility = _selected?.IsGif == true ? Visibility.Visible : Visibility.Collapsed;
            PlayPauseButton.Content = _state.GifPlaying ? "Pause GIF" : "Play GIF";
            if (EmptyLibrary != null)
                EmptyLibrary.Visibility = _library.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (EmptyProfiles != null)
                EmptyProfiles.Visibility = _profiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            HotkeyBadge.Text = _state.VisibilityHotkeyEnabled ? "Ctrl+Alt+O" : "Hotkey off";
            HotkeyBadge.Opacity = _state.VisibilityHotkeyEnabled ? 1.0 : 0.55;
            OverlayStatusText.Text = _overlayVisible ? "Visible" : "Hidden";
            OverlayStatusDot.Fill = (Brush)Application.Current.Resources[_overlayVisible ? "AccentBrush" : "SecondaryTextBrush"];
            OverlayToggleButton.Content = _overlayVisible ? "Hide" : "Show";
            CompactShowHideButton.Content = _overlayVisible ? "Hide overlay" : "Show overlay";
            UpdateQuickSlots();
        }

        private void UpdateQuickSlots()
        {
            var slots = new[] { QuickSlot1, QuickSlot2, QuickSlot3, QuickSlot4, QuickSlot5 };
            var recentItems = _library.OrderByDescending(item => item.AddedAt).Take(slots.Length).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                var item = i < recentItems.Length ? recentItems[i] : null;
                slots[i].Tag = item?.Id;
                slots[i].Content = (i + 1).ToString();
                Windows.UI.Xaml.Automation.AutomationProperties.SetName(slots[i], item?.DisplayName ?? ("Empty quick slot " + (i + 1)));
                slots[i].IsEnabled = item != null;
                slots[i].Foreground = item != null && _selected != null && item.Id == _selected.Id
                    ? (Brush)Application.Current.Resources["AccentBrush"]
                    : (Brush)Application.Current.Resources["SecondaryTextBrush"];
            }
        }

        private async void QuickSlot_Click(object sender, RoutedEventArgs e)
        {
            var id = (sender as FrameworkElement)?.Tag as string;
            var item = _library.FirstOrDefault(x => x.Id == id);
            if (item != null) await SelectImageAsync(item);
        }

        private async void Import_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var item = await _images.PickAndImportAsync();
                if (item == null || _cleanedUp) return;
                var next = _state.Clone();
                next.SelectedImageId = item.Id;
                await SettingsStore.Current.AddImageAndSelectAsync(item, next);
            }
            catch (Exception ex) { ShowError("Cannot import this image: " + ex.Message); }
        }

        private async void Page_Drop(object sender, DragEventArgs e)
        {
            var deferral = e.GetDeferral();
            try
            {
                var items = await e.DataView.GetStorageItemsAsync();
                var file = items.OfType<StorageFile>().FirstOrDefault();
                if (file == null || _cleanedUp) return;
                var item = await _images.ImportAsync(file);
                if (_cleanedUp) return;
                var next = _state.Clone();
                next.SelectedImageId = item.Id;
                await SettingsStore.Current.AddImageAndSelectAsync(item, next);
            }
            catch (Exception ex) { ShowError("Cannot import dropped file: " + ex.Message); }
            finally { deferral.Complete(); }
        }

        private void Page_DragOver(object sender, DragEventArgs e)
        {
            e.AcceptedOperation = e.DataView.Contains(StandardDataFormats.StorageItems)
                ? DataPackageOperation.Copy : DataPackageOperation.None;
        }

        private void ImagesTab_Click(object sender, RoutedEventArgs e) => ShowLibraryPanel(false);
        private void PresetsTab_Click(object sender, RoutedEventArgs e) => ShowLibraryPanel(true);

        private void ShowLibraryPanel(bool presets)
        {
            ImagesPanel.Visibility = presets ? Visibility.Collapsed : Visibility.Visible;
            PresetsPanel.Visibility = presets ? Visibility.Visible : Visibility.Collapsed;
            ImagesTabButton.Foreground = (Brush)Application.Current.Resources[presets ? "SecondaryTextBrush" : "AccentBrush"];
            PresetsTabButton.Foreground = (Brush)Application.Current.Resources[presets ? "AccentBrush" : "SecondaryTextBrush"];
        }

        private void Library_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as ImageRecord;
            if (item != null) _ = SelectImageAsync(item);
        }

        private void LibraryTile_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.Tag as ImageRecord;
            if (item != null) _ = SelectImageAsync(item);
        }

        private async Task SelectImageAsync(ImageRecord item)
        {
            if (item == null || _cleanedUp) return;
            _selected = item;
            var next = _state.Clone();
            next.SelectedImageId = item.Id;
            try
            {
                await SettingsStore.Current.AddImageAndSelectAsync(item, next);
                await ApplyStoreSnapshotAsync(SettingsStore.Current.GetSnapshot(), false);
            }
            catch (Exception ex)
            {
                AppDiagnostics.Log("Select library image", ex);
                ShowError("The image could not be selected.");
            }
        }

        private async void LibraryThumbnail_DataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            var image = sender as Image;
            if (image == null) return;
            image.Source = null;
            var expectedItem = args.NewValue as ImageRecord;
            if (expectedItem == null || _cleanedUp) return;

            BitmapImage cached;
            if (_thumbnailCache.TryGetValue(expectedItem.Id, out cached))
            {
                if (ReferenceEquals(image.DataContext, expectedItem)) image.Source = cached;
                return;
            }

            try
            {
                var file = await _images.GetFileAsync(expectedItem);
                using (var stream = await file.OpenReadAsync())
                {
                    var bitmap = new BitmapImage { DecodePixelWidth = 160, AutoPlay = false };
                    await bitmap.SetSourceAsync(stream);
                    if (_cleanedUp || !ReferenceEquals(image.DataContext, expectedItem)) return;
                    while (_thumbnailCache.Count >= 40 && _thumbnailCacheOrder.Count > 0)
                    {
                        var expired = _thumbnailCacheOrder.Dequeue();
                        _thumbnailCache.Remove(expired);
                    }
                    _thumbnailCache[expectedItem.Id] = bitmap;
                    _thumbnailCacheOrder.Enqueue(expectedItem.Id);
                    image.Source = bitmap;
                }
            }
            catch (Exception ex) { AppDiagnostics.Log("Library thumbnail", ex); }
        }

        private async void RemoveImage_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.Tag as ImageRecord;
            if (item == null) return;
            try
            {
                await _images.DeleteAsync(item);
                _thumbnailCache.Remove(item.Id);
                if (!_cleanedUp)
                    await ApplyStoreSnapshotAsync(SettingsStore.Current.GetSnapshot(), false);
            }
            catch (Exception ex)
            {
                AppDiagnostics.Log("Remove library image", ex);
                ShowError("Cannot remove this image: " + ex.Message);
            }
        }

        private async void OverlayToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_widgetControl == null) return;
            try
            {
                if (_overlayVisible)
                    await _widgetControl.MinimizeAsync("PixelOverlay");
                else
                    await _widgetControl.RestoreAsync("PixelOverlay");
                _overlayVisible = !_overlayVisible;
                UpdateControls();
            }
            catch (Exception ex)
            {
                AppDiagnostics.Log("Toggle overlay from settings", ex);
                ShowError("The overlay visibility could not be changed: " + ex.Message);
            }
        }

        private void CompactToggle_Click(object sender, RoutedEventArgs e)
        {
            _compactMode = CompactToggle.IsChecked == true;
            ApplyCompactMode();
        }

        private void ApplyCompactMode()
        {
            StageHost.Visibility = _compactMode ? Visibility.Collapsed : Visibility.Visible;
            InspectorHost.Visibility = _compactMode ? Visibility.Collapsed : Visibility.Visible;
            NormalBottomBar.Visibility = _compactMode ? Visibility.Collapsed : Visibility.Visible;
            CompactBar.Visibility = _compactMode ? Visibility.Visible : Visibility.Collapsed;
            LibraryColumn.Width = _compactMode ? new GridLength(1, GridUnitType.Star) : new GridLength(190);
            StageColumn.Width = _compactMode ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            InspectorColumn.Width = _compactMode ? new GridLength(0) : new GridLength(240);
            CompactToggle.Content = _compactMode ? "Expand" : "Compact";
        }

        private void Nudge_Click(object sender, RoutedEventArgs e)
        {
            var direction = (sender as FrameworkElement)?.Tag as string;
            var shift = (Window.Current.CoreWindow.GetKeyState(VirtualKey.Shift) & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
            var step = shift ? 10 : 1;
            switch (direction)
            {
                case "Left": _state.PositionX -= step; break;
                case "Right": _state.PositionX += step; break;
                case "Up": _state.PositionY -= step; break;
                case "Down": _state.PositionY += step; break;
            }
        }

        private void OpacityPreset_Click(object sender, RoutedEventArgs e)
        {
            double value;
            if (double.TryParse((sender as FrameworkElement)?.Tag?.ToString(), out value))
                _state.Opacity = value;
        }

        private void ScalePreset_Click(object sender, RoutedEventArgs e)
        {
            double value;
            if (double.TryParse((sender as FrameworkElement)?.Tag?.ToString(), out value))
                _state.Scale = value;
        }

        private void TransformSection_Checked(object sender, RoutedEventArgs e)
        {
            if (TransformSection != null) TransformSection.Visibility = Visibility.Visible;
            if (TransformSectionToggle != null) TransformSectionToggle.Content = "Transform   ⌄";
        }
        private void TransformSection_Unchecked(object sender, RoutedEventArgs e)
        {
            if (TransformSection != null) TransformSection.Visibility = Visibility.Collapsed;
            if (TransformSectionToggle != null) TransformSectionToggle.Content = "Transform   +";
        }
        private void GifSection_Checked(object sender, RoutedEventArgs e)
        {
            if (GifSection != null) GifSection.Visibility = Visibility.Visible;
            if (GifSectionToggle != null) GifSectionToggle.Content = "GIF playback   ⌄";
        }
        private void GifSection_Unchecked(object sender, RoutedEventArgs e)
        {
            if (GifSection != null) GifSection.Visibility = Visibility.Collapsed;
            if (GifSectionToggle != null) GifSectionToggle.Content = "GIF playback   +";
        }
        private void OptionsSection_Checked(object sender, RoutedEventArgs e)
        {
            if (OptionsSection != null) OptionsSection.Visibility = Visibility.Visible;
            if (OptionsSectionToggle != null) OptionsSectionToggle.Content = "Options   ⌄";
        }
        private void OptionsSection_Unchecked(object sender, RoutedEventArgs e)
        {
            if (OptionsSection != null) OptionsSection.Visibility = Visibility.Collapsed;
            if (OptionsSectionToggle != null) OptionsSectionToggle.Content = "Options   +";
        }

        private async void HideOverlay_Click(object sender, RoutedEventArgs e) => await SetOverlayVisibilityAsync(false);
        private async void ShowOverlay_Click(object sender, RoutedEventArgs e) => await SetOverlayVisibilityAsync(true);

        private async Task SetOverlayVisibilityAsync(bool visible)
        {
            if (_widgetControl == null) return;
            try
            {
                if (visible) await _widgetControl.RestoreAsync("PixelOverlay");
                else await _widgetControl.MinimizeAsync("PixelOverlay");
                _overlayVisible = visible;
                UpdateControls();
            }
            catch (Exception ex) { AppDiagnostics.Log("Set overlay visibility", ex); ShowError("The overlay visibility could not be changed."); }
        }

        private void Center_Click(object sender, RoutedEventArgs e) => _state.Center();
        private void Reset_Click(object sender, RoutedEventArgs e) => _state.ResetTransform();
        private void ResetRotation_Click(object sender, RoutedEventArgs e) => _state.Rotation = 0;
        private void PlayPause_Click(object sender, RoutedEventArgs e) => _state.GifPlaying = !_state.GifPlaying;

        private void Preview_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            _dragging = true;
            _dragStart = e.GetCurrentPoint(PreviewSurface).Position;
            _originX = _state.PositionX;
            _originY = _state.PositionY;
            PreviewSurface.CapturePointer(e.Pointer);
        }
        private void Preview_PointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (!_dragging) return;
            var point = e.GetCurrentPoint(PreviewSurface).Position;
            var x = Math.Round(_originX + point.X - _dragStart.X);
            var y = Math.Round(_originY + point.Y - _dragStart.Y);
            var shift = (Window.Current.CoreWindow.GetKeyState(VirtualKey.Shift) & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;
            if (shift)
            {
                if (Math.Abs(x) <= 6) x = 0;
                if (Math.Abs(y) <= 6) y = 0;
            }
            _state.PositionX = x;
            _state.PositionY = y;
        }
        private void Preview_PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            _dragging = false;
            PreviewSurface.ReleasePointerCapture(e.Pointer);
        }
        private void Preview_PointerCaptureLost(object sender, PointerRoutedEventArgs e) => _dragging = false;
        private void Preview_PointerCanceled(object sender, PointerRoutedEventArgs e) => _dragging = false;

        private void SavePreset_Click(object sender, RoutedEventArgs e)
        {
            var name = ProfileNameBox.Text?.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                ShowError("Enter a preset name first.");
                return;
            }
            SettingsStore.Current.SaveProfile(_state.Snapshot(name));
            ProfileNameBox.Text = string.Empty;
        }

        private void Profile_ItemClick(object sender, ItemClickEventArgs e)
        {
            var profile = e.ClickedItem as OverlayProfile;
            if (profile != null) _state.Apply(profile);
        }

        private void ApplyPreset_Click(object sender, RoutedEventArgs e)
        {
            var profile = (sender as FrameworkElement)?.Tag as OverlayProfile;
            if (profile != null) _state.Apply(profile);
        }

        private void RemovePreset_Click(object sender, RoutedEventArgs e)
        {
            var profile = (sender as FrameworkElement)?.Tag as OverlayProfile;
            if (profile != null) SettingsStore.Current.RemoveProfile(profile.Name);
        }

        private async void ShowError(string message)
        {
            if (_dialogOpen || _cleanedUp || XamlRoot == null) return;
            _dialogOpen = true;
            try
            {
                var dialog = new ContentDialog
                {
                    Title = "Pixel Overlay",
                    Content = message,
                    CloseButtonText = "OK",
                    XamlRoot = this.XamlRoot
                };
                await dialog.ShowAsync();
            }
            catch (Exception ex) { AppDiagnostics.Log("Show error dialog", ex); }
            finally { _dialogOpen = false; }
        }
    }
}