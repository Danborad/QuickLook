// Copyright © 2017-2026 QL-Win Contributors
//
// This file is part of QuickLook program.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.

using Microsoft.Win32;
using QuickLook.Common.ExtensionMethods;
using QuickLook.Common.Helpers;
using QuickLook.Common.NativeMethods;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace QuickLook.PluginStore;

public sealed class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public partial class PluginStoreWindow : Window
{
    private const string WikiPageUrl = "https://github.com/QL-Win/QuickLook/wiki/Available-Plugins";

    private static PluginStoreWindow _instance;
    private static IntPtr _instanceHwnd = IntPtr.Zero;

    private readonly PluginStoreService _service = new();
    private readonly ObservableCollection<PluginCatalogItem> _filteredItems = [];
    private List<PluginCatalogItem> _allItems = [];
    private CancellationTokenSource _loadCts;
    private PluginCatalogItem _selectedItem;
    private bool _isUiReady;

    public PluginStoreWindow()
    {
        InitializeComponent();

        Icon = (App.IsWin10 ? Properties.Resources.app_white_png : Properties.Resources.app_png).ToBitmapSource();
        FontFamily = new FontFamily(TranslationHelper.Get("UI_FontFamily", failsafe: "Segoe UI"));

        ApplyTheme();
        InitializeCategoryFilter();
        ApplyLocalization();

        LstPlugins.ItemsSource = _filteredItems;

        SourceInitialized += OnWindowSourceInitialized;
        Loaded += OnWindowLoaded;
        Closed += OnWindowClosed;
        PreviewKeyDown += OnWindowPreviewKeyDown;
        DragOver += OnWindowDragOver;
        Drop += OnWindowDrop;

        _isUiReady = true;
    }

    public static void ShowWindow()
    {
        void ShowOnUiThread()
        {
            if (_instance != null)
            {
                if (_instance.WindowState == WindowState.Minimized)
                    _instance.WindowState = WindowState.Normal;
                _instance.Activate();
                _instance.Focus();
                return;
            }

            _instance = new PluginStoreWindow();
            _instance.Show();
            _instance.Activate();
        }

        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
            Application.Current.Dispatcher.BeginInvoke(new Action(ShowOnUiThread));
        else
            ShowOnUiThread();
    }

    public static bool IsForegroundWindow()
    {
        var hwnd = _instanceHwnd;
        return hwnd != IntPtr.Zero && User32.GetForegroundWindow() == hwnd;
    }

    private void OnWindowSourceInitialized(object sender, EventArgs e)
    {
        _instanceHwnd = new WindowInteropHelper(this).Handle;
        TrySetImmersiveDarkTitleBar(_instanceHwnd, OSThemeHelper.AppsUseDarkTheme());
    }

