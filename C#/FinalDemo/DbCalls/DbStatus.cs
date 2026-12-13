using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

public static class DbStatus
{
    public static int? GetStatusIdByName(
        string strStatusName)
    {
        const string strQuery = """
            SELECT status_id
            FROM STATUS
            WHERE status_name = @StatusName
            LIMIT 1;
            """;

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlCommand objCommand =
            new MySqlCommand(
                strQuery,
                objConnection);

        objCommand.Parameters.Add(
            "@StatusName",
            MySqlDbType.VarChar,
            50).Value = strStatusName;

        object? objResult =
            objCommand.ExecuteScalar();

        if (objResult is null ||
            objResult == DBNull.Value)
        {
            return null;
        }

        return Convert.ToInt32(objResult);
    }
}