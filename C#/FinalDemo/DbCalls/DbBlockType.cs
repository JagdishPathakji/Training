using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

public static class DbBlockType
{
    public static Dictionary<string, int> GetAllBlockTypeId()
    {
        const string strQuery = """
            SELECT block_type_id, type_name
            FROM BLOCK_TYPE
            ORDER BY block_type_id;
            """;

        Dictionary<string, int> dicBlockTypeId =
            new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlCommand objCommand =
            new MySqlCommand(
                strQuery,
                objConnection);

        using MySqlDataReader objReader =
            objCommand.ExecuteReader();

        while (objReader.Read())
        {
            int intBlockTypeId =
                objReader.GetInt32(
                    objReader.GetOrdinal(
                        "block_type_id"));

            string strBlockTypeName =
                objReader.GetString(
                    objReader.GetOrdinal(
                        "type_name"));

            dicBlockTypeId.Add(
                strBlockTypeName,
                intBlockTypeId);
        }

        return dicBlockTypeId;
    }
}