
using System.Text.Json.Serialization;

namespace Sonora.Models;

public sealed class Track
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("duration")]
    public double Duration { get; set; }

    [JsonPropertyName("user")]
    public Artist? User { get; set; }

    [JsonPropertyName("artwork")]
    public TrackArtwork? Artwork { get; set; }

    [JsonIgnore]
    public string DisplayTitle =>
        string.IsNullOrWhiteSpace(Title) ? "Untitled" : Title;

    [JsonIgnore]
    public string ArtistName =>
        User?.Name ?? User?.Handle ?? "Unknown artist";

    [JsonIgnore]
    public string? Cover =>
        Artwork?.Large ?? Artwork?.Small ?? Artwork?.ExtraLarge;
}

public sealed class TrackArtwork
{
    [JsonPropertyName("150x150")]
    public string? Small { get; set; }

    [JsonPropertyName("480x480")]
    public string? Large { get; set; }

    [JsonPropertyName("1000x1000")]
    public string? ExtraLarge { get; set; }
}

public sealed class Artist
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("handle")]
    public string? Handle { get; set; }
}

public sealed class TrackResponse
{
    [JsonPropertyName("data")]
    public List<Track>? Data { get; set; }
}

[JsonSerializable(typeof(TrackResponse))]
[JsonSerializable(typeof(List<Track>))]
internal partial class MusicJsonContext : JsonSerializerContext { }
