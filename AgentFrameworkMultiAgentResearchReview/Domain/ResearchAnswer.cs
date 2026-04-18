namespace AgentFrameworkMultiAgentResearchReview.Domain;

public sealed class ResearchAnswer
{
    public string Answer { get; set; } = string.Empty;
    public List<string> KeyPoints { get; set; } = [];
    public List<string> Citations { get; set; } = [];
    public List<string> UnsupportedClaims { get; set; } = [];
    public string Confidence { get; set; } = "low";
    public bool Approved { get; set; }
}
