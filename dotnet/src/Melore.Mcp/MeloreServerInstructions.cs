namespace Melore.Mcp;

/// <summary>
/// MCP の <c>initialize</c> 応答で返すサーバーの instructions。
/// </summary>
/// <remarks>
/// Claude Code はツールを遅延読み込みにすることがあり、そのときエージェントに見えるのはツール名だけで、
/// ツールの説明（「grep より先に使う」）は読み込むまで見えない。instructions はツールが遅延でもシステムプロンプトに載るので、
/// いつ Melore を使い、いつ grep に任せるかをここに書く（2026-12-02 の Statevia のセッション記録の調査で、
/// 調査の初手の大半が grep で、Melore は名前しか見えていなかったことによる）。
/// 毎セッション読まれるので短く保つ。ツールの細部は各ツールの説明に置く。
/// </remarks>
public static class MeloreServerInstructions
{
    /// <summary>
    /// instructions の本文。英語で書き、クエリ例だけ日本語にする（ツールの説明と同じ方針）。
    /// </summary>
    public const string Text =
        "Melore indexes this repository's specifications (docs, specs), C# symbols (summary and remarks), and tests. " +
        "When you do not know which file holds a specification, implementation, or test, call search before grep, find, or Glob. " +
        "If the tools are deferred, load this server's search and get tools with tool search first. " +
        "Write the query in natural language; Japanese is fine (for example 冪等性キーで重複を防ぐ仕組み), and add identifiers you already know. " +
        "Each hit has a path and line range: confirm it with Read, or pass its id to get. " +
        "Use references on a type or spec chunk to list related specs, implementations, and tests. " +
        "Keep using grep for callers, writers, and literal values, which are not indexed. " +
        "The index reflects the last commit; check files changed on your branch with grep or Read.";
}
