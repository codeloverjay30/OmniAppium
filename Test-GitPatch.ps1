<#
.SYNOPSIS
    Safely validates a Git patch without applying it or modifying the working tree.

.DESCRIPTION
    Checks that the patch exists, Git can parse it, the patch paths are within the
    repository, optional path allow-list rules are satisfied, and the patch can be
    applied to the current working tree. Also reports the existing working-tree
    state so that pre-existing changes remain visible.

    This script NEVER runs git apply (without --check), reset, checkout, clean,
    restore, or any command that changes source files.

.EXAMPLE
    .\Test-GitPatch.ps1 -PatchPath .\OmniAppium-Issue65-Provenance-Integration-v7.patch

.EXAMPLE
    .\Test-GitPatch.ps1 -PatchPath .\change.patch -AllowedPath @(
        'OmniAppium.EngineUtilityServices/Models/Observation/IAndroidScreenObservation.cs',
        'OmniAppium.EngineUtilityServices/Models/Observation/AndroidScreenObservation.cs'
    )
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateNotNullOrEmpty()]
    [string] $PatchPath,

    # Optional exact allow-list. When supplied, every path in the patch must be listed.
    [Parameter(Mandatory = $false)]
    [string[]] $AllowedPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:FailureCount = 0
$script:WarningCount = 0

function Write-Section {
    param([string] $Title)
    Write-Host "`n========== $Title ==========" -ForegroundColor Cyan
}

function Write-Pass {
    param([string] $Message)
    Write-Host "[PASS] $Message" -ForegroundColor Green
}

function Write-Fail {
    param([string] $Message)
    $script:FailureCount++
    Write-Host "[FAIL] $Message" -ForegroundColor Red
}

function Write-Warn {
    param([string] $Message)
    $script:WarningCount++
    Write-Host "[WARN] $Message" -ForegroundColor Yellow
}

function Invoke-GitReadOnly {
    param(
        [Parameter(Mandatory = $true)] [string[]] $GitArguments,
        [switch] $AllowFailure
    )

    $output = @(& git @GitArguments 2>&1)
    $exitCode = $LASTEXITCODE
    if (-not $AllowFailure -and $exitCode -ne 0) {
        $message = ($output | ForEach-Object { $_.ToString() }) -join [Environment]::NewLine
        throw "git $($GitArguments -join ' ') failed (exit $exitCode).`n$message"
    }

    [PSCustomObject]@{
        ExitCode = $exitCode
        Output   = $output
    }
}

Write-Section 'Input'

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Fail 'Git was not found in PATH.'
    exit 2
}

if (-not (Test-Path -LiteralPath $PatchPath -PathType Leaf)) {
    Write-Fail "Patch file does not exist: $PatchPath"
    exit 2
}

$resolvedPatchPath = (Resolve-Path -LiteralPath $PatchPath).Path
$patchItem = Get-Item -LiteralPath $resolvedPatchPath
if ($patchItem.Length -eq 0) {
    Write-Fail 'Patch file is empty.'
    exit 2
}

Write-Pass "Patch found: $resolvedPatchPath"
Write-Host ("Patch size: {0:N0} bytes" -f $patchItem.Length)

$repoResult = Invoke-GitReadOnly -GitArguments @('rev-parse', '--show-toplevel') -AllowFailure
if ($repoResult.ExitCode -ne 0) {
    Write-Fail 'Current directory is not inside a Git working tree.'
    $repoResult.Output | ForEach-Object { Write-Host $_ }
    exit 2
}

$repoRoot = [string]($repoResult.Output | Select-Object -First 1)
$repoRoot = $repoRoot.Trim()
Write-Pass "Git repository: $repoRoot"

Write-Section 'Existing working-tree state'
$statusResult = Invoke-GitReadOnly -GitArguments @('status', '--short', '--untracked-files=all')
if ($statusResult.Output.Count -eq 0) {
    Write-Host 'Working tree is clean.'
}
else {
    Write-Warn 'Pre-existing changes were found. This script will not modify them:'
    $statusResult.Output | ForEach-Object { Write-Host "  $_" }
}

