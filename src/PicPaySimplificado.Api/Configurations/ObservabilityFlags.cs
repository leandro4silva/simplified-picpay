namespace PicPaySimplificado.Api.Configurations;

internal static class ObservabilityFlags
{
    /// <summary>
    /// Variável simples (sem __) para o ConfigMap do Kubernetes; evita ambiguidade de binding.
    /// </summary>
    private const string EnvDisable = "PICPAY_OBSERVABILITY_DISABLED";

    public static bool IsDisabled(IConfiguration configuration) =>
        string.Equals(Environment.GetEnvironmentVariable(EnvDisable), "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Environment.GetEnvironmentVariable(EnvDisable), "1", StringComparison.OrdinalIgnoreCase)
        || configuration.GetValue<bool>("Observability:Disabled");
}
