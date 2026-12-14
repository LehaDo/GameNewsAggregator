var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddHttpClient("Api", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "https://localhost:57222");
});

var app = builder.Build();

app.UseStaticFiles();
app.MapRazorPages();

app.Run();
