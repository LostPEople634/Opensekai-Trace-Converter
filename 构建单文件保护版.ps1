# =====================================================================
# OpenSekai Trace 一键转换器 —— 一键构建「单文件 + 混淆防解包」发布版
# 用法：在本脚本上点右键 →“使用 PowerShell 运行”；
#       或在本目录打开 PowerShell，执行： ./构建单文件保护版.ps1
# 产物：..\OpenSekai Trace一键转换器.exe（一个文件即可双击运行，免装 .NET）
# =====================================================================
$ErrorActionPreference = "Stop"
$proj = $PSScriptRoot
Set-Location -LiteralPath $proj

$tfmDir   = Join-Path $proj "bin\Release\net8.0-windows10.0.19041.0\win-x64"
$outExe   = Join-Path $tfmDir "publish\OpenSekaiTraceTool.exe"
$delivery = Join-Path (Split-Path $proj -Parent) "OpenSekai Trace一键转换器.exe"

Write-Host "== 1/4 关闭正在运行的程序 ==" -ForegroundColor Cyan
Get-Process | Where-Object { $_.Path -eq $delivery -or $_.Path -eq $outExe } |
    Stop-Process -Force -ErrorAction SilentlyContinue

Write-Host "== 2/4 清理旧编译（避免对已混淆程序集二次混淆）==" -ForegroundColor Cyan
dotnet clean -c Release -v q

Write-Host "== 3/4 发布：self-contained 单文件 + Obfuscar 混淆 + 压缩 ==" -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -p:Obfuscate=true
if ($LASTEXITCODE -ne 0) { throw "发布失败，请向上滚动查看 dotnet/Obfuscar 报错。" }

Write-Host "== 4/4 复制到交付位置并备份混淆映射表 ==" -ForegroundColor Cyan
Copy-Item -LiteralPath $outExe -Destination $delivery -Force

$map = Join-Path $tfmDir "obfout\Mapping.txt"
if (Test-Path -LiteralPath $map) {
    $mapBackup = Join-Path $proj ("buildtools\Mapping_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".txt")
    Copy-Item -LiteralPath $map -Destination $mapBackup -Force
    Write-Host "混淆映射表(保密用)已备份：$mapBackup" -ForegroundColor DarkYellow
}

$mb = [math]::Round((Get-Item -LiteralPath $delivery).Length / 1MB, 1)
Write-Host ""
Write-Host "完成！单文件保护版已生成：$delivery （$mb MB）" -ForegroundColor Green
Write-Host "注意：Mapping_*.txt 是“原名↔混淆名”对照表，仅用于还原报错堆栈，请自行保密，不要随 exe 分发。" -ForegroundColor Yellow
Write-Host "边界：.NET 程序无法 100% 防解包；本方案可挡住普通 ILSpy/dnSpy 直接看源码与明文搜索，专业动态脱壳需商业强壳。" -ForegroundColor Yellow
