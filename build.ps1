#requires -Version 5.0
# ---------------------------------------------------------------------------
#  nophenia 宽屏补丁 & 拍照模式增强工具 — 从源码构建
#
#  需要：Windows 10 / 11 x64；.NET Framework 4.x（系统自带 csc.exe 与 WPF，
#        不需要装 Visual Studio / .NET SDK / Python）。
#  用法（在本目录打开 PowerShell）：
#      powershell -ExecutionPolicy Bypass -File .\build.ps1
#  产物：dist\NopheniaDisplayPatch.exe + dist\assets\ + dist\lang\ + dist\README.txt
# ---------------------------------------------------------------------------
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "找不到 csc.exe：$csc`n需要 Windows 10/11 x64 自带的 .NET Framework 4.x。"
}
$out = Join-Path $root 'dist'
if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force }
New-Item -ItemType Directory -Path $out | Out-Null

Push-Location $root
try {
    & $csc /nologo /target:winexe /platform:x64 /optimize+ `
        "/out:$out\NopheniaDisplayPatch.exe" `
        "/win32manifest:$root\src\app.manifest" `
        "/win32icon:$root\assets\app.ico" `
        "/reference:$fw\WPF\PresentationFramework.dll" `
        "/reference:$fw\WPF\PresentationCore.dll" `
        "/reference:$fw\WPF\WindowsBase.dll" `
        "/reference:$fw\System.Xaml.dll" `
        "/resource:mod\global_config.gd,payload_global_config.gd" `
        "/resource:mod\global_game.gd,payload_global_game.gd" `
        "/resource:mod\pause_menu.tscn,payload_pause_menu.tscn" `
        "/resource:mod\freecam.gd,payload_freecam.gd" `
        "src\NopheniaDisplayTool.cs"
    if ($LASTEXITCODE -ne 0) { throw "csc 编译失败（exit $LASTEXITCODE）" }
} finally { Pop-Location }

# 运行所需的外部文件（与 exe 同目录）
Copy-Item -LiteralPath (Join-Path $root 'assets') -Destination (Join-Path $out 'assets') -Recurse
Copy-Item -LiteralPath (Join-Path $root 'lang')   -Destination (Join-Path $out 'lang')   -Recurse
Copy-Item -LiteralPath (Join-Path $root 'README.txt') -Destination (Join-Path $out 'README.txt')

Write-Host ''
Write-Host "构建完成：$out\NopheniaDisplayPatch.exe"
Get-ChildItem -LiteralPath $out -Recurse -File | ForEach-Object {
    '{0,10}  {1}' -f $_.Length, $_.FullName.Substring($out.Length + 1)
}
Write-Host ''
Write-Host '可直接运行 dist\NopheniaDisplayPatch.exe（右键以管理员身份运行，或按提示 UAC 提权）。'
