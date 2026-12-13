using FinalDemo.Models.POCO;
using MySql.Data.MySqlClient;

namespace FinalDemo.DbCalls;

public static class DbArticleReview
{
    public static Guid SaveDecision(
        EditorialReview objEditorialReview)
    {
        const string strGetVersionQuery = """
            SELECT
                BIN_TO_UUID(av.article_id, 1) AS article_id,
                BIN_TO_UUID(av.created_by, 1) AS author_id
            FROM ARTICLE_VERSION av
            INNER JOIN STATUS s
                ON s.status_id = av.status_id
            WHERE av.version_id = UUID_TO_BIN(@VersionId, 1)
              AND s.status_name = 'Pending Editor Review'
            FOR UPDATE;
            """;

        const string strCheckEditorRoleQuery = """
            SELECT EXISTS
            (
                SELECT 1
                FROM USER_ROLE ur
                INNER JOIN ROLE r
                    ON r.role_id = ur.role_id
                WHERE ur.user_id = UUID_TO_BIN(@EditorId, 1)
                  AND r.role_name = 'Editor'
            );
            """;

        const string strInsertReviewQuery = """
            INSERT INTO EDITORIAL_REVIEW
            (
                review_id,
                version_id,
                editor_id,
                decision,
                feedback
            )
            VALUES
            (
                UUID_TO_BIN(@ReviewId, 1),
                UUID_TO_BIN(@VersionId, 1),
                UUID_TO_BIN(@EditorId, 1),
                @Decision,
                @Feedback
            );
            """;

        const string strUpdateVersionStatusQuery = """
            UPDATE ARTICLE_VERSION av
            INNER JOIN STATUS sNew
                ON sNew.status_name = @Decision
            INNER JOIN STATUS sPending
                ON sPending.status_name =
                    'Pending Editor Review'
            SET av.status_id = sNew.status_id
            WHERE av.version_id = UUID_TO_BIN(@VersionId, 1)
              AND av.status_id = sPending.status_id;
            """;

        const string strUpdatePublishedVersionQuery = """
            UPDATE ARTICLE
            SET current_published_version_id =
                UUID_TO_BIN(@VersionId, 1)
            WHERE article_id = UUID_TO_BIN(@ArticleId, 1);
            """;

        using MySqlConnection objConnection =
            DbConnection.Create();

        objConnection.Open();

        using MySqlTransaction objTransaction =
            objConnection.BeginTransaction();

        try
        {
            Guid objArticleId;
            Guid objAuthorId;

            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strGetVersionQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.VersionId.ToString();

                using MySqlDataReader objReader =
                    objCommand.ExecuteReader();

                if (!objReader.Read())
                {
                    throw new InvalidOperationException(
                        "The version was not found or is not pending review.");
                }

                objArticleId = Guid.Parse(
                    objReader.GetString("article_id"));

                objAuthorId = Guid.Parse(
                    objReader.GetString("author_id"));
            }

            if (objEditorialReview.EditorId == objAuthorId)
            {
                throw new InvalidOperationException(
                    "An editor cannot review their own article.");
            }

            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strCheckEditorRoleQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@EditorId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.EditorId.ToString();

                object? objResult =
                    objCommand.ExecuteScalar();

                bool boolIsEditor =
                    objResult is not null &&
                    objResult != DBNull.Value &&
                    Convert.ToBoolean(objResult);

                if (!boolIsEditor)
                {
                    throw new InvalidOperationException(
                        "The selected user does not have the Editor role.");
                }
            }

            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strInsertReviewQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@ReviewId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.ReviewId.ToString();

                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.VersionId.ToString();

                objCommand.Parameters.Add(
                    "@EditorId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.EditorId.ToString();

                objCommand.Parameters.Add(
                    "@Decision",
                    MySqlDbType.VarChar,
                    50).Value =
                        objEditorialReview.Decision;

                objCommand.Parameters.Add(
                    "@Feedback",
                    MySqlDbType.Text).Value =
                        objEditorialReview.Feedback;

                int intReviewRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intReviewRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Editorial review was not inserted.");
                }
            }

            using (MySqlCommand objCommand =
                new MySqlCommand(
                    strUpdateVersionStatusQuery,
                    objConnection,
                    objTransaction))
            {
                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.VersionId.ToString();

                objCommand.Parameters.Add(
                    "@Decision",
                    MySqlDbType.VarChar,
                    50).Value =
                        objEditorialReview.Decision;

                int intVersionRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intVersionRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Article version status was not updated.");
                }
            }

            if (objEditorialReview.Decision == "Published")
            {
                using MySqlCommand objCommand =
                    new MySqlCommand(
                        strUpdatePublishedVersionQuery,
                        objConnection,
                        objTransaction);

                objCommand.Parameters.Add(
                    "@ArticleId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objArticleId.ToString();

                objCommand.Parameters.Add(
                    "@VersionId",
                    MySqlDbType.VarChar,
                    36).Value =
                        objEditorialReview.VersionId.ToString();

                int intArticleRowsAffected =
                    objCommand.ExecuteNonQuery();

                if (intArticleRowsAffected != 1)
                {
                    throw new InvalidOperationException(
                        "Current published version was not updated.");
                }
            }

            objTransaction.Commit();

            return objArticleId;
        }
        catch
        {
            objTransaction.Rollback();
            throw;
        }
    }
}