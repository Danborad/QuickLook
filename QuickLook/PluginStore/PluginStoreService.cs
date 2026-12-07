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

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using QuickLook.Common.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using UnblockZoneIdentifier;

namespace QuickLook.PluginStore;

internal sealed class PluginStoreService
{
    private const string WikiCatalogRawUrl = "https://raw.githubusercontent.com/wiki/QL-Win/QuickLook/Available-Plugins.md";

    private static readonly string[] DownloadMirrors =
    [
        string.Empty,
        "https://ghfast.top/",
        "https://gh-proxy.com/",
    ];

    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromMinutes(15);

    private static readonly Regex MarkdownLinkRegex = new(@"\[([^\]]+)\]\(([^)]+)\)", RegexOptions.Compiled);
    private static readonly Regex RepoSlugRegex = new(@"github\.com/([^/\s]+)/([^/\s#?]+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex ExpandedAssetHrefRegex = new(@"href\s*=\s*[""']([^""']*releases/download/[^""']+)[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HttpClient Http = CreateHttpClient();

    public static string StagingRoot => Path.Combine(App.UserPluginPath, ".staging");
    public static string PendingOpsFilePath => Path.Combine(App.UserPluginPath, ".pending_ops.json");
    public static string DisabledPluginsFilePath => Path.Combine(App.UserPluginPath, ".disabled_plugins.json");
    private static string CacheFilePath => Path.Combine(App.LocalDataPath, "PluginStore", "catalog_cache.json");

    static PluginStoreService()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
        }
        catch
        {
            // Ignore on older OS configurations where some enum flags are unavailable.
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        };
        var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(45),
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("QuickLook-PluginStore/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json, text/html, text/plain, */*");
        return client;
    }

