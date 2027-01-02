namespace AFKRaiders.Server.Domain;

public sealed record LifeDecisionOptions
{
    public static LifeDecisionOptions Default { get; } = new();

    public LifeDecisionOptions(bool Enabled = false, bool Below10Retreat = false)
    {
        if (Below10Retreat && !Enabled)
            throw new ArgumentException(
                "Life:Below10Retreat cannot be enabled without Life:Enabled.");
        this.Enabled = Enabled;
        this.Below10Retreat = Below10Retreat;
    }

    public bool Enabled { get; init; }
    public bool Below10Retreat { get; init; }
}
