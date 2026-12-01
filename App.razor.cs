using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Sonora.Models;
using Sonora.Services;

namespace Sonora;

public partial class App : IAsyncDisposable
{
    [Inject] private MusicService Music { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private string View = "home";
    private string Query = "";
    private string ResultsTitle = "Popular tracks";
    private string CatalogStatus = "CONNECTING";
    private string? TrendingError, SearchError, Notice;
    private bool TrendingBusy, SearchBusy, HasSearched, Playing;
    private List<Track> Trending = [], Results = [], Favorites = [], Queue = [];
    private Track? CurrentTrack;
    private int CurrentIndex = -1;
    private double Position, Length, Volume = 0.8;
    private DotNetObjectReference<App>? self;
    private CancellationTokenSource? noticeTimer;
    private bool disposed;
    private long playbackId;

    private string Breadcrumb => View switch { "home" => "LISTEN NOW", "search" => "BROWSE", _ => "LOVED SONGS" };
    private string NavClass(string name) => $"nav-item{(View == name ? " active" : "")}";
    private string ProgressValue => (Length > 0 ? Math.Clamp(Position / Length * 100, 0, 100) : 0).ToString(CultureInfo.InvariantCulture);
    private string VolumeValue => Volume.ToString(CultureInfo.InvariantCulture);
    private void ShowHome() => View = "home";
    private void ShowSearch() => View = "search";
    private void ShowFavorites() => View = "favorites";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        self = DotNetObjectReference.Create(this);
        try { await JS.InvokeVoidAsync("sonoraAudio.init", self, Volume); }
        catch (JSException) { ShowNotice("Audio controls could not start. Try reloading."); }
        try
        {
            var json = await JS.InvokeAsync<string?>("sonoraAudio.loadFavorites");
            if (!string.IsNullOrWhiteSpace(json)) Favorites = JsonSerializer.Deserialize(json, MusicJsonContext.Default.ListTrack) ?? [];
        }
        catch (Exception ex) when (ex is JSException or JsonException) { }
        await LoadTrending();
    }

    private async Task LoadTrending()
    {
        if (TrendingBusy) return;
        TrendingBusy = true;
        TrendingError = null;
        StateHasChanged();
        try
        {
            Trending = await Music.TrendingAsync();
            if (!HasSearched) Results = Trending.ToList();
            CatalogStatus = "LIVE CATALOG";
        }
        catch (Exception)
        {
            TrendingError = "Could not connect to the music catalogue. Please refresh and try again.";
            CatalogStatus = "OFFLINE";
        }
        finally { TrendingBusy = false; StateHasChanged(); }
    }

    private async Task SearchTracks()
    {
        var query = Query.Trim();
        if (SearchBusy) return;
        if (query.Length == 0)
        {
            HasSearched = false; Results = Trending.ToList(); ResultsTitle = "Popular tracks"; SearchError = null;
            return;
        }
        HasSearched = true; SearchBusy = true; SearchError = null;
        Results = []; ResultsTitle = $"Results for “{query}”";
        try { Results = await Music.SearchAsync(query); CatalogStatus = "LIVE CATALOG"; }
        catch (Exception) { SearchError = "Search is temporarily unavailable. Try again."; CatalogStatus = "OFFLINE"; }
        finally { SearchBusy = false; }
    }

    private bool IsLiked(Track track) => Favorites.Any(t => t.Id == track.Id);
    private async Task ToggleFavorite(Track track)
    {
        if (IsLiked(track)) { Favorites.RemoveAll(t => t.Id == track.Id); ShowNotice("Removed from Loved Songs"); }
        else { Favorites.Insert(0, track); ShowNotice("Added to Loved Songs"); }
        try { await JS.InvokeVoidAsync("sonoraAudio.saveFavorites", JsonSerializer.Serialize(Favorites, MusicJsonContext.Default.ListTrack)); }
        catch (JSException) { ShowNotice("Browser storage unavailable. Changes are temporary."); }
    }
    private Task LoveCurrent() => CurrentTrack is null ? Task.CompletedTask : ToggleFavorite(CurrentTrack);
    private Task PlaySearch(Track track) => PlayTrack(track, Results);
    private Task PlayFavorite(Track track) => PlayTrack(track, Favorites);

