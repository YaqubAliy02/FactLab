namespace FactLab.EldSimulator;

public class SimulatorOptions
{
    public const string Section = "Simulator";

    /// <summary>Where the API is. In Docker Compose: http://nginx (through the load balancer).</summary>
    public string ApiBaseUrl { get; set; } = "http://localhost:8080";

    /// <summary>How much faster than real time. 60 = one real second is one simulated minute.</summary>
    public double TimeScale { get; set; } = 60;

    /// <summary>How often each truck sends a ping (real seconds).</summary>
    public double TickSeconds { get; set; } = 2;

    /// <summary>This truck's driver skips breaks, so the map shows HOS violations. 0 = nobody.</summary>
    public int ViolatorTruckId { get; set; } = 6;
}
