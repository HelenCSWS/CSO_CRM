# IIS Upload Issues - Debugging Guide

## Quick Fix for 400 Bad Request on IIS

### Step 1: Rebuild and Republish
```powershell
cd D:\MVCPractice\CSO_CRM\CSO_CRM\CSO_CRM
dotnet publish -c Release
```

Copy the published files to your IIS server (the **web.config** is critical).

### Step 2: Verify web.config is in Place

On your **IIS server**, check that `web.config` exists in the site directory with these settings:

```xml
<requestLimits maxAllowedContentLength="1073741824" maxUrl="10240" maxQueryString="2048" />
<httpRuntime maxRequestLength="1048576" executionTimeout="3600" />
```

The key value is **`maxAllowedContentLength="1073741824"`** (1 GB in bytes)

### Step 3: Run IIS Configuration Check Script

Run this on your IIS server as **Administrator**:

```powershell
# Download or copy the IIS-Check.ps1 script and run:
C:\Scripts\IIS-Check.ps1
```

This will verify your configuration.

### Step 4: Restart IIS Application Pool

If configuration looks correct, restart the app pool:

```powershell
# Command Prompt (as Administrator):
appcmd recycle apppool /apppool.name:CSO_MVC

# OR PowerShell (as Administrator):
Restart-WebAppPool -Name "CSO_MVC"
```

### Step 5: Check IIS Logs for Detailed Error

On your IIS server, check the detailed logs:

**Path:** `C:\inetpub\logs\LogFiles\W3SVC1` (or W3SVC2, depending on your site ID)

Look for entries with:
- Method: `POST`
- cs-uri-stem: `/Uploads/UploadONSales`
- sc-status: `400`
- sc-bytes: Check the response size

**What to look for:**
- If **sc-bytes is very small** (< 500), it's likely a configuration issue
- If **cs-bytes is large and sc-bytes is small**, the upload was rejected before processing

### Step 6: Enable IIS Failed Request Tracing

For detailed debugging on IIS:

1. In **IIS Manager**, select your site
2. Click **Failed Request Tracing** (double-click to install if needed)
3. Right-click site → **Edit Failed Request Tracing Settings**
4. Set to trace all content
5. Right-click site → **Add Failed Request Tracing Rule**
   - **Status code:** 400
   - Save the rule
6. **Try uploading** a file
7. Check the trace log at: `C:\inetpub\logs\FailedReqLogFiles\`

### Step 7: Check Application Event Log

On Windows Server, check **Event Viewer**:

1. Open **Event Viewer**
2. Go to **Windows Logs → Application**
3. Look for errors from **IIS** or **ASP.NET Core Module**
4. Note the error codes and messages

### Step 8: Test with Small File First

Create a **1 KB test.dat** file and try uploading:
- If it works → issue is related to file size
- If it fails → issue is configuration/validation

### Step 9: Check IIS Application Pool Identity

The app pool identity needs proper permissions:

```powershell
# Get app pool identity
Get-IISAppPool -Name "CSO_MVC" | Select-Object ProcessModel.IdentityType, ProcessModel.UserName
```

Ensure the identity has:
- Read/Write permissions to the site directory
- Read/Write permissions to `C:\inetpub\temp` (if used)

### Common IIS Error Codes

| Code | Meaning | Solution |
|------|---------|----------|
| 400 | Bad Request | Check `maxAllowedContentLength` in web.config |
| 413 | Payload Too Large | Increase `maxAllowedContentLength` and `maxRequestLength` |
| 414 | URI Too Long | Increase `maxUrl` in requestLimits |
| 500.19 | Configuration Error | Check web.config syntax |
| 502 | Bad Gateway | App pool crashed, check event logs |

### Enable Enhanced Logging in Program.cs (Already Done)

Your application now includes:
- Middleware logging for upload requests
- Diagnostic endpoint at `/Uploads/DiagnosticInfo`

Visit: `https://your-server/Uploads/DiagnosticInfo` to see current limits

### IIS Configuration Checklist

- [ ] web.config deployed to site root
- [ ] maxAllowedContentLength = 1073741824 (1 GB)
- [ ] httpRuntime maxRequestLength = 1048576 KB (1 GB)
- [ ] executionTimeout = 3600 seconds (1 hour)
- [ ] App pool restarted after web.config changes
- [ ] IIS logs checked for 400 errors
- [ ] Small test file uploads successfully
- [ ] Application pool identity has proper permissions

### Still Not Working?

1. Check `C:\Windows\System32\inetsrv\config\applicationHost.config` for global upload limits
2. Contact your hosting provider about any firewall/WAF rules
3. Check if there's a reverse proxy (nginx/HAProxy) with size limits
4. Enable detailed ETW tracing for IIS

---

## Key URLs to Test

- **Diagnostic Info:** `https://dev2.christopherstewart.com/Uploads/DiagnosticInfo`
- **Upload Page:** `https://dev2.christopherstewart.com/Uploads/ONSales`
- **Test with small file first** before attempting large uploads
