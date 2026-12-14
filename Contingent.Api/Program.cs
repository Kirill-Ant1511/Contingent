using Contingent.Domain;
using Contingent.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<RegistryDb>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Registry") ?? "Data Source=registry.db;Foreign Keys=True"));
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<RegistryCatalog>();

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<RegistryDb>().Database.EnsureCreatedAsync();
    await scope.ServiceProvider.GetRequiredService<RegistryCatalog>().InitializeAsync();
}

app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (DomainException ex)
    {
        await Results.Problem(detail: ex.Message, statusCode: 400).ExecuteAsync(context);
    }
    catch (DbUpdateConcurrencyException)
    {
        await Results.Problem(detail: "Карточка уже изменилась. Обновите её и повторите действие.", statusCode: 409)
            .ExecuteAsync(context);
    }
    catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
    {
        await Results.Problem(detail: "Конфликт данных. Проверьте номер студенческого билета и реквизиты приказа.",
            statusCode: 409).ExecuteAsync(context);
    }
});
app.MapControllers();
app.Run();
