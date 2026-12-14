using System.Net.Http.Json;
using System.Text.Json;

namespace Contingent.Front.Components.Pages;

internal static class RegistryResponse
{
    public static async Task CheckAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        var message = $"Запрос завершился кодом {(int)response.StatusCode}.";
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("detail", out var detail))
                message = detail.GetString() ?? message;
            else if (problem.TryGetProperty("errors", out var errors))
                message = string.Join(" ", errors.EnumerateObject().SelectMany(field =>
                    field.Value.EnumerateArray().Select(error => error.GetString())));
        }
        throw new HttpRequestException(message, null, response.StatusCode);
    }
}
