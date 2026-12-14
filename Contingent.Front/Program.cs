using Contingent.Front.Components;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpClient("Registry", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["RegistryApi"] ?? "http://127.0.0.1:5081/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
var app = builder.Build();
app.UseExceptionHandler("/Error", createScopeForErrors: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
