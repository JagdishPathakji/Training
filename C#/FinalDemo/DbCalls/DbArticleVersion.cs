using FinalDemo.Models.POCO;
using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

public static class DbArticleVersion
{
    public static int SubmitForReview(
        Guid objVersionId,
        Guid objAuthorId)
    {
        const string strQuery = """
            UPDATE ARTICLE_VERSION av
            INNER JOIN ARTICLE a
                ON a.article_id = av.article_id
            INNER JOIN STATUS sDraft
                ON sDraft.status_name = @DraftStatusName
            INNER JOIN STATUS sPendingReview
                ON sPendingReview.status_name =
                    @PendingReviewStatusName
            SET av.status_id = sPendingReview.status_id
            WHERE av.version_id = UUID_TO_BIN(@VersionId, 1)
              AND a.author_id = UUID_TO_BIN(@AuthorId, 1)
              AND av.status_id = sDraft.status_id;
            """;

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlCommand objCommand =
            new MySqlCommand(
                strQuery,
                objConnection);

        objCommand.Parameters.Add(
            "@VersionId",
            MySqlDbType.VarChar,
            36).Value =
                objVersionId.ToString();

        objCommand.Parameters.Add(
            "@AuthorId",
            MySqlDbType.VarChar,
            36).Value =
                objAuthorId.ToString();

        objCommand.Parameters.Add(
            "@DraftStatusName",
            MySqlDbType.VarChar,
            50).Value = "Draft";

        objCommand.Parameters.Add(
            "@PendingReviewStatusName",
            MySqlDbType.VarChar,
            50).Value =
                "Pending Editor Review";

        int intRowsAffected =
            objCommand.ExecuteNonQuery();

        return intRowsAffected;
    }

    public static int? GetNextVersionNumber(
        Guid objArticleId,
        Guid objAuthorId)
    {
        const string strQuery = """
            SELECT
                MAX(av.version_number) + 1 AS next_version_number
            FROM ARTICLE a
            INNER JOIN ARTICLE_VERSION av
                ON av.article_id = a.article_id
            WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
            AND a.author_id = UUID_TO_BIN(@AuthorId, 1)
            GROUP BY a.article_id;
            """;

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlCommand objCommand =
            new MySqlCommand(
                strQuery,
                objConnection);

        objCommand.Parameters.Add(
            "@ArticleId",
            MySqlDbType.VarChar,
            36).Value =
                objArticleId.ToString();

        objCommand.Parameters.Add(
            "@AuthorId",
            MySqlDbType.VarChar,
            36).Value =
                objAuthorId.ToString();

        object? objResult =
            objCommand.ExecuteScalar();

        if (objResult is null ||
            objResult == DBNull.Value)
        {
            return null;
        }

        return Convert.ToInt32(objResult);
    }

    public static void SaveNewVersion(
        ArticleVersion objArticleVersion,
        List<ContentBlock> lstContentBlock)
    {
        const string strInsertVersionQuery = """
            INSERT INTO ARTICLE_VERSION
            (
                version_id,
                article_id,
                version_number,
                title,
                status_id,
                created_by
            )
            VALUES
            (
                UUID_TO_BIN(@VersionId, 1),
                UUID_TO_BIN(@ArticleId, 1),
                @VersionNumber,
                @Title,
                @StatusId,
                UUID_TO_BIN(@CreatedBy, 1)
            );
            """;

        const string strInsertContentBlockQuery = """
            INSERT INTO CONTENT_BLOCK
            (
                block_id,
                version_id,
                block_type_id,
                content_data,
                sequence_order
            )
            VALUES
            (
                UUID_TO_BIN(@BlockId, 1),
                UUID_TO_BIN(@VersionId, 1),
                @BlockTypeId,
                @ContentData,
                @SequenceOrder
            );
            """;

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlTransaction objTransaction =
            objConnection.BeginTransaction();

        try
        {
            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strInsertVersionQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticleVersion.VersionId.ToString();

                objCommand.Parameters.Add(
                    "@ArticleId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticleVersion.ArticleId.ToString();

                objCommand.Parameters.Add(
                    "@VersionNumber",
                    MySqlDbType.Int32).Value =
                        objArticleVersion.VersionNumber;

                objCommand.Parameters.Add(
                    "@Title",
                    MySqlDbType.VarChar,
                    255).Value =
                        objArticleVersion.Title;

                objCommand.Parameters.Add(
                    "@StatusId",
                    MySqlDbType.Int32).Value =
                        objArticleVersion.StatusId;

                objCommand.Parameters.Add(
                    "@CreatedBy",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticleVersion.CreatedBy.ToString();

                int intVersionRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intVersionRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "New article version was not inserted.");
                }
            }

            foreach (ContentBlock objContentBlock
                in lstContentBlock)
            {
                using MySqlCommand objCommand =
                    new MySqlCommand(
                        strInsertContentBlockQuery,
                        objConnection,
                        objTransaction);

                objCommand.Parameters.Add(
                    "@BlockId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objContentBlock.BlockId.ToString();

                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objContentBlock.VersionId.ToString();

                objCommand.Parameters.Add(
                    "@BlockTypeId",
                    MySqlDbType.Int32).Value =
                        objContentBlock.BlockTypeId;

                objCommand.Parameters.Add(
                    "@ContentData",
                    MySqlDbType.Text).Value =
                        objContentBlock.ContentData;

                objCommand.Parameters.Add(
                    "@SequenceOrder",
                    MySqlDbType.Int32).Value =
                        objContentBlock.SequenceOrder;

                int intContentBlockRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intContentBlockRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Content block was not inserted.");
                }
            }

            objTransaction.Commit();
        }
        catch
        {
            objTransaction.Rollback();
            throw;
        }
    }
}