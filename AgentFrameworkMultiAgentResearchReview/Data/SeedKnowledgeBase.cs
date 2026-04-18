using AgentFrameworkMultiAgentResearchReview.Domain;

namespace AgentFrameworkMultiAgentResearchReview.Data;

public static class SeedKnowledgeBase
{
    public static IReadOnlyList<KnowledgeDocument> Create() =>
    [
        new(
            "DOC-001",
            "Prompt Change Control Checklist",
            "Prompting",
            "Prompt changes should be versioned, evaluated on frozen datasets, and promoted only after measurable improvements in quality and safety. Review pass rate, refusal behavior, and structured output compliance before rollout."),
        new(
            "DOC-002",
            "RAG Retrieval Design Notes",
            "Retrieval",
            "Retrieval quality improves when the system chunks content consistently, stores stable document identifiers, and validates top-k recall against a labeled set. Use deterministic score thresholds and do not treat vector similarity as ground truth."),
        new(
            "DOC-003",
            "AI Observability Checklist",
            "Reliability",
            "Track request latency, model latency, token usage, safety failures, cache hit rate, fallback rate, and queue saturation. Correlate prompts, model ids, and policy decisions with traces so regressions can be diagnosed quickly."),
        new(
            "DOC-004",
            "Memory Safety Principles",
            "Memory",
            "Memory writes should be sanitized, bounded, and scoped by lifetime. Session memory, user memory, and knowledge memory should not be mixed without explicit policy. Retrieval should prefer evidence with clear provenance."),
        new(
            "DOC-005",
            "Agent Role Design",
            "Agents",
            "Small multi-agent systems work best when each agent has a narrow role. One agent can gather evidence and draft an answer, while another agent reviews grounding, unsupported claims, and output quality before approval."),
        new(
            "DOC-006",
            "Azure AI Cost Controls",
            "Cost",
            "Apply hard request budgets, route low-priority work to cheaper execution paths, and reuse cache-safe deterministic responses. Cost controls should exist before execution, not only in billing dashboards.")
    ];
}
