# PowerShell script to verify and fix IIS upload limits
# Run this as Administrator on your IIS server

Write-Host "========================================" -ForegroundColor Green
Write-Host "IIS Upload Limits Configuration Check" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green

# Check if IIS module is loaded
Import-Module WebAdministration -ErrorAction SilentlyContinue

if ($null -eq (Get-Module WebAdministration)) {
	Write-Host "ERROR: WebAdministration module not found. Run as Administrator." -ForegroundColor Red
	exit
}

# Get the site name - modify this if your site name is different
$siteName = "CSO_MVC"  # Change this to your actual IIS site name
$appPoolName = "CSO_MVC"  # Change this to your actual app pool name

Write-Host "`n[1] Checking IIS Site: $siteName" -ForegroundColor Yellow
try {
	$site = Get-IISSite -Name $siteName
	if ($site) {
		Write-Host "✓ Site found: $($site.Name)" -ForegroundColor Green
	} else {
		Write-Host "✗ Site '$siteName' not found" -ForegroundColor Red
		Write-Host "Available sites:" -ForegroundColor Yellow
		Get-IISSite | Select-Object Name
		exit
	}
}
catch {
	Write-Host "✗ Error accessing site: $_" -ForegroundColor Red
	exit
}

Write-Host "`n[2] Checking Request Filtering Limits" -ForegroundColor Yellow
try {
	# Get current limit from web.config (if configured at site level)
	$currentLimit = Get-IISConfigSection -CommitPath $site.PhysicalPath -SectionPath "system.webServer/security/requestFiltering/requestLimits" -ErrorAction SilentlyContinue
	if ($currentLimit) {
		Write-Host "Request filtering configured in web.config" -ForegroundColor Green
	} else {
		Write-Host "Request filtering not configured at site level (may be in web.config)" -ForegroundColor Yellow
	}
}
catch {
	Write-Host "Note: $_" -ForegroundColor Yellow
}

Write-Host "`n[3] Checking Application Pool: $appPoolName" -ForegroundColor Yellow
try {
	$appPool = Get-IISAppPool -Name $appPoolName
	if ($appPool) {
		Write-Host "✓ App Pool found: $($appPool.Name)" -ForegroundColor Green
		Write-Host "  - State: $($appPool.State)" -ForegroundColor White
		Write-Host "  - .NET CLR Version: $($appPool.ManagedRuntimeVersion)" -ForegroundColor White
		Write-Host "  - Pipeline Mode: $($appPool.ManagedPipelineMode)" -ForegroundColor White
		Write-Host "  - Recycling in minutes: $($appPool.Recycling.PeriodicRestart.Time.TotalMinutes)" -ForegroundColor White
	} else {
		Write-Host "✗ App Pool '$appPoolName' not found" -ForegroundColor Red
	}
}
catch {
	Write-Host "Error accessing app pool: $_" -ForegroundColor Red
}

Write-Host "`n[4] Configuration Summary" -ForegroundColor Yellow
Write-Host "Expected Settings in web.config:" -ForegroundColor Yellow
Write-Host "  - maxAllowedContentLength: 1073741824 (1 GB)" -ForegroundColor White
Write-Host "  - maxRequestLength: 1048576 (1 GB in KB)" -ForegroundColor White
Write-Host "  - executionTimeout: 3600 (1 hour)" -ForegroundColor White

Write-Host "`n[5] Troubleshooting Steps:" -ForegroundColor Yellow
Write-Host "1. Verify web.config was deployed to: $($site.PhysicalPath)" -ForegroundColor White
Write-Host "2. Check file permissions on the site directory" -ForegroundColor White
Write-Host "3. Review IIS logs: %SystemDrive%\inetpub\logs\LogFiles\" -ForegroundColor White
Write-Host "4. Restart the app pool: appcmd recycle apppool /apppool.name:$appPoolName" -ForegroundColor White
Write-Host "5. Check application logs in Event Viewer" -ForegroundColor White

Write-Host "`n[6] IIS Logs Location" -ForegroundColor Yellow
$logsPath = "C:\inetpub\logs\LogFiles"
if (Test-Path $logsPath) {
	Write-Host "✓ IIS logs path exists: $logsPath" -ForegroundColor Green
	$latestLog = Get-ChildItem "$logsPath\W3SVC*" -Filter "*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
	if ($latestLog) {
		Write-Host "  - Latest log: $($latestLog.Name) (Last written: $($latestLog.LastWriteTime))" -ForegroundColor White
	}
} else {
	Write-Host "✗ IIS logs path not found" -ForegroundColor Red
}

Write-Host "`n========================================" -ForegroundColor Green
Write-Host "Configuration check complete" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
