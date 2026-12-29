#Requires -Version 7.4
<#
.SYNOPSIS
  Rebuilds the solution and the UI, runs all test suites in parallel and prints a short result.
.DESCRIPTION
  Build errors stop the check before the tests. Warnings do not, but the check still fails.
  The API build writes openapi.json, and the UI's API code is generated from it. When this changes a file, the check
  fails and leaves the new files in place, to be reviewed and committed.
  Test projects are the *.Tests.csproj files listed in the solution; the UI component tests run with them.
  Exit code: 0 when everything passed without warnings, 1 otherwise.
.PARAMETER Configuration
  Release by default, because a running API locks the Debug files.
.EXAMPLE
  ./scripts/check.ps1
.EXAMPLE
  ./scripts/check.ps1 -Configuration Debug
#>
[CmdletBinding()]
param(
  [ValidateSet('Release', 'Debug')]
  [string] $Configuration = 'Release'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$root = Split-Path $PSScriptRoot
$solution = Join-Path $root 'JobSearchificatorApps.slnx'
$uiFolder = Join-Path $root 'JobReviewer/src/JobReviewer.UI'
$angularCli = Join-Path $uiFolder 'node_modules/@angular/cli/bin/ng.js'
$orval = Join-Path $uiFolder 'node_modules/orval/dist/bin/orval.mjs'
$generatedFiles = @('JobReviewer/src/JobReviewer.Api/openapi.json', 'JobReviewer/src/JobReviewer.UI/src/app/api/api.ts')
$reportFolder = Join-Path $root 'TestResults/check'

# Runs the commands at the same time. Each one has Name, Folder, File and Arguments.
function Invoke-Parallel([object[]] $Commands) {
  $Commands | ForEach-Object -ThrottleLimit 16 -Parallel {
    $PSNativeCommandUseErrorActionPreference = $false
    $command = $_
    $arguments = $command.Arguments
    Set-Location $command.Folder
    $output = & $command.File @arguments 2>&1 | ForEach-Object { "$_" }
    [pscustomobject]@{ Name = $command.Name; ExitCode = $LASTEXITCODE; Output = @($output) }
  }
}

function Write-Section([string] $Title, [string[]] $Lines, [string] $Color) {
  Write-Host "`n$Title" -ForegroundColor $Color
  $Lines | ForEach-Object { Write-Host "  $_" }
}

# MSBuild repeats each message in its summary and once per project that reports it.
function Get-DotnetMessages([string[]] $Output, [string] $Level) {
  @($Output |
    Where-Object { $_ -match "(^|:|\s)$Level(\s+[A-Za-z]+\d+)?\s*:" } |
    ForEach-Object { ($_ -replace '\s+\[[^\]]+proj\]$', '').Trim() } |
    Select-Object -Unique)
}

# Angular prints each message as a block: a line with [WARNING] or [ERROR], then indented lines.
function Get-AngularMessages([string[]] $Output, [string] $Level) {
  $inBlock = $false

  @(foreach ($line in $Output) {
    if ($line -match '^\S') { $inBlock = $line -match "\[$Level\]" }
    if ($inBlock -and $line.Trim()) { $line }
  })
}

# Line endings are ignored: git may change them on checkout.
function Read-GeneratedFiles {
  $contents = @{}

  foreach ($file in $generatedFiles) {
    $path = Join-Path $root $file
    $contents[$file] = (Test-Path $path) ? ((Get-Content $path -Raw) -replace '\r\n', "`n") : ''
  }

  $contents
}

function Get-ErrorText([string] $Message, [string] $StackTrace) {
  $ownFrames = @($StackTrace -split '\r?\n' | Where-Object { $_ -match ' in .+:line \d+' })
  (@($Message.Trim()) + $ownFrames) -join "`n"
}

function Read-TrxReport([string] $Path) {
  $run = ([xml](Get-Content $Path -Raw)).DocumentElement
  $namespaces = @{ t = $run.NamespaceURI }
  $counters = (Select-Xml -Xml $run -XPath '//t:Counters' -Namespace $namespaces).Node

  $classNames = @{}
  Select-Xml -Xml $run -XPath '//t:UnitTest' -Namespace $namespaces | ForEach-Object {
    $classNames[$_.Node.GetAttribute('id')] = $_.Node.TestMethod.GetAttribute('className')
  }

  $results = @(Select-Xml -Xml $run -XPath '//t:UnitTestResult' -Namespace $namespaces | ForEach-Object Node)
  $failures = @($results | Where-Object { $_.GetAttribute('outcome') -notin 'Passed', 'NotExecuted' } | ForEach-Object {
    $message = Select-Xml -Xml $_ -XPath './/t:ErrorInfo/t:Message' -Namespace $namespaces
    $stackTrace = Select-Xml -Xml $_ -XPath './/t:ErrorInfo/t:StackTrace' -Namespace $namespaces
    $className = ($classNames[$_.GetAttribute('testId')] -split ',')[0] -replace '^.*\.', ''
    [pscustomobject]@{
      Test = "$className.$($_.GetAttribute('testName'))"
      Error = Get-ErrorText "$message" "$stackTrace"
    }
  })

  $total = [int] $counters.GetAttribute('total')
  $passed = [int] $counters.GetAttribute('passed')
  [pscustomobject]@{ Passed = $passed; Failed = $failures.Count; Skipped = $total - $passed - $failures.Count; Failures = $failures }
}

function Read-VitestReport([string] $Path) {
  $report = Get-Content $Path -Raw | ConvertFrom-Json
  $failures = @(foreach ($file in $report.testResults) {
    $failedTests = @($file.assertionResults | Where-Object status -eq 'failed')

    foreach ($test in $failedTests) {
      $lines = ($test.failureMessages -join "`n") -split '\r?\n' | Where-Object { $_ -notmatch '^\s+at .*(node_modules|node:|<anonymous>)' }
      [pscustomobject]@{ Test = $test.fullName; Error = $lines -join "`n" }
    }

    # A file that fails outside its tests has no failed test to report.
    if ($file.status -eq 'failed' -and -not $failedTests) {
      [pscustomobject]@{ Test = Split-Path $file.name -Leaf; Error = $file.message }
    }
  })

  [pscustomobject]@{
    Passed = $report.numPassedTests
    Failed = $failures.Count
    Skipped = $report.numPendingTests + $report.numTodoTests
    Failures = $failures
  }
}

function Invoke-Check {
  if (-not (Test-Path $angularCli) -or -not (Test-Path $orval)) {
    Write-Host "UI packages are not installed. Run: npm ci --prefix $uiFolder" -ForegroundColor Red
    return $false
  }

  $stopwatch = [Diagnostics.Stopwatch]::StartNew()
  Write-Host "Building ($Configuration)..."

  # --no-incremental: a project that is not recompiled does not repeat its warnings.
  $dotnetBuild = @{ Name = '.NET'; Folder = $root; File = 'dotnet'; Arguments = @('build', $solution, '-c', $Configuration, '--no-incremental', '--nologo', '--tl:off') }
  $generation = @{ Name = 'API code'; Folder = $uiFolder; File = 'node'; Arguments = @($orval) }
  $uiBuild = @{ Name = 'UI'; Folder = $uiFolder; File = 'node'; Arguments = @($angularCli, 'build') }

  # One after another: each step uses the files written by the previous one.
  $filesBefore = Read-GeneratedFiles
  $builds = @(foreach ($step in $dotnetBuild, $generation, $uiBuild) { Invoke-Parallel $step })
  $filesAfter = Read-GeneratedFiles

  $changedFiles = @($generatedFiles | Where-Object { $filesBefore[$_] -cne $filesAfter[$_] })

  if ($changedFiles) {
    Write-Section 'Generated files were out of date and have been updated. Review and commit them:' $changedFiles 'Red'
  }

  $warningCount = 0
  $buildFailed = $false

  foreach ($build in $builds) {
    $readMessages = $build.Name -eq 'UI' ? ${function:Get-AngularMessages} : ${function:Get-DotnetMessages}

    # Warnings of a failed build are left out: with a locked file they are ten copy retries that hide the error.
    if ($build.ExitCode -ne 0) {
      $buildFailed = $true
      $errors = @(& $readMessages $build.Output 'error')
      Write-Section "$($build.Name) build: failed" ($errors ? $errors : $build.Output) 'Red'
      continue
    }

    $warnings = @(& $readMessages $build.Output 'warning')

    if ($warnings) {
      $warningCount += $warnings.Count
      Write-Section "$($build.Name) build: warnings" $warnings 'Yellow'
    }
  }

  if ($buildFailed) {
    Write-Host "`nFAILED: build errors, tests were not run." -ForegroundColor Red
    return $false
  }

  Write-Host 'Running tests...'

  if (Test-Path $reportFolder) { Remove-Item $reportFolder -Recurse -Force }
  New-Item $reportFolder -ItemType Directory | Out-Null

  $testProjects = @(([xml](Get-Content $solution -Raw)).SelectNodes('//Project') |
    ForEach-Object { $_.GetAttribute('Path') } |
    Where-Object { $_ -like '*.Tests.csproj' })

  $suites = @(foreach ($project in $testProjects) {
    $name = Split-Path $project -LeafBase
    @{
      Name = $name; Folder = $root; File = 'dotnet'; Report = Join-Path $reportFolder "$name.trx"
      Arguments = @('test', '--project', $project, '-c', $Configuration, '--no-build', '--no-ansi', '--no-progress',
        '--report-trx', '--report-trx-filename', "$name.trx", '--results-directory', $reportFolder)
    }
  })
  $componentReport = Join-Path $reportFolder 'components.json'
  $suites += @{
    Name = 'JobReviewer.UI (component)'; Folder = $uiFolder; File = 'node'; Report = $componentReport
    Arguments = @($angularCli, 'test', '--watch=false', '--reporters=json', "--output-file=$componentReport")
  }

  $runs = Invoke-Parallel $suites
  $testsPassed = $true

  $rows = foreach ($suite in $suites) {
    $run = $runs | Where-Object Name -eq $suite.Name
    $hasReport = Test-Path $suite.Report
    $result = $null

    if ($hasReport) {
      $result = $suite.Report -like '*.trx' ? (Read-TrxReport $suite.Report) : (Read-VitestReport $suite.Report)

      foreach ($failure in $result.Failures) {
        Write-Section "$($suite.Name): $($failure.Test)" ($failure.Error -split '\r?\n') 'Red'
      }
    }

    # The suite failed for a reason that is not a failed test, for example it crashed or found no tests.
    $failedOutsideTests = -not $hasReport -or ($run.ExitCode -ne 0 -and $result.Failed -eq 0)

    if ($failedOutsideTests) {
      Write-Section "$($suite.Name): failed with exit code $($run.ExitCode)" $run.Output 'Red'
    }

    $suitePassed = $run.ExitCode -eq 0 -and $hasReport -and $result.Failed -eq 0
    if (-not $suitePassed) { $testsPassed = $false }

    [pscustomobject]@{
      Suite = $suite.Name
      Passed = $hasReport ? $result.Passed : '-'
      Failed = $hasReport ? $result.Failed : '-'
      Skipped = $hasReport ? $result.Skipped : '-'
      Result = $suitePassed ? 'ok' : 'FAILED'
    }
  }

  Write-Host ($rows | Format-Table -AutoSize | Out-String).TrimEnd()

  $seconds = [int] $stopwatch.Elapsed.TotalSeconds
  $checkPassed = $testsPassed -and $warningCount -eq 0 -and -not $changedFiles

  if ($checkPassed) {
    Write-Host "`nPASSED in $seconds s" -ForegroundColor Green
  }
  else {
    $reasons = @(
      if (-not $testsPassed) { 'tests failed' }
      if ($warningCount -gt 0) { 'build warnings' }
      if ($changedFiles) { 'generated files were out of date' }
    )
    Write-Host "`nFAILED in $seconds s: $($reasons -join ', ')" -ForegroundColor Red
  }

  return $checkPassed
}

# The tools print UTF-8 and, in this mode, English messages without colors.
$previousEncoding = [Console]::OutputEncoding
$previousVariables = @{}
$variables = @{ NO_COLOR = '1'; NG_CLI_ANALYTICS = 'false'; DOTNET_CLI_UI_LANGUAGE = 'en' }

try {
  [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
  foreach ($name in $variables.Keys) {
    $previousVariables[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $variables[$name])
  }

  $passed = Invoke-Check
}
finally {
  [Console]::OutputEncoding = $previousEncoding
  foreach ($name in $previousVariables.Keys) {
    [Environment]::SetEnvironmentVariable($name, $previousVariables[$name])
  }
}

exit ($passed ? 0 : 1)
