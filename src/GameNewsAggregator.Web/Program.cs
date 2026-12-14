var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddHttpClient("Api", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:57223");
});

var app = builder.Build();

app.UseStaticFiles();
app.MapRazorPages();

app.Run();
