$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework 4.x compiler is required.'
}

$buildDirectory = Join-Path $PSScriptRoot 'build'
$outputDirectory = Join-Path $PSScriptRoot 'dist'
$payload = Join-Path $PSScriptRoot 'data.zip'
$resources = Join-Path $buildDirectory 'resources.zip'
$executable = Join-Path $outputDirectory 'MM3D OG-Shader.exe'
if (-not (Test-Path -LiteralPath $payload)) {
    throw 'data.zip is missing. Restore the resource bundle from this repository.'
}

[void](New-Item -ItemType Directory -Path $buildDirectory -Force)
[void](New-Item -ItemType Directory -Path $outputDirectory -Force)
Copy-Item -LiteralPath $payload -Destination $resources -Force

# Refresh the editable UI resources without changing the original asset bundle.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($resources, [System.IO.Compression.ZipArchiveMode]::Update)
try {
    foreach ($name in @('languages.txt', 'window.xaml')) {
        $entry = $archive.GetEntry($name)
        if ($null -ne $entry) { $entry.Delete() }
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, (Join-Path $PSScriptRoot $name), $name,
            [System.IO.Compression.CompressionLevel]::Optimal)
    }
}
finally {
    $archive.Dispose()
}

$arguments = @(
    '/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize+',
    "/win32icon:$(Join-Path $PSScriptRoot 'app.ico')",
    "/out:$executable", "/resource:$resources,data",
    '/r:System.IO.Compression.dll', '/r:System.Xaml.dll',
    "/r:$(Join-Path $framework 'WPF\WindowsBase.dll')",
    "/r:$(Join-Path $framework 'WPF\PresentationFramework.dll')",
    "/r:$(Join-Path $framework 'WPF\PresentationCore.dll')"
)
$sources = @('App.cs', 'Engine.cs', 'IniEditor.cs', 'IniLookup.cs', 'GameActivity.cs', 'Theme.cs', 'ThemeIcon.cs', 'Tests.cs', 'MemoryTests.cs', 'ConfigurationTests.cs', 'EditingTests.cs', 'AssemblyInfo.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler @arguments @sources
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host "Build completed: $executable"
