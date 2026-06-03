# IIS 400 Bad Request - Quick Fix Summary

## The Problem
You're getting HTTP 400 Bad Request when uploading files to IIS, but it works fine locally in development.

## The Root Cause
IIS has default request size limits that are **much smaller** than your ASP.NET Core Kestrel configuration.

---

## The Solution (3 Steps)

### STEP 1: Update web.config
Your updated `web.config` now includes:
```xml
<requestLimits maxAllowedContentLength="1073741824" />  <!-- 1 GB -->
<httpRuntime maxRequestLength="1048576" executionTimeout="3600" />
```

### STEP 2: Republish to IIS
```powershell
dotnet publish -c Release
# Copy files to your IIS site directory
```

**CRITICAL:** Make sure `web.config` is in your site root directory.

### STEP 3: Restart IIS App Pool

**PowerShell (as Admin):**
```powershell
Restart-WebAppPool -Name "CSO_MVC"
```

**OR Command Prompt (as Admin):**
```cmd
appcmd recycle apppool /apppool.name:CSO_MVC
```

---

## Verify It Worked

### Option A: Test Upload
1. Go to `https://dev2.christopherstewart.com/Uploads/ONSales`
2. Try uploading a file
3. If it works → ✓ Fixed!

### Option B: Check Diagnostic Page
1. Go to `https://dev2.christopherstewart.com/Uploads/DiagnosticInfo`
2. Should return JSON with server configuration
3. If you get a valid response → Configuration is loaded

---

## If Still Not Working

### Quick Checklist
- [ ] `web.config` is in the site root directory on IIS
- [ ] App pool has been restarted (wait 10 seconds after restart)
- [ ] You're testing with HTTPS (not HTTP)
- [ ] Firewall/WAF isn't blocking large requests
- [ ] You're not behind a proxy with smaller limits

### Get More Details

#### Check IIS Logs
```
C:\inetpub\logs\LogFiles\W3SVC1\
```
Look for POST requests to `/Uploads/UploadONSales` with status 400

#### Check Event Viewer
1. Press `Win + R`
2. Type `eventvwr.msc`
3. Go to **Windows Logs → Application**
4. Look for IIS or ASP.NET errors around upload time

#### Run Diagnostic Script
```powershell
# On your IIS server (as Admin)
C:\Path\To\IIS-Check.ps1
```

---

## File Changes Made

| File | Change |
|------|--------|
| `web.config` | ✓ Created with proper IIS upload limits |
| `Program.cs` | ✓ Added middleware logging for diagnostics |
| `Uploads.cs` | ✓ Added DiagnosticInfo endpoint + logging |
| `IIS-Check.ps1` | ✓ Created for PowerShell verification |
| `IIS_DEBUGGING_GUIDE.md` | ✓ Created - full troubleshooting guide |
| `IIS_MANAGER_GUI_STEPS.md` | ✓ Created - GUI configuration steps |

---

## Key Settings Reference

| Setting | Value | Location |
|---------|-------|----------|
| **Max Upload Size** | 1 GB (1073741824 bytes) | web.config / `maxAllowedContentLength` |
| **Max Request Size** | 1 GB (1048576 KB) | web.config / `httpRuntime.maxRequestLength` |
| **Timeout** | 3600 seconds (1 hour) | web.config / `httpRuntime.executionTimeout` |
| **Max URL Length** | 10240 bytes | web.config / `requestLimits.maxUrl` |

---

## Next Steps

1. **Republish** your application
2. **Restart** the app pool
3. **Test** with a small file first (to isolate issues)
4. **Check logs** if still getting 400 error
5. **Run diagnostic script** to verify configuration

---

## Common HTTP 400 Reasons

| Symptom | Likely Cause | Solution |
|---------|-------------|----------|
| File uploads always fail | Request size limit | Check `maxAllowedContentLength` |
| Large files fail, small OK | Size limit too small | Increase limits in web.config |
| Immediate 400 no delay | Configuration error | Check web.config syntax |
| 400 after 30+ seconds | Timeout | Increase `executionTimeout` |
| No console logs | Request rejected before app | Check IIS/middleware |

---

## Support

If still not working after these steps:

1. Share the exact error response from browser DevTools
2. Share relevant lines from IIS logs (redact sensitive data)
3. Confirm file size you're trying to upload
4. Confirm server is running IIS (not something else)
