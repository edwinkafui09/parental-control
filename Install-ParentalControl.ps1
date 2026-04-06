#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Installs or uninstalls the ParentalControl Windows Service.

.PARAMETER Action
    Install  - Publishes the service binary and registers it with Windows.
    Uninstall - Removes the Windows service and cleans up the hosts file.

.EXAMPLE
    .\Install-ParentalControl.ps1 -Action Install
    .\Install-ParentalControl.ps1 -Action Uninstall
#>
param(
    [ValidateSet('Install','Uninstall')]
    [string]$Action = 'Install'
)

$ErrorActionPreference = 'Stop'

$ServiceName  = 'ParentalControlService'
$DisplayName  = 'Parental Control Service'
$Description  = 'Multi-layered content filtering service for parental controls.'
$InstallDir   = 'C:\Program Files\ParentalControl'
$ServiceExe   = Join-Path $InstallDir 'ParentalControlService.exe'

function Install-Service {
    Write-Host "Building ParentalControl service..." -ForegroundColor Cyan
    $scriptDir = Split-Path -Parent $MyInvocation.ScriptName
    $svcProject = Join-Path $scriptDir 'src\ParentalControlService\ParentalControlService.csproj'
    dotnet publish "$svcProject" -c Release -r win-x64 --self-contained true -o "$InstallDir"

    if ($LASTEXITCODE -ne 0) { throw "Build/publish failed with exit code $LASTEXITCODE" }

    Write-Host "Registering Windows Service..." -ForegroundColor Cyan
    $existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host "Stopping existing service..." -ForegroundColor Yellow
        Stop-Service $ServiceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $ServiceName | Out-Null
        Start-Sleep -Seconds 2
    }

    New-Service -Name $ServiceName `
                -DisplayName $DisplayName `
                -Description $Description `
                -BinaryPathName "`"$ServiceExe`"" `
                -StartupType Automatic | Out-Null

    Start-Service $ServiceName
    Write-Host "✅ Service '$ServiceName' installed and started." -ForegroundColor Green
    Write-Host "   Install directory: $InstallDir"
}

function Uninstall-Service {
    Write-Host "Stopping and removing '$ServiceName'..." -ForegroundColor Cyan
    $svc = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($svc) {
        Stop-Service $ServiceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $ServiceName | Out-Null
    }

    # Clean up hosts file
    $hostsPath = "$env:SystemRoot\System32\drivers\etc\hosts"
    if (Test-Path $hostsPath) {
        $content = Get-Content $hostsPath -Raw
        $start   = '# === ParentalControl BEGIN ==='
        $end     = '# === ParentalControl END ==='
        $pattern = "(?s)`n?$([regex]::Escape($start)).*?$([regex]::Escape($end))`n?"
        $cleaned = $content -replace $pattern, ''
        Set-Content $hostsPath $cleaned -Encoding UTF8
        Write-Host "Hosts file cleaned." -ForegroundColor Green
    }

    if (Test-Path $InstallDir) {
        Remove-Item $InstallDir -Recurse -Force
        Write-Host "Install directory removed." -ForegroundColor Green
    }

    Write-Host "✅ ParentalControl Service uninstalled." -ForegroundColor Green
}

switch ($Action) {
    'Install'   { Install-Service   }
    'Uninstall' { Uninstall-Service }
}
