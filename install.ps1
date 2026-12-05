<#
Copies the screen savers to %LOCALAPPDATA%\ToasterFlock and selects one for the current
user. Run from Windows, or from WSL with:

    powershell.exe -ExecutionPolicy Bypass -File "$(wslpath -w install.ps1)" [options]

  -Select <name>  Toasters, Aquarium, Freshwater or Mower (full names work too). Without it, a
                  selection that is already one of these stays selected; otherwise
                  Toaster Flock is selected.
  -NoDialog       Do not open Screen Saver Settings afterwards.
  -System         Also copy them into System32, so that all of them are listed in Screen
                  Saver Settings. Windows will ask for administrator rights.
#>
param(
    [string]$Select,
    [switch]$NoDialog,
    [switch]$System
)
$ErrorActionPreference = 'Stop'

$savers = [ordered]@{ Toasters = 'Toaster Flock'; Aquarium = 'Aquarium'; Freshwater = 'Freshwater Tank'; Mower = 'Mowing Day' }
function Find-Saver([string]$name) {
    $plain = ($name -replace '\s', '')
    foreach ($key in $savers.Keys) {
        if ($plain -ieq $key -or $plain -ieq ($savers[$key] -replace '\s', '')) { return $savers[$key] }
    }
    throw "Unknown screen saver '$name'. Choose Toasters, Aquarium, Freshwater or Mower."
}
if ($Select) { $Select = Find-Saver $Select }

# The files have to live on a Windows drive: a \\wsl.localhost path is not there when WSL
# is stopped, and Windows treats it as a network location and prompts before running it.
$folder = Join-Path $env:LOCALAPPDATA 'ToasterFlock'
New-Item -ItemType Directory -Force -Path $folder | Out-Null

$installed = @()
foreach ($name in $savers.Values) {
    $source = Join-Path $PSScriptRoot "dist\$name.scr"
    if (-not (Test-Path -LiteralPath $source)) { Write-Warning "Not built, skipped: $source"; continue }
    try {
        Copy-Item -LiteralPath $source -Destination (Join-Path $folder "$name.scr") -Force
        $installed += $name
    } catch [System.IO.IOException] {
        Write-Warning "$name.scr is in use, so it was not replaced. Close Screen Saver Settings (and any settings window it opened), then run this again."
    }
}
if ($installed.Count -gt 0) { "Copied to ${folder}: " + ($installed -join ', ') }

# Optional System32 copies. A 32-bit PowerShell sees SysWOW64 as System32, so go
# through Sysnative there to reach the folder Screen Saver Settings reads.
$systemFolder = Join-Path $env:windir 'System32'
if (-not [Environment]::Is64BitProcess -and [Environment]::Is64BitOperatingSystem) { $systemFolder = Join-Path $env:windir 'Sysnative' }
if ($System -and $installed.Count -gt 0) {
    $lines = @('$ErrorActionPreference = "Stop"')
    foreach ($name in $installed) {
        $lines += "Copy-Item -LiteralPath '{0}' -Destination '{1}' -Force" -f (Join-Path $folder "$name.scr"), (Join-Path $systemFolder "$name.scr")
    }
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes(($lines -join "`n")))
    try {
        $p = Start-Process powershell.exe -Verb RunAs -Wait -PassThru -WindowStyle Hidden -ArgumentList '-NoProfile', '-EncodedCommand', $encoded
        if ($p.ExitCode -ne 0) { Write-Warning "Copying into $systemFolder failed (exit code $($p.ExitCode))." }
        else { "Copied to ${systemFolder}: " + ($installed -join ', ') }
    } catch {
        Write-Warning "Administrator rights were not granted, so nothing was copied into $systemFolder."
    }
}

# Which one to select: as asked, else the one of ours already selected, else Toaster Flock.
$desktop = 'HKCU:\Control Panel\Desktop'
$current = (Get-ItemProperty -Path $desktop -Name 'SCRNSAVE.EXE' -ErrorAction SilentlyContinue).'SCRNSAVE.EXE'
if (-not $Select) {
    $Select = 'Toaster Flock'
    foreach ($name in $savers.Values) {
        if ($current -and [IO.Path]::GetFileName($current) -ieq "$name.scr") { $Select = $name }
    }
}
$target = Join-Path $folder "$Select.scr"
$systemCopy = Join-Path $systemFolder "$Select.scr"
if ($System -and (Test-Path -LiteralPath $systemCopy)) { $target = Join-Path $env:windir "System32\$Select.scr" }
if (-not (Test-Path -LiteralPath $target)) { throw "$target is missing; build it first." }

Set-ItemProperty -Path $desktop -Name 'SCRNSAVE.EXE' -Value $target
if (-not (Get-ItemProperty -Path $desktop -Name 'ScreenSaveTimeOut' -ErrorAction SilentlyContinue)) {
    Set-ItemProperty -Path $desktop -Name 'ScreenSaveTimeOut' -Value '600'
}
# Turn the screen saver on and tell Windows the settings changed.
Add-Type -Namespace Install -Name User32 -MemberDefinition '[DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, System.IntPtr data, uint flags);'
[void][Install.User32]::SystemParametersInfo(0x11, 1, [IntPtr]::Zero, 3)  # SPI_SETSCREENSAVEACTIVE, save and broadcast
"Selected: $target"

if (-not $NoDialog) {
    "Opening Screen Saver Settings - choose the wait time there and press OK to apply."
    Start-Process control.exe -ArgumentList 'desk.cpl,,@screensaver'
}
