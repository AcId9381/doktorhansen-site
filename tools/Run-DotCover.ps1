Param(
  [string]$Config = "$PSScriptRoot\..\dotcover-config.xml",
  [string]$Solution = "",
  [string]$OutputDir = "$PSScriptRoot\..\coverage",
  [switch]$HtmlReport
)

function Write-Info($msg) { Write-Host "[dotCover] $msg" }

$Config = [System.IO.Path]::GetFullPath($Config)
if (-not [string]::IsNullOrWhiteSpace($Solution)) {
  $Solution = [System.IO.Path]::GetFullPath($Solution)
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

$snapshot = Join-Path $OutputDir "dotCover.Snapshot.dcvr"
$reportHtml = Join-Path $OutputDir "dotCover.html"
$reportXml  = Join-Path $OutputDir "dotCover.xml"

$dotCoverExe = $env:DOTCOVER_EXE
if (-not $dotCoverExe) {
  if ($env:DOTCOVER_HOME) {
    $candidate = Join-Path $env:DOTCOVER_HOME "dotCover.exe"
    if (Test-Path $candidate) { $dotCoverExe = $candidate }
  }
}
if (-not $dotCoverExe) {
  $dotCoverExe = "dotCover.exe"
}

Write-Info "Using config: $Config"
if ($Solution) { Write-Info "Solution hint: $Solution" }
Write-Info "Snapshot: $snapshot"

$coverArgs = @("cover", "/dc=`"$Config`"", "/Output=`"$snapshot`"", "/ReturnTargetExitCode", "/AnalyzeChildProcesses=true")
Write-Info "Running: $dotCoverExe $($coverArgs -join ' ')"
& $dotCoverExe @coverArgs
$exit = $LASTEXITCODE
if ($exit -ne 0) {
  Write-Host "[dotCover] dotCover returned non-zero exit code: $exit"
  exit $exit
}

$reportArgsHtml = @("report", "/Source=`"$snapshot`"", "/ReportType=HTML", "/Output=`"$reportHtml`"")
Write-Info "Report (HTML): $dotCoverExe $($reportArgsHtml -join ' ')"
& $dotCoverExe @reportArgsHtml | Out-Null

$reportArgsXml = @("report", "/Source=`"$snapshot`"", "/ReportType=DetailedXML", "/Output=`"$reportXml`"")
Write-Info "Report (XML): $dotCoverExe $($reportArgsXml -join ' ')"
& $dotCoverExe @reportArgsXml | Out-Null

Write-Info "Done. Open: $reportHtml"
