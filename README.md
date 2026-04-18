# nl-agent-framework-multi-agent-research-review

An educational local C# project showing how a small multi-agent workflow can stay grounded by combining deterministic retrieval, narrow agent roles, and strict structured-output validation.

This version uses a **research and review** scenario with seeded documents, a sequential two-agent workflow, and final citation validation before results are shown.

## Overview

This repository demonstrates a practical multi-agent control flow:

1. Load runtime configuration for provider, endpoint, model, and retrieval depth.
2. Accept a user question from the console.
3. Run deterministic lexical retrieval over a small seeded knowledge base.
4. Ask `ResearchAgent` to draft a grounded JSON answer from retrieved evidence only.
5. Ask `ReviewerAgent` to remove weak claims, approve only supported content, and return final JSON.
6. Normalize, validate, and print the final answer with citations and unsupported-claim tracking.

The result is a real multi-agent workflow without unnecessary orchestration noise.

## What This Project Demonstrates

- Microsoft Agent Framework agent creation with `ChatClientAgent`
- Sequential workflow with distinct researcher and reviewer roles
- OpenAI-compatible chat model integration for Azure AI Foundry, Azure OpenAI, or other compatible endpoints
- Deterministic lexical retrieval before any agent execution
- Structured JSON output contracts for both agents
- Deterministic normalization and validation of citations, confidence, and answer shape
- Small inspectable architecture that keeps multi-agent behavior easy to reason about

## Prerequisites

- .NET 10 SDK or later
- A deployed OpenAI-compatible chat model
- One of these endpoint styles:
  - Azure AI Foundry project endpoint such as `https://YOUR-RESOURCE.services.ai.azure.com/api/projects/YOUR-PROJECT`
  - Azure OpenAI v1 endpoint such as `https://YOUR-RESOURCE.openai.azure.com/openai/v1/`
- A valid API key for that endpoint

If you provide a Foundry project endpoint, the app resolves it to the matching Azure OpenAI v1 inference endpoint before making chat calls.

## Quick Start

From the project root:

```bash
dotnet run --project AgentFrameworkMultiAgentResearchReview
```

Console commands:

- `/sample`
- `/docs`
- `/exit`

The app prints endpoint details, lets you inspect the seeded documents, and then runs the retrieval-plus-review workflow for each question.

## Configuration

Default settings are in `AgentFrameworkMultiAgentResearchReview/appsettings.json` under `Agent`.

Example:

```json
{
  "Agent": {
    "Provider": "foundry-openai",
    "BaseUrl": "https://YOUR-RESOURCE.services.ai.azure.com/api/projects/YOUR-PROJECT",
    "ApiKey": "replace-me",
    "ModelId": "gpt-oss-120b",
    "TopDocumentCount": 3
  }
}
```

Environment variable overrides use prefix `MARR_`:

- `MARR_Agent__Provider`
- `MARR_Agent__BaseUrl`
- `MARR_Agent__ApiKey`
- `MARR_Agent__ModelId`
- `MARR_Agent__TopDocumentCount`

The app accepts either of these endpoint styles in `BaseUrl`:

- Foundry project endpoint: `https://<resource>.services.ai.azure.com/api/projects/<project>`
- Azure OpenAI v1 endpoint: `https://<resource>.openai.azure.com/openai/v1/`

If you provide the Foundry project endpoint, the app automatically resolves it to the matching Azure OpenAI v1 inference endpoint for direct model calls.

## How It Works

1. `Program.cs` loads config, resolves the chat endpoint, seeds the knowledge base, and runs the console loop.
2. `KnowledgeBaseSearchService` performs deterministic lexical retrieval and formats the selected evidence for prompting.
3. `ResearchReviewService` builds agent instructions and prompts for both `ResearchAgent` and `ReviewerAgent`.
4. `ResearchAgent` returns a draft JSON answer limited to supplied evidence.
5. `ReviewerAgent` reviews the draft, removes unsupported claims, and returns the final approved JSON.
6. `ResearchReviewService` extracts JSON, normalizes text and citations, and validates the final structure against retrieved documents.
7. The console prints the retrieved evidence, draft output, reviewed output, and final validated answer.

## Project Structure

```text
.
+-- AgentFrameworkMultiAgentResearchReview.slnx
+-- AgentFrameworkMultiAgentResearchReview/
|   +-- AgentFrameworkMultiAgentResearchReview.csproj
|   +-- Program.cs
|   +-- appsettings.json
|   +-- App/
|   |   +-- AgentAppConfig.cs
|   +-- Data/
|   |   +-- SeedKnowledgeBase.cs
|   +-- Domain/
|   |   +-- KnowledgeDocument.cs
|   |   +-- ResearchAnswer.cs
|   +-- Services/
|       +-- KnowledgeBaseSearchService.cs
|       +-- ResearchReviewService.cs
+-- LICENSE
+-- README.md
```

## Grounding Guarantees

- Retrieval happens before agent execution and uses a deterministic local scoring step
- Both agents are constrained to a fixed JSON schema
- Final citations must reference only retrieved document ids
- Confidence is normalized to `high`, `medium`, or `low`
- Inline citation markers and formatting artifacts are removed before the answer is trusted
- Weak or fabricated claims are expected to be moved into `unsupportedClaims`

## Tests

There is no automated test project in this repo yet.

## License

See the [LICENSE](LICENSE) file for details.

## Contributing

Contributions are welcome for improvements within current project scope.

Suggested areas:

- Add automated tests for retrieval, endpoint resolution, and structured-output validation
- Replace the seeded knowledge base with Azure AI Search or another external store
- Add richer retrieval scoring while preserving determinism and inspectability
- Extend the workflow with additional review or policy agents without losing grounded-output guarantees
