// Browser-only bridge. Catalogue, UI, queue and favourites logic are in C#.
window.sonoraAudio = (() => {
    let audio, dotnet, id = 0, listeners = [], lastReport = 0;
    const finite = n => Number.isFinite(n) ? n : 0;
    const call = (method, ...args) => dotnet?.invokeMethodAsync(method, ...args).catch(console.error);
    const report = () => call('AudioState', id, finite(audio.currentTime), finite(audio.duration), !audio.paused && !audio.ended);
    const listen = (event, fn) => { audio.addEventListener(event, fn); listeners.push([event, fn]); };
    return {
        init(ref, volume) {
            audio = document.getElementById('audio'); dotnet = ref; audio.volume = volume;
            for (const event of ['play', 'pause', 'loadedmetadata', 'durationchange', 'seeked']) listen(event, report);
            listen('timeupdate', () => { if (performance.now() - lastReport > 350) { lastReport = performance.now(); report(); } });
            listen('ended', () => { report(); call('AudioEnded', id); });
            listen('error', () => call('AudioError', id));
        },
        async play(url, playbackId) { id = playbackId; audio.src = url; await audio.play(); report(); },
        async toggle() { if (audio.paused) await audio.play(); else audio.pause(); },
        seek(percent) { if (Number.isFinite(audio.duration) && audio.duration > 0) audio.currentTime = audio.duration * Math.max(0, Math.min(100, percent)) / 100; },
        volume(value) { audio.volume = Math.max(0, Math.min(1, value)); },
        loadFavorites() { return localStorage.getItem('sonora-favorites'); },
        saveFavorites(json) { localStorage.setItem('sonora-favorites', json); },
        dispose() { for (const [event, fn] of listeners) audio.removeEventListener(event, fn); listeners = []; audio?.pause(); dotnet = null; }
    };
})();
