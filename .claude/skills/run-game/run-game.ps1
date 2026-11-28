<#
.SYNOPSIS
Builds and starts the game, waits, prints the window title, saves a screenshot of the
window, then closes the game.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/run-game/run-game.ps1 -Language en
#>
param(
    # Passed to Godot as --language; empty keeps the OS locale.
    [string]$Language = '',
    # Seconds to let the game run after its window appears, before the screenshot.
    [int]$Seconds = 3,
    # Where the screenshot goes; a temp file by default.
    [string]$Screenshot = '',
    # Extra arguments for Godot, e.g. '--resolution', '1920x1080'.
    [string[]]$GodotArgs = @()
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path

$console = [Environment]::GetEnvironmentVariable('GODOT_BIN', 'User')
if (-not $console) { $console = $env:GODOT_BIN }
if (-not $console) { throw 'GODOT_BIN is not set (see docs/developer/conventions.md, Godot install).' }
# The GUI build sits beside the console build and owns the game window.
$gui = $console -replace '_console\.exe$', '.exe'

if (-not $Screenshot) {
    $Screenshot = Join-Path ([IO.Path]::GetTempPath()) "noera-run-$(Get-Date -Format yyyyMMdd-HHmmss).png"
}

dotnet build (Join-Path $repo 'Noera.csproj') -v q -nologo | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }

Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class NoeraWindow {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
}
'@

$arguments = @('--path', "`"$repo`"") + $GodotArgs
if ($Language) { $arguments += @('--language', $Language) }

# Not --write-movie: the movie writer replaces the window title with the raw project name.
$process = Start-Process -FilePath $gui -ArgumentList $arguments -PassThru
try {
    $deadline = (Get-Date).AddSeconds(30)
    while (-not $process.MainWindowTitle) {
        if ($process.HasExited) { throw "Godot exited with code $($process.ExitCode) before showing a window." }
        if ((Get-Date) -gt $deadline) { throw 'No game window after 30 seconds.' }
        Start-Sleep -Milliseconds 200
        $process.Refresh()
    }

    Start-Sleep -Seconds $Seconds
    $process.Refresh()
    $handle = $process.MainWindowHandle

    $rect = New-Object NoeraWindow+Rect
    [NoeraWindow]::GetWindowRect($handle, [ref]$rect) | Out-Null
    $bitmap = New-Object System.Drawing.Bitmap ($rect.Right - $rect.Left), ($rect.Bottom - $rect.Top)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    # 2 = PW_RENDERFULLCONTENT: captures GPU-drawn content even when the window is covered.
    [NoeraWindow]::PrintWindow($handle, $hdc, 2) | Out-Null
    $graphics.ReleaseHdc($hdc)
    $bitmap.Save($Screenshot, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()

    "title: $($process.MainWindowTitle)"
    "screenshot: $Screenshot"
}
finally {
    if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force }
}
