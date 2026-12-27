using System.Data;
using Microsoft.Data.SqlClient;

namespace DialerApi.Api.Legacy;

internal static class SqlHelper
{
    internal static string connectionString { get; private set; } = string.Empty;

    internal static void Configure(string value) => connectionString =
        string.IsNullOrWhiteSpace(value)
            ? throw new InvalidOperationException("ConnectionStrings:DialerDatabase is not configured.")
            : value;

    internal static int ExecuteNonQuery(ref SqlCommand command, string procedure) =>
        Execute(command, procedure, static command => command.ExecuteNonQuery());

    internal static object? ExecuteScaler(ref SqlCommand command, string procedure) =>
        Execute(command, procedure, static command => command.ExecuteScalar());

    internal static object? ExecuteScalerInTrans(SqlCommand command, string procedure) =>
        Execute(command, procedure, static command => command.ExecuteScalar());

    internal static int ExecuteNonQueryInTrans(SqlCommand command, string procedure) =>
        Execute(command, procedure, static command => command.ExecuteNonQuery());

    internal static DataSet ExecuteDS(ref SqlCommand command, string procedure)
    {
        using var connection = OpenConnection();
        using var adapter = new SqlDataAdapter(command);
        Prepare(command, connection, procedure);
        var data = new DataSet();
        adapter.Fill(data);
        return data;
    }

    internal static DataSet ExecuteDSDayMonthYear(ref SqlCommand command, string procedure)
    {
        using var connection = OpenConnection();
        using (var dateFormatCommand = connection.CreateCommand())
        {
            dateFormatCommand.CommandText = "SET DATEFORMAT dmy;";
            dateFormatCommand.ExecuteNonQuery();
        }

        using var adapter = new SqlDataAdapter(command);
        Prepare(command, connection, procedure);
        var data = new DataSet();
        adapter.Fill(data);
        return data;
    }

    internal static async Task<DataSet> ExecuteDSAsync(SqlCommand command, string procedure)
    {
        await using var connection = new SqlConnection(connectionString);
        Prepare(command, connection, procedure);
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        var table = new DataTable();
        table.Load(reader);
        var data = new DataSet();
        data.Tables.Add(table);
        return data;
    }

    internal static async Task<DataSet> ExecuteDSWithRetryAsync(SqlCommand command, string procedure, int maxRetries = 3)
    {
        for (var attempt = 1; ; attempt++)
        {
            try { return await ExecuteDSAsync(command, procedure); }
            catch (SqlException exception) when (attempt < maxRetries && exception.Number is -2 or 53 or 40)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt));
            }
        }
    }

    internal static async Task<int> NewExecuteNonQueryAsync(SqlCommand command, string procedure)
    {
        await using var connection = new SqlConnection(connectionString);
        Prepare(command, connection, procedure);
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync();
    }

    internal static void ExecuteBulk(DataTable table, string destinationTable)
    {
        using var connection = OpenConnection();
        using var bulk = new SqlBulkCopy(connection)
        {
            DestinationTableName = destinationTable,
            BulkCopyTimeout = 120,
            EnableStreaming = true
        };
        bulk.WriteToServer(table);
    }

    internal static bool ExecuteBulkCopyOnDataTable(DataTable table, string destinationTable)
    {
        ExecuteBulk(table, destinationTable);
        return true;
    }

    internal static void ErrorLogging(string message) { }

    private static T Execute<T>(SqlCommand command, string procedure, Func<SqlCommand, T> operation)
    {
        using var connection = OpenConnection();
        Prepare(command, connection, procedure);
        return operation(command);
    }

    private static SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static void Prepare(SqlCommand command, SqlConnection connection, string procedure)
    {
        command.Connection = connection;
        command.CommandText = procedure;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandTimeout = 30;
    }
}
