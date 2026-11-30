using System.Net;
using System.Net.Http.Headers;

namespace ToySearchNet.Services;

/// <summary>Cliente HTTP con robots.txt, retraso por dominio y reintentos.</summary>
public sealed class PoliteHttpClient : IDisposable
{
    private readonly HttpClient _client;
    private readonly double _delay;
    private readonly int _retries;
    private readonly bool _respectRobots;
    private readonly bool _quiet;
    private readonly Dictionary<string, DateTimeOffset> _lastRequest = new();
    private readonly Dictionary<string, List<string>> _disallows = new();
    private readonly Dictionary<string, bool> _robotsChecked = new();

    public PoliteHttpClient(double delay, double timeout, int retries, string userAgent,
        bool respectRobots, bool quiet)
    {
        _delay = Math.Max(0, delay);
        _retries = Math.Max(0, retries);
        _respectRobots = respectRobots;
        _quiet = quiet;
        _client = new HttpClient { Timeout = TimeSpan.FromSeconds(Math.Max(1, timeout)) };
        _client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
    }

    private static string Origin(string url)
    {
        var uri = new Uri(url);
        return $"{uri.Scheme}://{uri.Authority}";
    }

    private async Task ThrottleAsync(string url)
    {
        if (_delay <= 0) return;
        var origin = Origin(url);
        if (_lastRequest.TryGetValue(origin, out var last))
        {
            var wait = TimeSpan.FromSeconds(_delay) - (DateTimeOffset.UtcNow - last);
            if (wait > TimeSpan.Zero) await Task.Delay(wait);
        }
        _lastRequest[origin] = DateTimeOffset.UtcNow;
    }

    private async Task<bool> AllowedAsync(string url)
    {
        if (!_respectRobots) return true;
        var origin = Origin(url);
        if (!_robotsChecked.ContainsKey(origin))
        {
            var rules = new List<string>();
            try
            {
                var text = await _client.GetStringAsync($"{origin}/robots.txt");
                var applies = false;
                foreach (var raw in text.Split('\n'))
                {
                    var line = raw.Split('#')[0].Trim();
                    if (line.StartsWith("User-agent:", StringComparison.OrdinalIgnoreCase))
                    {
                        var agent = line["User-agent:".Length..].Trim();
                        applies = agent == "*" || agent.Contains("BuscadorJuguetes", StringComparison.OrdinalIgnoreCase);
                    }
                    else if (applies && line.StartsWith("Disallow:", StringComparison.OrdinalIgnoreCase))
                    {
                        var path = line["Disallow:".Length..].Trim();
                        if (!string.IsNullOrEmpty(path)) rules.Add(path);
                    }
                }
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            _disallows[origin] = rules;
            _robotsChecked[origin] = true;
        }
        var pathAndQuery = new Uri(url).PathAndQuery;
        return !_disallows[origin].Any(rule => pathAndQuery.StartsWith(rule, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<string?> GetAsync(string url, Dictionary<string, string>? headers = null)
    {
        if (!await AllowedAsync(url))
        {
            Log($"[robots] Omitido por robots.txt: {url}");
            return null;
        }
        for (var attempt = 0; attempt <= _retries; attempt++)
        {
            await ThrottleAsync(url);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                foreach (var header in headers ?? new Dictionary<string, string>())
                {
                    request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
                using var response = await _client.SendAsync(request);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return await response.Content.ReadAsStringAsync();
                }
                Log($"[http] {(int)response.StatusCode} en {url} (intento {attempt + 1}/{_retries + 1})");
                if (attempt < _retries && ((int)response.StatusCode == 429 || (int)response.StatusCode >= 500))
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt) * Math.Max(1, _delay)));
                    continue;
                }
                return null;
            }
            catch (HttpRequestException ex)
            {
                Log($"[http] Error en {url}: {ex.Message}");
                if (attempt < _retries)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt) * Math.Max(1, _delay)));
                    continue;
                }
            }
            catch (TaskCanceledException)
            {
                Log($"[http] Timeout en {url}");
                if (attempt < _retries) continue;
            }
        }
        return null;
    }

    private void Log(string message)
    {
        if (!_quiet) Console.Error.WriteLine(message);
    }

    public void Dispose() => _client.Dispose();
}
