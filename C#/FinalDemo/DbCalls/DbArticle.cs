using FinalDemo.Models.POCO;
using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

public static class DbArticle
{
    public static void SaveNewArticle(
        Article objArticle,
        ArticleVersion objArticleVersion,
        List<ContentBlock> lstContentBlock)
    {
        const string strInsertArticleQuery = """
            INSERT INTO ARTICLE
            (
                article_id,
                author_id,
                current_published_version_id
            )
            VALUES
            (
                UUID_TO_BIN(@ArticleId, 1),
                UUID_TO_BIN(@AuthorId, 1),
                NULL
            );
            """;

        const string strInsertArticleVersionQuery = """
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
                    strInsertArticleQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@ArticleId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticle.ArticleId.ToString();

                objCommand.Parameters.Add(
                    "@AuthorId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticle.AuthorId.ToString();

                int intArticleRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intArticleRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Article was not inserted.");
                }
            }

            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strInsertArticleVersionQuery,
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

                int intArticleVersionRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intArticleVersionRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Article version was not inserted.");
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