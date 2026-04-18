namespace AgentFrameworkMultiAgentResearchReview.Domain;

public sealed record KnowledgeDocument(
    string DocumentId,
    string Title,
    string Category,
    string Content);

public sealed record KnowledgeHit(
    KnowledgeDocument Document,
    int Score);
