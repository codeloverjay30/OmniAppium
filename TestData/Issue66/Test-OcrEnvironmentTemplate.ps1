#Requires -Version 7.2
<#
.SYNOPSIS
Checks the two Python paths in the shared OCR environment template without printing local values.
.EXAMPLE
./TestData/Issue66/Test-OcrEnvironmentTemplate.ps1 -Source Index
.EXAMPLE
./TestData/Issue66/Test-OcrEnvironmentTemplate.ps1 -Source Head
.EXAMPLE
./TestData/Issue66/Test-OcrEnvironmentTemplate.ps1 -Source Worktree
#>
param(
    [ValidateSet('Index', 'Head', 'Worktree')]
    [string] $Source = 'Index'
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '../..')
$file = 'OmniAppiumDemo/ocr.environment.config.json5'
if ($Source -eq 'Worktree') {
    $content = Get-Content -LiteralPath (Join-Path $root $file) -Raw -Encoding utf8
} else {
    $revision = if ($Source -eq 'Head') { "HEAD:$file" } else { ":$file" }
    $content = (git -C $root show $revision) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw "Cannot read $file from $Source." }
}

# Check each occurrence so duplicate keys cannot hide a local value.
function Get-UniqueProperty([System.Text.Json.JsonElement] $Object, [string] $Name) {
    $fields = @($Object.EnumerateObject() | Where-Object Name -eq $Name)
    if ($fields.Count -ne 1) { throw "Expected one $Name property in $file ($Source)." }
    return $fields[0].Value
}

$options = [System.Text.Json.JsonDocumentOptions]@{
    AllowTrailingCommas = $true
    CommentHandling = 'Skip'
}
try {
    $document = [System.Text.Json.JsonDocument]::Parse([string]$content, $options)
} catch {
    throw "Cannot parse $file ($Source). Use a JSON template with quoted keys."
}
try {
    $python = Get-UniqueProperty $document.RootElement 'Python'
    $expected = @{
        Executable = 'C:/path/to/python.exe'
        BridgeScript = 'C:/path/to/issue59_paddleocr_bridge_rescan.py'
    }
    foreach ($name in $expected.Keys) {
        $value = Get-UniqueProperty $python $name
        if ($value.ValueKind -ne 'String' -or $value.GetString() -cne $expected[$name]) {
            throw "Restore the Python.$name placeholder in $file ($Source) before committing."
        }
    }
    "PASS $Source $file (Python.Executable, Python.BridgeScript)"
} finally {
    $document.Dispose()
}
