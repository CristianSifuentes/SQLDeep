using Microsoft.Data.SqlClient;
using Musa.Demo.Mensajeria;

namespace Musa.Demo.Datos;

/// <summary>
/// Escena 35 · la bandeja de entrada COMPARTIDA: una tabla con PRIMARY KEY (Receptor, EventoId). Dos instancias de un
/// receptor que compiten por la misma cola preguntan aquí, y el INSERT es el árbitro: el primero entra, el segundo choca con
/// la clave (error 2627) y sabe que es un duplicado. Mismo patrón que la reserva de la escena 18: la base decide, no un SELECT.
///
/// Es lo PRIMERO que escribe en una base en todo el demo (DC2 decía «solo lectura»): por eso usa su propia conexión
/// (MUSA_BANDEJA) y su propia tabla, idealmente en una base de mensajería aparte de la de Musa. Nunca toca las 9 tablas.
///
/// Límite honesto: aquí el efecto (mandar un email) no está en la base, así que no puede ir en la misma transacción que el
/// INSERT. Si el proceso muere ENTRE el INSERT y el efecto, el evento queda como procesado sin efecto (como mucho una vez).
/// Un efecto que SÍ vive en la base (bajar stock) va en la misma transacción que el INSERT: eso es «exactamente un efecto».
/// </summary>
public sealed class BandejaDeEntradaSql : IBandejaDeEntrada
{
    private const int ClaveDuplicada = 2627, IndiceUnicoDuplicado = 2601;
    private readonly string _conexion;

    private BandejaDeEntradaSql(string conexion) => _conexion = conexion;

    /// <summary>Crea la tabla si no existe (idempotente: la llaman todas las instancias al arrancar).</summary>
    public static async Task<BandejaDeEntradaSql> CrearAsync(string conexion, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(conexion);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand("""
            IF OBJECT_ID(N'dbo.BandejaDeEntrada', N'U') IS NULL
                CREATE TABLE dbo.BandejaDeEntrada (
                    Receptor    NVARCHAR(100)    NOT NULL,
                    EventoId    UNIQUEIDENTIFIER NOT NULL,
                    ProcesadoEn DATETIME2(3)     NOT NULL CONSTRAINT DF_BandejaDeEntrada_ProcesadoEn DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT PK_BandejaDeEntrada PRIMARY KEY (Receptor, EventoId));
            """, c);
        await cmd.ExecuteNonQueryAsync(ct);
        return new BandejaDeEntradaSql(conexion);
    }

    public async ValueTask<bool> PrimeraVezAsync(string receptor, Guid eventoId, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_conexion);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand("INSERT INTO dbo.BandejaDeEntrada (Receptor, EventoId) VALUES (@r, @e)", c);
        cmd.Parameters.Add(new SqlParameter("@r", System.Data.SqlDbType.NVarChar, 100) { Value = receptor });
        cmd.Parameters.Add(new SqlParameter("@e", System.Data.SqlDbType.UniqueIdentifier) { Value = eventoId });
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
            return true;
        }
        catch (SqlException ex) when (ex.Number is ClaveDuplicada or IndiceUnicoDuplicado)
        {
            return false; // otra instancia (o una entrega anterior) ya lo procesó
        }
    }

    public async ValueTask OlvidarAsync(string receptor, Guid eventoId, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_conexion);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand("DELETE FROM dbo.BandejaDeEntrada WHERE Receptor = @r AND EventoId = @e", c);
        cmd.Parameters.Add(new SqlParameter("@r", System.Data.SqlDbType.NVarChar, 100) { Value = receptor });
        cmd.Parameters.Add(new SqlParameter("@e", System.Data.SqlDbType.UniqueIdentifier) { Value = eventoId });
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int> ProcesadosAsync(string receptor, CancellationToken ct = default)
    {
        await using var c = new SqlConnection(_conexion);
        await c.OpenAsync(ct);
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.BandejaDeEntrada WHERE Receptor = @r", c);
        cmd.Parameters.AddWithValue("@r", receptor);
        return (int)(await cmd.ExecuteScalarAsync(ct))!;
    }
}
