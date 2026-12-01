using System.Net.Http.Json;
using Sonora.Models;

namespace Sonora.Services;

public sealed class MusicService(HttpClient http)
{
    private const string Api = "https://api.audius.co/v1";
    private const string AppName = "SonoraCollegeProject";

    public Task<List<Track>> TrendingAsync() => GetAsync("/tracks/trending?limit=10&time=week");
    public Task<List<Track>> SearchAsync(string query) => GetAsync($"/tracks/search?query={Uri.EscapeDataString(query)}&limit=25");
    public string StreamUrl(string id) => $"{Api}/tracks/{Uri.EscapeDataString(id)}/stream?app_name={AppName}";

    private async Task<List<Track>> GetAsync(string path)
    {
        var url = $"{Api}{path}&app_name={AppName}";
        var result = await http.GetFromJsonAsync(url, MusicJsonContext.Default.TrackResponse);
        return result?.Data?.Where(track => !string.IsNullOrWhiteSpace(track.Id)).ToList() ?? [];
    }
}
