using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);

// Increase limits for large file uploads
// Configure FormOptions for multipart body length
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 1024L * 1024L * 1024L; // 1 GB
    options.MemoryBufferThreshold = (int)(1024 * 1024); // 1 MB before using disk
});

// Configure Kestrel max request body size
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 1024L * 1024L * 1024L; // 1 GB
});

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Add logging middleware to capture request details
app.Use(async (context, next) =>
{
    if (context.Request.Path.Value?.Contains("UploadONSales", StringComparison.OrdinalIgnoreCase) == true)
    {
        Console.WriteLine($"[Middleware] Request: {context.Request.Method} {context.Request.Path}");
        Console.WriteLine($"[Middleware] Content-Length: {context.Request.ContentLength}");
        Console.WriteLine($"[Middleware] Content-Type: {context.Request.ContentType}");
    }

    await next(context);

    if (context.Request.Path.Value?.Contains("UploadONSales", StringComparison.OrdinalIgnoreCase) == true)
    {
        Console.WriteLine($"[Middleware] Response Status: {context.Response.StatusCode}");
    }
});

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
