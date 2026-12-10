param([string]$Only = '')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$player = (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Builds/Windows') -Filter '*.exe' | Where-Object Name -NotLike 'UnityCrash*' | Select-Object -First 1).FullName
if (-not (Test-Path -LiteralPath $player)) { throw "Build the Windows player first: $player" }
$cases = @(
    @('p0a','-arenaP0ATest','p0a-runtime-result.json'),
    @('soak','-arenaP0ASoak','p0a-soak-result.json'),
    @('runtime','-arenaSmokeTest','smoke-result.json'),
    @('wall','-arenaV11Test','v11-smoke-result.json'),
    @('visual','-arenaVisualTest','visual-runtime-result.json'),
    @('camera','-arenaCameraTest','camera-runtime-result.json'),
    @('paper','-arenaPaperTest','paper-runtime-result.json'),
    @('comedy','-arenaComedyTest','comedy-runtime-result.json')
)
$summary = @()
foreach ($case in $cases) {
    if ($Only -and $case[0] -ne $Only) { continue }
    $output = Join-Path $projectRoot ('Artifacts/p0a-validation/' + $case[0])
    New-Item -ItemType Directory -Path $output -Force | Out-Null
    $arguments = '-batchmode -screen-width 1440 -screen-height 900 ' + $case[1] + ' "' + $output + '" -logFile "' + (Join-Path $output 'player.log') + '"'
    $process = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (-not $process.WaitForExit(240000)) { Stop-Process -Id $process.Id; throw "Timed out: $($case[0])" }
    $reportPath = Join-Path $output $case[2]
    if (-not (Test-Path -LiteralPath $reportPath)) { throw "Missing report: $reportPath, exit=$($process.ExitCode)" }
    $report = Get-Content -LiteralPath $reportPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $summary += [pscustomobject]@{suite=$case[0];passed=$report.passed;checks=$report.checks.Count;error=$report.error}
    $summary | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $projectRoot 'Artifacts/p0a-validation/summary.json') -Encoding UTF8
    if (-not $report.passed) { throw "$($case[0]): $($report.error)" }
}
$summary | Format-Table -AutoSize
