<#
.SYNOPSIS
Exports the game with an export preset, then prints the exported exe's version info and any
tracked file the export changed.

.EXAMPLE
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/export-game/export-game.ps1
#>
param(
    # The preset's name in export_presets.cfg.
    [string]$Preset = 'Windows Desktop',
    # Export a debug build instead of a release build.
    [switch]$Debug,
    # How long the export may run before it is treated as stuck and stopped.
    [int]$TimeoutSeconds = 180
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path

$godot = [Environment]::GetEnvironmentVariable('GODOT_BIN', 'User')
if (-not $godot) { $godot = $env:GODOT_BIN }
if (-not $godot) { throw 'GODOT_BIN is not set (see docs/developer/conventions.md, Godot install).' }

# Templates live in a folder named after the engine version, e.g. 4.7.2.stable.mono.
$version = ((& $godot --version) -split '\.')[0..4] -join '.'
$templates = Join-Path $env:APPDATA "Godot\export_templates\$version"
if (-not (Test-Path $templates)) {
    throw "No export templates for $version at $templates. Install them from the editor (Editor > Manage Export Templates)."
}

# The output path comes from the preset, so the exe lands where the preset says.
$presets = Get-Content (Join-Path $repo 'export_presets.cfg') -Raw
$section = [regex]::Match($presets, "(?ms)^name=`"$([regex]::Escape($Preset))`"$.*?^export_path=`"([^`"]*)`"")
if (-not $section.Success) { throw "export_presets.cfg has no preset named '$Preset' with an export_path." }
$output = Join-Path $repo $section.Groups[1].Value
New-Item -ItemType Directory -Force (Split-Path $output) | Out-Null

$started = Get-Date
$mode = if ($Debug) { '--export-debug' } else { '--export-release' }
# Godot's output goes to a log file, not a pipe: a piped run from a nested shell once sat
# idle until it was killed. The export takes seconds, so a long wait means it is stuck.
$log = Join-Path ([IO.Path]::GetTempPath()) "noera-export-$(Get-Date -Format yyyyMMdd-HHmmss).log"
$arguments = @('--headless', '--path', "`"$repo`"", $mode, "`"$Preset`"", "`"$output`"")
$process = Start-Process -FilePath $godot -ArgumentList $arguments -NoNewWindow -PassThru `
    -RedirectStandardOutput $log -RedirectStandardError "$log.err"
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    Get-Content $log, "$log.err" -Tail 20 -ErrorAction SilentlyContinue
    throw "The export ran longer than $TimeoutSeconds seconds and was stopped. Log: $log"
}

# Godot can exit 0 after a failed export, so the exe's timestamp is the real check.
$exe = Get-Item $output -ErrorAction SilentlyContinue
if (-not $exe -or $exe.LastWriteTime -lt $started) {
    Get-Content $log, "$log.err" -Tail 20 -ErrorAction SilentlyContinue
    throw "The export wrote no new $output. Log: $log"
}

"exe: $($exe.FullName)"
$exe.VersionInfo | Format-List ProductName, FileDescription, CompanyName, LegalCopyright, FileVersion, ProductVersion, Language

$changed = git -C $repo status --porcelain --untracked-files=no
if ($changed) { "tracked files the export changed:"; $changed } else { 'tracked files the export changed: none' }
