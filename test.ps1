param([switch]$Integration, [switch]$Memory)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
& (Join-Path $PSScriptRoot 'compile.ps1')

$executable = Join-Path $PSScriptRoot 'dist\MM3D OG-Shader.exe'
$resultsDirectory = Join-Path $PSScriptRoot 'build\test-results'
[void](New-Item -ItemType Directory -Path $resultsDirectory -Force)
$cases = @(
    @{ Argument = '--test-editing'; Report = 'editing-test.txt' },
    @{ Argument = '--test-configuration'; Report = 'configuration-test.txt' },
    @{ Argument = '--test-resources'; Report = 'resource-test.txt' },
    @{ Argument = '--test-language'; Report = 'language-test.txt' },
    @{ Argument = '--test-theme'; Report = 'theme-test.txt' }
)
if ($Memory) {
    $cases += @{ Argument = '--test-large-editing'; Report = 'large-editing-test.txt' }
    $cases += @{ Argument = '--test-memory'; Report = 'memory-test.csv' }
}
if ($Integration) {
    $cases += @{ Argument = '--test-ui'; Report = 'ui-test.txt' }
    $cases += @{ Argument = '--test'; Report = 'test.txt' }
}
foreach ($case in $cases) {
    $report = Join-Path $resultsDirectory $case.Report
    $errorReport = Join-Path $resultsDirectory 'error.txt'
    foreach ($previous in @($report, $errorReport)) {
        if (Test-Path -LiteralPath $previous) { Remove-Item -LiteralPath $previous }
    }
    $process = Start-Process -FilePath $executable -ArgumentList $case.Argument `
        -WorkingDirectory $resultsDirectory -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $errorReport) { Get-Content -LiteralPath $errorReport | Write-Host }
        throw "Tests failed: $($case.Argument) (exit $($process.ExitCode))."
    }
    if (-not (Test-Path -LiteralPath $report)) { throw "Test report missing: $report" }
    Get-Content -LiteralPath $report | Write-Host
}
