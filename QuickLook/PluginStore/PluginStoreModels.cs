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

using QuickLook.Common.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;

namespace QuickLook.PluginStore;

public enum PluginCategory
{
    All = 0,
    Document = 1,
    Media = 2,
    ThreeDAndCad = 3,
    CodeAndData = 4,
    Utility = 5,
    Other = 6,
}

public enum PluginInstallState
{
    NotInstalled = 0,
    Installed = 1,
    UpdateAvailable = 2,
    BuiltIn = 3,
    PendingInstall = 4,
    PendingUpdate = 5,
    PendingUninstall = 6,
}

public enum PendingPluginOpType
{
    Install = 0,
    Update = 1,
    Uninstall = 2,
}

public sealed class PendingPluginOp
{
    public PendingPluginOpType OpType { get; set; }
    public string Namespace { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string TargetVersion { get; set; } = string.Empty;
    public string StagingPath { get; set; } = string.Empty;
    public string TargetPath { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CatalogCacheData
{
    public DateTime CachedAtUtc { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
    public string RawMarkdown { get; set; } = string.Empty;
}

public sealed class InstalledPluginInfo
{
    public string Namespace { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string InstallPath { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }
}

public sealed class PluginDownloadProgress
{
    public double Percent { get; set; }
    public string StatusText { get; set; } = string.Empty;
}

public sealed class PluginCatalogItem : INotifyPropertyChanged
{
    private string _name = string.Empty;
    private string _repoSlug = string.Empty;
    private string _repoUrl = string.Empty;
    private string _releasesUrl = string.Empty;
    private string _directAssetUrl = string.Empty;
    private string _latestVersion = string.Empty;
    private string _lastUpdated = string.Empty;
    private string _originalDescription = string.Empty;
    private string _chineseTitle = string.Empty;
    private string _chineseSummary = string.Empty;
    private string _supportedFormats = string.Empty;
    private PluginCategory _category = PluginCategory.Other;
    private bool _isLegacy;
    private bool _isBuiltIn;
    private string _installedVersion = string.Empty;
    private string _installedNamespace = string.Empty;
    private string _expectedNamespace = string.Empty;
    private string _installPath = string.Empty;
    private PluginInstallState _installState = PluginInstallState.NotInstalled;
    private bool _isDisabled;
    private bool _isBusy;
    private double _progressPercent;
    private string _progressText = string.Empty;
    private string _lastError = string.Empty;

    public event PropertyChangedEventHandler PropertyChanged;

    public string Id => !string.IsNullOrWhiteSpace(RepoSlug)
        ? RepoSlug
        : (!string.IsNullOrWhiteSpace(InstalledNamespace) ? InstalledNamespace : Name);

    public string Name
    {
        get => _name;
        set { if (SetProperty(ref _name, value ?? string.Empty)) NotifyComputed(); }
    }

    public string RepoSlug
    {
        get => _repoSlug;
        set => SetProperty(ref _repoSlug, value ?? string.Empty);
    }

    public string RepoUrl
    {
        get => _repoUrl;
        set { if (SetProperty(ref _repoUrl, value ?? string.Empty)) NotifyComputed(); }
    }

    public string ReleasesUrl
    {
        get => _releasesUrl;
        set { if (SetProperty(ref _releasesUrl, value ?? string.Empty)) NotifyComputed(); }
    }

    public string DirectAssetUrl
    {
        get => _directAssetUrl;
        set => SetProperty(ref _directAssetUrl, value ?? string.Empty);
    }

    public string LatestVersion
    {
        get => _latestVersion;
        set { if (SetProperty(ref _latestVersion, value ?? string.Empty)) NotifyComputed(); }
    }

    public string LastUpdated
    {
        get => _lastUpdated;
        set { if (SetProperty(ref _lastUpdated, value ?? string.Empty)) NotifyComputed(); }
    }

    public string OriginalDescription
    {
        get => _originalDescription;
        set { if (SetProperty(ref _originalDescription, value ?? string.Empty)) NotifyComputed(); }
    }

    public string ChineseTitle
    {
        get => _chineseTitle;
        set { if (SetProperty(ref _chineseTitle, value ?? string.Empty)) NotifyComputed(); }
    }

    public string ChineseSummary
    {
        get => _chineseSummary;
        set { if (SetProperty(ref _chineseSummary, value ?? string.Empty)) NotifyComputed(); }
    }

    public string SupportedFormats
    {
        get => _supportedFormats;
        set { if (SetProperty(ref _supportedFormats, value ?? string.Empty)) NotifyComputed(); }
    }

    public PluginCategory Category
    {
        get => _category;
        set { if (SetProperty(ref _category, value)) NotifyComputed(); }
    }

    public bool IsLegacy
    {
        get => _isLegacy;
        set { if (SetProperty(ref _isLegacy, value)) NotifyComputed(); }
    }

    public bool IsBuiltIn
    {
        get => _isBuiltIn;
        set { if (SetProperty(ref _isBuiltIn, value)) NotifyComputed(); }
    }

    public string InstalledVersion
    {
        get => _installedVersion;
        set { if (SetProperty(ref _installedVersion, value ?? string.Empty)) NotifyComputed(); }
    }

    public string InstalledNamespace
    {
        get => _installedNamespace;
        set { if (SetProperty(ref _installedNamespace, value ?? string.Empty)) NotifyComputed(); }
    }

    public string ExpectedNamespace
    {
        get => _expectedNamespace;
        set { if (SetProperty(ref _expectedNamespace, value ?? string.Empty)) NotifyComputed(); }
    }

    public string InstallPath
    {
        get => _installPath;
        set { if (SetProperty(ref _installPath, value ?? string.Empty)) NotifyComputed(); }
    }

    public PluginInstallState InstallState
    {
        get => _installState;
        set { if (SetProperty(ref _installState, value)) NotifyComputed(); }
    }

    public bool IsDisabled
    {
        get => _isDisabled;
        set { if (SetProperty(ref _isDisabled, value)) NotifyComputed(); }
    }

    public bool IsBusy
    {
        get => _isBusy;
        set { if (SetProperty(ref _isBusy, value)) NotifyComputed(); }
    }

    public double ProgressPercent
    {
        get => _progressPercent;
        set => SetProperty(ref _progressPercent, value);
    }

    public string ProgressText
    {
        get => _progressText;
        set => SetProperty(ref _progressText, value ?? string.Empty);
    }

    public string LastError
    {
        get => _lastError;
        set { if (SetProperty(ref _lastError, value ?? string.Empty)) NotifyComputed(); }
    }

    public bool IsInstalled =>
        InstallState == PluginInstallState.Installed
        || InstallState == PluginInstallState.UpdateAvailable
        || InstallState == PluginInstallState.BuiltIn
        || InstallState == PluginInstallState.PendingUpdate
        || InstallState == PluginInstallState.PendingUninstall;

    public bool IsPendingRestart =>
        InstallState == PluginInstallState.PendingInstall
        || InstallState == PluginInstallState.PendingUpdate
        || InstallState == PluginInstallState.PendingUninstall;

    public bool IsShowInstalledBadge => IsInstalled && !IsDisabled && !IsPendingRestart;

    public bool IsShowDisabledBadge => IsInstalled && IsDisabled && !IsPendingRestart;

    public bool HasDownloadSource =>
        !string.IsNullOrWhiteSpace(DirectAssetUrl)
        || !string.IsNullOrWhiteSpace(ReleasesUrl)
        || !string.IsNullOrWhiteSpace(RepoUrl);

    public bool CanInstallOrUpdate =>
        !IsBusy && !IsBuiltIn && HasDownloadSource &&
        (InstallState == PluginInstallState.NotInstalled
         || InstallState == PluginInstallState.UpdateAvailable);

    public bool CanForceReinstall =>
        !IsBusy && !IsBuiltIn && HasDownloadSource &&
        InstallState == PluginInstallState.Installed;

    public bool CanToggleEnable =>
        !IsBusy && !IsBuiltIn &&
        (InstallState == PluginInstallState.Installed
         || InstallState == PluginInstallState.UpdateAvailable
         || InstallState == PluginInstallState.PendingUpdate);

    public bool CanUninstall =>
        !IsBusy && !IsBuiltIn &&
        (InstallState == PluginInstallState.Installed
         || InstallState == PluginInstallState.UpdateAvailable);

    public bool CanCancelPending => !IsBusy && IsPendingRestart;

    public bool CanOpenFolder => !string.IsNullOrWhiteSpace(InstallPath);

    public string DisplayTitle
    {
        get
        {
            var isChinese = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(ChineseTitle))
            {
                if (isChinese)
                {
                    return string.Equals(ChineseTitle, Name, StringComparison.OrdinalIgnoreCase)
                        ? ChineseTitle
                        : $"{ChineseTitle} ({Name})";
                }
                return $"{Name} - {ChineseTitle}";
            }

            return Name;
        }
    }

    public string DisplaySummary
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ChineseSummary))
                return ChineseSummary;

            if (!string.IsNullOrWhiteSpace(OriginalDescription))
                return OriginalDescription;

            return TranslationHelper.Get("PS_NoDescription", failsafe: "No description available.");
        }
    }

