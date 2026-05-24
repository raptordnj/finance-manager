using Dapper;
using Microsoft.AspNetCore.Authentication.Cookies;
using WebApplication1.Data;

SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

var connString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddScoped(_ => new TransactionRepository(connString));
builder.Services.AddScoped(_ => new CategoryRepository(connString));
builder.Services.AddScoped(_ => new UserRepository(connString));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Transaction}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
