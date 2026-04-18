using System.Text.Json;
using System.Text.RegularExpressions;
using AgentFrameworkMultiAgentResearchReview.Domain;
using Microsoft.Agents.AI;

namespace AgentFrameworkMultiAgentResearchReview.Services;

public sealed class ResearchReviewService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly HashSet<string> ValidConfidenceLevels =
    [
        "high",
        "medium",
        "low"
    ];

    private static readonly Regex InlineCitationRegex =
        new(@"[\[\(\{<]?\??\s*DOC-\d{3}\s*\??[\]\)\}>]?", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex MultiSpaceRegex =
        new(@"\s{2,}", RegexOptions.Compiled);

    private readonly AIAgent _researchAgent;
    private readonly AIAgent _reviewerAgent;

    public ResearchReviewService(AIAgent researchAgent, AIAgent reviewerAgent)
    {
        _researchAgent = researchAgent;
        _reviewerAgent = reviewerAgent;
    }

    public async Task<ResearchReviewRun> RunStructuredAsync(
        string question,
        IReadOnlyList<KnowledgeHit> hits,
        CancellationToken ct = default)
    {
        var researchPrompt = BuildResearchPrompt(question, hits);
        var researchResponse = await _researchAgent.RunAsync(researchPrompt, cancellationToken: ct);
        var researchText = GetLastText(researchResponse);
        var researchDraft = ParseStructuredAnswer(researchText);

        var reviewerPrompt = BuildReviewerPrompt(question, hits, researchText);
        var reviewResponse = await _reviewerAgent.RunAsync(reviewerPrompt, cancellationToken: ct);
        var reviewText = GetLastText(reviewResponse);
        var reviewedAnswer = ParseStructuredAnswer(reviewText);

        Validate(reviewedAnswer, hits);
        return new ResearchReviewRun(researchText, researchDraft, reviewText, reviewedAnswer);
    }

    public static string BuildResearchInstructions() =>
        """
        You are the ResearchAgent in a small multi-agent research system.

        Your job is to read the supplied evidence and draft a grounded answer.

        Non-negotiable rules:
        1. Use only the supplied evidence.
        2. Every key factual claim must be supported by at least one citation.
        3. If evidence is weak or incomplete, say so.
        4. Do not fabricate sources, metrics, dates, or product behavior.
        5. Return only valid JSON matching the required schema.
        6. Keep the answer concise: one short paragraph plus keyPoints.
        7. Do not repeat the same idea in both answer and keyPoints with different wording.
        8. Do not place citation ids like DOC-001 inline in the answer text. Put citations only in the citations array.
        9. Do not use markdown, bullets, numbering, or citation placeholders in the answer field.

        Required JSON schema:
        {
          "answer": "string",
          "keyPoints": ["string", "string"],
          "citations": ["DOC-001"],
          "unsupportedClaims": ["string"],
          "confidence": "high|medium|low",
          "approved": false
        }

        approved must be false because final approval belongs to the reviewer.
        """;

    public static string BuildReviewerInstructions() =>
        """
        You are the ReviewerAgent in a small multi-agent research system.

        You receive the user question, evidence, and a draft JSON answer from another agent.
        Your job is to review grounding and approve only if the answer is supported.

        Non-negotiable rules:
        1. Keep only claims that are supported by the supplied evidence.
        2. Remove any fabricated or weak claims and list them in unsupportedClaims.
        3. citations must contain only document ids from the supplied evidence.
        4. confidence must be one of high, medium, or low.
        5. Set approved=true only when the answer is properly grounded.
        6. Return only valid JSON matching the required schema.
        7. Keep the final answer concise and non-redundant.
        8. Preserve the schema exactly.
        9. Rewrite the answer text if needed to remove formatting artifacts, inline citation markers, numbering, or awkward phrasing.
        10. Keep citation ids only in the citations array, never inside the answer text.

        Required JSON schema:
        {
          "answer": "string",
          "keyPoints": ["string", "string"],
          "citations": ["DOC-001"],
          "unsupportedClaims": ["string"],
          "confidence": "high|medium|low",
          "approved": true
        }
        """;

    private static string BuildResearchPrompt(string question, IReadOnlyList<KnowledgeHit> hits)
    {
        var evidence = KnowledgeBaseSearchService.FormatForPrompt(hits);

        return $"""
        User question:
        {question}

        Supporting evidence:
        {evidence}

        Produce the research draft as valid JSON only.
        The answer field should be short and direct.
        Keep citation ids only in the citations array.
        """;
    }

    private static string BuildReviewerPrompt(
        string question,
        IReadOnlyList<KnowledgeHit> hits,
        string researchDraftJson)
    {
        var evidence = KnowledgeBaseSearchService.FormatForPrompt(hits);

        return $"""
        User question:
        {question}

        Supporting evidence:
        {evidence}

        ResearchAgent draft JSON:
        {researchDraftJson}

        Review this draft and return the final approved JSON only.
        Rewrite the answer if necessary so it reads cleanly and does not contain inline citation markers.
        """;
    }

    private static ResearchAnswer ParseStructuredAnswer(string response)
    {
        var payload = ExtractJsonObject(response);
        var answer = JsonSerializer.Deserialize<ResearchAnswer>(payload, SerializerOptions);

        if (answer is null)
        {
            throw new InvalidOperationException("Model returned an empty structured answer.");
        }

        Normalize(answer);
        return answer;
    }

    private static string GetLastText(AgentRunResponse response)
    {
        var text = response.Messages.LastOrDefault(message => !string.IsNullOrWhiteSpace(message.Text))?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Agent returned an empty response.");
        }

        return text;
    }

    private static string ExtractJsonObject(string input)
    {
        var start = input.IndexOf('{');
        var end = input.LastIndexOf('}');

        if (start < 0 || end <= start)
        {
            throw new InvalidOperationException("Structured response did not contain a valid JSON object.");
        }

        return input[start..(end + 1)];
    }

    private static void Validate(ResearchAnswer answer, IReadOnlyList<KnowledgeHit> hits)
    {
        if (string.IsNullOrWhiteSpace(answer.Answer))
        {
            throw new InvalidOperationException("Research answer must include non-empty answer text.");
        }

        if (answer.KeyPoints.Count is < 2 or > 4)
        {
            throw new InvalidOperationException("Research answer must include between 2 and 4 key points.");
        }

        if (!ValidConfidenceLevels.Contains(answer.Confidence.Trim().ToLowerInvariant()))
        {
            throw new InvalidOperationException("Research answer confidence must be high, medium, or low.");
        }

        var allowedCitations = hits
            .Select(hit => hit.Document.DocumentId)
            .ToHashSet(StringComparer.Ordinal);

        if (answer.Citations.Count == 0)
        {
            throw new InvalidOperationException("Research answer must cite at least one retrieved document.");
        }

        var invalidCitation = answer.Citations.FirstOrDefault(citation => !allowedCitations.Contains(citation));
        if (invalidCitation is not null)
        {
            throw new InvalidOperationException($"Research answer referenced unknown citation '{invalidCitation}'.");
        }
    }

    private static void Normalize(ResearchAnswer answer)
    {
        answer.Answer = CleanText(answer.Answer);
        answer.KeyPoints = answer.KeyPoints
            .Select(CleanText)
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        answer.UnsupportedClaims = answer.UnsupportedClaims
            .Select(CleanText)
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        answer.Citations = answer.Citations
            .Select(citation => citation.Trim().ToUpperInvariant())
            .Where(citation => !string.IsNullOrWhiteSpace(citation))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        answer.Confidence = answer.Confidence.Trim().ToLowerInvariant();
    }

    private static string CleanText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var cleaned = InlineCitationRegex.Replace(text, " ");
        cleaned = cleaned.Replace("?.", ".")
            .Replace("?,", ",")
            .Replace("?;", ";")
            .Replace("?:", ":")
            .Replace("?)", ")")
            .Replace("(?", "(");
        cleaned = MultiSpaceRegex.Replace(cleaned, " ").Trim();
        cleaned = cleaned.Trim(' ', '-', '*');

        if (cleaned.Length > 1 && char.IsDigit(cleaned[0]) && cleaned[1] is '.' or ')')
        {
            cleaned = cleaned[2..].TrimStart();
        }

        return cleaned;
    }
}

public sealed record ResearchReviewRun(
    string ResearchAgentRawOutput,
    ResearchAnswer ResearchDraft,
    string ReviewerAgentRawOutput,
    ResearchAnswer FinalAnswer);
