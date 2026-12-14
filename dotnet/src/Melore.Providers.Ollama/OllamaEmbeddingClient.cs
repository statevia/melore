using Melore.Core.Ports;
using OllamaSharp;
using OllamaSharp.Models;

namespace Melore.Providers.Ollama;

/// <summary>
/// Ollama `/api/embed` 経由の Embedding。デーモンが無いときは利用不可。
/// </summary>
public sealed class OllamaEmbeddingClient : IEmbeddingClient, IDisposable
{
    /// <summary>
    /// 埋め込みモデルを Ollama に載せておく時間（Ollama の <c>keep_alive</c>）。
    /// Ollama の既定は 5 分で、MCP の呼び出しが 5 分以上空くとモデルが外れ、次の <c>search</c> が 2〜3 秒かかっていた
    /// （2026-12-06〜12-13 の Statevia の <c>mcp_invocations</c>。2 回目以降は 0.2 秒）。
    /// 調査の合間はおよそ 1 時間に収まると見て 60 分にする。モデルは約 0.6B で、常駐させてもメモリは 1GB 未満。
    /// </summary>
    internal const string KeepAlive = "60m";

    private const string QueryInstruction =
        "Instruct: Given a search query, retrieve relevant specification and code passages\nQuery:";

    private readonly OllamaApiClient _client;
    private readonly HttpClient _probe;

    /// <summary>
    /// ローカル Ollama に接続する。
    /// </summary>
    public OllamaEmbeddingClient(Uri endpoint, string modelName)
    {
        ModelName = modelName;
        var baseUri = OllamaEndpoint.WithTrailingSlash(endpoint);
        _client = new OllamaApiClient(baseUri, modelName);
        _probe = new HttpClient { BaseAddress = baseUri, Timeout = TimeSpan.FromSeconds(2) };
        IsAvailable = Probe();
    }

    /// <inheritdoc />
    public bool IsAvailable { get; }

    /// <inheritdoc />
    public string ModelName { get; }

    /// <inheritdoc />
    public string AnalyzerVersion => "embed:" + ModelName.Replace(":", "-", StringComparison.Ordinal);

    /// <inheritdoc />
    public async Task<float[]?> EmbedAsync(string text, bool isQuery, CancellationToken cancellationToken)
    {
        if (!IsAvailable)
        {
            return null;
        }

        var payload = isQuery ? QueryInstruction + text : text;
        try
        {
            var request = new EmbedRequest
            {
                Model = ModelName,
                Input = [payload],
                KeepAlive = KeepAlive
            };
            var response = await _client.EmbedAsync(request, cancellationToken).ConfigureAwait(false);
            return response.Embeddings is [var vector, ..] && vector.Length > 0 ? vector : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _probe.Dispose();
        _client.Dispose();
    }

    private bool Probe()
    {
        try
        {
            using var response = _probe.GetAsync("api/tags").GetAwaiter().GetResult();
            return response.IsSuccessStatusCode;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
