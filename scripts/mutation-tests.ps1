#Requires -Version 7.4
<#
.SYNOPSIS
  Runs the mutation tests of one C# project with Stryker.NET, and lists the mutants that survived.
.DESCRIPTION
  Separate from check.ps1; run it when needed. Takes about 3 minutes for Api, 4 for Data, and less for the others.
  Data mutates only JobSearch.Data, but runs its own tests and those of every app that uses it.
  Collector does not run JobCollector.UI.Tests, which open a browser, so the browser code is not mutated.
  The settings are in stryker-config.json in the folder of the run, listed below. The report is in StrykerOutput in that folder.
  Survived mutants do not fail the run.
  Exit code: 0 when the run completed, otherwise the exit code of the failed command.
.PARAMETER Project
  The project to mutate.
.PARAMETER File
  Name of the only file to mutate, for example after adding a test. Without it, the whole project is mutated.
.EXAMPLE
  ./scripts/mutation-tests.ps1 Api
.EXAMPLE
  ./scripts/mutation-tests.ps1 Api -File JobsQuery.cs
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory, Position = 0)]
  [ValidateSet('Api', 'Collector', 'Data', 'Evaluator', 'Logging')]
  [string] $Project,

  [string] $File
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$runFolders = @{
  Api       = 'JobReviewer/tests/JobReviewer.Api.Tests'
  Collector = 'JobCollector/tests/JobCollector.Tests'
  Data      = 'Core/src/JobSearch.Data'
  Evaluator = 'JobEvaluator/tests/JobEvaluator.Tests'
  Logging   = 'Core/tests/JobSearch.Logging.Tests'
}

function Show-RemainingMutants([string] $reportFile) {
  $report = Get-Content $reportFile -Raw | ConvertFrom-Json -AsHashtable -Depth 100
  $remaining = 0
  $testedMutants = $report.files.Values.mutants | Where-Object { $_.status -notin 'Ignored', 'CompileError' }

  if (-not $testedMutants) { throw "No mutant was tested. $($File ? "Either '$File' does not exist in the project, or it has no code to mutate." : '')" }

  foreach ($path in $report.files.Keys | Sort-Object) {
    $lines = $report.files[$path].source -split '\r?\n'

    foreach ($mutant in $report.files[$path].mutants | Where-Object { $_.status -in 'Survived', 'NoCoverage' }) {
      $line = $mutant.location.start.line
      "$($mutant.status): $(Split-Path $path -Leaf):$line  $($lines[$line - 1].Trim())"
      "    mutant: $($mutant.replacement -replace '\s+', ' ')"
      $remaining++
    }
  }

  "$remaining mutants survived or have no coverage."
}

$repositoryRoot = Split-Path $PSScriptRoot
$runFolder = Join-Path $repositoryRoot $runFolders[$Project]

# During a mutation run the API tests do not remove their databases, because several test processes use the folder.
if ($Project -in 'Api', 'Data') {
  $testDatabases = Join-Path $repositoryRoot 'JobReviewer/tests/JobReviewer.Api.Tests/bin/Release/*/TestDatabases'
  if (Test-Path $testDatabases) { Remove-Item $testDatabases -Recurse -Force }
}

Push-Location $runFolder

try {
  dotnet tool restore
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

  $fileOptions = $File ? @('--mutate', "**/$File") : @()
  $startTime = Get-Date
  dotnet stryker @fileOptions
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

  $reportFile = Get-ChildItem 'StrykerOutput/*/reports/mutation-report.json' |
    Where-Object LastWriteTime -ge $startTime | Sort-Object LastWriteTime | Select-Object -Last 1

  if (-not $reportFile) { throw 'Stryker wrote no report.' }

  Show-RemainingMutants $reportFile.FullName
}
finally {
  Pop-Location
}
