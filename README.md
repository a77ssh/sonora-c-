# SONORA — C# Digital Audio Streaming Application

A standalone .NET 10 Blazor WebAssembly rewrite of the original Sonora project. The original Apple Music-inspired layout and CSS are retained. The catalogue, search, queue, player state and favourites are implemented in C#. A small JavaScript bridge calls the browser's native HTML audio and localStorage APIs. The official Audius API supplies the catalogue and stream URLs; no audio files are hosted by Sonora.

## Cloudflare Pages (no local SDK installation needed)

1. Extract this source ZIP. Create a new public GitHub repository named `sonora-csharp`. Upload all files and folders **inside** the extracted `sonora-csharp` folder to the repository root. The root must contain `Sonora.csproj`, `build.sh`, `App.razor`, `Models`, `Services` and `wwwroot`. Upload the extracted files, not the ZIP. Alternatively, upload the entire inner folder to your existing repository and set the Cloudflare root directory to `sonora-csharp`.
2. Open https://dash.cloudflare.com/ and go to Workers & Pages → Create application → Get started / Continue to Pages → Import an existing Git repository. Select the repository and Begin setup. Do not choose Workers.
3. Set framework preset to None; production branch `main`; build command `bash build.sh`; build output directory `output/wwwroot`; root directory blank (when source files are at repo root).
4. Save and Deploy. The build script installs .NET 10 if needed and publishes the static WebAssembly files. Open the generated `.pages.dev` URL when it finishes. For an existing Git-connected Pages project you can instead update its build settings to match, then push a commit or retry a deployment.

Cloudflare's official Blazor guide: https://developers.cloudflare.com/pages/framework-guides/deploy-a-blazor-site/

## Run locally (optional)

Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0, open a terminal inside the project directory and run:

```sh
dotnet run --project Sonora.csproj --urls http://localhost:5000
```

Open http://localhost:5000. To build production files, run `bash build.sh`. The static files to host are inside `output/wwwroot`, not the source ZIP.

## Source files for project demonstration

- `Program.cs`: starts Blazor and registers services.
- `Models/Track.cs`: C# models representing Audius JSON data, including JSON serialization metadata.
- `Services/MusicService.cs`: C# HTTP requests and stream URL generation.
- `App.razor`: user interface, C# event bindings and Razor templates.
- `App.razor.cs`: navigation, search state, playback queue, controls and favourites.
- `TrackList.razor`: reusable search and favourite song list.
- `wwwroot/audio.js`: browser-only JavaScript interop; no catalogue or queue logic.
- `wwwroot/style.css`: original responsive design plus accessibility and layout fixes.

## Demo checklist

- Open Listen Now and confirm trending tracks display.
- Open Browse and search for a track or artist.
- Select a result and check audio, play/pause, seek, volume and next/previous.
- Save a song using the heart, open Loved Songs, reload and confirm persistence.
- Try another track if the selected one is unavailable or restricted.

## Limitations and verification status

The original Audius API endpoint is retained (`https://api.audius.co/v1`, `app_name=SonoraCollegeProject`). Catalogue availability, browser CORS, API authentication/rate limits and streaming permissions depend on Audius. No private API credentials are embedded. This is an independent music catalogue, not the full Apple Music or YouTube catalogue. Loved Songs are device-local; no user account or server database. The .NET SDK and outbound network access were unavailable in the source-generation environment, so this rewrite has not yet been compiled or tested against the live API. The first Cloudflare deployment will perform the actual compilation; the demo checklist above is required before submission.
