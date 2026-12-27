param([ValidatePattern('^\d+\.\d+(\.\d+)?$')][string]$Version = '2.1.1')

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
& (Join-Path $PSScriptRoot 'compile.ps1')

$staging = Join-Path $PSScriptRoot ("build\release\v$Version-" + [Guid]::NewGuid().ToString('N'))
$output = Join-Path $PSScriptRoot "dist\MM3D.OG-Shader.v$Version.zip"
[void](New-Item -ItemType Directory -Path $staging -Force)
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'dist\MM3D OG-Shader.exe') `
    -Destination (Join-Path $staging "MM3D OG-Shader v$Version.exe") -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'release\Leeme-Readme.txt') -Destination $staging -Force
[void](New-Item -ItemType Directory -Path (Join-Path $staging 'licenses') -Force)
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses\ReShade-LICENSE.txt') `
    -Destination (Join-Path $staging 'licenses\ReShade-LICENSE.txt') -Force
foreach ($notice in @('LICENSE', 'THIRD_PARTY.md', 'THIRD_PARTY.en.md', 'Soska.txt')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $notice) -Destination $staging -Force
}
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output }
[System.IO.Compression.ZipFile]::CreateFromDirectory($staging, $output)
$hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText("$output.sha256", "$hash  $([System.IO.Path]::GetFileName($output))`n")
Write-Host "Release package: $output"
