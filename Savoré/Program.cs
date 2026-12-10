using Microsoft.EntityFrameworkCore;
using Savoré.Data;

var builder = WebApplication.CreateBuilder(args);

// ========================
// SERVICES
// ========================
builder.Services.AddControllersWithViews();

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// Session & Memory Cache
builder.Services.AddDistributedMemoryCache(); // wajib buat session
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // session auto expire
    options.Cookie.HttpOnly = true; // cookie tidak bisa diakses JS
    options.Cookie.IsEssential = true; // tetap jalan meski ada kebijakan cookie
});

var app = builder.Build();

// ========================
// SEED ADMIN
// ========================
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Seed(context); // pastikan DbInitializer ngecek data dulu
}

// ========================
// MIDDLEWARE
// ========================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();       // harus sebelum UseAuthorization
app.UseAuthorization();

// ========================
// ROUTING
// ========================
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();