    private async Task PlayTrack(Track track, IReadOnlyList<Track> list)
    {
        Queue = list.ToList();
        CurrentIndex = Queue.FindIndex(t => t.Id == track.Id);
        if (CurrentIndex < 0) { Queue = [track]; CurrentIndex = 0; }
        CurrentTrack = track; Position = 0; Length = Math.Max(0, track.Duration); Playing = false;
        var id = ++playbackId;
        StateHasChanged();
        try { await JS.InvokeVoidAsync("sonoraAudio.play", Music.StreamUrl(track.Id), id); }
        catch (JSException) { if (id == playbackId) { Playing = false; ShowNotice("This track could not be played. Try another one."); } }
    }
    private async Task TogglePlayback()
    {
        if (CurrentTrack is null)
        {
            var list = View == "favorites" ? Favorites : View == "search" ? Results : Trending;
            if (list.Count > 0) await PlayTrack(list[0], list);
            return;
        }
        try { await JS.InvokeVoidAsync("sonoraAudio.toggle"); }
        catch (JSException) { ShowNotice("Playback unavailable. Try selecting another track."); }
    }
    private Task Previous() => Move(-1);
    private Task Next() => Move(1);
    private Task Move(int step)
    {
        if (Queue.Count == 0) return Task.CompletedTask;
        var next = (CurrentIndex + step + Queue.Count) % Queue.Count;
        return PlayTrack(Queue[next], Queue);
    }
    private async Task Seek(ChangeEventArgs args)
    {
        if (double.TryParse(args.Value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var percent))
        {
            try { await JS.InvokeVoidAsync("sonoraAudio.seek", percent); }
            catch (JSException) { ShowNotice("Seeking unavailable for this track."); }
        }
    }
    private async Task SetVolume(ChangeEventArgs args)
    {
        if (double.TryParse(args.Value?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
        {
            Volume = Math.Clamp(v, 0, 1);
            try { await JS.InvokeVoidAsync("sonoraAudio.volume", Volume); } catch (JSException) { }
        }
    }

    [JSInvokable]
    public Task AudioState(long id, double position, double duration, bool playing) => InvokeAsync(() =>
    {
        if (disposed || id != playbackId) return;
        Position = Math.Max(0, position);
        if (duration > 0) Length = duration;
        Playing = playing;
        StateHasChanged();
    });

    [JSInvokable]
    public Task AudioEnded(long id) => InvokeAsync(async () => { if (!disposed && id == playbackId) await Next(); });

    [JSInvokable]
    public Task AudioError(long id) => InvokeAsync(() =>
    {
        if (disposed || id != playbackId) return;
        Playing = false; ShowNotice("This track is unavailable. Try another one."); StateHasChanged();
    });

    public static string FormatTime(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) return "0:00";
        var total = (int)Math.Min(seconds, int.MaxValue);
        return $"{total / 60}:{total % 60:00}";
    }

    private void ShowNotice(string message)
    {
        Notice = message;
        noticeTimer?.Cancel(); noticeTimer?.Dispose();
        noticeTimer = new CancellationTokenSource();
        _ = ClearNotice(noticeTimer.Token);
    }
    private async Task ClearNotice(CancellationToken token)
    {
        try { await Task.Delay(2400, token); await InvokeAsync(() => { if (!disposed && !token.IsCancellationRequested) { Notice = null; StateHasChanged(); } }); }
        catch (OperationCanceledException) { }
    }
    public async ValueTask DisposeAsync()
    {
        disposed = true; noticeTimer?.Cancel(); noticeTimer?.Dispose();
        try { await JS.InvokeVoidAsync("sonoraAudio.dispose"); } catch (JSException) { }
        self?.Dispose();
    }
}
