using Melore.Core.Ports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Melore.Mcp;

/// <summary>
/// MCP サーバーの起動直後に、クエリ側の埋め込みを 1 回だけ空打ちする。
/// </summary>
/// <remarks>
/// 起動直後の最初の <c>search</c> は 6 秒前後かかり、2 回目以降は 0.3 秒程度だった（Statevia の <c>mcp_invocations</c>）。
/// 差の大半は Ollama が埋め込みモデルをメモリへ載せる時間と見て、利用者の最初の呼び出しより前にこの時間を払う。
/// SQLite の接続はツールと共有していて排他が無いので、ここでは触らない（埋め込みは HTTP だけ）。
/// 失敗しても検索は FTS とシンボルで動くので、結果は捨て、ログを stderr に残すだけにする。
/// </remarks>
/// <param name="embeddings">クエリ側の埋め込み。利用不可なら何もしない。</param>
/// <param name="logger">診断ログ（stderr）。</param>
public sealed partial class EmbeddingWarmupService(IEmbeddingClient embeddings, ILogger<EmbeddingWarmupService> logger)
    : BackgroundService
{
    /// <summary>
    /// 空打ちの上限時間。モデルの読み込みは数秒なので、余裕を見て 30 秒。
    /// Ollama が応答しないときに、起動したまま待ち続けないための上限。
    /// </summary>
    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>空打ちに使う短いクエリ。結果は使わない。</summary>
    internal const string WarmupQuery = "warmup";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!embeddings.IsAvailable)
        {
            return;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        timeout.CancelAfter(Timeout);
        try
        {
            var vector = await embeddings.EmbedAsync(WarmupQuery, isQuery: true, timeout.Token).ConfigureAwait(false);
            if (vector is null)
            {
                LogWarmupFailed(logger);
            }
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            LogWarmupTimedOut(logger, Timeout.TotalSeconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Embedding warmup returned no vector")]
    private static partial void LogWarmupFailed(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Embedding warmup timed out after {Seconds} seconds")]
    private static partial void LogWarmupTimedOut(ILogger logger, double seconds);
}
