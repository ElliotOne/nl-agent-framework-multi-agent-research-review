using AgentFrameworkMultiAgentResearchReview.App;
using AgentFrameworkMultiAgentResearchReview.Data;
using AgentFrameworkMultiAgentResearchReview.Domain;
using AgentFrameworkMultiAgentResearchReview.Services;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

const string SampleQuestion =
    "What are the most important engineering controls for a small multi-agent AI system, and how should we keep it grounded?";

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables(prefix: "MARR_")
    .Build();

var config = AgentAppConfig.Load(configuration);
config.Validate();
var chatEndpoint = config.GetChatEndpoint();

var knowledgeBase = SeedKnowledgeBase.Create();
var searchService = new KnowledgeBaseSearchService(knowledgeBase);

IChatClient chatClient =
    new ChatClient(
        config.ModelId,
        new ApiKeyCredential(config.ApiKey),
        new OpenAIClientOptions
        {
            Endpoint = chatEndpoint
        })
    .AsIChatClient();

AIAgent researchAgent = new ChatClientAgent(
    chatClient,
    new ChatClientAgentOptions
    {
        Name = "ResearchAgent",
        Instructions = ResearchReviewService.BuildResearchInstructions()
    });

AIAgent reviewerAgent = new ChatClientAgent(
    chatClient,
    new ChatClientAgentOptions
    {
        Name = "ReviewerAgent",
        Instructions = ResearchReviewService.BuildReviewerInstructions()
    });

var service = new ResearchReviewService(researchAgent, reviewerAgent);

Console.WriteLine("=== Minimal Multi-Agent Research and Review System ===");
Console.WriteLine($"Provider: {config.Provider}");
Console.WriteLine($"Model: {config.ModelId}");
Console.WriteLine($"Configured endpoint: {config.BaseUrl}");
Console.WriteLine($"Resolved chat endpoint: {chatEndpoint}");
Console.WriteLine($"Knowledge documents: {knowledgeBase.Count}");
Console.WriteLine("Commands: /sample, /docs, /exit");
Console.WriteLine();

while (true)
{
    Console.Write("Question> ");
    var input = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(input))
    {
        continue;
    }

    if (input.Equals("/exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (input.Equals("/sample", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine(SampleQuestion);
        Console.WriteLine();
        continue;
    }

    if (input.Equals("/docs", StringComparison.OrdinalIgnoreCase))
    {
        PrintDocuments(knowledgeBase);
        Console.WriteLine();
        continue;
    }

    var hits = searchService.Search(input, config.TopDocumentCount);
    if (hits.Count == 0)
    {
        Console.WriteLine("No supporting documents matched the question. Try asking about prompts, RAG, observability, memory, agents, or cost.");
        Console.WriteLine();
        continue;
    }

    try
    {
        var run = await service.RunStructuredAsync(input, hits);
        PrintHits(hits);
        PrintRun(run);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Structured workflow failed safely: {ex.Message}");
    }

    Console.WriteLine();
}

static void PrintDocuments(IReadOnlyList<KnowledgeDocument> documents)
{
    Console.WriteLine("Knowledge base:");
    foreach (var document in documents)
    {
        Console.WriteLine($"- {document.DocumentId} | {document.Category} | {document.Title}");
    }
}

static void PrintHits(IReadOnlyList<KnowledgeHit> hits)
{
    Console.WriteLine("Retrieved evidence:");
    foreach (var hit in hits)
    {
        Console.WriteLine($"- {hit.Document.DocumentId} score={hit.Score} title={hit.Document.Title}");
    }

    Console.WriteLine();
}

static void PrintRun(ResearchReviewRun run)
{
    Console.WriteLine("=== Agent 1: ResearchAgent Draft ===");
    PrintAnswer(run.ResearchDraft, labelPrefix: "Draft");
    Console.WriteLine("Raw JSON:");
    Console.WriteLine(run.ResearchAgentRawOutput);
    Console.WriteLine();

    Console.WriteLine("=== Agent 2: ReviewerAgent Review ===");
    PrintAnswer(run.FinalAnswer, labelPrefix: "Reviewed");
    Console.WriteLine("Raw JSON:");
    Console.WriteLine(run.ReviewerAgentRawOutput);
    Console.WriteLine();

    Console.WriteLine("=== Final Validated Output ===");
    PrintAnswer(run.FinalAnswer, labelPrefix: "Final");
}

static void PrintAnswer(ResearchAnswer answer, string labelPrefix)
{
    Console.WriteLine($"{labelPrefix} Approved: {answer.Approved}");
    Console.WriteLine($"{labelPrefix} Confidence: {answer.Confidence}");
    Console.WriteLine($"{labelPrefix} Answer:");
    Console.WriteLine(answer.Answer);
    Console.WriteLine();

    Console.WriteLine($"{labelPrefix} Key Points:");
    foreach (var item in answer.KeyPoints)
    {
        Console.WriteLine($"- {item}");
    }

    Console.WriteLine($"{labelPrefix} Citations:");
    foreach (var citation in answer.Citations)
    {
        Console.WriteLine($"- {citation}");
    }

    Console.WriteLine($"{labelPrefix} Unsupported Claims:");
    if (answer.UnsupportedClaims.Count == 0)
    {
        Console.WriteLine("- none");
        return;
    }

    foreach (var claim in answer.UnsupportedClaims)
    {
        Console.WriteLine($"- {claim}");
    }
}
