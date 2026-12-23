using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.Data.SqlClient;

namespace Musa.Demo.IntegracionTests;

/// <summary>
/// Escena 35 · un SQL Server DE PRUEBA, en su propio contenedor, creado y destruido por Testcontainers. Nunca la base de
/// Musa. La clave se genera en cada corrida y solo vive en este proceso. Memoria limitada: Docker puede estar corriendo
/// otro SQL Server.
/// </summary>
public sealed class SqlServerReal : IAsyncLifetime
{
    private readonly string _clave = $"Prueba-{Guid.NewGuid():N}!Aa1";

    public IContainer Contenedor { get; }

    public SqlServerReal() => Contenedor = new ContainerBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithEnvironment("ACCEPT_EULA", "Y")
        .WithEnvironment("MSSQL_SA_PASSWORD", _clave)
        .WithEnvironment("MSSQL_MEMORY_LIMIT_MB", "1024")
        .WithPortBinding(1433, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("SQL Server is now ready for client connections"))
        .Build();

    public string Conexion(string baseDeDatos = "master") =>
        new SqlConnectionStringBuilder
        {
            DataSource = $"{Contenedor.Hostname},{Contenedor.GetMappedPublicPort(1433)}",
            UserID = "sa", Password = _clave, InitialCatalog = baseDeDatos, TrustServerCertificate = true, ConnectRetryCount = 5,
        }.ConnectionString;

    /// <summary>Una base nueva por prueba: «MusaMensajeria_xxxx». La bandeja nunca comparte base con los datos de Musa.</summary>
    public async Task<string> BaseNuevaAsync()
    {
        var nombre = $"MusaMensajeria_{Guid.NewGuid():N}"[..30];
        for (var intento = 1; ; intento++) // recién arrancado, SQL Server puede rechazar las primeras conexiones
        {
            try
            {
                await using var c = new SqlConnection(Conexion());
                await c.OpenAsync();
                await using var cmd = new SqlCommand($"CREATE DATABASE [{nombre}]", c);
                await cmd.ExecuteNonQueryAsync();
                return Conexion(nombre);
            }
            catch (SqlException) when (intento < 10)
            {
                await Task.Delay(2000);
            }
        }
    }

    public Task InitializeAsync() => Contenedor.StartAsync();
    public Task DisposeAsync() => Contenedor.DisposeAsync().AsTask();
}