    public IReadOnlyList<string> FormatTags
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SupportedFormats))
                return Array.Empty<string>();

            return SupportedFormats
                .Split([' ', ',', ';', '、', '/'], StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(14)
                .ToArray();
        }
    }

    public string CategoryLabel => Category switch
    {
        PluginCategory.Document => TranslationHelper.Get("PS_Cat_Document", failsafe: "Documents & Office"),
        PluginCategory.Media => TranslationHelper.Get("PS_Cat_Media", failsafe: "Images, Audio & Video"),
        PluginCategory.ThreeDAndCad => TranslationHelper.Get("PS_Cat_ThreeDAndCad", failsafe: "3D & CAD"),
        PluginCategory.CodeAndData => TranslationHelper.Get("PS_Cat_CodeAndData", failsafe: "Dev, Git & Data"),
        PluginCategory.Utility => TranslationHelper.Get("PS_Cat_Utility", failsafe: "Enhancements & Tools"),
        _ => TranslationHelper.Get("PS_Cat_Other", failsafe: "Other Formats"),
    };

    public string VersionSummary
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(InstalledVersion))
            {
                parts.Add($"{TranslationHelper.Get("PS_InstalledLabel", failsafe: "Installed")}: {InstalledVersion}");
            }
            if (!string.IsNullOrWhiteSpace(LatestVersion))
            {
                parts.Add($"{TranslationHelper.Get("PS_LatestLabel", failsafe: "Latest")}: {LatestVersion}");
            }
            if (!string.IsNullOrWhiteSpace(LastUpdated))
            {
                parts.Add($"{TranslationHelper.Get("PS_UpdatedLabel", failsafe: "Updated")}: {LastUpdated}");
            }

            return string.Join("  |  ", parts);
        }
    }

    public string StatusBadgeText => IsPendingRestart
        ? InstallState switch
        {
            PluginInstallState.PendingInstall => TranslationHelper.Get("PS_Status_PendingInstall", failsafe: "Installed (Restart required)"),
            PluginInstallState.PendingUpdate => TranslationHelper.Get("PS_Status_PendingUpdate", failsafe: "Updated (Restart required)"),
            PluginInstallState.PendingUninstall => TranslationHelper.Get("PS_Status_PendingUninstall", failsafe: "Uninstall pending restart"),
            _ => TranslationHelper.Get("PS_Status_NotInstalled", failsafe: "Available"),
        }
        : IsDisabled
            ? TranslationHelper.Get("PS_Status_Disabled", failsafe: "Disabled")
            : InstallState switch
            {
                PluginInstallState.BuiltIn => TranslationHelper.Get("PS_Status_BuiltIn", failsafe: "Built-in"),
                PluginInstallState.Installed => TranslationHelper.Get("PS_Status_Installed", failsafe: "Installed"),
                PluginInstallState.UpdateAvailable => TranslationHelper.Get("PS_Status_UpdateAvailable", failsafe: "Update available"),
                _ => TranslationHelper.Get("PS_Status_NotInstalled", failsafe: "Available"),
            };

    public string ToggleEnableActionText => IsDisabled
        ? TranslationHelper.Get("PS_Btn_Enable", failsafe: "Enable")
        : TranslationHelper.Get("PS_Btn_Disable", failsafe: "Disable");

    public string PrimaryActionText => InstallState switch
    {
        PluginInstallState.UpdateAvailable => TranslationHelper.Get("PS_Btn_Update", failsafe: "Update"),
        PluginInstallState.Installed => TranslationHelper.Get("PS_Btn_Reinstall", failsafe: "Reinstall"),
        PluginInstallState.PendingInstall or PluginInstallState.PendingUpdate or PluginInstallState.PendingUninstall
            => TranslationHelper.Get("PS_Btn_CancelPending", failsafe: "Cancel"),
        PluginInstallState.BuiltIn => TranslationHelper.Get("PS_Status_BuiltIn", failsafe: "Built-in"),
        _ => TranslationHelper.Get("PS_Btn_Install", failsafe: "Install"),
    };

    public string UninstallActionText => TranslationHelper.Get("PS_Btn_Uninstall", failsafe: "Uninstall");

    public bool MatchesQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;

        var terms = query.Split([' '], StringSplitOptions.RemoveEmptyEntries);
        foreach (var term in terms)
        {
            var matched =
                ContainsIgnoreCase(Name, term)
                || ContainsIgnoreCase(ChineseTitle, term)
                || ContainsIgnoreCase(ChineseSummary, term)
                || ContainsIgnoreCase(OriginalDescription, term)
                || ContainsIgnoreCase(SupportedFormats, term)
                || ContainsIgnoreCase(RepoSlug, term)
                || ContainsIgnoreCase(InstalledNamespace, term)
                || ContainsIgnoreCase(ExpectedNamespace, term)
                || ContainsIgnoreCase(CategoryLabel, term);

            if (!matched)
                return false;
        }

        return true;
    }

    public void RefreshDisplayBindings() => NotifyComputed();

    private static bool ContainsIgnoreCase(string source, string value)
        => !string.IsNullOrEmpty(source) && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void NotifyComputed()
    {
        OnPropertyChanged(nameof(DisplayTitle));
        OnPropertyChanged(nameof(DisplaySummary));
        OnPropertyChanged(nameof(FormatTags));
        OnPropertyChanged(nameof(CategoryLabel));
        OnPropertyChanged(nameof(VersionSummary));
        OnPropertyChanged(nameof(StatusBadgeText));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(ToggleEnableActionText));
        OnPropertyChanged(nameof(UninstallActionText));
        OnPropertyChanged(nameof(IsInstalled));
        OnPropertyChanged(nameof(IsPendingRestart));
        OnPropertyChanged(nameof(IsShowInstalledBadge));
        OnPropertyChanged(nameof(IsShowDisabledBadge));
        OnPropertyChanged(nameof(HasDownloadSource));
        OnPropertyChanged(nameof(CanInstallOrUpdate));
        OnPropertyChanged(nameof(CanForceReinstall));
        OnPropertyChanged(nameof(CanToggleEnable));
        OnPropertyChanged(nameof(CanUninstall));
        OnPropertyChanged(nameof(CanCancelPending));
        OnPropertyChanged(nameof(CanOpenFolder));
    }

    private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
