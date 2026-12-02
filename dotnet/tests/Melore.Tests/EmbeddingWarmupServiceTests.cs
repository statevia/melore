using Melore.Core.Ports;
using Melore.Mcp;
using Microsoft.Extensions.Logging.Abstractions;

namespace Melore.Tests;

/// <summary>
/// MCP の起動時に埋め込みを空打ちするサービスを確かめる。
/// </summary>
public sealed class EmbeddingWarmupServiceTests
{
    /// <summary>埋め込みが使えるとき、クエリとして 1 回だけ空打ちする。</summary>
    [Fact]
    public async Task Start_EmbeddingAvailable_EmbedsQueryOnce()
    {
        // Arrange
        var embeddings = new RecordingEmbeddingClient(isAvailable: true);
        using var service = new EmbeddingWarmupService(embeddings, NullLogger<EmbeddingWarmupService>.Instance);

        // Act
        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;

        // Assert
        var call = Assert.Single(embeddings.Calls);
        Assert.Equal((EmbeddingWarmupService.WarmupQuery, true), call);
    }

    /// <summary>埋め込みが使えないとき（Ollama 停止中）は呼ばない。</summary>
    [Fact]
    public async Task Start_EmbeddingUnavailable_DoesNotEmbed()
    {
        // Arrange
        var embeddings = new RecordingEmbeddingClient(isAvailable: false);
        using var service = new EmbeddingWarmupService(embeddings, NullLogger<EmbeddingWarmupService>.Instance);

        // Act
        await service.StartAsync(CancellationToken.None);
        await service.ExecuteTask!;

        // Assert
        Assert.Empty(embeddings.Calls);
    }

    /// <summary>埋め込みが失敗して null を返しても、例外にせず終わる（検索は FTS とシンボルで動くため）。</summary>
    [Fact]
    public async Task Start_EmbeddingFails_CompletesWithoutException()
    {
        // Arrange
        var embeddings = new RecordingEmbeddingClient(isAvailable: true, fails: true);
        using var service = new EmbeddingWarmupService(embeddings, NullLogger<EmbeddingWarmupService>.Instance);

        // Act
        await service.StartAsync(CancellationToken.None);
        var exception = await Record.ExceptionAsync(() => service.ExecuteTask!);

        // Assert
        Assert.Null(exception);
        Assert.Single(embeddings.Calls);
    }

    /// <summary>
    /// 呼び出しを記録する埋め込みのスタブ。
    /// </summary>
    /// <param name="isAvailable">利用可能とみなすか。</param>
    /// <param name="fails">true なら失敗を表す null を返す。</param>
    private sealed class RecordingEmbeddingClient(bool isAvailable, bool fails = false) : IEmbeddingClient
    {
        private readonly float[]? _result = fails ? null : [0.1f];

        /// <summary>受け取った (テキスト, クエリか) の列。</summary>
        public List<(string Text, bool IsQuery)> Calls { get; } = [];

        /// <inheritdoc />
        public bool IsAvailable { get; } = isAvailable;

        /// <inheritdoc />
        public string ModelName => "stub";

        /// <inheritdoc />
        public string AnalyzerVersion => "embed:stub";

        /// <inheritdoc />
        public Task<float[]?> EmbedAsync(string text, bool isQuery, CancellationToken cancellationToken)
        {
            Calls.Add((text, isQuery));
            return Task.FromResult(_result);
        }
    }
}