    private async void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        await ReloadCatalogAsync(forceRefresh: false);
    }

    private void OnWindowClosed(object sender, EventArgs e)
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        if (_selectedItem != null)
            _selectedItem.PropertyChanged -= SelectedItem_PropertyChanged;

        _instanceHwnd = IntPtr.Zero;
        _instance = null;
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            TxtSearch.Focus();
            TxtSearch.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && !string.IsNullOrEmpty(TxtSearch.Text))
        {
            TxtSearch.Clear();
            e.Handled = true;
        }
    }

    private void OnWindowDragOver(object sender, DragEventArgs e)
    {
        if (GetDroppedPackagePath(e.Data) != null)
            e.Effects = DragDropEffects.Copy;
        else
            e.Effects = DragDropEffects.None;

        e.Handled = true;
    }

    private async void OnWindowDrop(object sender, DragEventArgs e)
    {
        var path = GetDroppedPackagePath(e.Data);
        if (path != null)
            await InstallLocalPackageFileAsync(path);
    }

    private static string GetDroppedPackagePath(IDataObject data)
    {
        if (data == null || !data.GetDataPresent(DataFormats.FileDrop))
            return null;

        if (data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
            return null;

        return files.FirstOrDefault(f =>
            f.EndsWith(".qlplugin", StringComparison.OrdinalIgnoreCase)
            || f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyTheme()
    {
        if (!OSThemeHelper.AppsUseDarkTheme())
            return;

        SetBrush("StoreWindowBg", "#1B1E24");
        SetBrush("StoreSurfaceBg", "#252932");
        SetBrush("StoreCardHoverBg", "#2E3440");
        SetBrush("StoreCardSelectedBg", "#1E3A5F");
        SetBrush("StoreBorder", "#363C4A");
        SetBrush("StoreTextPrimary", "#F0F2F5");
        SetBrush("StoreTextSecondary", "#A3ACBE");
        SetBrush("StoreAccent", "#4DA3FF");
        SetBrush("StoreAccentHover", "#3391F5");
        SetBrush("StoreAccentForeground", "#0D1117");
        SetBrush("StoreTagBg", "#2F3949");
        SetBrush("StoreTagFg", "#9EC8FF");
        SetBrush("StoreBannerBg", "#3B2D17");
        SetBrush("StoreBannerBorder", "#7D5B26");
        SetBrush("StoreBannerFg", "#FFD584");
        SetBrush("StoreDanger", "#FF6B6B");
        SetBrush("StoreSuccessBg", "#1E3A2A");
        SetBrush("StoreSuccessFg", "#7CE3A1");
    }

    private void SetBrush(string key, string hexColor)
    {
        var color = (Color)ColorConverter.ConvertFromString(hexColor)!;
        Resources[key] = new SolidColorBrush(color);
    }

    private static void TrySetImmersiveDarkTitleBar(IntPtr hwnd, bool enabled)
    {
        if (hwnd == IntPtr.Zero || Environment.OSVersion.Version < new Version(10, 0, 17763))
            return;

        var dark = enabled ? 1 : 0;
        var attr = Environment.OSVersion.Version < new Version(10, 0, 18985)
            ? (uint)Dwmapi.WindowAttribute.UseImmersiveDarkModeOld
            : (uint)Dwmapi.WindowAttribute.UseImmersiveDarkMode;

        Dwmapi.DwmSetWindowAttribute(hwnd, attr, ref dark, Marshal.SizeOf(typeof(int)));
    }

    private void InitializeCategoryFilter()
    {
        var options = new[]
        {
            new KeyValuePair<PluginCategory, string>(PluginCategory.All, TranslationHelper.Get("PS_Cat_All", failsafe: "All Categories")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.Document, TranslationHelper.Get("PS_Cat_Document", failsafe: "Documents & Office")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.Media, TranslationHelper.Get("PS_Cat_Media", failsafe: "Images, Audio & Video")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.ThreeDAndCad, TranslationHelper.Get("PS_Cat_ThreeDAndCad", failsafe: "3D & CAD")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.CodeAndData, TranslationHelper.Get("PS_Cat_CodeAndData", failsafe: "Dev, Git & Data")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.Utility, TranslationHelper.Get("PS_Cat_Utility", failsafe: "Enhancements & Tools")),
            new KeyValuePair<PluginCategory, string>(PluginCategory.Other, TranslationHelper.Get("PS_Cat_Other", failsafe: "Other Formats")),
        };

        CmbCategory.ItemsSource = options;
        CmbCategory.DisplayMemberPath = "Value";
        CmbCategory.SelectedValuePath = "Key";
        CmbCategory.SelectedIndex = 0;
    }

    private void ApplyLocalization()
    {
        Title = TranslationHelper.Get("PS_WindowTitle", failsafe: "QuickLook Plugin Store");
        TxtHeaderTitle.Text = TranslationHelper.Get("PS_HeaderTitle", failsafe: "QuickLook Plugin Store");
        BtnInstallLocal.Content = TranslationHelper.Get("PS_Btn_InstallLocal", failsafe: "Install Local .qlplugin...");
        BtnOpenFolder.Content = TranslationHelper.Get("PS_Btn_OpenPluginDir", failsafe: "Plugin Folder");
        BtnOpenWiki.Content = TranslationHelper.Get("PS_Btn_OpenWiki", failsafe: "Official Wiki");
        BtnRefresh.Content = TranslationHelper.Get("PS_Btn_Refresh", failsafe: "Refresh Data");
        BtnRefresh.ToolTip = TranslationHelper.Get("PS_Btn_RefreshTooltip", failsafe: "Reload online plugin catalog and rescan local plugins");

        TxtRestartBanner.Text = TranslationHelper.Get("PS_Banner_RestartRequired", failsafe: "Plugin changes have been staged. Restart QuickLook to take effect.");
        BtnRestartNow.Content = TranslationHelper.Get("PS_Btn_RestartNow", failsafe: "Restart QuickLook Now");

        ChkShowLegacy.Content = TranslationHelper.Get("PS_Filter_ShowLegacy", failsafe: "Show legacy plugins");
        TxtSearchPlaceholder.Text = TranslationHelper.Get("PS_Search_Placeholder", failsafe: "Search name, description, or .ext (Ctrl+F)");
        TxtLoadingStatus.Text = TranslationHelper.Get("PS_LoadingCatalog", failsafe: "Loading plugin catalog...");
        TxtEmptyDetail.Text = TranslationHelper.Get("PS_Detail_EmptyHint", failsafe: "Select a plugin from the list to inspect details and supported formats.");

        LblDetailDesc.Text = TranslationHelper.Get("PS_Detail_SummaryHeader", failsafe: "Description");
        LblDetailFormats.Text = TranslationHelper.Get("PS_Detail_FormatsHeader", failsafe: "Supported Formats");
        LblDetailOriginal.Text = TranslationHelper.Get("PS_Detail_OriginalHeader", failsafe: "Original Wiki Description");
        BtnDetailUninstall.Content = TranslationHelper.Get("PS_Btn_Uninstall", failsafe: "Uninstall");
        BtnDetailOpenLocal.Content = TranslationHelper.Get("PS_Btn_OpenFolder", failsafe: "Open Plugin Folder");
        BtnDetailRepo.Content = TranslationHelper.Get("PS_Btn_OpenRepo", failsafe: "GitHub Repo");
        BtnDetailReleases.Content = TranslationHelper.Get("PS_Btn_OpenReleases", failsafe: "Releases Page");
        TxtFooterHint.Text = TranslationHelper.Get("PS_Footer_DropHint", failsafe: "Tip: Drag and drop a .qlplugin file anywhere in this window to install.");

        UpdateTabHeaders();
    }

    private void UpdateTabHeaders()
    {
        var totalOnline = _allItems.Count(i => !i.IsBuiltIn && (!i.IsLegacy || ChkShowLegacy.IsChecked == true));
        var installedCount = _allItems.Count(i => i.IsInstalled || i.IsPendingRestart);

        TabAll.Content = string.Format(
            TranslationHelper.Get("PS_Tab_All", failsafe: "Store Catalog ({0})"),
            totalOnline);
        TabInstalled.Content = string.Format(
            TranslationHelper.Get("PS_Tab_Installed", failsafe: "Installed ({0})"),
            installedCount);
    }

    private async Task ReloadCatalogAsync(bool forceRefresh)
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;

        LoadingOverlay.Visibility = Visibility.Visible;
        BtnRefresh.IsEnabled = false;
        WarningBanner.Visibility = Visibility.Collapsed;

        try
        {
            var result = await _service.LoadCatalogAsync(forceRefresh, ct);
            if (ct.IsCancellationRequested)
                return;

            _allItems = result.Items;
            if (!string.IsNullOrWhiteSpace(result.Warning))
            {
                TxtWarningBanner.Text = result.Warning;
                WarningBanner.Visibility = Visibility.Visible;
            }

            UpdateSummaryStats();
            ApplyFilters();
            RefreshPendingBanner();
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer refresh.
        }
        catch (Exception ex)
        {
            TxtWarningBanner.Text = ex.Message;
            WarningBanner.Visibility = Visibility.Visible;
        }
        finally
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
            BtnRefresh.IsEnabled = true;
        }
    }

    private void UpdateSummaryStats()
    {
        var storeCount = _allItems.Count(i => !i.IsBuiltIn && !i.IsLegacy);
        var installedUser = _allItems.Count(i => !i.IsBuiltIn && (i.IsInstalled || i.IsPendingRestart));
        var builtInCount = _allItems.Count(i => i.IsBuiltIn);

        TxtHeaderSubtitle.Text = string.Format(
            TranslationHelper.Get("PS_HeaderSubtitle", failsafe: "{0} active store plugins  •  {1} user installed  •  {2} built-in"),
            storeCount,
            installedUser,
            builtInCount);

        UpdateTabHeaders();
    }

    private void ApplyFilters()
    {
        if (!_isUiReady)
            return;

        UpdateTabHeaders();

        var onlyInstalled = TabInstalled.IsChecked == true;
        var showLegacy = ChkShowLegacy.IsChecked == true;
        var category = CmbCategory.SelectedValue is PluginCategory cat ? cat : PluginCategory.All;
        var query = TxtSearch.Text?.Trim() ?? string.Empty;

        var filtered = _allItems.Where(item =>
        {
            if (onlyInstalled)
            {
                if (!item.IsInstalled && !item.IsPendingRestart)
                    return false;
            }
            else
            {
                if (item.IsBuiltIn && string.IsNullOrWhiteSpace(item.RepoSlug))
                    return false;
                if (item.IsLegacy && !showLegacy && !item.IsInstalled && !item.IsPendingRestart)
                    return false;
            }

            if (category != PluginCategory.All && item.Category != category)
                return false;

            return item.MatchesQuery(query);
        })
        .OrderByDescending(i => i.InstallState == PluginInstallState.UpdateAvailable)
        .ThenByDescending(i => i.IsPendingRestart)
        .ThenByDescending(i => !i.IsBuiltIn && i.IsInstalled)
        .ThenBy(i => i.IsLegacy)
        .ThenBy(i => i.IsBuiltIn)
        .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
        .ToList();

        var prevSelectedId = _selectedItem?.Id;

        _filteredItems.Clear();
        foreach (var item in filtered)
        {
            _filteredItems.Add(item);
        }

        TxtFooterCount.Text = string.Format(
            TranslationHelper.Get("PS_Footer_ShowingCount", failsafe: "Showing {0} plugins"),
            _filteredItems.Count);

        if (!string.IsNullOrEmpty(prevSelectedId))
        {
            var match = _filteredItems.FirstOrDefault(i => i.Id == prevSelectedId);
            if (match != null)
                LstPlugins.SelectedItem = match;
        }

        if (LstPlugins.SelectedItem == null && _filteredItems.Count > 0)
            LstPlugins.SelectedIndex = 0;

        UpdateDetailPanel(LstPlugins.SelectedItem as PluginCatalogItem);
    }

    private void RefreshPendingBanner()
    {
        var pendingOps = PluginStoreService.LoadPendingOps();
        if (pendingOps.Count > 0)
        {
            TxtRestartBanner.Text = string.Format(
                TranslationHelper.Get("PS_Banner_PendingCount", failsafe: "{0} plugin change(s) pending. Restart QuickLook to apply them."),
                pendingOps.Count);
            RestartBanner.Visibility = Visibility.Visible;
        }
        else
        {
            RestartBanner.Visibility = Visibility.Collapsed;
        }
    }

    private void FilterChanged(object sender, RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        var hasText = !string.IsNullOrEmpty(TxtSearch.Text);
        TxtSearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
        BtnClearSearch.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
        ApplyFilters();
    }

    private void BtnClearSearch_Click(object sender, RoutedEventArgs e)
    {
        TxtSearch.Clear();
        TxtSearch.Focus();
    }

    private void LstPlugins_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateDetailPanel(LstPlugins.SelectedItem as PluginCatalogItem);
    }

    private void UpdateDetailPanel(PluginCatalogItem item)
    {
        if (_selectedItem != null)
            _selectedItem.PropertyChanged -= SelectedItem_PropertyChanged;

        _selectedItem = item;
        if (_selectedItem != null)
            _selectedItem.PropertyChanged += SelectedItem_PropertyChanged;

        if (item == null)
        {
            TxtEmptyDetail.Visibility = Visibility.Visible;
            DetailScroll.Visibility = Visibility.Collapsed;
            return;
        }

        TxtEmptyDetail.Visibility = Visibility.Collapsed;
        DetailScroll.Visibility = Visibility.Visible;

        TxtDetailTitle.Text = item.DisplayTitle;
        TxtDetailSlug.Text = !string.IsNullOrWhiteSpace(item.RepoSlug)
            ? $"{item.RepoSlug}  ({(!string.IsNullOrWhiteSpace(item.InstalledNamespace) ? item.InstalledNamespace : item.ExpectedNamespace)})"
            : (!string.IsNullOrWhiteSpace(item.InstalledNamespace) ? item.InstalledNamespace : item.Name);

        TxtDetailCategory.Text = item.CategoryLabel;
        TxtDetailStatus.Text = item.StatusBadgeText;
        if (item.IsShowDisabledBadge || item.IsPendingRestart)
        {
            DetailStatusBadge.SetResourceReference(Border.BackgroundProperty, "StoreBannerBg");
            TxtDetailStatus.SetResourceReference(TextBlock.ForegroundProperty, "StoreBannerFg");
        }
        else
        {
            DetailStatusBadge.SetResourceReference(Border.BackgroundProperty, "StoreSuccessBg");
            TxtDetailStatus.SetResourceReference(TextBlock.ForegroundProperty, "StoreSuccessFg");
        }
        TxtDetailVersions.Text = item.VersionSummary;
        TxtDetailVersions.Visibility = string.IsNullOrWhiteSpace(item.VersionSummary) ? Visibility.Collapsed : Visibility.Visible;

        TxtDetailSummary.Text = item.DisplaySummary;
        TxtDetailFormats.Text = string.IsNullOrWhiteSpace(item.SupportedFormats)
            ? TranslationHelper.Get("PS_NoFormatsListed", failsafe: "See description")
            : item.SupportedFormats;

        var showOriginal = !string.IsNullOrWhiteSpace(item.OriginalDescription)
                           && !string.Equals(item.OriginalDescription.Trim(), item.DisplaySummary.Trim(), StringComparison.Ordinal);
        OriginalDescBox.Visibility = showOriginal ? Visibility.Visible : Visibility.Collapsed;
        TxtDetailOriginal.Text = item.OriginalDescription;

        DetailProgressPanel.Visibility = item.IsBusy ? Visibility.Visible : Visibility.Collapsed;
        DetailProgressBar.Value = item.ProgressPercent;
        TxtDetailProgress.Text = item.ProgressText;

        TxtDetailError.Visibility = string.IsNullOrWhiteSpace(item.LastError) ? Visibility.Collapsed : Visibility.Visible;
        TxtDetailError.Text = item.LastError;

        BtnDetailPrimary.Content = item.PrimaryActionText;
        BtnDetailPrimary.IsEnabled = !item.IsBusy && (item.CanInstallOrUpdate || item.CanForceReinstall || item.CanCancelPending);
        BtnDetailPrimary.Visibility = item.IsBuiltIn ? Visibility.Collapsed : Visibility.Visible;

        BtnDetailToggleEnable.Content = item.ToggleEnableActionText;
        BtnDetailToggleEnable.Visibility = item.CanToggleEnable ? Visibility.Visible : Visibility.Collapsed;

        BtnDetailUninstall.Visibility = item.CanUninstall ? Visibility.Visible : Visibility.Collapsed;
        BtnDetailOpenLocal.Visibility = item.CanOpenFolder ? Visibility.Visible : Visibility.Collapsed;
        BtnDetailRepo.IsEnabled = !string.IsNullOrWhiteSpace(item.RepoUrl);
        BtnDetailReleases.IsEnabled = !string.IsNullOrWhiteSpace(item.ReleasesUrl);
    }

    private void SelectedItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (sender is PluginCatalogItem item && ReferenceEquals(item, _selectedItem))
        {
            Dispatcher.BeginInvoke(new Action(() => UpdateDetailPanel(item)));
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        await ReloadCatalogAsync(forceRefresh: true);
    }

    private async void BtnInstallLocal_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = TranslationHelper.Get("PS_Dialog_SelectPackage", failsafe: "Select QuickLook Plugin Package"),
            Filter = "QuickLook Plugin (*.qlplugin;*.zip)|*.qlplugin;*.zip|All Files (*.*)|*.*",
        };

        if (dialog.ShowDialog(this) == true)
            await InstallLocalPackageFileAsync(dialog.FileName);
    }

    private async Task InstallLocalPackageFileAsync(string path)
    {
        LoadingOverlay.Visibility = Visibility.Visible;
        TxtLoadingStatus.Text = string.Format(
            TranslationHelper.Get("PS_InstallingLocal", failsafe: "Installing {0}..."),
            Path.GetFileName(path));

        try
        {
            var result = await _service.InstallLocalPackageAsync(path);
            PluginStoreService.RefreshStates(_allItems);
            UpdateSummaryStats();
            ApplyFilters();
            RefreshPendingBanner();

            var target = _allItems.FirstOrDefault(i =>
                string.Equals(i.InstalledNamespace, result.Namespace, StringComparison.OrdinalIgnoreCase));
            if (target != null)
                LstPlugins.SelectedItem = target;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            TxtLoadingStatus.Text = TranslationHelper.Get("PS_LoadingCatalog", failsafe: "Loading plugin catalog...");
            LoadingOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(App.UserPluginPath);
        Process.Start(new ProcessStartInfo
        {
            FileName = App.UserPluginPath,
            UseShellExecute = true,
        });
    }

    private void BtnOpenWiki_Click(object sender, RoutedEventArgs e)
    {
        OpenUrl(WikiPageUrl);
    }

    private void BtnRestartNow_Click(object sender, RoutedEventArgs e)
    {
        TrayIconManager.GetInstance().Restart(forced: true);
    }

    private async void CardInstallOrUpdate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PluginCatalogItem item })
            await ExecuteInstallOrUpdateAsync(item);
    }

    private void CardUninstall_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PluginCatalogItem item })
            ExecuteUninstall(item);
    }

    private void CardToggleEnable_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PluginCatalogItem item })
            ExecuteToggleEnable(item);
    }

    private void CardCancelPending_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PluginCatalogItem item })
            ExecuteCancelPending(item);
    }

    private async void BtnDetailPrimary_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem == null)
            return;

        if (_selectedItem.CanCancelPending)
        {
            ExecuteCancelPending(_selectedItem);
            return;
        }

        if (_selectedItem.CanInstallOrUpdate || _selectedItem.CanForceReinstall)
            await ExecuteInstallOrUpdateAsync(_selectedItem);
    }

    private void BtnDetailUninstall_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
            ExecuteUninstall(_selectedItem);
    }

    private void BtnDetailToggleEnable_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null)
            ExecuteToggleEnable(_selectedItem);
    }

    private void BtnDetailOpenLocal_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedItem != null && !string.IsNullOrWhiteSpace(_selectedItem.InstallPath) && Directory.Exists(_selectedItem.InstallPath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _selectedItem.InstallPath,
                UseShellExecute = true,
            });
        }
    }

    private void BtnDetailRepo_Click(object sender, RoutedEventArgs e)
    {
        OpenUrl(_selectedItem?.RepoUrl);
    }

    private void BtnDetailReleases_Click(object sender, RoutedEventArgs e)
    {
        OpenUrl(_selectedItem?.ReleasesUrl);
    }

    private async Task ExecuteInstallOrUpdateAsync(PluginCatalogItem item)
    {
        if (item == null || item.IsBusy)
            return;

        item.LastError = string.Empty;
        item.IsBusy = true;
        item.ProgressPercent = 0;
        item.ProgressText = TranslationHelper.Get("PS_Step_Starting", failsafe: "Starting...");

        var progress = new Progress<PluginDownloadProgress>(p =>
        {
            item.ProgressPercent = p.Percent;
            item.ProgressText = p.StatusText;
        });

        try
        {
            await _service.InstallOrUpdateAsync(item, progress);
            PluginStoreService.RefreshStates(_allItems);
            UpdateSummaryStats();
            ApplyFilters();
            RefreshPendingBanner();
        }
        catch (Exception ex)
        {
            item.LastError = string.Format(
                TranslationHelper.Get("PS_Err_InstallFailed", failsafe: "Install failed: {0}"),
                ex.Message);
        }
        finally
        {
            item.IsBusy = false;
        }
    }

    private void ExecuteToggleEnable(PluginCatalogItem item)
    {
        if (item == null || !item.CanToggleEnable)
            return;

        var nextDisabled = !item.IsDisabled;
        if (!PluginStoreService.SetPluginDisabled(item, nextDisabled, out var error))
        {
            item.LastError = error;
            return;
        }

        item.LastError = string.Empty;
        PluginStoreService.RefreshStates(_allItems);
        UpdateSummaryStats();
        ApplyFilters();
        RefreshPendingBanner();
    }

    private void ExecuteUninstall(PluginCatalogItem item)
    {
        if (item == null || !item.CanUninstall)
            return;

        var confirm = MessageBox.Show(
            this,
            string.Format(
                TranslationHelper.Get("PS_Confirm_Uninstall", failsafe: "Queue plugin \"{0}\" for removal on next QuickLook restart?"),
                item.DisplayTitle),
            Title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
            return;

        if (!PluginStoreService.UninstallPlugin(item, out var error))
        {
            item.LastError = error;
            return;
        }

        item.LastError = string.Empty;
        PluginStoreService.RefreshStates(_allItems);
        UpdateSummaryStats();
        ApplyFilters();
        RefreshPendingBanner();
    }

    private void ExecuteCancelPending(PluginCatalogItem item)
    {
        if (item == null || !item.CanCancelPending)
            return;

        PluginStoreService.CancelPendingOperation(item);
        item.LastError = string.Empty;
        PluginStoreService.RefreshStates(_allItems);
        UpdateSummaryStats();
        ApplyFilters();
        RefreshPendingBanner();
    }

    private static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true,
            });
        }
        catch
        {
            // Ignore shell launch error.
        }
    }
}
