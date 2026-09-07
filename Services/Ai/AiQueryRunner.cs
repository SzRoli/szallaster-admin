using System.Data;
using System.Globalization;
using System.Text;
using foglalas.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace foglalas.Services.Ai;

/// <summary>Egy lefuttatott lekérdezés eredménye a modell számára.</summary>
public record AiQueryResult(bool Ok, string Text, int RowCount, string? Error);

/// <summary>
/// Az AI súgó egyetlen adatelérési pontja. Csak ellenőrzött SELECT-et futtat, a partner
/// nézeteire szűkítve (AiDataSchema.CtePrefix), visszagörgetett tranzakcióban, sor- és
/// időkorláttal. Írás semmilyen úton nem lehetséges innen.
/// </summary>
public class AiQueryRunner
{
    /// <summary>Ennyi sort adunk vissza a modellnek — a többit levágjuk (a promptot is védi).</summary>
    private const int MaxRows = 200;

    private const int MaxCellLength = 300;
    private const int CommandTimeoutSeconds = 20;

    private readonly AppDbContext _db;

    public AiQueryRunner(AppDbContext db) => _db = db;

    /// <summary>
    /// Lefuttatja a modell lekérdezését a megadott partner adataira. A hibát nem dobjuk
    /// tovább: a modell megkapja szövegként, és javított lekérdezéssel újrapróbálkozhat.
    /// </summary>
    public async Task<AiQueryResult> RunAsync(string sql, int partnerId, CancellationToken ct = default)
    {
        if (!AiSqlGuard.TryValidate(sql, out var safeSql, out var guardError))
            return new AiQueryResult(false, "", 0, guardError);

        var connection = (SqlConnection)_db.Database.GetDbConnection();
        var opened = false;

        try
        {
            if (connection.State != ConnectionState.Open)
            {
                await connection.OpenAsync(ct);
                opened = true;
            }

            // Védelem a mélyben: a lekérdezés tranzakcióban fut, amit MINDIG visszagörgetünk.
            // Így egy esetleg átcsúszott írási kísérlet sem hagyna nyomot az adatbázisban.
            await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);

            string text;
            int rows;
            // Az olvasót a visszagörgetés ELŐTT le kell zárni: nyitott DataReader mellett a
            // Rollback "There is already an open DataReader..." hibával szállna el.
            await using (var cmd = connection.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandTimeout = CommandTimeoutSeconds;
                cmd.CommandText = AiDataSchema.CtePrefix + "\n" + safeSql;
                cmd.Parameters.Add(new SqlParameter("@pid", SqlDbType.Int) { Value = partnerId });

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                (text, rows) = await FormatAsync(reader, ct);
            }

            await tx.RollbackAsync(ct);

            return new AiQueryResult(true, text, rows, null);
        }
        catch (SqlException ex)
        {
            return new AiQueryResult(false, "", 0, $"SQL hiba: {ex.Message}");
        }
        catch (Exception ex)
        {
            return new AiQueryResult(false, "", 0, $"A lekérdezés nem futott le: {ex.Message}");
        }
        finally
        {
            if (opened) await connection.CloseAsync();
        }
    }

    /// <summary>Az eredmény tömör, pipe-elválasztású táblázat — ez megy vissza a modellnek.</summary>
    private static async Task<(string Text, int Rows)> FormatAsync(SqlDataReader reader, CancellationToken ct)
    {
        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(" | ", columns));

        var rows = 0;
        var truncated = false;
        while (await reader.ReadAsync(ct))
        {
            if (rows >= MaxRows)
            {
                truncated = true;
                break;
            }

            var values = new string[columns.Length];
            for (var i = 0; i < columns.Length; i++)
                values[i] = Cell(reader, i);

            sb.AppendLine(string.Join(" | ", values));
            rows++;
        }

        if (rows == 0) sb.AppendLine("(nincs találat)");
        if (truncated) sb.AppendLine($"(csak az első {MaxRows} sor látszik — szűkítsd a lekérdezést vagy összesíts)");

        return (sb.ToString(), rows);
    }

    private static string Cell(SqlDataReader reader, int i)
    {
        if (reader.IsDBNull(i)) return "";

        var value = reader.GetValue(i);
        var text = value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            TimeSpan ts => ts.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
            decimal d => d.ToString("0.##", CultureInfo.InvariantCulture),
            double d => d.ToString("0.####", CultureInfo.InvariantCulture),
            bool b => b ? "igen" : "nem",
            _ => value.ToString() ?? ""
        };

        text = text.Replace("\r", " ").Replace("\n", " ").Replace("|", "/");
        return text.Length > MaxCellLength ? text[..MaxCellLength] + "…" : text;
    }
}
