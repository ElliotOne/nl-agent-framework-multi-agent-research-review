using System.Text.RegularExpressions;
using AgentFrameworkMultiAgentResearchReview.Domain;

namespace AgentFrameworkMultiAgentResearchReview.Services;

public sealed class KnowledgeBaseSearchService
{
    private static readonly Regex TokenRegex = new("[a-z0-9]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly IReadOnlyList<KnowledgeDocument> _documents;

    public KnowledgeBaseSearchService(IReadOnlyList<KnowledgeDocument> documents)
    {
        _documents = documents;
    }

    public IReadOnlyList<KnowledgeHit> Search(string query, int top)
    {
        var queryTerms = Tokenize(query);

        return _documents
            .Select(document =>
            {
                var haystack = $"{document.Title} {document.Category} {document.Content}";
                var score = queryTerms.Count == 0
                    ? 0
                    : queryTerms.Count(term => haystack.Contains(term, StringComparison.OrdinalIgnoreCase));

                return new KnowledgeHit(document, score);
            })
            .Where(hit => hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.Document.DocumentId, StringComparer.Ordinal)
            .Take(top)
            .ToList();
    }

    public static string FormatForPrompt(IReadOnlyList<KnowledgeHit> hits)
    {
        if (hits.Count == 0)
        {
            return "No supporting documents were retrieved.";
        }

        var lines = new List<string>(hits.Count * 4);
        foreach (var hit in hits)
        {
            lines.Add($"[{hit.Document.DocumentId}] {hit.Document.Title}");
            lines.Add($"Category: {hit.Document.Category}");
            lines.Add($"Evidence: {hit.Document.Content}");
            lines.Add(string.Empty);
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static HashSet<string> Tokenize(string text)
    {
        return TokenRegex.Matches(text)
            .Select(match => match.Value.ToLowerInvariant())
            .Where(token => token.Length >= 3)
            .ToHashSet(StringComparer.Ordinal);
    }
}
