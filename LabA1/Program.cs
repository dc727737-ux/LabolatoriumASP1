using LabA1.Middlewares;
using LabA1.Filters;
using LabA1.Models.Ef;
using LabA1.Models;
using LabA1.Gravity.Data;
using LabA1.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
var gravityConnection = builder.Configuration.GetConnectionString("Gravity")
    ?? throw new InvalidOperationException("Connection string 'Gravity' is not configured.");

builder.Services.AddControllersWithViews(options => 
{
    options.Filters.Add<GlobalExceptionFilter>();
});


builder.Services.AddSingleton<RequestStats>();


builder.Services.AddScoped<LogActionFilter>();

builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlite(connection));

builder.Services.AddDbContext<GravityContext>(
    options => options.UseSqlite(gravityConnection));

builder.Services.AddScoped<IBookService, EfBookService>();
builder.Services.AddScoped<PublisherReportRepository>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}


app.UseMiddleware<RequestTimingMiddleware>();

if (!app.Environment.IsDevelopment())
{
   
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}


app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();


app.MapControllerRoute(
    name: "gravity-area",
    pattern: "Gravity/{controller=Books}/{action=Index}/{id?}",
    defaults: new { area = "Gravity" });


app.MapControllerRoute(
    name: "admin-area",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");


app.MapControllerRoute(
    name: "archive",
    pattern: "archive/{year:int}/{month:int:range(1,12)}",
    defaults: new { controller = "Book", action = "Archive" });


app.MapControllerRoute(
    name: "books-by-year",
    pattern: "books/year/{year:int:min(1450)}",
    defaults: new { controller = "Book", action = "ByYear" });

app.MapControllerRoute(
    name: "books-by-isbn",
    pattern: "books/isbn/{isbn:regex(^\\d{{13}}$)}",
    defaults: new { controller = "Book", action = "ByIsbn" });

app.MapControllerRoute(
    name: "docs",
    pattern: "docs/{*path}",
    defaults: new { controller = "Home", action = "Docs" });


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();