# IIS Manager GUI Configuration Steps

## Fix 400 Bad Request Error Using IIS Manager UI

### Step 1: Open IIS Manager
1. Press `Win + R`
2. Type `inetmgr` and press Enter
3. Or go to **Server Manager → Tools → Internet Information Services (IIS) Manager**

### Step 2: Select Your Site
1. In the left panel, expand your server
2. Expand **Sites**
3. Click **CSO_MVC** (or your site name)

### Step 3: Configure Request Filtering Limits (GUI Method)

1. Double-click **Request Filtering** icon
2. Click the **Edit Feature Settings** link (top-right) or right-click → **Edit Feature Settings**
3. Set these values:
   - **Maximum allowed content length (bytes):** `1073741824` (1 GB)
   - **Maximum URL length (bytes):** `10240`
   - **Maximum query string (bytes):** `2048`
4. Click **OK**

### Step 4: Configure Handler Mappings (if needed)

1. Double-click **Handler Mappings**
2. Look for entries with `.dat` or POST handlers
3. If you see any that are restricted, click **Edit Permissions** and enable all options

### Step 5: Configure MIME Types (allow .dat and .zip)

1. Double-click **MIME Types**
2. If `.dat` is not listed:
   - Click **Add** (right panel)
   - File name extension: `.dat`
   - MIME type: `application/octet-stream`
   - Click **OK**
3. If `.zip` is not listed:
   - Click **Add**
   - File name extension: `.zip`
   - MIME type: `application/zip`
   - Click **OK**

### Step 6: Restart Application Pool

1. In left panel, expand **Application Pools**
2. Right-click **CSO_MVC** (or your pool name)
3. Click **Restart**
4. Wait a few seconds for it to restart

### Step 7: Verify Configuration in web.config

1. In IIS Manager, right-click your site → **Explore**
2. Look for and open **web.config** in Notepad
3. Verify these sections exist:

```xml
<requestLimits maxAllowedContentLength="1073741824" />
<httpRuntime maxRequestLength="1048576" executionTimeout="3600" />
```

If they don't exist, manually add them (or republish your app).

### Step 8: Enable Failed Request Tracing (for debugging)

1. Click your site in IIS Manager
2. Double-click **Failed Request Tracing Rules** (or look for it in Features View)
3. If not visible, click **View server features** and enable it
4. Right-click site → **Add Failed Request Tracing Rule**
5. For Trace Type, select **All content** (or just Static File and Executable)
6. For Status code, enter: `400`
7. Click **Next** → **Finish**
8. Try uploading and check logs in `C:\inetpub\logs\FailedReqLogFiles\`

### Step 9: Test the Upload

1. Open browser to: `https://dev2.christopherstewart.com/Uploads/ONSales`
2. Try uploading a **small test file** (1-10 MB) first
3. If it works, try a larger file
4. If it fails, note the exact error and check the logs in **Failed Request Tracing**

---

## Visual Troubleshooting

### Where to Check Logs in IIS Manager

1. **IIS Logs:**
   - Click site → right-click → **Explore**
   - Navigate to parent directory
   - Go to `\logs\LogFiles\W3SVC1`
   - Open latest `.log` file with Notepad
   - Look for requests to `/Uploads/UploadONSales` with status 400

2. **Failed Request Traces:**
   - Click site → **View Trace Logs** (if enabled)
   - Or navigate to `C:\inetpub\logs\FailedReqLogFiles\`

3. **Application Events:**
   - Open **Event Viewer** (search in Start menu)
   - Go to **Windows Logs → Application**
   - Filter by **IIS** or **ASP.NET**

---

## If Still Getting 400

### Check Global IIS Settings

These settings might override your site settings:

1. Click your **Server** (not the site) in IIS Manager
2. Double-click **Request Filtering**
3. Click **Edit Feature Settings**
4. Check that `maxAllowedContentLength` is **at least 1073741824**

### Check Application Pool

1. Right-click your **Application Pool** → **Properties**
2. Go to **Advanced Settings**
3. Find **Queue Length** - set to **65535** if it's lower
4. Find **Private Memory Limit** - set to **0** (unlimited) if it's set
5. Click **OK** and restart pool

### Check Physical Directory Permissions

1. In IIS Manager, right-click site → **Edit Permissions**
2. Verify the app pool identity has **Modify** permissions
3. Or in Windows Explorer:
   - Right-click site directory → **Properties**
   - Go to **Security**
   - Click **Edit**
   - Select app pool identity (e.g., `IIS APPPOOL\CSO_MVC`)
   - Click **Full Control** ✓
   - Click **Apply** → **OK**

---

## Summary

After following these steps, your uploads should work. If they still don't:

1. Share the log entries (redact sensitive info)
2. Share the output from `/Uploads/DiagnosticInfo`
3. Let me know what file size you're trying to upload
