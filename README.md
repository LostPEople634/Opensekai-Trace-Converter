# OpenSekai Trace 一键转换器 · OpenSekai Trace Converter

**by 豆包工作 · @辣椒油助燃**

![Platform](https://img.shields.io/badge/Windows-x64-0078D4?logo=windows)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![License](https://img.shields.io/github/license/LostPEople634/Opensekai-Trace-Converter)
![Release](https://img.shields.io/github/v/release/LostPEople634/Opensekai-Trace-Converter)
![Downloads](https://img.shields.io/github/downloads/LostPEople634/Opensekai-Trace-Converter/total)

一个**完全离线、免安装运行时**的 Windows 桌面小工具：批量把 OpenSekai 谱面里的点击键 / 上滑键 / 长条头 / 长条尾一键换成对应类型与颜色的 Trace 键，并附带谱面格式互转、音频转码、舞萌 Simai 导出、多语言与经典外观等功能。

A fully **offline, portable** Windows desktop tool that batch-converts Tap / Flick / Hold-start / Hold-end notes in [OpenSekai](https://github.com/) charts into the matching Trace notes (keeping their original color), plus chart-format conversion, audio transcoding, maimai Simai export, four languages and a classic Win32 UI mode.

> 本工具是**外挂式本地文件转换器**，不是游戏内插件：它直接读写 OpenSekai 曲库目录里的 `score.json` / `manifest.json`。
> It is an **external local-file converter**, not an in-game mod: it reads and writes the `score.json` / `manifest.json` files in your OpenSekai song library.

---

## ⬇️ 下载 / Download

前往 **[Releases 页面](https://github.com/LostPEople634/Opensekai-Trace-Converter/releases/latest)** 下载最新的 `OpenSekai.Trace.exe`（约 69 MB，单文件，已内置 .NET 8 桌面运行时）。受 GitHub 资产命名限制，Release 里的实际文件名为英文 `OpenSekai.Trace.exe`（页面上会显示中文标签「OpenSekai Trace一键转换器 v1.9」），下载后可自行重命名为 `OpenSekai Trace一键转换器.exe`，内容完全相同。

- ✅ 64 位 Windows 10 / 11（win-x64），**无需另外安装 .NET**，双击即用。
- 🧩 仅一个 exe，配置写在 `%APPDATA%\OpenSekaiTraceTool\settings.json`。
- 🛡️ 程序**没有代码签名证书**，首次运行时 Windows SmartScreen 可能提示“未知发布者”：点击 **“更多信息” → “仍要运行”** 即可。文件可在本仓库自行编译核对。
- 🔒 所有谱面与音频处理都在本机完成；源码中**没有任何网络请求代码**，不会上传你的谱面或文件。

---

## ✨ 功能 / Features

### 1. Trace 一键转换（核心）
- 点击键 Tap → 绿色 Trace 线；上滑键 Flick → 带箭头的红色 Trace（方向保留）。
- 长条开头 → Trace 长条；长条结尾 → Trace 结尾（原本是上滑尾的会变成带箭头 Trace）。
- 颜色三策略：**跟随原谱**（普通绿 / CRITICAL 黄，默认）、全部普通（绿）、全部 CRITICAL（黄）。
- 只改音符**类型**，不动位置、时间、连线、BPM / 变速事件，节奏不变；Guide 导引线与隐形接力点保持不动。
- 转换前可**预览**；自动生成 `score.json.bak-时间戳` 备份，可一键**还原最近备份**；另有后台**监视模式**，导入新谱时自动转换。

### 2. 曲库管理与音频体检
- 自动定位曲库：`%USERPROFILE%\AppData\LocalLow\Cube\Open Sekai\CustomMusicScores`，也可手动“浏览…”。
- **F5 / 按钮刷新曲库**，切回窗口时自动刷新；列表显示音频格式与体检结果（缺失 / 不支持会标红）。
- 音频体检修复：可用 ffmpeg 把 `.m4a` / `.flac` 等转成 `audio_fixed.mp3` 并自动改好 `manifest.json`（原文件保留、清单备份）。
- **音频转换…**：对不支持的音频自选输出 `.ogg` / `.mp3` / `.wav`；优先使用 ffmpeg，缺失时回退 Windows 系统引擎（系统引擎仅支持 mp3 / wav，不能编码 ogg）。

### 3. 谱面格式互转（4 × 4）
`.sus` ↔ `.usc` ↔ `.sekai` ↔ `.zip` 任意互转，支持批量添加、从曲库直接勾选、输出到 `桌面\谱面转换`、重名自动加 `_2/_3` 不覆盖原文件。

| 格式 | 说明 | 音频 / 曲绘 |
|---|---|---|
| `.sus` | 老式 SUS 文本谱，仅音符 | 无 |
| `.usc` | Universal Sekai Chart（JSON，仅音符） | 无 |
| `.sekai` | WebSekai 工程（单 JSON，可内嵌 base64） | 可内嵌 |
| `.zip` | OpenSekai 谱面包（manifest + score + 音频 + 曲绘），游戏可直接使用 | 有 |

- `.zip ↔ .sekai` 完全无损；`.usc` 近乎 100% 还原（个别写歪的长条首尾会按正确位置修正并在日志提示）。
- `.sus` 为老旧格式，超过 36 条长条的极密谱可能简化少量缓动 / 隐藏细节；每次转换会自动回读校验，若日志出现“无法精确表示 X/Y 个音符”，建议改用 `.usc` / `.zip`。
- 转成 `.zip` / `.sekai` 但原谱缺音频时，会弹窗让你现场选择一个 `.mp3 / .ogg / .wav`。

### 4. 舞萌 Simai 导出（v1.7+）
在“谱面转换”窗口选择“舞萌 Simai 文件夹”，可把上述四种格式导出为 **Visual MaiMai / MiaCode / AstroDX** 可打开的 `maidata` 文件夹（`maidata.txt` + `track.mp3` + 曲绘）。

- 三种键位模式：① 全部放在同一个键（可选 1–8，单键整活）；② 按轨道多键分配（尽量用满外圈 1–8 键）；③ 只用自选的两个键（默认 1 / 5，按左右轨分配，全挤一边时自动交替）。
- 映射：Tap→Tap，Flick→Break，Trace→触摸区 A 键，Hold→Hold，Trace 长条→TouchHold；同键同时多押自动合并，重叠 Hold 自动截短。
- PJSK 长条链中间的**中継点**会转成长条旁边键上的 Tap，并自动避开当前被 Hold 按住的键。
- 自动应用每首歌的 `fillerSec / offsetMs`（正偏移补休止、负偏移用 ffmpeg 给音频补静音），并提供“同步微调 (ms)”。
- 舞萌没有 PJSK 式滑动轨迹，复杂星星滑条 / 彩色 Guide / 隐形节点会被近似或跳过并在日志报告；建议导出后先在 MiaCode 的语法 / 无理检测里过一遍。

### 5. 外观与语言
- 右上角可在 **Win11 现代控件**与**经典 Win32 控件**之间切换（重启生效，经典模式固定宋体 / 新宋体 9pt 且不提供设置入口）。
- 现代模式的“设置”可改**字体、字号（8–14）与语言**：简体中文（默认）、繁體中文、English、Русский。

---

## 🚀 快速开始 / Quick Start

1. **完全退出 OpenSekai**（避免游戏覆盖改动）。
2. 双击 exe；找不到曲库就点“浏览…”手动选择 `CustomMusicScores` 文件夹。
3. 勾选谱面（可“全选 / 全不选”，新导入的谱按 **F5** 刷新）。
4. 先点“预览（不修改）”查看将转换的数量，再点蓝色“一键转换选中”。
5. 打开游戏进入该谱，即为 Trace 版。想反悔就勾选该谱 →“还原最近备份”。

**English:** Quit OpenSekai first → run the exe → tick charts (press **F5** to rescan) → optionally Preview → click **Convert selected to Trace** → relaunch the game. Use **Restore latest backup** to undo.

---

## 🛠️ 从源码构建 / Build from Source

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（目标框架 `net8.0-windows10.0.19041.0`，WinForms，**无第三方 NuGet 依赖**）。

普通编译 / 调试：

```powershell
dotnet build
dotnet run
```

发布为单文件、自包含 exe（**不混淆**，任何人都可复现）：

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false
```

产物位于 `bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\OpenSekaiTraceTool.exe`。

### 关于混淆 / About obfuscation

作者发布的 v1.9 exe 额外使用 [Obfuscar](https://github.com/obfuscar/obfuscar) 做了重命名与字符串加密。该步骤是**可选**的，仅当发布命令带 `-p:Obfuscate=true` 时才会执行，并且需要把 Obfuscar 的 `GlobalTools.dll` 放到 `buildtools\obfuscar\`（仓库只保留配置 `buildtools/obfuscar/obfuscar.xml`，不提交第三方二进制）。

- 一键出包脚本：`构建单文件保护版.ps1`（右键 →“使用 PowerShell 运行”），会先 `dotnet clean` 再混淆、打包并把 exe 复制到上一级目录。
- 混淆映射表 `buildtools/Mapping_*.txt` 是“原名 ↔ 混淆名”对照表，**仅用于还原报错堆栈，属于机密，已被 .gitignore 排除，请勿公开或随 exe 分发**。
- 诚实边界：.NET 程序属于中间语言，**无法 100% 防止解包**。Obfuscar 能挡住普通 ILSpy / dnSpy 直接查看源码与明文字符串，但专业人员仍可能通过动态调试 / 内存转储分析；更强保护需商业加壳（本项目未使用任何破解壳）。

---

## 📁 仓库结构 / Repository Layout

```
.
├─ Program.cs / MainForm.cs / SettingsDialog.cs / Strings.cs   # 程序入口、主窗口、设置、多语言文案
├─ AppSettings.cs / TraceConverter.cs                           # 设置持久化、Trace 转换核心
├─ AudioTranscoder.cs / AudioConvertDialog.cs                   # ffmpeg / 系统引擎音频转码
├─ OpenSekaiTraceTool.csproj                                    # .NET 8 WinForms 工程（含可选混淆 target）
├─ 构建单文件保护版.ps1                                          # 一键 clean + 混淆 + 单文件发布
├─ 使用说明.txt                                                  # 完整中文使用说明与版本更新记录
├─ Chart/                                                       # 谱面格式与舞萌导出
│  ├─ ChartModel.cs / ChartConverter.cs / ChartConvertDialog.cs
│  ├─ SusFormat.cs / UscFormat.cs / PackFormats.cs / MaiFormat.cs
├─ buildtools/obfuscar/obfuscar.xml                             # 混淆规则（仅此配置入库）
└─ docs/
   ├─ Guide.zh-CN.md                                            # 中文完全介绍与使用指南
   └─ Guide.en.md                                               # Full English guide
```

---

## 🔒 隐私与安全 / Privacy & Safety

- **完全离线**：源码不含任何 `HttpClient` / `WebClient` / Socket 等网络调用，谱面、音频、恢复类文件都不会被上传。
- 转换只写入选定的谱面文件夹，并默认生成带时间戳的备份；不会修改 OpenSekai 程序本体。
- 不会提交 `bin/`、`obj/`、`*.pdb`、第三方混淆器二进制、`Mapping_*.txt` 映射表与任何 `*.bak` 备份（见 `.gitignore`）。

---

## ⚠️ 边界与免责 / Disclaimer

- 本项目是面向 OpenSekai / 舞萌玩家的**学习与个人备份工具**，与 OpenSekai、SEGA、Colorful Palette、Crypton 等权利方无官方关联；谱面、音乐、曲绘版权归原作者所有，请在合法范围内使用。
- 工具按“现状”提供，不对任何特定谱面 / 第三方播放器（Visual MaiMai、MiaCode、AstroDX 等）的兼容性作保证；转换前请保留原始文件。
- 舞萌导出属于跨游戏格式近似映射，复杂滑条与特效无法 1:1 还原。
- 未做代码签名，也未使用商业强壳；请仅从本仓库 Releases 获取 exe。

---

## 📜 License

[MIT License](LICENSE) © LostPEople634
