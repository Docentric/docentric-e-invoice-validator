#!/usr/bin/env pwsh

<#
.SYNOPSIS
    Runs the end-to-end tests of the web UI.
.DESCRIPTION
    Installs the npm packages and the Playwright browsers when they are missing, builds and starts the server, and
    runs the tests. The exit code is 0 when all tests pass.
.PARAMETER Browser
    The browser for the tests. The default is all browsers.
.PARAMETER Grep
    Runs only the scenarios with this text in the name. The text is a regular expression.
.PARAMETER RecordAll
    Keeps the screenshot, video and trace of each scenario. Without this parameter, only failed scenarios have them.
.PARAMETER Ui
    Opens the Playwright UI mode, where you can run single scenarios and look at each step.
.PARAMETER Report
    Opens the report of the last run and does not run tests.
.EXAMPLE
    ./webui-e2e-tests.ps1
.EXAMPLE
    ./webui-e2e-tests.ps1 -Browser chrome -Grep "Valid PDF"
.EXAMPLE
    ./webui-e2e-tests.ps1 -Browser chrome -RecordAll
.EXAMPLE
    ./webui-e2e-tests.ps1 -Ui
#>
[CmdletBinding(DefaultParameterSetName = 'Run')]
param(
    [Parameter(ParameterSetName = 'Run')]
    [ValidateSet('all', 'chrome', 'edge', 'firefox')]
    [string] $Browser = 'all',

    [Parameter(ParameterSetName = 'Run')]
    [string] $Grep,

    [Parameter(ParameterSetName = 'Run')]
    [switch] $RecordAll,

    [Parameter(ParameterSetName = 'Ui', Mandatory = $true)]
    [switch] $Ui,

    [Parameter(ParameterSetName = 'Report', Mandatory = $true)]
    [switch] $Report
)

$ErrorActionPreference = 'Stop'

function Assert-ExitCode([string] $Step) {
    if ($LASTEXITCODE -ne 0) { throw "$Step failed with the exit code $LASTEXITCODE." }
}

foreach ($tool in 'node', 'npm', 'dotnet', 'java') {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        throw "The command '$tool' was not found. See the prerequisites in README.md."
    }
}

$previousRecordAll = $env:E2E_RECORD_ALL
Push-Location (Join-Path $PSScriptRoot 'WebUI.E2E.Tests')
try {
    if ($Report) {
        npx playwright show-report
        return
    }

    # npm writes this file at the end of an installation
    $installed = Get-Item 'node_modules/.package-lock.json' -Force -ErrorAction SilentlyContinue
    if (-not $installed -or $installed.LastWriteTime -lt (Get-Item 'package-lock.json').LastWriteTime) {
        npm ci
        Assert-ExitCode 'npm ci'
    }

    # This command does nothing when the browsers are up to date
    npx playwright install firefox ffmpeg
    Assert-ExitCode 'The installation of the Playwright browsers'

    if ($Ui) {
        npm run ui
        exit $LASTEXITCODE
    }

    npx bddgen
    Assert-ExitCode 'The generation of the tests'

    $options = @()
    if ($Browser -ne 'all') { $options += "--project=$Browser" }
    if ($Grep) { $options += "--grep=$Grep" }
    # playwright.config.ts reads this variable
    if ($RecordAll) { $env:E2E_RECORD_ALL = '1' }
    npx playwright test @options
    exit $LASTEXITCODE
}
finally {
    $env:E2E_RECORD_ALL = $previousRecordAll
    Pop-Location
}
