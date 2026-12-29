#Requires -Version 7.4
<#
.SYNOPSIS
  Runs the mutation tests of JobSearch.Logging with Stryker.NET.
.DESCRIPTION
  Separate from check.ps1; run it when needed. Mutates only JobSearch.Logging and runs only its own tests.
  The settings are in stryker-config.json in the test project.
  Stryker writes the report to StrykerOutput in that project and prints its address at the end.
  Survived mutants do not fail the run.
  Exit code: 0 when the run completed, otherwise the exit code of the failed command.
.EXAMPLE
  ./scripts/mutation-tests-logging.ps1
#>
[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$repositoryRoot = Split-Path $PSScriptRoot

Push-Location (Join-Path $repositoryRoot 'Core/tests/JobSearch.Logging.Tests')

try {
  dotnet tool restore
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

  dotnet stryker
  exit $LASTEXITCODE
}
finally {
  Pop-Location
}
