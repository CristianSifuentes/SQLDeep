using System.Text;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 40 · el emulador OFICIAL de Azure Service Bus (mcr.microsoft.com/azure-messaging/servicebus-emulator), con el SQL
/// Server que necesita, en una red propia. Testcontainers los crea y los destruye. La cadena de conexión es la pública de
/// desarrollo que documenta Microsoft (SAS_KEY_VALUE): no es un secreto y no sirve contra Azure real.
/// </summary>
public sealed class ServiceBusEmulador : IAsyncLifetime
{
    private const string Clave = "SAS_KEY_VALUE"; // valor fijo y público del emulador
    private readonly string _claveSql = $"Prueba-{Guid.NewGuid():N}!Aa1";
    private readonly INetwork _red = new NetworkBuilder().Build();
    private IContainer? _sql;
    private IContainer? _emulador;

    // Las entidades se crean con el cliente de administración; el archivo solo declara el namespace (obligatorio).
    private const string Configuracion = """
        { "UserConfig": { "Namespaces": [ { "Name": "sbemulatorns", "Queues": [], "Topics": [] } ], "Logging": { "Type": "File" } } }
        """;

    public string Conexion => $"Endpoint=sb://{_emulador!.Hostname}:{_emulador.GetMappedPublicPort(5672)};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey={Clave};UseDevelopmentEmulator=true;";
    public string ConexionAdministracion => $"Endpoint=sb://{_emulador!.Hostname}:{_emulador.GetMappedPublicPort(5300)};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey={Clave};UseDevelopmentEmulator=true;";

    public async Task InitializeAsync()
    {
        await _red.CreateAsync();
        _sql = new ContainerBuilder("mcr.microsoft.com/mssql/server:2022-latest")
            .WithNetwork(_red).WithNetworkAliases("sqlemulador")
            .WithEnvironment("ACCEPT_EULA", "Y")
            .WithEnvironment("MSSQL_SA_PASSWORD", _claveSql)
            .WithEnvironment("MSSQL_MEMORY_LIMIT_MB", "1024")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("SQL Server is now ready for client connections"))
            .Build();
        await _sql.StartAsync();

        _emulador = new ContainerBuilder("mcr.microsoft.com/azure-messaging/servicebus-emulator:latest")
            .WithNetwork(_red)
            .WithEnvironment("ACCEPT_EULA", "Y")
            .WithEnvironment("SQL_SERVER", "sqlemulador")
            .WithEnvironment("MSSQL_SA_PASSWORD", _claveSql)
            .WithEnvironment("SQL_WAIT_INTERVAL", "0")
            .WithResourceMapping(Encoding.UTF8.GetBytes(Configuracion), "/ServiceBus_Emulator/ConfigFiles/Config.json")
            .WithPortBinding(5672, assignRandomHostPort: true)
            .WithPortBinding(5300, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Emulator Service is Successfully Up!"))
            .Build();
        await _emulador.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_emulador is not null) await _emulador.DisposeAsync();
        if (_sql is not null) await _sql.DisposeAsync();
        await _red.DisposeAsync();
    }
}
