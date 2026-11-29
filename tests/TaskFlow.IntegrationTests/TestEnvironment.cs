using System.Runtime.CompilerServices;

namespace TaskFlow.IntegrationTests;

internal static class TestEnvironment
{
    [ModuleInitializer]
    internal static void Initialize() =>
        Environment.SetEnvironmentVariable(
            "Jwt__SigningKey",
            "integration-tests-only-signing-key-0123456789");
}