Write-Section 'Patch parse check'
$statResult = Invoke-GitReadOnly -GitArguments @('apply', '--stat', '--', $resolvedPatchPath) -AllowFailure
if ($statResult.ExitCode -ne 0) {
    Write-Fail 'Git could not parse the patch with git apply --stat.'
    $statResult.Output | ForEach-Object { Write-Host $_ }
    Write-Host "`nResult: FAILED. No files were changed." -ForegroundColor Red
    exit 1
}
$statResult.Output | ForEach-Object { Write-Host $_ }
Write-Pass 'Patch syntax is readable by Git.'

Write-Section 'Changed-path inspection'
$numstatResult = Invoke-GitReadOnly -GitArguments @('apply', '--numstat', '--', $resolvedPatchPath) -AllowFailure
if ($numstatResult.ExitCode -ne 0) {
    Write-Fail 'Could not read the patch changed-file list.'
    $numstatResult.Output | ForEach-Object { Write-Host $_ }
}
else {
    $changedPaths = @()
    foreach ($lineObject in $numstatResult.Output) {
        $line = $lineObject.ToString()
        if ([string]::IsNullOrWhiteSpace($line)) { continue }

        # numstat fields are additions<TAB>deletions<TAB>path.
        $parts = $line -split "`t", 3
        if ($parts.Count -lt 3) {
            Write-Warn "Could not parse numstat line: $line"
            continue
        }

        $path = $parts[2]
        if ($path.StartsWith('{') -and $path.Contains(' => ')) {
            Write-Warn "Rename-style path needs manual review: $path"
        }
        $changedPaths += $path
        Write-Host ("  +{0} -{1}  {2}" -f $parts[0], $parts[1], $path)
    }

    if ($changedPaths.Count -eq 0) {
        Write-Fail 'No changed paths were found in the patch.'
    }

    foreach ($path in $changedPaths) {
        $normalized = $path.Replace('\', '/')
        if ([IO.Path]::IsPathRooted($normalized) -or
            $normalized -match '(^|/)\.\.(/|$)' -or
            $normalized -match '^[A-Za-z]:') {
            Write-Fail "Patch contains a path outside the repository: $path"
        }
    }

    if ($PSBoundParameters.ContainsKey('AllowedPath')) {
        $allowed = @{}
        foreach ($item in $AllowedPath) {
            $key = $item.Replace('\', '/').TrimStart('./')
            $allowed[$key] = $true
        }

        foreach ($path in $changedPaths) {
            $key = $path.Replace('\', '/').TrimStart('./')
            if (-not $allowed.ContainsKey($key)) {
                Write-Fail "Patch modifies a path not in -AllowedPath: $path"
            }
        }
        Write-Pass 'Changed paths were checked against the supplied allow-list.'
    }
    else {
        Write-Warn 'No -AllowedPath list supplied; changed paths are displayed for manual scope review.'
    }
}

Write-Section 'Whitespace / applicability check'
$checkResult = Invoke-GitReadOnly -GitArguments @(
    'apply', '--check', '--whitespace=error-all', '--', $resolvedPatchPath
) -AllowFailure

if ($checkResult.ExitCode -eq 0) {
    Write-Pass 'git apply --check passed. The patch is applicable to the current working tree.'
}
else {
    Write-Fail 'git apply --check failed. The patch must not be applied in its current form.'
    $checkResult.Output | ForEach-Object { Write-Host $_ }
}

Write-Section 'Final result'
Write-Host "Failures : $script:FailureCount"
Write-Host "Warnings : $script:WarningCount"

if ($script:FailureCount -eq 0) {
    Write-Host 'VALIDATION PASSED. No source files were changed.' -ForegroundColor Green
    Write-Host 'You may review the patch and decide separately whether to run git apply.'
    exit 0
}

Write-Host 'VALIDATION FAILED. Do not apply this patch until the reported issues are resolved.' -ForegroundColor Red
Write-Host 'No source files were changed.'
exit 1
