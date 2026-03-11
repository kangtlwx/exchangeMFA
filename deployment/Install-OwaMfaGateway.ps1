param(
  [Parameter(Mandatory = $true)]
  [string]$SiteName,
  [Parameter(Mandatory = $true)]
  [string]$GatewayPath,
  [Parameter(Mandatory = $true)]
  [string]$OwaBackendUrl
)

Import-Module WebAdministration

if (-not (Test-Path "IIS:\Sites\$SiteName")) {
  throw "IIS site $SiteName does not exist"
}

Write-Host "[1/4] Ensure ASP.NET Core Hosting Bundle installed..."
Write-Host "请手工安装 dotnet-hosting-8.0.x-win.exe"

Write-Host "[2/4] Create application pool and app..."
if (-not (Test-Path "IIS:\AppPools\OwaMfaPool")) {
  New-WebAppPool -Name "OwaMfaPool" | Out-Null
}
Set-ItemProperty "IIS:\AppPools\OwaMfaPool" -Name managedRuntimeVersion -Value ""

if (-not (Test-Path "IIS:\Sites\$SiteName\OwaMfa")) {
  New-WebApplication -Site $SiteName -Name "OwaMfa" -PhysicalPath $GatewayPath -ApplicationPool "OwaMfaPool" | Out-Null
}

Write-Host "[3/4] Configure reverse proxy target in appsettings.json..."
$config = Join-Path $GatewayPath "appsettings.json"
if (-not (Test-Path $config)) {
  Copy-Item (Join-Path $GatewayPath "appsettings.sample.json") $config
}
(Get-Content $config -Raw).Replace("https://exchange.internal.local/", $OwaBackendUrl) | Set-Content $config -Encoding UTF8

Write-Host "[4/4] URL Rewrite recommendations: block direct /owa on internet and expose only /OwaMfa/owa"
Write-Host "安装完成，请重启 IIS: iisreset"
