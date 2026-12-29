#Requires -Version 7.4
<#
.SYNOPSIS
  Runs the mutation tests of JobSearch.Data with Stryker.NET. Takes about 2 minutes.
.DESCRIPTION
  Separate from check.ps1; run it when needed. Mutates only JobSearch.Data, but runs its own tests and
  those of every app that uses it. The settings, with the list of test projects, are in stryker-config.json in the project.
  Stryker writes the report to StrykerOutput in that project and prints its address at the end.
  Survived mutants do not fail the run.
  Exit code: 0 when the run completed, otherwise the exit code of the failed command.
.EXAMPLE
  ./scripts/mutation-tests-data.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$repositoryRoot = Split-Path $PSScriptRoot
$project = Join-Path $repositoryRoot 'Core/src/JobSearch.Data'
$testDatabases = Join-Path $repositoryRoot 'JobReviewer/tests/JobReviewer.Api.Tests/bin/Release/*/TestDatabases'

# During a mutation run the tests do not remove databases, because several test processes use the folder.
if (Test-Path $testDatabases) { Remove-Item $testDatabases -Recurse -Force }

Push-Location $project

try {
  dotnet tool restore
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

  dotnet stryker
  exit $LASTEXITCODE
}
finally {
  Pop-Location
}
