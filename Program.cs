using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AzulGrooveAddon;

// Addon "yt-dlp" do Azul Groove Music (protocolo em ADDONS.md do app).
// Uso: AzulGrooveAddon-YtDlp.exe --fonte youtube|soundcloud   (o pedido chega em JSON pela entrada padrão)
static class Program
{
    const string YtDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe";
    const string FfmpegUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

    static string Fonte = "youtube";
    static string AddonDir = AppContext.BaseDirectory;
    static string ToolsDir => Path.Combine(AddonDir, "tools");
    static readonly HttpClient Http = CreateHttp();
    static readonly Regex YtIdRx = new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);
    static readonly Regex ScIdRx = new(@"^\d{1,15}$", RegexOptions.Compiled);
    static readonly Regex PctRx = new(@"\[download\]\s+(\d{1,3}(?:\.\d+)?)%", RegexOptions.Compiled);

    static HttpClient CreateHttp()
    {
        var c = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("AzulGrooveAddon-YtDlp/1.0");
        return c;
    }

    // ---------- saída: uma linha JSON por evento ----------
    static readonly object OutLock = new();
    static void Emit(Dictionary<string, object?> ev)
    {
        string json = JsonSerializer.Serialize(ev);
        lock (OutLock) { Console.Out.WriteLine(json); Console.Out.Flush(); }
    }
    static void Progress(int pct, string? texto = null) => Emit(new() { ["tipo"] = "progresso", ["pct"] = pct, ["texto"] = texto ?? "" });

    static string? Str(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        Console.InputEncoding = new UTF8Encoding(false);
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "--fonte") Fonte = args[i + 1].ToLowerInvariant();
        string? dir = Environment.GetEnvironmentVariable("AZUL_GROOVE_ADDON_DIR");
        if (!string.IsNullOrWhiteSpace(dir)) AddonDir = dir;
        if (Fonte != "youtube" && Fonte != "soundcloud") { Emit(new() { ["tipo"] = "erro", ["mensagem"] = "Fonte desconhecida: " + Fonte }); return 1; }

        try
        {
            string input = await Console.In.ReadToEndAsync();
            using var doc = JsonDocument.Parse(input);
            JsonElement req = doc.RootElement;
            string acao = Str(req, "acao") ?? "";
            using var cts = new CancellationTokenSource();
            switch (acao)
            {
                case "preparar": await EnsureToolsAsync(true, cts.Token); break;
                case "buscar": await BuscarAsync(Str(req, "q") ?? "", req.TryGetProperty("limite", out var l) && l.TryGetInt32(out int n) ? Math.Clamp(n, 1, 25) : 10, cts.Token); break;
                case "resolver": await ResolverAsync(Str(req, "url") ?? "", cts.Token); break;
                case "baixar": await BaixarAsync(req, cts.Token); break;
                default: Emit(new() { ["tipo"] = "erro", ["mensagem"] = "Ação desconhecida: " + acao }); return 1;
            }
            Emit(new() { ["tipo"] = "fim" });
            return 0;
        }
        catch (Exception ex)
        {
            Emit(new() { ["tipo"] = "erro", ["mensagem"] = ex.Message });
            return 1;
        }
    }

    static bool IsHttp(string u) => Uri.TryCreate(u, UriKind.Absolute, out var x) && (x.Scheme == Uri.UriSchemeHttp || x.Scheme == Uri.UriSchemeHttps);

    // ---------- ações ----------
    static async Task BuscarAsync(string q, int limite, CancellationToken ct)
    {
        if (q.Trim().Length < 2) return;
        await EnsureToolsAsync(false, ct);
        bool yt = Fonte == "youtube";
        var args = new List<string>
        {
            (yt ? "ytsearch" : "scsearch") + limite + ":" + q, "--flat-playlist", "--no-warnings", "--ignore-errors", "--skip-download", "--ignore-config",
            "--socket-timeout", "10", "--extractor-retries", "1",
            "--print", yt ? "%(id)s\t%(title)s\t%(channel,uploader|)s\t%(duration)s" : "%(id)s\t%(title)s\t%(uploader,channel|)s\t%(duration)s\t%(url,webpage_url|)s"
        };
        var seen = new HashSet<string>();
        await RunYtDlpAsync(args, line =>
        {
            string[] p = line.Split('\t');
            if (p.Length < 2) return;
            string id = p[0].Trim();
            if (!(yt ? YtIdRx : ScIdRx).IsMatch(id) || !seen.Add(id)) return;
            string url, capa = "";
            if (yt) { url = "https://www.youtube.com/watch?v=" + id; capa = "https://i.ytimg.com/vi/" + id + "/hqdefault.jpg"; }
            else
            {
                url = p.Length > 4 ? p[4].Trim() : "";
                if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase) || !url.Contains("soundcloud.com", StringComparison.OrdinalIgnoreCase))
                    url = "https://api.soundcloud.com/tracks/" + id;
            }
            double.TryParse(p.Length > 3 ? p[3].Trim() : "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double dur);
            Emit(new()
            {
                ["tipo"] = "resultado", ["id"] = id, ["titulo"] = p[1].Trim(),
                ["artista"] = p.Length > 2 && p[2].Trim() != "NA" ? p[2].Trim() : "",
                ["duracao"] = dur > 0 ? Math.Round(dur) : 0, ["capa"] = capa, ["url"] = url
            });
        }, null, ct);
    }

    static async Task ResolverAsync(string url, CancellationToken ct)
    {
        if (!IsHttp(url)) throw new InvalidOperationException("Endereço inválido.");
        await EnsureToolsAsync(false, ct);
        string? direct = null; string? erro = null;
        await RunYtDlpAsync(new[]
        {
            "-f", "bestaudio[ext=m4a]/bestaudio/best", "-g", "--no-playlist", "--no-warnings", "--no-mark-watched", "--ignore-config",
            "--socket-timeout", "10", "--extractor-retries", "1", url
        }, line => { if (direct == null && line.StartsWith("http", StringComparison.OrdinalIgnoreCase)) direct = line.Trim(); },
        line => { if (line.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase)) erro = line; }, ct);
        if (direct == null) throw new InvalidOperationException(erro ?? "Não foi possível pegar o áudio desta faixa (o yt-dlp pode precisar de atualização).");
        Emit(new() { ["tipo"] = "stream", ["url"] = direct });
    }

    static async Task BaixarAsync(JsonElement req, CancellationToken ct)
    {
        string url = Str(req, "url") ?? "", id = Str(req, "id") ?? "", pasta = Str(req, "pasta") ?? "";
        bool video = Str(req, "modo") == "video" && Fonte == "youtube";
        if (!IsHttp(url)) throw new InvalidOperationException("Endereço inválido.");
        if (!Path.IsPathRooted(pasta)) throw new InvalidOperationException("Pasta de destino inválida.");
        Directory.CreateDirectory(pasta);
        await EnsureToolsAsync(true, ct);

        var args = new List<string>
        {
            "--no-playlist", "--ignore-errors", "--no-warnings", "--newline", "--no-overwrites", "--continue", "--no-quiet",
            "--socket-timeout", "30", "--retries", "5", "--fragment-retries", "5", "--windows-filenames", "--embed-metadata",
            "--ffmpeg-location", ToolsDir,
            "-o", Path.Combine(pasta, "%(title).100s [" + (Fonte == "youtube" ? "%(id)s" : "sc-" + id) + "].%(ext)s"),
            "--print", "after_move:AZULFILE|%(filepath)s"
        };
        if (!video) args.AddRange(new[] { "-f", "bestaudio/best", "-x", "--audio-format", "mp3", "--audio-quality", "0", "--embed-thumbnail", "--convert-thumbnails", "jpg" });
        else args.AddRange(new[] { "-f", "bv*[height<=1080][ext=mp4]+ba[ext=m4a]/b[height<=1080][ext=mp4]/bv*[height<=1080]+ba/b", "--merge-output-format", "mp4" });
        args.Add(url);

        string? path = null; string? erro = null; int last = -1;
        await RunYtDlpAsync(args, line =>
        {
            if (line.StartsWith("AZULFILE|", StringComparison.Ordinal)) { path = line.Substring(9).Trim(); return; }
            var m = PctRx.Match(line);
            if (m.Success)
            {
                int pct = (int)double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (pct != last) { last = pct; Progress(Math.Min(pct, 99)); }
            }
            else if (line.Contains("[ExtractAudio]") || line.Contains("[Merger]") || line.Contains("[Metadata]")) Progress(100, "Convertendo...");
        }, line => { if (line.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase)) erro = line; }, ct);

        if (path == null || !File.Exists(path))   // plano B: procura pelo código da faixa no nome
        {
            string code = Fonte == "youtube" ? id : "sc-" + id;
            path = Directory.EnumerateFiles(pasta, "* [" + code + "].*").Where(f => !f.EndsWith(".part", StringComparison.OrdinalIgnoreCase) && !f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        }
        if (path == null) throw new InvalidOperationException(erro ?? "O download não gerou nenhum arquivo.");
        Emit(new() { ["tipo"] = "arquivo", ["caminho"] = path });
    }

    // ---------- yt-dlp / ffmpeg ----------
    static async Task RunYtDlpAsync(IEnumerable<string> args, Action<string>? onOut, Action<string>? onErr, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(Path.Combine(ToolsDir, "yt-dlp.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = ToolsDir
        };
        foreach (string a in args) psi.ArgumentList.Add(a);
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        using var proc = new Process { StartInfo = psi };
        proc.Start();
        using var reg = ct.Register(() => { try { if (!proc.HasExited) proc.Kill(true); } catch { } });
        Task errTask = Task.Run(async () => { string? l; while ((l = await proc.StandardError.ReadLineAsync()) != null) { try { onErr?.Invoke(l); } catch { } } });
        string? line;
        while ((line = await proc.StandardOutput.ReadLineAsync()) != null) { try { onOut?.Invoke(line); } catch { } }
        await proc.WaitForExitAsync(CancellationToken.None);
        await errTask;
        ct.ThrowIfCancellationRequested();
    }

    static async Task DownloadFileAsync(string url, string dest, string label, CancellationToken ct)
    {
        string part = dest + ".part";
        using (var r = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            r.EnsureSuccessStatusCode();
            long total = r.Content.Headers.ContentLength ?? -1;
            await using var src = await r.Content.ReadAsStreamAsync(ct);
            await using var dst = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);
            var buf = new byte[81920]; long done = 0; int n, last = -1;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                done += n;
                int pct = total > 0 ? (int)(done * 100 / total) : -1;
                if (pct != last) { last = pct; Progress(pct, label + (total > 0 ? " (" + (done >> 20) + " de " + (total >> 20) + " MB)" : "")); }
            }
            if (total > 0 && done != total) throw new IOException("Download incompleto (a conexão caiu). Tente de novo.");
        }
        File.Move(part, dest, true);
    }

    // Baixa o yt-dlp (e o ffmpeg só quando precisa converter/baixar) para a pasta do addon e atualiza o yt-dlp no máximo 1 vez por dia
    static async Task EnsureToolsAsync(bool needFfmpeg, CancellationToken ct)
    {
        Directory.CreateDirectory(ToolsDir);
        string ytdlp = Path.Combine(ToolsDir, "yt-dlp.exe"), ffmpeg = Path.Combine(ToolsDir, "ffmpeg.exe"), ffprobe = Path.Combine(ToolsDir, "ffprobe.exe");
        string stamp = Path.Combine(ToolsDir, "last-update.txt");
        bool fresh = false;
        if (!File.Exists(ytdlp))
        {
            await DownloadFileAsync(YtDlpUrl, ytdlp, "Baixando yt-dlp", ct);
            fresh = true;
            File.WriteAllText(stamp, DateTime.UtcNow.ToString("o"));
        }
        if (needFfmpeg && (!File.Exists(ffmpeg) || !File.Exists(ffprobe)))
        {
            string zip = Path.Combine(ToolsDir, "ffmpeg.zip");
            await DownloadFileAsync(FfmpegUrl, zip, "Baixando ffmpeg (só na primeira vez)", ct);
            Progress(-1, "Extraindo ffmpeg...");
            using (var archive = ZipFile.OpenRead(zip))
                foreach (var entry in archive.Entries)
                    if (entry.Name.Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase) || entry.Name.Equals("ffprobe.exe", StringComparison.OrdinalIgnoreCase))
                        entry.ExtractToFile(Path.Combine(ToolsDir, entry.Name), true);
            try { File.Delete(zip); } catch { }
            if (!File.Exists(ffmpeg)) throw new FileNotFoundException("ffmpeg.exe não foi encontrado no arquivo baixado.");
        }
        bool due = !fresh && (!File.Exists(stamp) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(stamp)).TotalHours > 24);
        if (due)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(90));
                await RunYtDlpAsync(new[] { "-U" }, null, null, timeout.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            catch (Exception ex) when (ex is not OperationCanceledException) { }
            try { File.WriteAllText(stamp, DateTime.UtcNow.ToString("o")); } catch { }
        }
    }
}
