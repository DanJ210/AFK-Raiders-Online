namespace AFKRaiders.Server.Hosting;

public sealed class InMemoryGameplayRuntimePolicy
{
    public const string LiveTestingEnvironmentName = "LiveTesting";

    public InMemoryGameplayRuntimePolicy(IHostEnvironment environment, IConfiguration configuration)
    {
        EnvironmentName = environment.EnvironmentName;
        IsDevelopment = environment.IsDevelopment();
        IsLiveTesting = environment.IsEnvironment(LiveTestingEnvironmentName)
            && configuration.GetValue("LiveTesting:Enabled", false)
            && !environment.IsProduction();
        IsGameplayEnabled = IsDevelopment || IsLiveTesting;
    }

    public string EnvironmentName { get; }
    public bool IsDevelopment { get; }
    public bool IsLiveTesting { get; }
    public bool IsGameplayEnabled { get; }
}
