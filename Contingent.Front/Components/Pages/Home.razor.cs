using System.Net.Http.Json;
using System.Text.Json;
using Contingent.Domain;

namespace Contingent.Front.Components.Pages;

public partial class Home
{
    private const string Endpoint = "api/students";
    private IReadOnlyList<CatalogOption> Options = [];
    private RegistryPage Page = new([], [], []);
    private StudentCard? Card;
    private StudentInput? Editor;
    private MovementInput? Movement;
    private bool Busy, ConfirmDelete;
    private string? Search, Error, Message;
    private Guid? GroupId, ProgramId;
    private StudentStatus? FilterStatus;

    protected override Task OnInitializedAsync() => SearchAsync();

    private Task SearchAsync() => RunAsync(LoadAsync);
    private Task OpenAsync(Guid id) => RunAsync(async client =>
    {
        var card = await client.GetFromJsonAsync<StudentCard>($"{Endpoint}/{id}");
        Close();
        Card = card;
    });

    private Task NewCard() => RunAsync(async client =>
    {
        await LoadCatalogsAsync(client);
        Close();
        Editor = new StudentInput();
    });

    private Task Edit() => RunAsync(async client =>
    {
        await LoadCatalogsAsync(client);
        var card = Card!;
        var copy = JsonSerializer.Deserialize<StudentCard>(JsonSerializer.Serialize(card))!;
        Movement = null;
        ConfirmDelete = false;
        Editor = new StudentInput
        {
            Details = copy.Details,
            ContactInfo = copy.ContactInfo,
            PreviousEducations = copy.PreviousEducations.ToList(),
            StudyGroupId = copy.StudyGroupId
        };
    });

    private void BeginMovement()
    {
        ConfirmDelete = false;
        Movement = new MovementInput();
    }

    private Task SaveAsync() => RunAsync(async client =>
    {
        using var response = Card is null
            ? await client.PostAsJsonAsync(Endpoint, Editor)
            : await client.PutAsJsonAsync($"{Endpoint}/{Card.Id}", Editor);
        await RegistryResponse.CheckAsync(response);
        Card = await response.Content.ReadFromJsonAsync<StudentCard>();
        Editor = null;
        Message = "Карточка сохранена.";
        await LoadAsync(client);
    });

    private Task MoveAsync() => RunAsync(async client =>
    {
        using var response = await client.PostAsJsonAsync($"{Endpoint}/{Card!.Id}/movements", Movement);
        await RegistryResponse.CheckAsync(response);
        Card = await response.Content.ReadFromJsonAsync<StudentCard>();
        Movement = null;
        Message = "Движение сохранено.";
        await LoadAsync(client);
    });

    private Task DeleteAsync() => RunAsync(async client =>
    {
        using var response = await client.DeleteAsync($"{Endpoint}/{Card!.Id}");
        await RegistryResponse.CheckAsync(response);
        Close();
        Message = "Карточка удалена.";
        await LoadAsync(client);
    });

    private void Close()
    {
        Card = null;
        Editor = null;
        Movement = null;
        ConfirmDelete = false;
        Error = Message = null;
    }

    private void CancelEdit()
    {
        Editor = null;
        Error = null;
    }

    private async Task LoadAsync(HttpClient client) =>
        Page = (await client.GetFromJsonAsync<RegistryPage>(
            $"{Endpoint}?search={Uri.EscapeDataString(Search ?? "")}&groupId={GroupId}&programId={ProgramId}&status={FilterStatus}"))!;

    private Task RefreshCatalogsAsync() => RunAsync(LoadCatalogsAsync);

    private async Task LoadCatalogsAsync(HttpClient client)
    {
        var catalogs = (await client.GetFromJsonAsync<CatalogSnapshot>("api/catalogs"))!;
        Options = catalogs.Options;
        Page = Page with { Groups = catalogs.Groups, Programs = catalogs.Programs };
    }

    private async Task RunAsync(Func<HttpClient, Task> action)
    {
        if (Busy) return;
        Busy = true;
        Error = Message = null;
        try
        {
            using var client = Clients.CreateClient("Registry");
            await action(client);
        }
        catch (HttpRequestException e)
        {
            Error = e.StatusCode is null ? "Не удалось связаться с API. Проверьте запуск сервера." : e.Message;
        }
        catch (TaskCanceledException)
        {
            Error = "API не ответил вовремя. Обновите реестр перед повторной операцией.";
        }
        finally { Busy = false; }
    }

    private static string Shown(string? text) => string.IsNullOrWhiteSpace(text) ? "—" : text;

    private string GroupName(Guid id) => Page.Groups.FirstOrDefault(g => g.Id == id)?.Name ?? "—";

    private static string StatusLabel(StudentStatus value) => value switch
    {
        StudentStatus.Active => "Обучается",
        StudentStatus.OnLeave => "Академический отпуск",
        StudentStatus.Expelled => "Отчислен",
        StudentStatus.Graduated => "Выпущен",
        _ => "—"
    };

    private static string MovementLabel(MovementType value) => value switch
    {
        MovementType.Enrollment => "Зачисление",
        MovementType.Transfer => "Перевод",
        MovementType.AcademicLeave => "Академический отпуск",
        MovementType.Reinstatement => "Восстановление",
        MovementType.Expulsion => "Отчисление",
        MovementType.Graduation => "Выпуск",
        _ => "—"
    };
}