    /// <summary>
    /// Must run during startup BEFORE PluginManager.GetInstance() loads any DLLs.
    /// Safely applies queued plugin installs, updates, and uninstalls without file locks.
    /// </summary>
    public static void ApplyPendingOperations()
    {
        try
        {
            if (!Directory.Exists(App.UserPluginPath))
                return;

            CleanupResidualDeletedFiles(App.UserPluginPath);

            var ops = LoadPendingOps();
            if (ops.Count == 0)
            {
                CleanupEmptyStaging();
                return;
            }

            foreach (var op in ops)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(op.Namespace))
                        continue;

                    var targetDir = ValidateUserPluginTarget(op.Namespace);
                    if (targetDir == null)
                        continue;

                    if (op.OpType == PendingPluginOpType.Uninstall)
                    {
                        if (Directory.Exists(targetDir))
                            Directory.Delete(targetDir, true);
                        RemoveDisabledNamespace(op.Namespace);
                    }
                    else if (op.OpType == PendingPluginOpType.Install || op.OpType == PendingPluginOpType.Update)
                    {
                        if (string.IsNullOrWhiteSpace(op.StagingPath) || !Directory.Exists(op.StagingPath))
                            continue;

                        if (Directory.Exists(targetDir))
                            Directory.Delete(targetDir, true);

                        MoveOrCopyDirectory(op.StagingPath, targetDir);
                        UnblockDirectoryFiles(targetDir);
                    }
                }
                catch (Exception ex)
                {
                    ProcessHelper.WriteLog($"PluginStore ApplyPendingOperations failed for {op.Namespace}: {ex}");
                }
            }

            TryDeleteFile(PendingOpsFilePath);
            CleanupEmptyStaging();
        }
        catch (Exception ex)
        {
            ProcessHelper.WriteLog($"PluginStore ApplyPendingOperations error: {ex}");
        }
    }

    public static List<PendingPluginOp> LoadPendingOps()
    {
        try
        {
            if (!File.Exists(PendingOpsFilePath))
                return [];

            var json = File.ReadAllText(PendingOpsFilePath);
            return JsonConvert.DeserializeObject<List<PendingPluginOp>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static void SavePendingOps(List<PendingPluginOp> ops)
    {
        Directory.CreateDirectory(App.UserPluginPath);
        if (ops == null || ops.Count == 0)
        {
            TryDeleteFile(PendingOpsFilePath);
            return;
        }

        var json = JsonConvert.SerializeObject(ops, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(PendingOpsFilePath, json);
    }

    public static HashSet<string> LoadDisabledPlugins()
    {
        try
        {
            if (!File.Exists(DisabledPluginsFilePath))
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var json = File.ReadAllText(DisabledPluginsFilePath);
            var list = JsonConvert.DeserializeObject<List<string>>(json) ?? [];
            return new HashSet<string>(
                list.Where(s => !string.IsNullOrWhiteSpace(s)),
                StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static void SaveDisabledPlugins(HashSet<string> disabled)
    {
        Directory.CreateDirectory(App.UserPluginPath);
        if (disabled == null || disabled.Count == 0)
        {
            TryDeleteFile(DisabledPluginsFilePath);
            return;
        }

        var ordered = disabled.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        var json = JsonConvert.SerializeObject(ordered, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(DisabledPluginsFilePath, json);
    }

    private static void RemoveDisabledNamespace(string ns)
    {
        if (string.IsNullOrWhiteSpace(ns))
            return;

        var set = LoadDisabledPlugins();
        if (set.Remove(ns))
            SaveDisabledPlugins(set);
    }

    public static bool SetPluginDisabled(PluginCatalogItem item, bool disabled, out string error)
    {
        error = string.Empty;
        if (item == null || item.IsBuiltIn)
        {
            error = TranslationHelper.Get("PS_Err_BuiltInDisableProtected", failsafe: "Built-in core plugins cannot be disabled.");
            return false;
        }

        var ns = !string.IsNullOrWhiteSpace(item.InstalledNamespace)
            ? item.InstalledNamespace
            : (!string.IsNullOrWhiteSpace(item.InstallPath) ? Path.GetFileName(item.InstallPath) : item.ExpectedNamespace);

        if (string.IsNullOrWhiteSpace(ns))
        {
            error = TranslationHelper.Get("PS_Err_MissingNamespace", failsafe: "Unable to determine plugin namespace.");
            return false;
        }

        var set = LoadDisabledPlugins();
        if (disabled)
            set.Add(ns);
        else
            set.Remove(ns);

        SaveDisabledPlugins(set);

        var pm = PluginManager.GetInstance();
        pm.ReloadDisabledPlugins();

        if (!disabled && !string.IsNullOrWhiteSpace(item.InstallPath))
            pm.TryLoadPluginFolder(item.InstallPath);

        return true;
    }

    public static List<InstalledPluginInfo> ScanInstalledPlugins()
    {
        var result = new List<InstalledPluginInfo>();

        var builtInRoot = Path.Combine(App.AppPath, "QuickLook.Plugin");
        ScanPluginDirectory(builtInRoot, isBuiltIn: true, result);
        ScanPluginDirectory(App.UserPluginPath, isBuiltIn: false, result);

        return result;
    }

    private static void ScanPluginDirectory(string rootDir, bool isBuiltIn, List<InstalledPluginInfo> result)
    {
        if (string.IsNullOrWhiteSpace(rootDir) || !Directory.Exists(rootDir))
            return;

        foreach (var dir in Directory.GetDirectories(rootDir))
        {
            var folderName = Path.GetFileName(dir);
            if (string.IsNullOrWhiteSpace(folderName)
                || folderName.StartsWith(".", StringComparison.Ordinal))
                continue;

            var info = ReadInstalledPluginFolder(dir, isBuiltIn);
            if (info != null)
                result.Add(info);
        }
    }

    private static InstalledPluginInfo ReadInstalledPluginFolder(string dir, bool isBuiltIn)
    {
        var folderName = Path.GetFileName(dir);
        var metadataPath = Path.Combine(dir, "QuickLook.Plugin.Metadata.config");

        string ns = string.Empty;
        string version = string.Empty;
        string description = string.Empty;

        if (File.Exists(metadataPath))
        {
            try
            {
                var doc = new XmlDocument();
                doc.Load(metadataPath);
                ns = doc.SelectSingleNode("/Metadata/Namespace")?.InnerText?.Trim() ?? string.Empty;
                version = doc.SelectSingleNode("/Metadata/Version")?.InnerText?.Trim() ?? string.Empty;
                description = doc.SelectSingleNode("/Metadata/Description")?.InnerText?.Trim() ?? string.Empty;
            }
            catch
            {
                // Fallback to DLL inspection below.
            }
        }

        var pluginDlls = Directory.GetFiles(dir, "QuickLook.Plugin.*.dll", SearchOption.TopDirectoryOnly);
        if (string.IsNullOrWhiteSpace(ns))
        {
            if (pluginDlls.Length > 0)
                ns = Path.GetFileNameWithoutExtension(pluginDlls[0]);
            else if (folderName.StartsWith("QuickLook.Plugin.", StringComparison.OrdinalIgnoreCase))
                ns = folderName;
            else
                return null;
        }

        if (string.IsNullOrWhiteSpace(version) && pluginDlls.Length > 0)
        {
            try
            {
                var fvi = FileVersionInfo.GetVersionInfo(pluginDlls[0]);
                version = !string.IsNullOrWhiteSpace(fvi.ProductVersion) ? fvi.ProductVersion : fvi.FileVersion;
            }
            catch
            {
                // Ignore version inspection error.
            }
        }

        return new InstalledPluginInfo
        {
            Namespace = ns,
            Version = version ?? string.Empty,
            Description = description ?? string.Empty,
            InstallPath = dir,
            IsBuiltIn = isBuiltIn,
        };
    }

    public async Task<(List<PluginCatalogItem> Items, bool FromCache, string Warning)> LoadCatalogAsync(
        bool forceRefresh,
        CancellationToken ct = default)
    {
        CatalogCacheData cache = TryLoadCache();
        string markdown = null;
        bool fromCache = false;
        string warning = string.Empty;

        if (!forceRefresh
            && cache != null
            && !string.IsNullOrWhiteSpace(cache.RawMarkdown)
            && DateTime.UtcNow - cache.CachedAtUtc <= CatalogCacheTtl)
        {
            markdown = cache.RawMarkdown;
            fromCache = true;
        }
        else
        {
            try
            {
                var (content, usedUrl) = await DownloadTextWithMirrorsAsync(WikiCatalogRawUrl, ct).ConfigureAwait(false);
                markdown = content;
                SaveCache(new CatalogCacheData
                {
                    CachedAtUtc = DateTime.UtcNow,
                    SourceUrl = usedUrl,
                    RawMarkdown = content,
                });
            }
            catch (Exception ex)
            {
                if (cache != null && !string.IsNullOrWhiteSpace(cache.RawMarkdown))
                {
                    markdown = cache.RawMarkdown;
                    fromCache = true;
                    warning = string.Format(
                        TranslationHelper.Get("PS_Warn_UsingCache", failsafe: "Online catalog unreachable, showing cached catalog ({0})."),
                        ex.Message);
                }
                else
                {
                    warning = string.Format(
                        TranslationHelper.Get("PS_Warn_OfflineOnly", failsafe: "Online catalog unreachable, showing installed plugins only ({0})."),
                        ex.Message);
                }
            }
        }

        var items = string.IsNullOrWhiteSpace(markdown)
            ? []
            : ParseWikiMarkdown(markdown);

        MergeInstalledAndPendingStates(items);

        return (items, fromCache, warning);
    }

    public static void RefreshStates(IList<PluginCatalogItem> items)
    {
        if (items == null)
            return;

        MergeInstalledAndPendingStates(items);
    }

    private static void MergeInstalledAndPendingStates(IList<PluginCatalogItem> items)
    {
        var installed = ScanInstalledPlugins();
        var pendingOps = LoadPendingOps();
        var disabledPlugins = LoadDisabledPlugins();

        // Reset runtime fields on existing catalog items before re-matching
        foreach (var item in items)
        {
            item.IsBuiltIn = false;
            item.IsDisabled = false;
            item.InstalledVersion = string.Empty;
            item.InstalledNamespace = string.Empty;
            item.InstallPath = string.Empty;
            item.InstallState = PluginInstallState.NotInstalled;
        }

        var matchedInstalled = new HashSet<InstalledPluginInfo>();

        // Sort candidates so active entries take precedence over legacy duplicates (e.g. TorrentViewer, ShapefileViewer, OfficeViewer)
        var prioritizedItems = items
            .OrderBy(i => i.IsLegacy ? 1 : 0)
            .ToList();

        foreach (var item in prioritizedItems)
        {
            var expectedNs = item.ExpectedNamespace;
            if (string.IsNullOrWhiteSpace(expectedNs))
                expectedNs = $"QuickLook.Plugin.{PluginCatalogZh.StripPluginPrefix(item.Name)}";

            var match = installed.FirstOrDefault(inst =>
                !matchedInstalled.Contains(inst)
                && string.Equals(inst.Namespace, expectedNs, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                var shortName = PluginCatalogZh.StripPluginPrefix(item.Name);
                match = installed.FirstOrDefault(inst =>
                    !matchedInstalled.Contains(inst)
                    && string.Equals(PluginCatalogZh.StripPluginPrefix(inst.Namespace), shortName, StringComparison.OrdinalIgnoreCase));
            }

            if (match != null)
            {
                matchedInstalled.Add(match);
                ApplyInstalledInfoToItem(item, match, disabledPlugins);
            }
        }

        // Add remaining local / built-in / custom installed plugins not in the Wiki list
        foreach (var inst in installed)
        {
            if (matchedInstalled.Contains(inst))
                continue;

            var extra = new PluginCatalogItem
            {
                Name = PluginCatalogZh.StripPluginPrefix(inst.Namespace),
                ExpectedNamespace = inst.Namespace,
                OriginalDescription = inst.Description,
            };
            ApplyInstalledInfoToItem(extra, inst, disabledPlugins);
            PluginCatalogZh.Enrich(extra);
            items.Add(extra);
        }

        // Overlay pending restart operations
        foreach (var op in pendingOps)
        {
            var target = items.FirstOrDefault(i =>
                string.Equals(i.InstalledNamespace, op.Namespace, StringComparison.OrdinalIgnoreCase)
                || string.Equals(i.ExpectedNamespace, op.Namespace, StringComparison.OrdinalIgnoreCase));

            if (target == null && op.OpType == PendingPluginOpType.Install)
            {
                target = new PluginCatalogItem
                {
                    Name = !string.IsNullOrWhiteSpace(op.DisplayName)
                        ? op.DisplayName
                        : PluginCatalogZh.StripPluginPrefix(op.Namespace),
                    ExpectedNamespace = op.Namespace,
                    InstalledNamespace = op.Namespace,
                };
                PluginCatalogZh.Enrich(target);
                items.Add(target);
            }

            if (target == null)
                continue;

            target.InstalledNamespace = op.Namespace;
            if (!string.IsNullOrWhiteSpace(op.TargetVersion))
                target.InstalledVersion = op.TargetVersion;

            target.InstallState = op.OpType switch
            {
                PendingPluginOpType.Install => PluginInstallState.PendingInstall,
                PendingPluginOpType.Update => PluginInstallState.PendingUpdate,
                PendingPluginOpType.Uninstall => PluginInstallState.PendingUninstall,
                _ => target.InstallState,
            };
        }
    }

    private static void ApplyInstalledInfoToItem(PluginCatalogItem item, InstalledPluginInfo inst, HashSet<string> disabledPlugins)
    {
        item.IsBuiltIn = inst.IsBuiltIn;
        item.InstalledVersion = inst.Version;
        item.InstalledNamespace = inst.Namespace;
        item.InstallPath = inst.InstallPath;
        item.IsDisabled = !inst.IsBuiltIn && (disabledPlugins?.Contains(inst.Namespace) ?? false);

        if (inst.IsBuiltIn)
        {
            item.InstallState = PluginInstallState.BuiltIn;
        }
        else if (IsNewerVersion(item.LatestVersion, inst.Version))
        {
            item.InstallState = PluginInstallState.UpdateAvailable;
        }
        else
        {
            item.InstallState = PluginInstallState.Installed;
        }
    }

    public static List<PluginCatalogItem> ParseWikiMarkdown(string markdown)
    {
        var list = new List<PluginCatalogItem>();
        if (string.IsNullOrWhiteSpace(markdown))
            return list;

        var isLegacySection = false;
        var inPluginsSection = false;

        var lines = markdown.Split(["\r\n", "\n"], StringSplitOptions.None);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            if (line.StartsWith("### List of plugins", StringComparison.OrdinalIgnoreCase))
            {
                inPluginsSection = true;
                isLegacySection = false;
                continue;
            }
            if (line.StartsWith("## List of legacy plugins", StringComparison.OrdinalIgnoreCase))
            {
                inPluginsSection = true;
                isLegacySection = true;
                continue;
            }
            if (line.StartsWith("## How to install", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (!inPluginsSection || !line.Contains("|"))
                continue;

            var columns = SplitMarkdownTableRow(line);
            if (columns.Count < 4)
                continue;

            // Skip header and separator rows
            var col0Clean = CleanMarkdownFormatting(columns[0]);
            if (col0Clean.Equals("Plugin", StringComparison.OrdinalIgnoreCase)
                || col0Clean.All(c => c == '-' || c == ':' || c == ' '))
                continue;

            var linkMatch = MarkdownLinkRegex.Match(columns[0]);
            if (!linkMatch.Success)
                continue;

            var name = CleanMarkdownFormatting(linkMatch.Groups[1].Value);
            var repoUrl = linkMatch.Groups[2].Value.Trim().TrimEnd('/');
            var afterLink = columns[0].Substring(linkMatch.Index + linkMatch.Length);
            var latestVersion = CleanMarkdownFormatting(afterLink);
            var lastUpdated = CleanMarkdownFormatting(columns[1]);

            var dlLinkMatch = MarkdownLinkRegex.Match(columns[2]);
            var dlUrl = dlLinkMatch.Success ? dlLinkMatch.Groups[2].Value.Trim() : string.Empty;

            var description = CleanDescriptionText(columns[3]);

            var slugMatch = RepoSlugRegex.Match(repoUrl);
            var repoSlug = slugMatch.Success
                ? $"{slugMatch.Groups[1].Value}/{slugMatch.Groups[2].Value}"
                : string.Empty;

            var directAssetUrl = IsDirectArchiveUrl(dlUrl) ? dlUrl : string.Empty;
            var releasesUrl = !string.IsNullOrWhiteSpace(dlUrl)
                ? dlUrl
                : (!string.IsNullOrWhiteSpace(repoUrl) ? $"{repoUrl}/releases" : string.Empty);

            var item = new PluginCatalogItem
            {
                Name = name,
                RepoSlug = repoSlug,
                RepoUrl = repoUrl,
                ReleasesUrl = releasesUrl,
                DirectAssetUrl = directAssetUrl,
                LatestVersion = latestVersion,
                LastUpdated = lastUpdated,
                OriginalDescription = description,
                IsLegacy = isLegacySection,
            };

            PluginCatalogZh.Enrich(item);
            list.Add(item);
        }

        return list;
    }

    private static List<string> SplitMarkdownTableRow(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.StartsWith("|", StringComparison.Ordinal))
            trimmed = trimmed.Substring(1);
        if (trimmed.EndsWith("|", StringComparison.Ordinal))
            trimmed = trimmed.Substring(0, trimmed.Length - 1);

        return trimmed.Split('|').Select(s => s.Trim()).ToList();
    }

    private static string CleanMarkdownFormatting(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var s = text.Trim();
        s = s.Replace("~~", string.Empty);
        s = s.Replace("**", string.Empty);
        s = s.Replace("`", string.Empty);
        return s.Trim();
    }

    private static string CleanDescriptionText(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var s = raw.Trim();
        s = MarkdownLinkRegex.Replace(s, "$1");
        s = s.Replace("~~", string.Empty);
        s = s.Replace("**", string.Empty);
        s = s.Replace("`", string.Empty);
        s = s.Replace(":bangbang:", "⚠");
        return Regex.Replace(s, @"\s{2,}", " ").Trim();
    }

    public async Task<(bool NeedRestart, string Namespace, string InstalledVersion)> InstallOrUpdateAsync(
        PluginCatalogItem item,
        IProgress<PluginDownloadProgress> progress = null,
        CancellationToken ct = default)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));

        progress?.Report(new PluginDownloadProgress
        {
            Percent = 5,
            StatusText = TranslationHelper.Get("PS_Step_Resolving", failsafe: "Resolving download URL..."),
        });

        var assetUrl = await ResolveDownloadAssetUrlAsync(item, ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(assetUrl))
        {
            throw new InvalidOperationException(
                TranslationHelper.Get("PS_Err_NoReleaseAsset", failsafe: "No downloadable .qlplugin or .zip asset found in releases."));
        }

        var tempFile = Path.Combine(Path.GetTempPath(), $"ql_plugin_{Guid.NewGuid():N}.qlplugin");
        try
        {
            await DownloadFileWithMirrorsAsync(assetUrl, tempFile, progress, ct).ConfigureAwait(false);
            return await Task.Run(() => InstallPackageInternal(tempFile, item.Name, progress), ct).ConfigureAwait(false);
        }
        finally
        {
            TryDeleteFile(tempFile);
        }
    }

    public Task<(bool NeedRestart, string Namespace, string InstalledVersion)> InstallLocalPackageAsync(
        string packagePath,
        IProgress<PluginDownloadProgress> progress = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(packagePath) || !File.Exists(packagePath))
            throw new FileNotFoundException("Plugin package not found.", packagePath);

        return Task.Run(() => InstallPackageInternal(packagePath, Path.GetFileNameWithoutExtension(packagePath), progress), ct);
    }

    private (bool NeedRestart, string Namespace, string InstalledVersion) InstallPackageInternal(
        string packagePath,
        string fallbackDisplayName,
        IProgress<PluginDownloadProgress> progress)
    {
        progress?.Report(new PluginDownloadProgress
        {
            Percent = 82,
            StatusText = TranslationHelper.Get("PS_Step_Validating", failsafe: "Validating plugin package..."),
        });

        var tempExtractDir = Path.Combine(Path.GetTempPath(), $"ql_extract_{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(tempExtractDir);
            ZipFile.ExtractToDirectory(packagePath, tempExtractDir);

            // Handle packages that wrap contents inside a single top-level directory
            var payloadDir = ResolvePluginPayloadRoot(tempExtractDir);
            var metadataFile = Path.Combine(payloadDir, "QuickLook.Plugin.Metadata.config");

            string ns = string.Empty;
            string version = string.Empty;

            if (File.Exists(metadataFile))
            {
                var doc = new XmlDocument();
                doc.Load(metadataFile);
                ns = doc.SelectSingleNode("/Metadata/Namespace")?.InnerText?.Trim() ?? string.Empty;
                version = doc.SelectSingleNode("/Metadata/Version")?.InnerText?.Trim() ?? string.Empty;
            }
            else
            {
                var dll = Directory.GetFiles(payloadDir, "QuickLook.Plugin.*.dll", SearchOption.TopDirectoryOnly).FirstOrDefault();
                if (dll != null)
                {
                    ns = Path.GetFileNameWithoutExtension(dll);
                    var fvi = FileVersionInfo.GetVersionInfo(dll);
                    version = !string.IsNullOrWhiteSpace(fvi.ProductVersion) ? fvi.ProductVersion : fvi.FileVersion;
                }
            }

            if (string.IsNullOrWhiteSpace(ns)
                || !ns.StartsWith("QuickLook.Plugin.", StringComparison.OrdinalIgnoreCase)
                || ns.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || ns.Contains(".."))
            {
                throw new InvalidOperationException(
                    TranslationHelper.Get("PS_Err_InvalidPackage", failsafe: "Invalid plugin package: missing QuickLook.Plugin.Metadata.config or invalid Namespace."));
            }

            progress?.Report(new PluginDownloadProgress
            {
                Percent = 92,
                StatusText = TranslationHelper.Get("PS_Step_Installing", failsafe: "Extracting and unblocking files..."),
            });

            UnblockDirectoryFiles(payloadDir);

            var targetDir = ValidateUserPluginTarget(ns);
            var existingLoadedOrPresent = Directory.Exists(targetDir) && Directory.EnumerateFileSystemEntries(targetDir).Any();

            var ops = LoadPendingOps();
            ops.RemoveAll(o => string.Equals(o.Namespace, ns, StringComparison.OrdinalIgnoreCase));

            if (!existingLoadedOrPresent)
            {
                Directory.CreateDirectory(App.UserPluginPath);
                if (Directory.Exists(targetDir))
                    Directory.Delete(targetDir, true);

                MoveOrCopyDirectory(payloadDir, targetDir);

                // QuickLook discovers plugins only on startup, so record PendingInstall so UI prompts user to restart
                ops.Add(new PendingPluginOp
                {
                    OpType = PendingPluginOpType.Install,
                    Namespace = ns,
                    DisplayName = fallbackDisplayName ?? ns,
                    TargetVersion = version ?? string.Empty,
                    StagingPath = string.Empty,
                    TargetPath = targetDir,
                });
                SavePendingOps(ops);

                progress?.Report(new PluginDownloadProgress
                {
                    Percent = 100,
                    StatusText = TranslationHelper.Get("PS_Status_PendingInstall", failsafe: "Installed (Restart required)"),
                });

                return (true, ns, version ?? string.Empty);
            }
            else
            {
                // Stage update cleanly because loaded DLLs in targetDir are likely locked in the current AppDomain
                var stagingDir = Path.Combine(StagingRoot, ns);
                if (Directory.Exists(stagingDir))
                    Directory.Delete(stagingDir, true);

                Directory.CreateDirectory(StagingRoot);
                MoveOrCopyDirectory(payloadDir, stagingDir);

                ops.Add(new PendingPluginOp
                {
                    OpType = PendingPluginOpType.Update,
                    Namespace = ns,
                    DisplayName = fallbackDisplayName ?? ns,
                    TargetVersion = version ?? string.Empty,
                    StagingPath = stagingDir,
                    TargetPath = targetDir,
                });
                SavePendingOps(ops);

                progress?.Report(new PluginDownloadProgress
                {
                    Percent = 100,
                    StatusText = TranslationHelper.Get("PS_Status_PendingUpdate", failsafe: "Updated (Restart required)"),
                });

                return (true, ns, version ?? string.Empty);
            }
        }
        finally
        {
            TryDeleteDirectory(tempExtractDir);
        }
    }

    public static bool UninstallPlugin(PluginCatalogItem item, out string error)
    {
        error = string.Empty;
        if (item == null || item.IsBuiltIn)
        {
            error = TranslationHelper.Get("PS_Err_BuiltInProtected", failsafe: "Built-in core plugins cannot be uninstalled.");
            return false;
        }

        var ns = !string.IsNullOrWhiteSpace(item.InstalledNamespace)
            ? item.InstalledNamespace
            : (!string.IsNullOrWhiteSpace(item.InstallPath) ? Path.GetFileName(item.InstallPath) : item.ExpectedNamespace);

        if (string.IsNullOrWhiteSpace(ns))
        {
            error = TranslationHelper.Get("PS_Err_MissingNamespace", failsafe: "Unable to determine plugin namespace.");
            return false;
        }

        var targetDir = ValidateUserPluginTarget(ns);
        if (targetDir == null)
        {
            error = TranslationHelper.Get("PS_Err_InvalidPath", failsafe: "Plugin folder is outside user plugins directory.");
            return false;
        }

        var ops = LoadPendingOps();
        var pendingInstall = ops.FirstOrDefault(o =>
            string.Equals(o.Namespace, ns, StringComparison.OrdinalIgnoreCase)
            && o.OpType == PendingPluginOpType.Install);

        if (pendingInstall != null)
        {
            // Installed in current session and not loaded by PluginManager yet -> safe to delete immediately
            ops.Remove(pendingInstall);
            SavePendingOps(ops);
            RemoveDisabledNamespace(ns);
            PluginManager.GetInstance().ReloadDisabledPlugins();
            TryDeleteDirectory(targetDir);
            return true;
        }

        // Remove any staged update for this plugin
        ops.RemoveAll(o => string.Equals(o.Namespace, ns, StringComparison.OrdinalIgnoreCase));
        TryDeleteDirectory(Path.Combine(StagingRoot, ns));

        ops.Add(new PendingPluginOp
        {
            OpType = PendingPluginOpType.Uninstall,
            Namespace = ns,
            DisplayName = item.Name,
            TargetVersion = item.InstalledVersion,
            StagingPath = string.Empty,
            TargetPath = targetDir,
        });
        SavePendingOps(ops);
        return true;
    }

    public static void CancelPendingOperation(PluginCatalogItem item)
    {
        if (item == null)
            return;

        var ns = !string.IsNullOrWhiteSpace(item.InstalledNamespace) ? item.InstalledNamespace : item.ExpectedNamespace;
        if (string.IsNullOrWhiteSpace(ns))
            return;

        var ops = LoadPendingOps();
        var existing = ops.FirstOrDefault(o => string.Equals(o.Namespace, ns, StringComparison.OrdinalIgnoreCase));
        if (existing == null)
            return;

        ops.Remove(existing);
        SavePendingOps(ops);

        if (existing.OpType == PendingPluginOpType.Install && !string.IsNullOrWhiteSpace(existing.TargetPath))
            TryDeleteDirectory(existing.TargetPath);

        if (!string.IsNullOrWhiteSpace(existing.StagingPath))
            TryDeleteDirectory(existing.StagingPath);

        CleanupEmptyStaging();
    }

    private async Task<string> ResolveDownloadAssetUrlAsync(PluginCatalogItem item, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(item.DirectAssetUrl))
            return item.DirectAssetUrl;

        // Try HTML-based release asset resolution first to avoid GitHub's 60 req/hr unauthenticated API limit
        if (!string.IsNullOrWhiteSpace(item.RepoSlug))
        {
            var htmlAsset = await ResolveAssetFromGitHubWebAsync(item.RepoSlug, item.ReleasesUrl, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(htmlAsset))
                return htmlAsset;

            // Fallback to GitHub REST API (returns both latest and prereleases if needed)
            var apiAsset = await ResolveAssetFromGitHubApiAsync(item.RepoSlug, ct).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(apiAsset))
                return apiAsset;
        }

        return null;
    }

    private static async Task<string> ResolveAssetFromGitHubWebAsync(string repoSlug, string releasesUrl, CancellationToken ct)
    {
        try
        {
            string tag = null;
            if (!string.IsNullOrWhiteSpace(releasesUrl))
            {
                var tagMatch = Regex.Match(releasesUrl, @"/releases/tag/([^/?#]+)", RegexOptions.IgnoreCase);
                if (tagMatch.Success)
                    tag = Uri.UnescapeDataString(tagMatch.Groups[1].Value);
            }

            if (string.IsNullOrWhiteSpace(tag))
            {
                var latestUrl = $"https://github.com/{repoSlug}/releases/latest";
                using var req = new HttpRequestMessage(HttpMethod.Get, latestUrl);
                using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                var finalUri = resp.RequestMessage?.RequestUri?.ToString() ?? string.Empty;
                var finalTagMatch = Regex.Match(finalUri, @"/releases/tag/([^/?#]+)", RegexOptions.IgnoreCase);
                if (finalTagMatch.Success)
                    tag = Uri.UnescapeDataString(finalTagMatch.Groups[1].Value);
            }

            if (string.IsNullOrWhiteSpace(tag))
                return null;

            var expandedUrl = $"https://github.com/{repoSlug}/releases/expanded_assets/{Uri.EscapeDataString(tag)}";
            using var assetsResp = await Http.GetAsync(expandedUrl, ct).ConfigureAwait(false);
            if (!assetsResp.IsSuccessStatusCode)
                return null;

            var html = await assetsResp.Content.ReadAsStringAsync().ConfigureAwait(false);
            var candidates = ExpandedAssetHrefRegex.Matches(html)
                .Cast<Match>()
                .Select(m => NormalizeGitHubHref(m.Groups[1].Value))
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .ToList();

            return SelectBestPluginAssetUrl(candidates);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<string> ResolveAssetFromGitHubApiAsync(string repoSlug, CancellationToken ct)
    {
        string[] endpoints =
        [
            $"https://api.github.com/repos/{repoSlug}/releases/latest",
            $"https://api.github.com/repos/{repoSlug}/releases?per_page=5",
        ];

        foreach (var endpoint in endpoints)
        {
            try
            {
                using var resp = await Http.GetAsync(endpoint, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                    continue;

                var json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var token = JToken.Parse(json);
                var assetsTokens = token is JArray arr
                    ? arr.SelectMany(r => r["assets"]?.Children() ?? Enumerable.Empty<JToken>())
                    : token["assets"]?.Children() ?? Enumerable.Empty<JToken>();

                var urls = assetsTokens
                    .Select(a => a["browser_download_url"]?.Value<string>())
                    .Where(u => !string.IsNullOrWhiteSpace(u))
                    .ToList();

                var best = SelectBestPluginAssetUrl(urls);
                if (!string.IsNullOrWhiteSpace(best))
                    return best;
            }
            catch
            {
                // Try next endpoint.
            }
        }

        return null;
    }

    private static string SelectBestPluginAssetUrl(IList<string> urls)
    {
        if (urls == null || urls.Count == 0)
            return null;

        // 1st priority: .qlplugin (prefer x64 if multiple architectures exist)
        var qlPlugins = urls.Where(u => u.EndsWith(".qlplugin", StringComparison.OrdinalIgnoreCase)).ToList();
        if (qlPlugins.Count > 0)
        {
            var x64Match = qlPlugins.FirstOrDefault(u =>
                u.IndexOf("x64", StringComparison.OrdinalIgnoreCase) >= 0
                || u.IndexOf("win64", StringComparison.OrdinalIgnoreCase) >= 0);
            return x64Match ?? qlPlugins[0];
        }

        // 2nd priority: .zip (exclude source code archives if named clearly)
        var zips = urls.Where(u => u.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
            && u.IndexOf("/archive/refs/", StringComparison.OrdinalIgnoreCase) < 0).ToList();
        if (zips.Count > 0)
        {
            var x64Zip = zips.FirstOrDefault(u => u.IndexOf("x64", StringComparison.OrdinalIgnoreCase) >= 0);
            return x64Zip ?? zips[0];
        }

        return null;
    }

    private static string NormalizeGitHubHref(string href)
    {
        if (string.IsNullOrWhiteSpace(href))
            return string.Empty;

        var decoded = WebUtility.HtmlDecode(href.Trim());
        if (decoded.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || decoded.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return decoded;

        return decoded.StartsWith("/", StringComparison.Ordinal)
            ? $"https://github.com{decoded}"
            : $"https://github.com/{decoded}";
    }

    private static async Task<(string Content, string UsedUrl)> DownloadTextWithMirrorsAsync(string rawUrl, CancellationToken ct)
    {
        Exception lastError = null;
        foreach (var prefix in DownloadMirrors)
        {
            var candidate = string.IsNullOrEmpty(prefix) ? rawUrl : $"{prefix}{rawUrl}";
            try
            {
                using var resp = await Http.GetAsync(candidate, ct).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                var text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(text))
                    return (text, candidate);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
        }

        throw lastError ?? new HttpRequestException($"Failed to download {rawUrl}");
    }

    private static async Task DownloadFileWithMirrorsAsync(
        string assetUrl,
        string destinationFile,
        IProgress<PluginDownloadProgress> progress,
        CancellationToken ct)
    {
        Exception lastError = null;
        foreach (var prefix in DownloadMirrors)
        {
            var candidate = string.IsNullOrEmpty(prefix) ? assetUrl : $"{prefix}{assetUrl}";
            try
            {
                using var resp = await Http.GetAsync(candidate, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();

                var totalBytes = resp.Content.Headers.ContentLength ?? -1L;
                using var stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var fs = new FileStream(destinationFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

                var buffer = new byte[81920];
                long downloaded = 0;
                int read;

                while ((read = await stream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false)) > 0)
                {
                    await fs.WriteAsync(buffer, 0, read, ct).ConfigureAwait(false);
                    downloaded += read;

                    if (totalBytes > 0)
                    {
                        var pct = 10 + (downloaded * 70.0 / totalBytes);
                        progress?.Report(new PluginDownloadProgress
                        {
                            Percent = pct,
                            StatusText = $"{FormatBytes(downloaded)} / {FormatBytes(totalBytes)}",
                        });
                    }
                    else
                    {
                        progress?.Report(new PluginDownloadProgress
                        {
                            Percent = 40,
                            StatusText = $"{FormatBytes(downloaded)}",
                        });
                    }
                }

                return;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                TryDeleteFile(destinationFile);
            }
        }

        throw lastError ?? new HttpRequestException($"Failed to download {assetUrl}");
    }

    private static string ResolvePluginPayloadRoot(string extractRoot)
    {
        if (File.Exists(Path.Combine(extractRoot, "QuickLook.Plugin.Metadata.config"))
            || Directory.GetFiles(extractRoot, "QuickLook.Plugin.*.dll", SearchOption.TopDirectoryOnly).Length > 0)
        {
            return extractRoot;
        }

        var subDirs = Directory.GetDirectories(extractRoot);
        var topFiles = Directory.GetFiles(extractRoot);
        if (subDirs.Length == 1 && topFiles.Length == 0)
        {
            var nested = subDirs[0];
            if (File.Exists(Path.Combine(nested, "QuickLook.Plugin.Metadata.config"))
                || Directory.GetFiles(nested, "QuickLook.Plugin.*.dll", SearchOption.TopDirectoryOnly).Length > 0)
            {
                return nested;
            }
        }

        return extractRoot;
    }

    private static void UnblockDirectoryFiles(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        foreach (var file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
        {
            try
            {
                if (ZoneIdentifierManager.IsZoneBlocked(file))
                    _ = ZoneIdentifierManager.UnblockZone(file);
            }
            catch
            {
                // Non-NTFS volumes or missing zone stream are safe to ignore.
            }
        }
    }

    private static string ValidateUserPluginTarget(string ns)
    {
        if (string.IsNullOrWhiteSpace(ns) || ns.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || ns.Contains(".."))
            return null;

        var fullRoot = Path.GetFullPath(App.UserPluginPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullTarget = Path.GetFullPath(Path.Combine(App.UserPluginPath, ns));

        return fullTarget.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase) ? fullTarget : null;
    }

    private static void MoveOrCopyDirectory(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);

        foreach (var file in Directory.GetFiles(sourceDir))
        {
            var destFile = Path.Combine(targetDir, Path.GetFileName(file));
            if (File.Exists(destFile))
                File.Delete(destFile);
            File.Move(file, destFile);
        }

        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            MoveOrCopyDirectory(subDir, Path.Combine(targetDir, Path.GetFileName(subDir)));
        }

        TryDeleteDirectory(sourceDir);
    }

    private static void CleanupResidualDeletedFiles(string rootDir)
    {
        try
        {
            foreach (var file in Directory.GetFiles(rootDir, "*.to_be_deleted", SearchOption.AllDirectories))
            {
                TryDeleteFile(file);
            }
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }

    private static void CleanupEmptyStaging()
    {
        try
        {
            if (Directory.Exists(StagingRoot) && !Directory.EnumerateFileSystemEntries(StagingRoot).Any())
                Directory.Delete(StagingRoot, false);
        }
        catch
        {
            // Ignore cleanup failure.
        }
    }

    private static CatalogCacheData TryLoadCache()
    {
        try
        {
            if (!File.Exists(CacheFilePath))
                return null;

            return JsonConvert.DeserializeObject<CatalogCacheData>(File.ReadAllText(CacheFilePath));
        }
        catch
        {
            return null;
        }
    }

    private static void SaveCache(CatalogCacheData data)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CacheFilePath)!);
            File.WriteAllText(CacheFilePath, JsonConvert.SerializeObject(data));
        }
        catch
        {
            // Ignore cache persistence errors.
        }
    }

    private static bool IsDirectArchiveUrl(string url)
        => !string.IsNullOrWhiteSpace(url)
           && (url.EndsWith(".qlplugin", StringComparison.OrdinalIgnoreCase)
               || url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));

    private static bool IsNewerVersion(string latestRaw, string installedRaw)
    {
        var latest = TryParseComparableVersion(latestRaw);
        var installed = TryParseComparableVersion(installedRaw);
        if (latest == null || installed == null)
            return false;

        return CompareVersions(latest, installed) > 0;
    }

    private static int[] TryParseComparableVersion(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var m = Regex.Match(raw.Trim(), @"\d+(?:\.\d+)*");
        if (!m.Success)
            return null;

        var parts = m.Value.Split('.').Select(s => int.TryParse(s, out var n) ? n : 0).ToArray();
        return parts.Length > 0 ? parts : null;
    }

    private static int CompareVersions(int[] a, int[] b)
    {
        var len = Math.Max(a.Length, b.Length);
        for (var i = 0; i < len; i++)
        {
            var va = i < a.Length ? a[i] : 0;
            var vb = i < b.Length ? b[i] : 0;
            if (va != vb)
                return va.CompareTo(vb);
        }

        return 0;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F2} MB";
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Ignore.
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // Ignore.
        }
    }
}
