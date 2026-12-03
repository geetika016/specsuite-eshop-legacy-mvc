#requires -Version 7
# Builds, tests, runs and probes the SpecSuite-generated app in modernized/.
# Nothing in modernized/ is edited; this only discovers and executes it.
param([string]$Root = "$PSScriptRoot/../modernized", [string]$Evidence = "$PSScriptRoot/../evidence/modern", [int]$Port = 5080)
$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force $Evidence | Out-Null
if (-not (Test-Path $Root)) { Write-Host "No modernized/ folder on this ref yet - nothing to verify."; exit 0 }
$Root = (Resolve-Path $Root).Path
$summary = [ordered]@{ root = $Root }

$projects = Get-ChildItem $Root -Recurse -Filter *.csproj -File | Where-Object FullName -notmatch '[\\/](bin|obj|\.specsmith)[\\/]'
# The generated app may hold several csproj files in one folder (e.g. verification console apps);
# pick the ASP.NET Core Web SDK project, preferring the one that is not a verification harness.
$web = $projects | Where-Object { (Get-Content $_.FullName -Raw) -match 'Sdk="Microsoft\.NET\.Sdk\.Web"' } |
  Sort-Object { $_.BaseName -match 'Verif|Test' }, { $_.FullName.Split([IO.Path]::DirectorySeparatorChar).Count } | Select-Object -First 1
$entry = Get-ChildItem $Root -Recurse -Include *.sln, *.slnx -File | Where-Object FullName -notmatch '[\\/](bin|obj)[\\/]' | Sort-Object { $_.FullName.Split([IO.Path]::DirectorySeparatorChar).Count } | Select-Object -First 1
if (-not $entry) { $entry = if ($web) { $web } else { $projects | Sort-Object { $_.FullName.Split([IO.Path]::DirectorySeparatorChar).Count } | Select-Object -First 1 } }
$summary.buildEntry = $entry.FullName.Substring($Root.Length)
Write-Host "Build entry: $($entry.FullName)"

dotnet build $entry.FullName -c Release -nologo 2>&1 | Tee-Object (Join-Path $Evidence 'modern-build.log')
$summary.buildExit = $LASTEXITCODE
$log = Get-Content (Join-Path $Evidence 'modern-build.log') -Raw
$summary.buildWarnings = ([regex]::Match($log, '(\d+) Warning\(s\)')).Groups[1].Value
$summary.buildErrors = ([regex]::Match($log, '(\d+) Error\(s\)')).Groups[1].Value

$testProjects = $projects | Where-Object { (Get-Content $_.FullName -Raw) -match 'Microsoft\.NET\.Test\.Sdk|xunit|nunit|MSTest' }
$summary.testProjects = @($testProjects | ForEach-Object { $_.FullName.Substring($Root.Length) })
if ($testProjects) {
  $testProjects | ForEach-Object { dotnet test $_.FullName -c Release --logger "trx;LogFilePrefix=$($_.BaseName)" --results-directory (Join-Path $Evidence 'tests') 2>&1 } | Tee-Object (Join-Path $Evidence 'modern-test.log')
  $summary.testExit = $LASTEXITCODE
  $tlog = Get-Content (Join-Path $Evidence 'modern-test.log') -Raw
  $m = [regex]::Matches($tlog, '(Passed|Failed)!\s+-\s+Failed:\s+(\d+),\s+Passed:\s+(\d+),\s+Skipped:\s+(\d+),\s+Total:\s+(\d+)')
  $summary.testsFailed = ($m | ForEach-Object { [int]$_.Groups[2].Value } | Measure-Object -Sum).Sum
  $summary.testsPassed = ($m | ForEach-Object { [int]$_.Groups[3].Value } | Measure-Object -Sum).Sum
}

$summary.webProject = if ($web) { $web.FullName.Substring($Root.Length) } else { $null }
if ($web -and $summary.buildExit -eq 0) {
  $env:ASPNETCORE_URLS = "http://localhost:$Port"; $env:ASPNETCORE_ENVIRONMENT = 'Development'; $env:DOTNET_ENVIRONMENT = 'Development'
  $out = Join-Path $Evidence 'modern-run.log'
  $proc = Start-Process dotnet -ArgumentList 'run', '--project', "`"$($web.FullName)`"", '-c', 'Release', '--no-build', '--urls', "http://localhost:$Port" `
    -WorkingDirectory $web.DirectoryName -RedirectStandardOutput $out -RedirectStandardError "$out.err" -PassThru
  $ok = $false
  for ($i = 0; $i -lt 40 -and -not $ok; $i++) {
    Start-Sleep 3
    if ($proc.HasExited) { break }
    try { $r = Invoke-WebRequest "http://localhost:$Port/" -SkipHttpErrorCheck -TimeoutSec 30; $ok = $r.StatusCode -lt 500; Write-Host "warm-up $i -> $($r.StatusCode)" } catch { }
  }
  $summary.started = $ok
  if ($ok) {
    (Invoke-WebRequest "http://localhost:$Port/" -SkipHttpErrorCheck).Content | Set-Content (Join-Path $Evidence 'modern-home.html')
    & "$PSScriptRoot/../tests/behavior-probe.ps1" -BaseUrl "http://localhost:$Port" -Label modern -Out (Join-Path $Evidence 'modern-probe.json')
    $probe = Get-Content (Join-Path $Evidence 'modern-probe.json') | ConvertFrom-Json
    $summary.probePassed = $probe.passed; $summary.probeTotal = $probe.total
  } else { Get-Content $out -Tail 80; Get-Content "$out.err" -Tail 80 }
  if (-not $proc.HasExited) { Stop-Process -Id $proc.Id -Force }
}
$summary | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $Evidence 'modern-summary.json')
$summary | ConvertTo-Json -Depth 4
if ($env:GITHUB_STEP_SUMMARY) {
  "## Modernized app`n``````json`n$($summary | ConvertTo-Json -Depth 4)`n``````" | Out-File -Append $env:GITHUB_STEP_SUMMARY
  if (Test-Path (Join-Path $Evidence 'modern-probe.json')) {
    (Get-Content (Join-Path $Evidence 'modern-probe.json') | ConvertFrom-Json).cases | ForEach-Object { "- $(if($_.pass){'✅'}else{'❌'}) ``$($_.id)`` $($_.description) ($($_.detail))" } | Out-File -Append $env:GITHUB_STEP_SUMMARY
  }
}
# Gate only on build/startup; generated-test and probe results are reported in the summary, not hidden.
if ($summary.buildExit -ne 0 -or ($web -and -not $summary.started)) { exit 1 }
exit 0
