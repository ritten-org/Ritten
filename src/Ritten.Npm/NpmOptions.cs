namespace Ritten.Npm;

/// <summary>
/// Settings for the NPM client.
/// </summary>
public class NpmOptions
{
    /// <summary>
    /// The environment variable the registry's token is read from.
    /// </summary>
    public const string TokenVariable = "RITTEN_NPM_TOKEN";

    /// <summary>
    /// The token to use when authenticating with the registry.
    /// </summary>
    /// <remarks>
    /// When missing,<see cref="Steps.NpmAuthenticate"/> prompts for user input.
    /// </remarks>
    public string? Token { get; set; }

    /// <summary>
    /// Configures the given options based on the current environment.
    /// </summary>
    public static void ConfigureFromEnvironment(NpmOptions options) =>
        ConfigureFromEnvironment(options, Environment.GetEnvironmentVariable);

    /// <summary>
    /// Configures the given options from the given environment.
    /// </summary>
    internal static void ConfigureFromEnvironment(NpmOptions options, Func<string, string?> envVar) =>
        options.Token = envVar(TokenVariable);
}
