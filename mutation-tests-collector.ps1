#Requires -Version 7.4
<#
.SYNOPSIS
  Placeholder for the mutation tests of JobCollector, which has no code yet.
.DESCRIPTION
  Will mutate only the Collector and run only its tests.
  Exit code: always 1, so that a run without tests does not look successful.
.EXAMPLE
  ./mutation-tests-collector.ps1
#>
[CmdletBinding()]
param()

Write-Host 'JobCollector has no mutation tests yet.' -ForegroundColor Yellow
exit 1
