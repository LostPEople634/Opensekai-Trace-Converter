# OpenSekai Trace One-Click Converter — Complete Guide (v1.9, single-file protected build)

**by 豆包工作 (Doubao Work) · @辣椒油助燃 (LajiaoYou Zhuran)**

> This is the long-form English manual for the tool. A shorter bilingual overview lives in the repository [README](../../README.md). The authoritative Chinese manual shipped with the program is `使用说明.txt`.

---

## Table of Contents

1. [What this tool is](#1-what-this-tool-is)
2. [The problems it solves](#2-the-problems-it-solves)
3. [Feature overview](#3-feature-overview)
4. [Core feature: one-click Trace conversion](#4-core-feature-one-click-trace-conversion)
5. [The song library list and refreshing](#5-the-song-library-list-and-refreshing)
6. [Chart-format conversion (.sus / .usc / .sekai / .zip)](#6-chart-format-conversion-sus--usc--sekai--zip)
7. [Audio health check, repair and custom transcoding](#7-audio-health-check-repair-and-custom-transcoding)
8. [maimai Simai export (Visual MaiMai / MiaCode / AstroDX)](#8-maimai-simai-export-visual-maimai--miacode--astrodx)
9. [Appearance, fonts and languages](#9-appearance-fonts-and-languages)
10. [Single-file packaging, building and code protection](#10-single-file-packaging-building-and-code-protection)
11. [Beginner quick start in five steps](#11-beginner-quick-start-in-five-steps)
12. [FAQ, known limits and disclaimer](#12-faq-known-limits-and-disclaimer)

---

## 1. What this tool is

### 1.1 OpenSekai and Trace notes

[OpenSekai](https://github.com/) is a fan-made, Unity-packaged desktop rhythm game that reads the same kind of chart data as the Project SEKAI / PJSK chart ecosystem. In these charts, a **Trace** note is a special note type that follows a guide line: the player does not tap a discrete judgment exactly on a conventional tap note; instead the judgment rides along a trace path. Traces are commonly used for slide-like and flick-like motions and they come in the same two color families as ordinary notes:

- **Green / normal** traces, and
- **Yellow / CRITICAL** traces (the game's special critical color).

Many chart authors do not use Trace notes everywhere, and many players enjoy the visual and gameplay feel of a "Trace version" of a chart. Editing every Tap, Flick and Hold endpoint by hand in a JSON file is slow and error-prone. This tool automates that replacement for an entire song library in a couple of clicks.

### 1.2 External file converter, not an in-game plugin

OpenSekai ships as a standalone Unity program and does **not** expose a mod or plugin API. For that reason this application is deliberately built as an **external local-file converter**. It locates OpenSekai's custom-song library on disk and directly reads and writes each chart's `score.json` (and, for audio fixes, `manifest.json`). After conversion, when you open that song inside the game, the chart is already the Trace edition.

Because it is external:

- You should **fully quit OpenSekai before converting**, so the game cannot overwrite your edited files when it saves.
- The tool never injects code into the game process and never modifies the game executable.
- Everything happens on your own machine and on your own chart files.

### 1.3 Capability list in one sentence

It batch-converts notes to Traces with backup/restore and a watch mode, rescans and health-checks the song library, converts between `.sus`, `.usc`, `.sekai` and `.zip`, repairs or transcodes chart audio to `.ogg/.mp3/.wav`, exports PJSK charts to maimai Simai `maidata` folders with three key-mapping modes, and offers four interface languages plus a classic Win32 appearance with configurable fonts.

---

## 2. The problems it solves

Players and chart collectors repeatedly run into the same chores:

1. **Converting many charts to Trace by hand is tedious.** A single chart can contain hundreds of Taps, Flicks and Hold endpoints. Doing it in a text editor invites missed notes and broken slide links.
2. **Newly imported songs do not always appear.** The library list can be stale until you rescan; the tool provides an explicit **Refresh (F5)** and auto-refreshes when its window regains focus.
3. **Some songs cannot be played because of audio.** OpenSekai only accepts `.ogg`, `.mp3` and `.wav`. A `.m4a`/`.flac` audio file, or a `manifest.json` pointing at a missing file, produces "audio file not found / cannot load audio" errors when you press Play or Auto-play. This is unrelated to Trace conversion.
4. **Format fragmentation.** Charts circulate as SUS text, USC JSON, WebSekai `.sekai` projects and OpenSekai `.zip` packages. Moving between them normally requires several tools.
5. **Cross-game demand.** Players want to bring PJSK-style charts into maimai simulators such as Visual MaiMai, MiaCode and AstroDX, which use Simai `maidata.txt` folders and an 8-button circular layout — a different note model entirely.
6. **Personal taste in UI.** Some users prefer a modern flat Win11 look with a chosen font and language; others want the compact classic Win32 controls and the old SimSun bitmap-style Chinese font.

This tool bundles answers to all six into one portable executable.

---

## 3. Feature overview

| Area | What it does |
|---|---|
| Trace conversion | Tap / Flick / Hold-start / Hold-end → matching Trace; three color policies; preview; backup & restore; watch mode |
| Library | Auto-detect `CustomMusicScores`, manual browse, F5 refresh, audio-status column, multi-select / select-all |
| Audio | Health check & one-click repair; custom transcode dialog for `.ogg/.mp3/.wav`; ffmpeg first, Windows engine fallback |
| Chart conversion | Batch 4×4 conversion among `.sus`, `.usc`, `.sekai`, `.zip`; pick charts straight from the library |
| maimai export | `maidata` folder with `maidata.txt`, `track.mp3`, cover art; three key modes; relay-point taps; offset sync |
| Appearance | Win11 vs classic Win32 mode with restart; font/size settings in modern mode; four languages |
| Safety | Timestamped backups, manifest backups, non-destructive output folders, fully offline source code |
| Distribution | Single self-contained win-x64 exe (~69 MB), optional Obfuscar protection, no .NET install required |

---

## 4. Core feature: one-click Trace conversion

### 4.1 Note mapping

| Original note | Resulting Trace |
|---|---|
| Tap (click note) | Green normal Trace line |
| Flick (upward swipe) | Red Trace with an arrow; original direction is preserved |
| Hold start | Trace Hold (a line-shaped Trace) |
| Hold end | Trace end; if the end was originally a flick-end, it becomes an arrowed Trace |

The converter understands the internal note and slide-chain structure rather than doing naive text replacement, so links between slide segments stay consistent.

### 4.2 Color policies

- **Follow the original chart (default):** a note that was yellow CRITICAL stays CRITICAL after becoming a Trace; ordinary notes stay green.
- **Force all normal (green):** every converted Trace uses the normal color.
- **Force all CRITICAL (yellow):** every converted Trace uses the critical color.

### 4.3 What it deliberately does not touch

- Note **positions, timing, velocities, slide curves, BPM and tempo events** are unchanged, so the rhythm and sync remain intact.
- **Guide** decorative guide lines and **invisible relay / skip points** (`isSkip`) are not converted.
- Hidden tails that the game itself does not render as judgments are intentionally left alone; they are not "missed" conversions.
- Internal combo segments inside a Hold chain and skip relay points are excluded from the convertible count, so the preview number matches the number actually changed.

### 4.4 Backup, restore and cleared records

If **Auto-backup before conversion** is ticked (default), every converted chart folder receives a file named like `score.json.bak-YYYYMMDD-HHMMSS`. To undo, select the chart and click **Restore latest backup**. Because the chart content changes, the game's clear / full-combo record flags for that chart are cleared after conversion; this is expected. If you later re-save the chart inside the game editor, the game's version becomes authoritative.

### 4.5 Watch mode

Tick **Watch mode** and leave the tool running in the background. When you later import a new song (the game creates a new chart folder), the watcher automatically converts that new chart to the Trace edition.

### 4.6 Charts on a phone

The tool edits files on the PC library directly. For charts that live on a phone, copy the whole chart folder containing `score.json` to the computer, use **Browse…** to select that folder, convert, and copy it back to the same relative location on the phone.

---

## 5. The song library list and refreshing

The default library location is:

```
%USERPROFILE%\AppData\LocalLow\Cube\Open Sekai\CustomMusicScores
```

If auto-detection fails, click **Browse…** and choose this folder manually. The list shows each chart with selection checkbox, title/artist information and an **Audio** column. Newly imported songs may not appear until you press **F5** or click **Refresh library (F5)**; the window also rescans automatically when it regains focus. Use **Select all / Select none** for bulk operations.

---

## 6. Chart-format conversion (.sus / .usc / .sekai / .zip)

Open the **Chart conversion…** button at the top-right of the main window.

### 6.1 The four formats

1. **`.sus`** — classic SUS text chart; notes only, no audio or cover.
2. **`.sekai`** — a WebSekai project, a single JSON file that may embed audio and cover art as base64.
3. **`.usc`** — Universal Sekai Chart, JSON, notes only.
4. **`.zip`** — an OpenSekai song package (`manifest.json` + `score.json` + audio + cover), the format the game can actually consume.

All 4×4 = 16 conversion paths are connected.

### 6.2 Steps

1. Click **Add files…** and select one or more supported files (or use **Choose from library…** to tick charts directly, including multi-select / select-all).
2. Pick the target format with the four radio buttons.
3. Choose an output folder (default: `Desktop\谱面转换`).
4. Click **Start conversion**. The log reports each output, its note count and a final `Done: N succeeded, M failed` line, then opens the output folder.

Original files are never modified. Duplicate output names receive `_2`, `_3`, … suffixes and existing files are not overwritten.

### 6.3 Fidelity and loss boundaries (important)

- **`.zip` ↔ `.sekai`** is effectively lossless: notes, tempo changes, volume, time signature, offset, audio and cover art are carried across unchanged.
- **`.usc`** reproduces almost every chart at 100%. On rare charts where an author wrote a malformed Hold head/tail type, the converter normalizes it to the correct position and prints a log note.
- **`.sus`** is an old format. Its Hold representation hits a limit around **36 simultaneous Holds**; on exceptionally dense charts a few easing / hidden details may be simplified and the total note count can differ slightly. Every SUS export is read back and compared; if the log contains a line such as `Verification: this format cannot represent X/Y note details exactly`, prefer `.usc` or `.zip` for that chart.
- `.sus` and `.usc` outputs contain notes only. To play them in-game, convert them onward to `.zip` or `.sekai`.
- When producing `.zip` / `.sekai` from a note-only source that has no audio, a dialog asks you to pick an `.mp3 / .ogg / .wav` file on the spot.

---

## 7. Audio health check, repair and custom transcoding

### 7.1 Why a song can fail with "no music file"

OpenSekai only recognizes **`.ogg`, `.mp3` and `.wav`**. If a chart's audio is `.m4a`, `.flac`, etc., or if the file named in `manifest.json` does not exist, pressing **Play** or **Auto-play** raises an audio-load error. This has nothing to do with the Trace conversion or the chart notes.

### 7.2 Audio health check / repair (v1.2)

The third list column, **Audio**, shows `mp3` / `ogg` / `wav` for healthy charts and a red reason for broken ones. Click **Audio health check / repair**:

- All problematic charts are listed.
- If [ffmpeg](https://ffmpeg.org/) is available, unsupported audio is converted to `audio_fixed.mp3`, and `manifest.json`'s `audioFileName` is updated automatically. The original audio is kept and the manifest is backed up as `manifest.json.bak-<timestamp>`.
- Without ffmpeg, convert the audio yourself (for example with Format Factory), drop the file into the chart folder and set `audioFileName` in `manifest.json`.

### 7.3 Audio conversion dialog (v1.3)

Designed specifically for charts whose audio format is unsupported (the red rows):

1. Tick such a chart. Ticking a healthy chart and opening the dialog shows a "no conversion needed" hint.
2. Click the green **Audio conversion…** button. A small dialog shows the current audio and the detected engine.
3. Click one of **`.ogg` / `.mp3` / `.wav`**. The output is written as `audio_converted.ogg/.mp3/.wav`, the manifest is repointed and backed up, and the original file is preserved.
4. Refresh the library in-game and press Play.

### 7.4 Two engines, chosen automatically

1. **ffmpeg** — used when found on `PATH` or in common install locations; it can output all three formats. Install it with `winget install Gyan.FFmpeg`.
2. **Built-in Windows media transcoder** — used as a fallback. It can only emit `.mp3` and `.wav` because Windows ships no OGG encoder. Choosing `.ogg` without ffmpeg shows a clear explanation instead of failing silently.

---

## 8. maimai Simai export (Visual MaiMai / MiaCode / AstroDX)

In the **Chart conversion** window choose the **maimai Simai folder** target. Any of `.sus/.usc/.sekai/.zip` can become a `maidata` folder containing `maidata.txt`, `track.mp3` and the cover image.

### 8.1 Three key-mapping modes

1. **Single position** — every note goes to one chosen button (1–8). Useful for single-key meme charts.
2. **Multi-position by tool** — maps vertical lane height onto the outer ring buttons 1–8; single-lane charts rotate through time so that all eight buttons are used as much as possible.
3. **Custom two buttons** — uses only two chosen buttons (default **1** and **5**), splitting by left/right lane; when everything crowds to one side, notes alternate automatically.

### 8.2 Note mapping and conflict handling

- Tap → `Tap`; Flick → `Break`; Trace → touch-area **A** notes; Hold → `Hold`; Trace Hold → `TouchHold`.
- Simultaneous notes on the same button are merged into multi-touch notation; a Hold that overlaps a later note on the same button is automatically shortened to reduce "unreasonable" maimai configurations.
- Colored Guide decoration strips and hidden nodes have no maimai gameplay equivalent; they are skipped and reported in the log. maimai has no PJSK-style slide trajectory, so flick-Hold tails are approximated as Break Holds and complex star slides are not reconstructed.

### 8.3 Relay points → Taps on neighboring buttons (v1.8.3)

PJSK Hold chains contain intermediate **relay / junction points (中継点)** that maimai slides do not have. Instead of discarding them, the exporter turns each relay point into a **Tap on a button next to the Hold**, choosing a button that is not currently held down (the self-check reports zero same-button conflicts). In two-button mode, if both chosen buttons are busy, the exporter temporarily borrows an adjacent button so relay points are preserved as much as possible. In the author's tests, *Tell Your World* produced **51** relay Taps and *怪獣になりたい* produced **614**, with zero syntax errors across all three key modes.

### 8.4 Timing quantization, parser compatibility and A/V sync

- Since v1.8.1 the writer emits both the standard `&inote_5=` and modern `&chart_5=` fields, writes Hold durations as standard note values `[192:N]` on a unified 192-grid, and computes merging/truncation in grid steps instead of raw seconds — fixing Visual MaiMai "chart parse failed" errors.
- Since v1.8.2 the exporter automatically applies each song's `fillerSec` / `offsetMs`: a positive offset inserts rests at the chart start, while a negative offset prepends silence to the audio with ffmpeg. A **sync fine-tune (ms)** box shifts all notes later (positive) or earlier (negative). In the author's measurements, *Tell Your World* (9 s filler) and *怪獣になりたい* (6.82 s filler; first chart note at 2.18 s) both place the first note at 9.00 s, matching the end of the audio intro.
- If a converted chart still drifts in a specific player, adjust that player's `first` offset or use the fine-tune box.

### 8.5 Known simplifications — please read

Cross-game conversion is approximate. Complex PJSK slide geometry, easing and effects cannot be represented 1:1 in Simai. Always run the result through MiaCode's syntax / reasonability check and test in your chosen simulator. Re-exporting creates a **new** `maidata` folder; make sure Visual MaiMai / MiaCode reloads the new files rather than a cached old import.

---

## 9. Appearance, fonts and languages

### 9.1 Win11 modern vs classic Win32 mode (v1.4)

The last button at the top-right toggles between **Classic controls mode** and **Win11 controls mode**. Clicking it asks whether to restart and apply the change. Confirm and the application restarts with classic Win32 chrome (raised 3D borders, square checkboxes, old-style title bar); click the button again (now labeled **Win11 controls mode**) and confirm to return. Cancel leaves everything unchanged. The choice is stored in `%APPDATA%\OpenSekaiTraceTool\settings.json`; deleting that file also restores the modern default. The audio dialog follows the same mode.

In classic mode the whole UI uses **SimSun (宋体) 9 pt**, with **NSimSun (新宋体) 9 pt** for logs/inputs and bold SimSun 12 pt for the main convert button. Whether the strokes look like bitmap dots depends on your system ClearType setting; the font family itself is the vintage one.

### 9.2 Settings: font, size, language (v1.5)

The **Settings** button appears only in Win11 mode. Classic mode intentionally has no settings entry and fixed fonts; switch back to modern mode to change them. Settings offer:

1. **Font** — every installed system font, applied to the whole UI including Chinese/Japanese titles, inputs and logs.
2. **Size** — 8 to 14.
3. **Language** — exactly four: **简体中文 (default)**, **繁體中文**, **English**, **Русский**.

Click OK to apply immediately and persist; Cancel discards changes. The native Windows title-bar text is drawn by the operating system font and is outside the app's control, which is normal.

---

## 10. Single-file packaging, building and code protection

### 10.1 The single file (v1.9)

Since v1.9 the release is a single `OpenSekai Trace一键转换器.exe` of about **69 MB**. It bundles the complete .NET 8 desktop runtime and all dependencies, so it runs on a clean 64-bit Windows machine without installing .NET. Only **win-x64** is supported. The size grew from ~25 MB to ~69 MB precisely because the runtime is embedded; this is expected.

### 10.2 Obfuscation and the honest "unpacking" boundary

The release build uses [Obfuscar](https://github.com/obfuscar/obfuscar) to rename classes/methods/fields, encrypt user strings, suppress ILDASM markers, omit debug symbols and compress the single-file bundle. A direct ILSpy/dnSpy decompilation of the shipped exe no longer shows original names such as `MaiExporter`, `maidata`, `inote_5` or the byline strings (verified: zero plaintext matches).

Please be honest about the boundary: .NET assemblies are intermediate language and **cannot be protected 100% from unpacking**. This level stops casual decompilation and string search; a determined analyst can still use dynamic debugging or memory dumping. Stronger protection requires commercial packers (.NET Reactor, VMProtect, Themida), which are paid, may trigger antivirus false positives, and were not used here. No cracked protector was used.

The mapping file `Mapping.txt` (original name ↔ obfuscated name, used to de-obfuscate crash stacks) is backed up to `buildtools\Mapping_<timestamp>.txt`. **Keep it secret and never ship it alongside the exe.** It is excluded from the Git repository by `.gitignore`.

### 10.3 Build it yourself

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). The project targets `net8.0-windows10.0.19041.0`, uses WinForms and has **no third-party NuGet references**.

```powershell
# ordinary debug build / run
dotnet build
dotnet run

# reproducible unobfuscated single-file release
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false
```

For the obfuscated author build, run `构建单文件保护版.ps1` (right-click → Run with PowerShell). It runs `dotnet clean` first (to avoid double-obfuscating an already obfuscated assembly), then publishes with `-p:Obfuscate=true`, copies the exe one level up and backs up the mapping. The obfuscation targets are optional and only activate with that property; they require the Obfuscar `GlobalTools.dll` under `buildtools\obfuscar\` (the repository stores only `obfuscar.xml`). Without that folder, use the plain publish command above.

---

## 11. Beginner quick start in five steps

1. **Fully quit OpenSekai.**
2. Double-click **`OpenSekai Trace一键转换器.exe`** (if SmartScreen appears: *More info → Run anyway*). If the library is not found, click **Browse…** and select `%USERPROFILE%\AppData\LocalLow\Cube\Open Sekai\CustomMusicScores`.
3. Tick one or more charts (use **Select all / none**; press **F5** after importing new songs). Check the **Audio** column for red warnings.
4. Click **Preview (no changes)** to see how many notes will change, then click the blue **Convert selected to Trace** button and confirm. Backups are created automatically.
5. Launch OpenSekai and open the song. To undo, select the chart and click **Restore latest backup**.

For format conversion or maimai export, open **Chart conversion…**; for unsupported audio, tick the red chart and use **Audio conversion…**.

---

## 12. FAQ, known limits and disclaimer

### Q1. Nothing changed in-game after converting.
Make sure OpenSekai was closed during conversion, that you converted the same library folder the game reads, and that you reopened the song rather than returning to a cached play screen. Press F5 in the tool and verify the backup files were created next to `score.json`.

### Q2. The tool cannot find my song library.
Use **Browse…** and point it at the exact `CustomMusicScores` folder that contains one subfolder per song (each with `score.json`).

### Q3. The game says "audio file not found / cannot load audio".
That is an audio-format/manifest problem, not a Trace problem. Check the red **Audio** column, run **Audio health check / repair**, or use **Audio conversion…** to produce `.mp3/.ogg/.wav`, then refresh the library.

### Q4. My clear / full-combo marks disappeared after conversion.
Expected: the chart content changed, so old score records no longer match. The conversion itself does not delete save data outside those chart flags.

### Q5. How do I handle charts on my phone?
Copy the chart folder (with `score.json`) to the PC, convert via **Browse…**, then copy it back to the same location.

### Q6. The maimai chart fails to parse, drifts out of sync, or I cannot see the relay Taps in Visual MaiMai.
Use v1.8.3 or newer, re-export to a fresh folder, and check the log for the relay-Tap count and zero same-button conflicts. In Visual MaiMai / MiaCode, re-import the newly generated `maidata` folder instead of a cached copy. Run MiaCode's syntax/reasonability check and adjust the player's `first` offset or the tool's ms fine-tune box if audio and notes drift. Cross-game export remains an approximation for complex slides.

### Q7. Antivirus or SmartScreen blocks the exe.
The exe is unsigned and a packed self-contained .NET single file can trigger false positives. Verify the source in this repository and build it yourself with the commands in Section 10 if you prefer. Do not download the exe from unofficial mirrors.

### Q8. Is macOS / Linux / 32-bit Windows supported?
No. It targets 64-bit Windows 10/11 (win-x64) because it uses WinForms and Windows audio/transcoding components.

### Q9. Does the tool connect to the internet or upload my charts?
No. A source audit finds zero `HttpClient`/`WebClient`/Socket/URL calls in the C# code. All chart and audio processing is local. The only optional external program is ffmpeg, which you install and run yourself.

### Known limitations (summary)

- External file tool only; no in-game plugin and no game-process injection.
- `.sus` is lossy for extremely dense Hold charts; prefer `.usc`/`.zip`.
- maimai export approximates PJSK slides; star slides, guides and hidden nodes are simplified or skipped.
- Windows fallback audio engine cannot encode `.ogg`.
- Obfuscation raises the bar but cannot guarantee anti-unpacking; the exe is not code-signed.
- Only 64-bit Windows is supported.

### Disclaimer

This is a personal learning and backup utility for the OpenSekai / maimai player community. It is not affiliated with or endorsed by OpenSekai, SEGA, Colorful Palette, Crypton Future Media or any rights holder. All charts, music and artwork remain the property of their respective owners; use them legally and back up your original files. The software is provided "as is", without warranty of any kind. Compatibility with third-party players (Visual MaiMai, MiaCode, AstroDX, etc.) is not guaranteed.

### Credits

- Designed and built with [豆包工作 / Doubao Work](https://www.doubao.com/).
- Co-credited to **@辣椒油助燃**.
- Thanks to the OpenSekai, SUS/USC/Sekai and Simai/maimai chart communities for their format documentation and testing.

Released under the **MIT License**.
