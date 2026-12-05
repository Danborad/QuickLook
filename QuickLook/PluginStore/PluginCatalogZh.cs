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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace QuickLook.PluginStore;

internal static class PluginCatalogZh
{
    public sealed class ZhMeta
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Formats { get; set; } = string.Empty;
        public PluginCategory Category { get; set; } = PluginCategory.Other;
        public string ExpectedNamespace { get; set; } = string.Empty;
    }

    private static readonly Regex ExtRegex = new(@"(?<![A-Za-z0-9])\.(?:[a-zA-Z0-9]{1,10}(?:\.[a-zA-Z0-9]{1,10})?)\b", RegexOptions.Compiled);

    private static readonly Dictionary<string, ZhMeta> ByRepoSlug = new(StringComparer.OrdinalIgnoreCase)
    {
        // ==================== 活跃第三方 / 官方扩展插件 (Wiki: List of plugins) ====================
        ["QL-Win/QuickLook.Plugin.OfficeViewer"] = new()
        {
            Title = "Office 文档免装预览",
            Summary = "无需安装 Microsoft Office 或 WPS，直接快速预览 Word、Excel、PowerPoint 等办公文档。",
            Formats = ".docx .doc .xlsx .xls .pptx .ppt .odt .ods .odp .rtf",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.OfficeViewer",
        },
        ["QL-Win/QuickLook.Plugin.PdfViewer-Native"] = new()
        {
            Title = "PDF 原生预览 (WebView2)",
            Summary = "基于 Edge WebView2 内核的 PDF 文档预览插件，渲染清晰、缩放流畅、支持目录和文本复制。",
            Formats = ".pdf",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.PdfViewer",
        },
        ["emako/QuickLook.Plugin.ShapefileViewer"] = new()
        {
            Title = "GIS 矢量地图 Shapefile 预览",
            Summary = "预览 ESRI Shapefile 地理信息矢量数据文件（v2 新版）。",
            Formats = ".shp",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.ShapefileViewer",
        },
        ["QL-Win/QuickLook.Plugin.PostScriptViewer"] = new()
        {
            Title = "PostScript 矢量排版预览",
            Summary = "预览 PostScript (.ps) 与 EPS 矢量图形排版文件。",
            Formats = ".ps .eps",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.PostScriptViewer",
        },
        ["canheo136/QuickLook.Plugin.ApkViewer"] = new()
        {
            Title = "Android APK 安装包解析预览",
            Summary = "查看安卓 APK 安装包的应用图标、包名、版本号、权限清单与签名等信息。",
            Formats = ".apk",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.ApkViewer",
        },
        ["siyu6974/QuickLook.Plugin.FitsViewer"] = new()
        {
            Title = "天文摄影 FITS 图像预览",
            Summary = "预览天文观测与深空摄影常用的 FITS 科学图像格式。",
            Formats = ".fits .fit",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.FitsViewer",
        },
        ["adyanth/QuickLook.Plugin.FolderViewer"] = new()
        {
            Title = "文件夹内容列表预览",
            Summary = "按空格预览文件夹内部的子文件与子目录树形/列表内容（原版）。",
            Formats = "文件夹",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.FolderViewer",
        },
        ["xingxuan-cat/QuickLook.Plugin.FolderViewer.For.Everything"] = new()
        {
            Title = "文件夹内容预览 (Everything 加速版)",
            Summary = "集成 Everything 索引优化的增强版文件夹内容预览插件，大目录统计与浏览更快速。",
            Formats = "文件夹",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.FolderViewer",
        },
        ["Cologler/QuickLook.Plugin.TorrentViewer"] = new()
        {
            Title = "BT 种子信息预览 (Cologler 版)",
            Summary = "预览 .torrent 种子文件内部包含的文件列表、大小与 Tracker 信息。",
            Formats = ".torrent",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.TorrentViewer",
        },
        ["zhangkaihua88/QuickLook.Plugin.JupyterNotebookViewer"] = new()
        {
            Title = "Jupyter Notebook 笔记本预览",
            Summary = "渲染预览 Python/数据科学常用的 .ipynb 交互式笔记本（含代码、Markdown 与图表输出）。",
            Formats = ".ipynb",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.JupyterNotebookViewer",
        },
        ["springmaple/QuickLook.Plugin.GraphvizDotViewer"] = new()
        {
            Title = "Graphviz DOT 流程图预览",
            Summary = "实时渲染并预览 Graphviz .dot 有向图/架构关系图脚本。",
            Formats = ".dot",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.GraphvizDotViewer",
        },
        ["zhangkaihua88/QuickLook.Plugin.DDSViewer"] = new()
        {
            Title = "DDS 游戏贴图纹理预览",
            Summary = "预览 DirectDraw Surface (.dds) 游戏材质与贴图纹理图像。",
            Formats = ".dds",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.DDSViewer",
        },
        ["NotFaceGUI/QuickLook.Plugin.AsepriteViewer"] = new()
        {
            Title = "Aseprite 像素画工程预览",
            Summary = "预览像素美术软件 Aseprite 导出的 .ase 与 .aseprite 工程及动画帧。",
            Formats = ".ase .aseprite",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.AsepriteViewer",
        },
        ["mooflu/QuickLook.Plugin.WebViewPlus"] = new()
        {
            Title = "WebView2 多格式全能预览增强",
            Summary = "基于 WebView2 浏览器引擎扩展预览网页、SVG、代码等更多文件类型（注意：内存占用略高）。",
            Formats = ".html .svg .md .pdf .xml",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.WebViewPlus",
        },
        ["emako/QuickLook.Plugin.PlantUMLViewer"] = new()
        {
            Title = "PlantUML 架构与时序图预览",
            Summary = "预览 PlantUML 图表脚本文件，并原生支持暗黑深色模式。",
            Formats = ".pu .puml .plantuml .wsd .iuml",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.PlantUMLViewer",
        },
        ["emako/QuickLook.Plugin.TorrentViewer"] = new()
        {
            Title = "BT 种子信息预览 (emako 维护版)",
            Summary = "预览 .torrent 种子文件内部结构、文件清单与发布信息（持续维护更新）。",
            Formats = ".torrent",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.TorrentViewer",
        },
        ["emako/QuickLook.Plugin.DrawIOViewer"] = new()
        {
            Title = "Draw.io 流程图与架构图预览",
            Summary = "直接预览 .drawio 绘图文件，无需打开浏览器或客户端，支持深色主题。",
            Formats = ".drawio",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.DrawIOViewer",
        },
        ["emako/QuickLook.Plugin.MarkmapViewer"] = new()
        {
            Title = "Markmap Markdown 思维导图预览",
            Summary = "将 Markmap 格式文件渲染为可交互的思维导图，并支持深色主题。",
            Formats = ".markmap .mm .mm.md .mm.rmd .mm.markdown",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.MarkmapViewer",
        },
        ["emako/QuickLook.Plugin.SumatraPDFReader"] = new()
        {
            Title = "电子书多格式全能阅读器 (SumatraPDF)",
            Summary = "基于 SumatraPDF 引擎预览 EPUB、MOBI、CBZ/CBR 漫画、FB2、CHM、XPS、DjVu 等电子书（注：不替代原生 PDF 插件）。",
            Formats = ".epub .mobi .cbz .cbr .fb2 .chm .xps .djvu",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.SumatraPDFReader",
        },
        ["emako/QuickLook.Plugin.ExifTool"] = new()
        {
            Title = "ExifTool 元数据与排版预览",
            Summary = "借助 ExifTool 解析并预览其支持的专业媒体与 Adobe InDesign 文档等元数据及缩略图。",
            Formats = ".indd .indt EXIF媒体",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.ExifTool",
        },
        ["emako/QuickLook.Plugin.CADImport"] = new()
        {
            Title = "AutoCAD 工程图纸预览",
            Summary = "无需安装 AutoCAD，直接快速预览 DWG、DXF 等常见二维/三维 CAD 工程图纸。",
            Formats = ".dwg .dxf .plt .cgm",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.CADImport",
        },
        ["xunmengshe/QuickLook.Plugin.PianoRollViewer"] = new()
        {
            Title = "MIDI 与虚拟歌姬工程钢琴卷帘窗预览",
            Summary = "以钢琴卷帘窗视图预览 MIDI 音频以及 Synthesizer V、UTAU、OpenUtau 等歌声合成工程音轨。",
            Formats = ".mid .midi .svp .ust .ustx",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.PianoRollViewer",
        },
        ["Cardroid/QuickLook.Plugin.WavLabelViewer"] = new()
        {
            Title = "音频标注文件 (.lab) 预览",
            Summary = "预览语音标注 .lab 文件，同目录下存在同名 .wav 音频时可提供更完整的波形对照预览。",
            Formats = ".lab .wav",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.WavLabelViewer",
        },
        ["luzi1024/QuickLook.Plugin.DumpBin"] = new()
        {
            Title = "Windows DLL/LIB 导出符号预览 (DumpBin)",
            Summary = "调用 Visual Studio dumpbin 工具检查并预览 .dll 动态库与 .lib 静态库的导出表、依赖与结构信息。",
            Formats = ".dll .lib",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.DumpBin",
        },
        ["syehoonkim/QuickLook.Plugin.HwpViewer"] = new()
        {
            Title = "韩文 Hancom Hangul (.hwp) 文档预览",
            Summary = "直接预览韩国办公软件 Hancom Hangul 生成的 .hwp 文档内容。",
            Formats = ".hwp",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.HwpViewer",
        },
        ["aiwaonly/QuickLook.Plugin.AFH5"] = new()
        {
            Title = "Ansys Fluent 仿真数据 (.cas.h5/.msh.h5) 预览",
            Summary = "预览流体力学仿真软件 Ansys Fluent 生成的 HDF5 算例与网格文件。",
            Formats = ".cas.h5 .msh.h5",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.AFH5",
        },
        ["f1ynng8/QuickLook.Plugin.Hdf5Viewer"] = new()
        {
            Title = "HDF5 科学数据集文件预览",
            Summary = "浏览与预览科研及 AI 训练常用的 HDF5 分层数据文件内部组、数据集与属性结构。",
            Formats = ".h5 .hdf5 .hdf .he5",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.Hdf5Viewer",
        },
        ["emako/QuickLook.Plugin.DuilibPreview"] = new()
        {
            Title = "Duilib 界面布局 XML 预览",
            Summary = "直接渲染并预览 Windows 桌面客户端框架 Duilib 的界面布局 .xml 文件效果。",
            Formats = ".xml",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.DuilibPreview",
        },
        ["ChouDan6/QuickLook.Plugin.EnhancedPreview"] = new()
        {
            Title = "预览增强配置 (自动重载/记忆位置)",
            Summary = "扩展插件：为指定类型文件提供文件变更自动重载与自定义预览窗口位置配置。",
            Formats = "通用增强",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.EnhancedPreview",
        },
        ["Chendaqian/QuickLook.Plugin.GitFolderViewer"] = new()
        {
            Title = ".git 隐藏文件夹仓库信息预览",
            Summary = "在资源管理器中选中 .git 目录按空格即可快速查看分支、提交记录等仓库状态。",
            Formats = ".git目录",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.GitFolderViewer",
        },
        ["marcoduering/MIQ-Win"] = new()
        {
            Title = "医学体数据影像交互预览 (MIQ)",
            Summary = "交互式切片浏览科研级医学影像格式（NIfTI、FreeSurfer、MRtrix、NRRD 等）。",
            Formats = ".nii .nii.gz .mgh .mgz .mif .mif.gz .nrrd",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.MIQ",
        },
        ["nielsr2/QuickLook.Plugin.XdfViewer"] = new()
        {
            Title = "脑电/多模态记录文件 (.xdf) 预览",
            Summary = "预览 LabRecorder / LSL 录制的 .xdf 数据流，支持流概览、事件标记与多通道可缩放波形图。",
            Formats = ".xdf",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.XdfViewer",
        },
        ["kanami09/QL-GitViewer"] = new()
        {
            Title = "Git 仓库全貌预览 (调用本地 git.exe)",
            Summary = "调用本地 git.exe 预览 Git 仓库概览、提交历史、分支、标签、远程仓库与工作区子模块信息。",
            Formats = "Git仓库",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.GitViewer",
        },
        ["yancongya/QuickLook.Plugin.PagViewer"] = new()
        {
            Title = "腾讯 PAG 动效动画预览",
            Summary = "采用 libpag WebAssembly 引擎流畅预览腾讯 .pag 便携动画文件。",
            Formats = ".pag",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.PagViewer",
        },
        ["yancongya/QuickLook.Plugin.SvgaViewer"] = new()
        {
            Title = "SVGA 动效动画预览",
            Summary = "预览直播与移动端常用的 .svga 动画文件，完整兼容 1.x 与 2.x 版本格式。",
            Formats = ".svga",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.SvgaViewer",
        },
        ["swankywu/QuickLook.Plugin.ComfyWebpViewer"] = new()
        {
            Title = "ComfyUI 生成 WebP 与工作流元数据预览",
            Summary = "预览 ComfyUI 导出的静态/无损/动态 WebP 图像并解析内嵌提示词与工作流节点，避免自带引擎崩溃。",
            Formats = ".webp",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.ComfyWebpViewer",
        },
        ["riverstill/quicklook-plugin-snpviewer"] = new()
        {
            Title = "射频 Touchstone S 参数曲线预览",
            Summary = "解析 .s1p–.s8p、.snp 等射频微波 Touchstone 网络参数文件并绘制频率响应曲线图。",
            Formats = ".s1p .s2p .s4p .s8p .snp .ts",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.SnpViewer",
        },
        ["Xalk07/QuickLook.Plugin.PbpViewer"] = new()
        {
            Title = "PSP / PS3 游戏镜像包 (.pbp) 预览",
            Summary = "预览索尼 PSP/PS3 掌机与主机的 EBOOT.PBP 打包文件图标、标题和参数信息。",
            Formats = ".pbp",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.PbpViewer",
        },
        ["bencsmartucph/QuickLook.Plugin.StickyPosition"] = new()
        {
            Title = "预览窗口位置与尺寸按类型记忆",
            Summary = "增强插件：按文件扩展名自动记忆预览窗口位置与大小，支持菜单一键锁定或清除记忆。",
            Formats = "通用增强",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.StickyPosition",
        },
        ["Xalk07/QuickLook.Plugin.IsoViewer"] = new()
        {
            Title = "ISO 光盘镜像与 PSP UMD 结构预览",
            Summary = "无需挂载或解压即可预览 .iso 光盘镜像文件目录树（支持读取 PSP UMD 游戏/影音元数据）。",
            Formats = ".iso",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.IsoViewer",
        },
        ["miguelo96/QuickLook.Plugin.Blender"] = new()
        {
            Title = "Blender 工程 (.blend) 高清渲染预览",
            Summary = "自动调用本地环境高清渲染并缓存 Blender 工程与备份文件，支持平滑缩放与拖拽浏览。",
            Formats = ".blend .blend1",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.Blender",
        },
        ["HexTTX/QuickLook.Plugin.SlbViewer"] = new()
        {
            Title = "AutoCAD 幻灯片与幻灯片库 (.sld/.slb) 预览",
            Summary = "空格快速查看 AutoCAD 幻灯片 (.sld) 及幻灯片合集库 (.slb) 图像。",
            Formats = ".sld .slb",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.SlbViewer",
        },
        ["Mostafa214/QuickLook.Plugin.StepViewer"] = new()
        {
            Title = "工业 3D CAD 与 SolidWorks 模型高性能预览",
            Summary = "免装 SolidWorks 预览 STEP/IGES/BREP/SLDPRT/STL/GLTF 等工业模型，支持智能测量、装配树与二维工程图导出。",
            Formats = ".step .stp .p21 .iges .igs .brep .sldprt .sldasm .stl .3mf .obj .ply .glb .gltf",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.StepViewer",
        },
        ["AhmedAredah/QuickLook.Plugin.DuckDbViewer"] = new()
        {
            Title = "大数据与列式文件预览 (Parquet / DuckDB / SQLite)",
            Summary = "内置 DuckDB 引擎预览 Parquet、DuckDB、SQLite、GeoPackage、Avro、Arrow/Feather 表格，支持排序筛选与导出 CSV/JSON。",
            Formats = ".parquet .parq .duckdb .ddb .db .sqlite .gpkg .mbtiles .avro .arrow .feather .ipc",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.DuckDbViewer",
        },
        ["Fuziongg/QuickLook.Plugin.PlaylistNav"] = new()
        {
            Title = "音视频播放器同目录上/下一曲切换",
            Summary = "为内置音视频预览窗口添加「上一首 / 下一首」切换按钮，方便顺序浏览同文件夹多媒体文件。",
            Formats = "音视频增强",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.PlaylistNav",
        },
        ["Fuziongg/QuickLook.Plugin.SrtViewer"] = new()
        {
            Title = "SRT 字幕时间轴友好预览",
            Summary = "将 .srt 字幕文件格式化为带有起止时间轴的清晰可读字幕列表。",
            Formats = ".srt",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.SrtViewer",
        },
        ["Fuziongg/QuickLook.Plugin.VrmViewer"] = new()
        {
            Title = "VRM 虚拟形象 3D 模型预览",
            Summary = "带贴图与自动旋转展示 .vrm 虚拟主播/二次元三维人物模型，并显示作者与授权信息。",
            Formats = ".vrm",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.VrmViewer",
        },
        ["bencsmartucph/QuickLook.Plugin.QuickEdit"] = new()
        {
            Title = "Markdown 预览窗口原地双击编辑",
            Summary = "增强插件：在 Markdown 预览界面双击文本即可原地编辑内容，Ctrl+S 快速保存并保留原有格式与换行符。",
            Formats = ".md .markdown",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.QuickEdit",
        },
        ["nielsr2/QuickLook.Plugin.AudioViewer"] = new()
        {
            Title = "专业音频波形与频谱图播放器",
            Summary = "支持波形、声谱图、频率/音符悬停读数、多声道、专辑封面与标签展示的增强音频预览器。",
            Formats = ".wav .mp3 .flac .ogg .oga .m4a .aac .wma .aif .aiff",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.AudioViewer",
        },
        ["McBenac/QuickLook.Plugin.SphereViewer"] = new()
        {
            Title = "360° 全景照片与全景视频球形交互预览",
            Summary = "以交互式全景球体视角浏览等距柱状全景 JPG 及 Insta360 (.insp/.insv/.lrv) 实景素材。",
            Formats = ".jpg .insp .insv .lrv",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.SphereViewer",
        },
        ["Natlab3d/QuickLook.Plugin.ThreeMFViewer"] = new()
        {
            Title = "3MF 与拓竹 BambuStudio 多色 3D 打印模型预览",
            Summary = "预览本地 3D 打印切片/模型文件，完整还原保存的耗材分色渲染效果。",
            Formats = ".3mf .bambu .bambustudio",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.ThreeMFViewer",
        },
        ["McBenac/QuickLook.Plugin.GpxViewer"] = new()
        {
            Title = "GPX 运动轨迹地图预览",
            Summary = "在在线/离线地图上展示 .gpx 骑行徒步轨迹与航点，并显示日期、里程、耗时和海拔剖面图。",
            Formats = ".gpx",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.GpxViewer",
        },
        ["luluuuse/QuickLook.Plugin.TrailViewer"] = new()
        {
            Title = "户外轨迹全能预览 (GPX/KML/FIT + 心率天气)",
            Summary = "在交互地图中预览户外轨迹、路标与附件照片，支持海拔剖面、多段测距、心率叠加与沿途天气。",
            Formats = ".gpx .kml .kmz .fit",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.TrailViewer",
        },
        ["Lech-S/QuickLook.Plugin.Rhino3dmViewer"] = new()
        {
            Title = "Rhino 犀牛 .3dm 模型预览 (预览版)",
            Summary = "离线预览 Rhino 3D (.3dm) 模型，支持图层控制、对象显隐、自动着色及剖切平面。",
            Formats = ".3dm",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.Rhino3dmViewer",
        },
        ["yancongya/QuickLook.Plugin.AlphaVideoViewer"] = new()
        {
            Title = "Alpha 透明通道礼物特效视频预览 (VAP)",
            Summary = "真透明背景播放直播礼物/动效双通道视频，支持腾讯 VAP vapc 元数据直读与像素自适应分离。",
            Formats = ".mp4 .mov .m4v",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.AlphaVideoViewer",
        },
        ["yancongya/QuickLook.Plugin.PluginManager"] = new()
        {
            Title = "第三方独立插件管理器",
            Summary = "外置插件形式的管理器（本版 QuickLook 已直接内置插件商店，通常无需重复安装此插件）。",
            Formats = "插件管理",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.PluginManager",
        },
        ["Sisyphe42/QuickLook.Plugin.ThreeDViewer"] = new()
        {
            Title = "现代 3D 模型与骨骼动画预览 (glTF/FBX/OBJ)",
            Summary = "支持鼠标旋转平移缩放、glTF PBR 物理材质、节点骨骼动画播放与明暗主题切换的 3D 模型预览器。",
            Formats = ".glb .gltf .fbx .obj .stl .ply .3ds .dae .off .x3d .3mf",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.ThreeDViewer",
        },
        ["gurenn/QuickLook.Plugin.CraftViewer"] = new()
        {
            Title = "ArtCraft 设计工程 (.vectorcraft/.pcraft) 预览",
            Summary = "快速预览 VectorCraft 与 PhotoCraft 设计项目包的内嵌合成图，支持 CLI 高保真渲染。",
            Formats = ".vectorcraft .pcraft",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.CraftViewer",
        },
        ["sandwich/QuickLook.Plugin.TrackerPlayer"] = new()
        {
            Title = "经典模块音乐 Tracker 播放器",
            Summary = "内置播放引擎直接播放 .mod/.s3m/.xm/.it 等芯片/Tracker 音乐，支持进度跳转、循环与实时音轨音序展示。",
            Formats = ".mod .s3m .xm .it .669 .stm .mtm",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.TrackerPlayer",
        },
        ["0H4S/QuickLook.Plugin.TreeExplorer"] = new()
        {
            Title = "文件夹与 ZIP 树形资源管理器 + Monaco 编辑",
            Summary = "支持嵌入式预览、内置离线 Monaco 代码编辑器（支持自动保存）及常用文件操作的文件夹/ZIP 交互浏览器。",
            Formats = "文件夹 .zip",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.TreeExplorer",
        },
        ["7owel/ZX-Codec"] = new()
        {
            Title = "ZX 高压缩图像格式预览",
            Summary = "在 Windows x64 版 QuickLook 中直接预览 .zxi/.zxf/.zx 等 ZX 编码图像文件。",
            Formats = ".zxi .zxil .zxf .zxraw .zxp .zx",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.ZX",
        },

        // ==================== 历史 / 已停止维护或被取代的插件 (Wiki: List of legacy plugins) ====================
        ["QL-Win/QuickLook.Plugin.EpubViewer"] = new()
        {
            Title = "EPUB 电子书预览 (已停止维护)",
            Summary = "早期 EPUB 阅读插件，官方已停更，建议改用活跃维护的 SumatraPDFReader。",
            Formats = ".epub",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.EpubViewer",
        },
        ["QL-Win/QuickLook.Plugin.OfficeViewer-Native"] = new()
        {
            Title = "Office 文档调用本机客户端预览 (历史版)",
            Summary = "需本机已安装 MS Office 或 WPS 才能预览文档（存在稳定性风险，建议优先用新版 OfficeViewer v6）。",
            Formats = ".docx .xlsx .pptx .doc .xls .ppt",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.OfficeViewer",
        },
        ["emako/QuickLook.Plugin.OfficeViewer"] = new()
        {
            Title = "Office 文档免装预览 v5 试用版 (历史版)",
            Summary = "旧版免装 Office 预览试用版本，已被官方 v6 版本取代。",
            Formats = ".docx .xlsx .pptx",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.OfficeViewer",
        },
        ["jeremyhart/QuickLook.Plugin.HelixViewer"] = new()
        {
            Title = "Helix 3D 模型预览 (历史版)",
            Summary = "早期三维模型插件（QuickLook 新版或 StepViewer/ThreeDViewer 已接替）。",
            Formats = ".stl .obj .3ds .lwo .ply",
            Category = PluginCategory.ThreeDAndCad,
            ExpectedNamespace = "QuickLook.Plugin.HelixViewer",
        },
        ["jeremyhart/QuickLook.Plugin.FontViewer"] = new()
        {
            Title = "字体文件预览 (历史不兼容版)",
            Summary = "早期第三方字体预览插件，与 QuickLook 3.7+ 存在兼容问题（新版 QuickLook 已内置字体预览）。",
            Formats = ".otf .ttf",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.FontViewer",
        },
        ["zhangkaihua88/QuickLook.Plugin.XMindViewer-Thumbnail"] = new()
        {
            Title = "XMind 思维导图缩略图预览 (历史版)",
            Summary = "提取并预览 .xmind 思维导图内部自带缩略图。",
            Formats = ".xmind",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.XMindViewer",
        },
        ["zhangkaihua88/QuickLook.Plugin.KritaVirwer-MergedImage"] = new()
        {
            Title = "Krita 绘画工程 (.kra) 合成图预览 (历史版)",
            Summary = "提取并预览开源绘画软件 Krita .kra 工程文件内的合并图层图像。",
            Formats = ".kra",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.KritaVirwer",
        },
        ["zhangkaihua88/QuickLook.Plugin.CorelDrawViewer-Thumbnail"] = new()
        {
            Title = "CorelDRAW (.cdr) 缩略图预览 (历史版)",
            Summary = "提取并预览 CorelDRAW 矢量设计文件 .cdr 内的缩略图。",
            Formats = ".cdr",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.CorelDrawViewer",
        },
        ["emako/QuickLook.Plugin.AdobeXDThumbnailViewer"] = new()
        {
            Title = "Adobe XD (.xd) 原型缩略图预览 (历史版)",
            Summary = "预览 Adobe XD 界面原型设计文件内的嵌入式缩略图。",
            Formats = ".xd",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.AdobeXDThumbnailViewer",
        },
        ["emako/QuickLook.Plugin.LottieFilesViewer"] = new()
        {
            Title = "Lottie 矢量动画预览 (历史版)",
            Summary = "预览 LottieFiles 动画文件 (.lottie / .lottie.json / .json)。",
            Formats = ".lottie .lottie.json .json",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.LottieFilesViewer",
        },
        ["emako/QuickLook.Plugin.FigmaThumbnailViewer"] = new()
        {
            Title = "Figma (.fig) 设计文件缩略图预览 (历史版)",
            Summary = "提取预览本地 Figma .fig 源文件缩略图，支持深色模式。",
            Formats = ".fig",
            Category = PluginCategory.Media,
            ExpectedNamespace = "QuickLook.Plugin.FigmaThumbnailViewer",
        },
        ["emako/QuickLook.Plugin.XMindThumbnailViewer"] = new()
        {
            Title = "XMind 思维导图缩略图预览 (emako 历史版)",
            Summary = "预览 .xmind 文件内置缩略图并支持深色主题。",
            Formats = ".xmind",
            Category = PluginCategory.Document,
            ExpectedNamespace = "QuickLook.Plugin.XMindThumbnailViewer",
        },
        ["birderyu/QuickLook.Plugin.ShapefileViewer"] = new()
        {
            Title = "GIS Shapefile 预览 v1 (历史版)",
            Summary = "早期 .shp 地理矢量文件预览插件，建议使用列表上方的 v2 版本。",
            Formats = ".shp",
            Category = PluginCategory.Other,
            ExpectedNamespace = "QuickLook.Plugin.ShapefileViewer",
        },
        ["emako/QuickLook.Plugin.IDManViewer"] = new()
        {
            Title = "IDM 下载队列预览 (已内置取代)",
            Summary = "新版 QuickLook 已直接内置 IDMan 下载记录支持，无需再单独安装此插件。",
            Formats = "IDM队列",
            Category = PluginCategory.Utility,
            ExpectedNamespace = "QuickLook.Plugin.IDManViewer",
        },
        ["heicycyu/QuickLook.Plugin.SqliteViewer"] = new()
        {
            Title = "SQLite 数据库预览 (已内置/已有更强替代)",
            Summary = "新版 QuickLook 已内置数据库预览器（也可使用上面的 DuckDbViewer），通常无需安装此历史插件。",
            Formats = ".sqlite .db",
            Category = PluginCategory.CodeAndData,
            ExpectedNamespace = "QuickLook.Plugin.SqliteViewer",
        },
    };

    private static readonly Dictionary<string, ZhMeta> ByNamespace = new(StringComparer.OrdinalIgnoreCase)
    {
        // Built-in QuickLook core plugins
        ["QuickLook.Plugin.ArchiveViewer"] = new()
        {
            Title = "压缩包内文件树预览 (内置)",
            Summary = "内置插件：无需解压即可查看 ZIP、RAR、7z、TAR、ISO 等压缩包目录结构和文件大小。",
            Formats = ".zip .rar .7z .tar .gz .xz .bz2",
            Category = PluginCategory.Utility,
        },
        ["QuickLook.Plugin.AppViewer"] = new()
        {
            Title = "应用安装包与快捷方式预览 (内置)",
            Summary = "内置插件：查看 EXE/MSI/MSIX 安装包及应用包元数据与签名信息。",
            Formats = ".exe .msi .appx .msix",
            Category = PluginCategory.Utility,
        },
        ["QuickLook.Plugin.BinaryViewer"] = new()
        {
            Title = "十六进制二进制查看器 (内置)",
            Summary = "内置兜底插件：以 Hex 十六进制与 ASCII 对照视图查看未知或二进制文件内容。",
            Formats = "通用二进制",
            Category = PluginCategory.CodeAndData,
        },
        ["QuickLook.Plugin.CertificateViewer"] = new()
        {
            Title = "数字证书信息预览 (内置)",
            Summary = "内置插件：查看 .cer、.crt、.pem、.pfx、.der 等数字安全证书详细信息。",
            Formats = ".cer .crt .pem .pfx .der",
            Category = PluginCategory.CodeAndData,
        },
        ["QuickLook.Plugin.CsvViewer"] = new()
        {
            Title = "CSV / TSV 表格数据预览 (内置)",
            Summary = "内置插件：以清晰表格形态预览 CSV、TSV 逗号/制表符分隔数据文件。",
            Formats = ".csv .tsv",
            Category = PluginCategory.CodeAndData,
        },
        ["QuickLook.Plugin.FontViewer"] = new()
        {
            Title = "字体文件预览 (内置)",
            Summary = "内置插件：查看 TTF、OTF、WOFF、WOFF2 字体字形样式与多字号预览示例。",
            Formats = ".ttf .otf .ttc .woff .woff2",
            Category = PluginCategory.Media,
        },
        ["QuickLook.Plugin.HelixViewer"] = new()
        {
            Title = "3D 网格模型预览 (内置)",
            Summary = "内置插件：使用 Helix Toolkit 交互式旋转缩放预览常见 3D 模型。",
            Formats = ".obj .stl .3ds .ply .lwo",
            Category = PluginCategory.ThreeDAndCad,
        },
        ["QuickLook.Plugin.ImageViewer"] = new()
        {
            Title = "图像与动图查看器 (内置)",
            Summary = "内置核心插件：预览 PNG、JPG、GIF、WEBP、BMP、SVG、PSD、RAW 等主流图片及 EXIF 信息。",
            Formats = ".png .jpg .jpeg .gif .webp .bmp .ico .svg .psd .tif",
            Category = PluginCategory.Media,
        },
        ["QuickLook.Plugin.InfoPanel"] = new()
        {
            Title = "文件/文件夹属性面板 (内置)",
            Summary = "内置核心兜底插件：展示文件/文件夹基本信息、磁盘容量统计及自定义图标预览。",
            Formats = "任意文件/文件夹",
            Category = PluginCategory.Utility,
        },
        ["QuickLook.Plugin.MailViewer"] = new()
        {
            Title = "电子邮件文件预览 (内置)",
            Summary = "内置插件：预览 .eml、.msg 等邮件正文、收发件人与附件列表。",
            Formats = ".eml .msg",
            Category = PluginCategory.Document,
        },
        ["QuickLook.Plugin.MarkdownViewer"] = new()
        {
            Title = "Markdown 排版预览 (内置)",
            Summary = "内置插件：渲染预览 .md / .markdown 文档排版，支持代码高亮与图表。",
            Formats = ".md .markdown",
            Category = PluginCategory.Document,
        },
        ["QuickLook.Plugin.MediaInfoViewer"] = new()
        {
            Title = "音视频编码信息 (MediaInfo)",
            Summary = "解析音视频文件详细编码、比特率、分辨率、音轨与字幕流技术参数。",
            Formats = "多媒体参数",
            Category = PluginCategory.Media,
        },
        ["QuickLook.Plugin.PdfViewer"] = new()
        {
            Title = "PDF 文档预览",
            Summary = "快速翻页、缩放与浏览 PDF 文档内容。",
            Formats = ".pdf",
            Category = PluginCategory.Document,
        },
        ["QuickLook.Plugin.PluginInstaller"] = new()
        {
            Title = "插件包 (.qlplugin) 安装器 (内置)",
            Summary = "内置核心插件：按空格预览本地 .qlplugin 插件安装包时直接提供一键安装界面。",
            Formats = ".qlplugin",
            Category = PluginCategory.Utility,
        },
        ["QuickLook.Plugin.TextViewer"] = new()
        {
            Title = "纯文本与代码高亮查看器 (内置)",
            Summary = "内置核心插件：语法高亮预览源代码、配置文件、JSON、XML、日志与纯文本文档。",
            Formats = ".txt .json .xml .yaml .cs .py .js .ts .log .ini",
            Category = PluginCategory.CodeAndData,
        },
        ["QuickLook.Plugin.VideoViewer"] = new()
        {
            Title = "音视频多媒体播放器 (内置)",
            Summary = "内置插件：直接播放 MP4、MKV、AVI、MOV、MP3、FLAC、WAV 等常见音视频文件。",
            Formats = ".mp4 .mkv .avi .mov .wmv .mp3 .flac .wav .m4a",
            Category = PluginCategory.Media,
        },
        ["QuickLook.Plugin.WebViewer"] = new()
        {
            Title = "网页文件预览 (内置)",
            Summary = "内置插件：安全沙箱预览本地 HTML/HTM/MHTML 网页文件。",
            Formats = ".html .htm .mht .mhtml",
            Category = PluginCategory.Document,
        },
        ["QuickLook.Plugin.SqliteViewer"] = new()
        {
            Title = "SQLite 数据库预览",
            Summary = "直接浏览 SQLite 数据库表结构与数据行。",
            Formats = ".sqlite .sqlite3 .db .db3",
            Category = PluginCategory.CodeAndData,
        },
    };

    private static readonly Dictionary<string, ZhMeta> ByName = new(StringComparer.OrdinalIgnoreCase);

    static PluginCatalogZh()
    {
        foreach (var pair in ByRepoSlug)
        {
            var meta = pair.Value;
            if (!string.IsNullOrWhiteSpace(meta.ExpectedNamespace) && !ByNamespace.ContainsKey(meta.ExpectedNamespace))
            {
                ByNamespace[meta.ExpectedNamespace] = meta;
            }

            var repoName = pair.Key.Split('/').LastOrDefault() ?? string.Empty;
            var shortName = StripPluginPrefix(repoName);
            if (!string.IsNullOrWhiteSpace(shortName) && !ByName.ContainsKey(shortName))
            {
                ByName[shortName] = meta;
            }
        }
    }

    public static void Enrich(PluginCatalogItem item)
    {
        if (item == null)
            return;

        ZhMeta meta = null;

        if (!string.IsNullOrWhiteSpace(item.RepoSlug) && ByRepoSlug.TryGetValue(item.RepoSlug, out var bySlug))
        {
            meta = bySlug;
        }
        else if (!string.IsNullOrWhiteSpace(item.InstalledNamespace) && ByNamespace.TryGetValue(item.InstalledNamespace, out var byNs))
        {
            meta = byNs;
        }
        else if (!string.IsNullOrWhiteSpace(item.ExpectedNamespace) && ByNamespace.TryGetValue(item.ExpectedNamespace, out var byExpNs))
        {
            meta = byExpNs;
        }
        else
        {
            var shortName = StripPluginPrefix(item.Name);
            if (!string.IsNullOrWhiteSpace(shortName) && ByName.TryGetValue(shortName, out var byName))
            {
                meta = byName;
            }
        }

        if (meta != null)
        {
            item.ChineseTitle = meta.Title;
            item.ChineseSummary = meta.Summary;
            item.SupportedFormats = meta.Formats;
            item.Category = meta.Category;
            if (string.IsNullOrWhiteSpace(item.ExpectedNamespace) && !string.IsNullOrWhiteSpace(meta.ExpectedNamespace))
                item.ExpectedNamespace = meta.ExpectedNamespace;
            return;
        }

        // 未命中内置词典时（如未来 Wiki 新增插件）：自动提取 "/" 后的中文与常见扩展名并推断分类
        var desc = item.OriginalDescription ?? string.Empty;
        var extractedZh = ExtractChineseSegment(desc);
        if (!string.IsNullOrWhiteSpace(extractedZh))
            item.ChineseSummary = extractedZh;

        var formats = ExtractFormatsFromText(desc);
        if (!string.IsNullOrWhiteSpace(formats))
            item.SupportedFormats = formats;

        item.Category = InferCategory($"{item.Name} {desc} {item.SupportedFormats}");
    }

    public static string StripPluginPrefix(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var s = value.Trim();
        const string prefix1 = "QuickLook.Plugin.";
        const string prefix2 = "quicklook-plugin-";
        const string prefix3 = "QL-";

        if (s.StartsWith(prefix1, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(prefix1.Length);
        else if (s.StartsWith(prefix2, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(prefix2.Length);
        else if (s.StartsWith(prefix3, StringComparison.OrdinalIgnoreCase))
            s = s.Substring(prefix3.Length);

        return s;
    }

    private static string ExtractChineseSegment(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return string.Empty;

        var slashIdx = description.IndexOf(" / ", StringComparison.Ordinal);
        if (slashIdx >= 0 && slashIdx + 3 < description.Length)
        {
            var right = description.Substring(slashIdx + 3).Trim();
            if (ContainsCjk(right))
                return right;
        }

        return ContainsCjk(description) ? description.Trim() : string.Empty;
    }

    private static string ExtractFormatsFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var matches = ExtRegex.Matches(text)
            .Cast<Match>()
            .Select(m => m.Value.ToLowerInvariant())
            .Where(ext => ext != ".exe" && ext != ".git")
            .Distinct()
            .Take(12)
            .ToArray();

        return string.Join(" ", matches);
    }

    private static PluginCategory InferCategory(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return PluginCategory.Other;

        var lower = text.ToLowerInvariant();
        if (ContainsAny(lower, ".dwg", ".dxf", ".step", ".stp", ".stl", ".obj", ".fbx", ".glb", ".gltf", ".3dm", ".3mf", ".blend", "cad", "3d", "solidworks"))
            return PluginCategory.ThreeDAndCad;
        if (ContainsAny(lower, ".pdf", ".doc", ".xls", ".ppt", ".epub", ".mobi", ".md", ".markdown", ".srt", ".drawio", ".xmind", ".hwp", "office", "ebook"))
            return PluginCategory.Document;
        if (ContainsAny(lower, ".png", ".jpg", ".webp", ".dds", ".ase", ".wav", ".mp3", ".flac", ".mp4", ".mov", ".pag", ".svga", ".mid", "audio", "video", "image", "360"))
            return PluginCategory.Media;
        if (ContainsAny(lower, ".git", ".ipynb", ".parquet", ".duckdb", ".sqlite", ".apk", ".dll", ".h5", ".hdf5", ".xml", ".json", "git", "code", "database", "sql"))
            return PluginCategory.CodeAndData;
        if (ContainsAny(lower, "folder", "explorer", "torrent", ".iso", "sticky", "manager", "window", "reload"))
            return PluginCategory.Utility;

        return PluginCategory.Other;
    }

    private static bool ContainsAny(string text, params string[] keywords)
        => keywords.Any(k => text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);

    private static bool ContainsCjk(string text)
        => text.Any(c => c >= 0x4E00 && c <= 0x9FFF);
}
