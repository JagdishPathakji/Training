using FrameworkDemo.DbCalls;
using FrameworkDemo.Models.POCO;
using FrameworkDemo.Models.DTO;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;

namespace FrameworkDemo.DbCalls
{
    public static class DbArticle
    {
        public static List<dtoArticle> GetPublishedArticles()
        {
            const string query = @"
                SELECT BIN_TO_UUID(a.article_id, 1) AS article_id,
                       BIN_TO_UUID(a.author_id, 1) AS author_id,
                       av.title, a.created_at
                FROM ARTICLE a
                INNER JOIN ARTICLE_VERSION av ON av.version_id = a.current_published_version_id
                INNER JOIN STATUS s ON s.status_id = av.status_id
                WHERE s.status_name = @PublishedStatus
                ORDER BY a.created_at DESC;";
            List<dtoArticle> articles = new List<dtoArticle>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@PublishedStatus", MySqlDbType.VarChar, 50).Value = "Published";
                    using (MySqlDataReader reader = command.ExecuteReader())
                        while (reader.Read()) articles.Add(ReadArticle(reader));
                }
            }
            return articles;
        }

        public static dtoArticle GetPublishedArticle(Guid articleId)
        {
            const string query = @"
                SELECT BIN_TO_UUID(a.article_id, 1) AS article_id,
                       BIN_TO_UUID(a.author_id, 1) AS author_id,
                       av.title, a.created_at
                FROM ARTICLE a
                INNER JOIN ARTICLE_VERSION av ON av.version_id = a.current_published_version_id
                INNER JOIN STATUS s ON s.status_id = av.status_id
                WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND s.status_name = @PublishedStatus
                LIMIT 1;";
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                    command.Parameters.Add("@PublishedStatus", MySqlDbType.VarChar, 50).Value = "Published";
                    using (MySqlDataReader reader = command.ExecuteReader())
                        return reader.Read() ? ReadArticle(reader) : null;
                }
            }
        }

        public static List<dtoArticle> GetPublishedArticlesByUsername(string username)
        {
            const string query = @"
                SELECT BIN_TO_UUID(a.article_id, 1) AS article_id,
                       BIN_TO_UUID(a.author_id, 1) AS author_id,
                       av.title, a.created_at
                FROM `USER` u
                INNER JOIN ARTICLE a ON a.author_id = u.user_id
                INNER JOIN ARTICLE_VERSION av ON av.version_id = a.current_published_version_id
                INNER JOIN STATUS s ON s.status_id = av.status_id
                WHERE u.username = @Username AND s.status_name = @PublishedStatus
                ORDER BY a.created_at DESC;";
            List<dtoArticle> articles = new List<dtoArticle>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                    command.Parameters.Add("@PublishedStatus", MySqlDbType.VarChar, 50).Value = "Published";
                    using (MySqlDataReader reader = command.ExecuteReader())
                        while (reader.Read()) articles.Add(ReadArticle(reader));
                }
            }
            return articles;
        }

        private static dtoArticle ReadArticle(MySqlDataReader reader)
        {
            return new dtoArticle
            {
                ArticleId = Guid.Parse(reader.GetString("article_id")),
                AuthorId = Guid.Parse(reader.GetString("author_id")),
                Title = reader.GetString("title"),
                CreatedAt = reader.GetDateTime("created_at")
            };
        }

        public static bool DeleteOwnedArticle(Guid articleId, string username)
        {
            const string clearPublishedVersionQuery = @"
                UPDATE ARTICLE a
                INNER JOIN `USER` u ON u.user_id = a.author_id
                SET a.current_published_version_id = NULL
                WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND u.username = @Username;";
            const string deleteArticleQuery = @"
                DELETE a FROM ARTICLE a
                INNER JOIN `USER` u ON u.user_id = a.author_id
                WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND u.username = @Username;";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (MySqlCommand command = new MySqlCommand(clearPublishedVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                            command.ExecuteNonQuery();
                        }
                        using (MySqlCommand command = new MySqlCommand(deleteArticleQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                            if (command.ExecuteNonQuery() != 1)
                            {
                                transaction.Rollback();
                                return false;
                            }
                        }
                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static int SubmitForReview(Guid articleId, Guid? versionId, string username)
        {
            const string query = @"
                UPDATE ARTICLE_VERSION av
                INNER JOIN `USER` u ON u.user_id = av.created_by
                SET av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @ReviewStatus)
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND (@VersionId IS NULL OR av.version_id = UUID_TO_BIN(@VersionId, 1))
                  AND u.username = @Username
                  AND av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @DraftStatus);";
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                    command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = versionId.HasValue ? (object)versionId.Value.ToString() : DBNull.Value;
                    command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                    command.Parameters.Add("@ReviewStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                    command.Parameters.Add("@DraftStatus", MySqlDbType.VarChar, 50).Value = "Draft";
                    return command.ExecuteNonQuery();
                }
            }
        }

        public static List<dtoPendingReviewArticleResponse> GetPendingReviewArticles()
        {
            const string query = @"
                SELECT BIN_TO_UUID(av.article_id, 1) AS ArticleId,
                       BIN_TO_UUID(av.version_id, 1) AS VersionId,
                       av.title AS Title,
                       u.username AS AuthorUsername,
                       av.created_at AS VersionCreatedAt
                FROM ARTICLE_VERSION av
                INNER JOIN `USER` u ON u.user_id = av.created_by
                WHERE av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @PendingStatus)
                ORDER BY av.created_at ASC;";
            List<dtoPendingReviewArticleResponse> articles =
                new List<dtoPendingReviewArticleResponse>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            articles.Add(new dtoPendingReviewArticleResponse
                            {
                                ArticleId = Guid.Parse(reader.GetString("ArticleId")),
                                VersionId = Guid.Parse(reader.GetString("VersionId")),
                                Title = reader.GetString("Title"),
                                AuthorUsername = reader.GetString("AuthorUsername"),
                                VersionCreatedAt = reader.GetDateTime("VersionCreatedAt")
                            });
                        }
                    }
                }
            }
            return articles;
        }

        public static dtoArticleReviewDetailsResponse GetPendingReviewDetails(
            Guid articleId, Guid? versionId)
        {
            const string articleQuery = @"
                SELECT BIN_TO_UUID(av.version_id, 1) AS VersionId,
                       av.title AS Title,
                       u.username AS AuthorUsername,
                       av.created_at AS VersionCreatedAt
                FROM ARTICLE_VERSION av
                INNER JOIN `USER` u ON u.user_id = av.created_by
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND (@VersionId IS NULL OR av.version_id = UUID_TO_BIN(@VersionId, 1))
                  AND av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @PendingStatus)
                ORDER BY av.version_number ASC
                LIMIT 1;";
            const string blocksQuery = @"
                SELECT bt.type_name AS BlockType,
                       cb.content_data AS Content,
                       cb.sequence_order AS SequenceOrder
                FROM CONTENT_BLOCK cb
                INNER JOIN BLOCK_TYPE bt ON bt.block_type_id = cb.block_type_id
                WHERE cb.version_id = UUID_TO_BIN(@VersionId, 1)
                ORDER BY cb.sequence_order;";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                dtoArticleReviewDetailsResponse response = null;
                using (MySqlCommand command = new MySqlCommand(articleQuery, connection))
                {
                    command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                    command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = versionId.HasValue ? (object)versionId.Value.ToString() : DBNull.Value;
                    command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            response = new dtoArticleReviewDetailsResponse
                            {
                                ArticleId = articleId,
                                VersionId = Guid.Parse(reader.GetString("VersionId")),
                                Title = reader.GetString("Title"),
                                AuthorUsername = reader.GetString("AuthorUsername"),
                                VersionCreatedAt = reader.GetDateTime("VersionCreatedAt")
                            };
                        }
                    }
                }
                if (response == null)
                    return null;

                using (MySqlCommand command = new MySqlCommand(blocksQuery, connection))
                {
                    command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = response.VersionId.ToString();
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int contentOrdinal = reader.GetOrdinal("Content");
                            response.Blocks.Add(new dtoArticleReviewContentBlockResponse
                            {
                                Type = reader.GetString("BlockType"),
                                Content = reader.IsDBNull(contentOrdinal) ? null : reader.GetString(contentOrdinal),
                                SequenceOrder = reader.GetInt32("SequenceOrder")
                            });
                        }
                    }
                }
                return response;
            }
        }

        public static ArticleReviewOutcome DecideReview(
            Guid articleId, Guid? requestedVersionId, string editorUsername,
            string decision, string feedback)
        {
            const string editorQuery = @"
                SELECT BIN_TO_UUID(user_id, 1)
                FROM `USER`
                WHERE username = @Username
                LIMIT 1;";
            const string pendingVersionQuery = @"
                SELECT BIN_TO_UUID(av.version_id, 1) AS VersionId,
                       BIN_TO_UUID(av.created_by, 1) AS AuthorId,
                       u.username AS AuthorUsername
                FROM ARTICLE_VERSION av
                INNER JOIN `USER` u ON u.user_id = av.created_by
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND (@VersionId IS NULL OR av.version_id = UUID_TO_BIN(@VersionId, 1))
                  AND av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @PendingStatus)
                ORDER BY av.version_number ASC
                LIMIT 1
                FOR UPDATE;";
            const string insertReviewQuery = @"
                INSERT INTO EDITORIAL_REVIEW (version_id, editor_id, decision, feedback)
                VALUES (UUID_TO_BIN(@VersionId, 1), UUID_TO_BIN(@EditorId, 1), @Decision, @Feedback);";
            const string updateStatusQuery = @"
                UPDATE ARTICLE_VERSION
                SET status_id = (SELECT status_id FROM STATUS WHERE status_name = @Decision)
                WHERE version_id = UUID_TO_BIN(@VersionId, 1)
                  AND status_id = (SELECT status_id FROM STATUS WHERE status_name = @PendingStatus);";
            const string publishQuery = @"
                UPDATE ARTICLE
                SET current_published_version_id = UUID_TO_BIN(@VersionId, 1)
                WHERE article_id = UUID_TO_BIN(@ArticleId, 1);";

            ArticleReviewOutcome outcome = new ArticleReviewOutcome();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        Guid editorId;
                        using (MySqlCommand command = new MySqlCommand(editorQuery, connection, transaction))
                        {
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = editorUsername;
                            object result = command.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                            {
                                transaction.Rollback();
                                return outcome;
                            }
                            editorId = Guid.Parse(Convert.ToString(result));
                            outcome.EditorFound = true;
                        }

                        Guid authorId;
                        // Lock the selected pending version so two editors cannot decide it at once.
                        using (MySqlCommand command = new MySqlCommand(pendingVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = requestedVersionId.HasValue ? (object)requestedVersionId.Value.ToString() : DBNull.Value;
                            command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                            using (MySqlDataReader reader = command.ExecuteReader())
                            {
                                if (!reader.Read())
                                {
                                    transaction.Rollback();
                                    return outcome;
                                }
                                outcome.VersionId = Guid.Parse(reader.GetString("VersionId"));
                                authorId = Guid.Parse(reader.GetString("AuthorId"));
                                outcome.AuthorUsername = reader.GetString("AuthorUsername");
                                outcome.PendingVersionFound = true;
                            }
                        }

                        if (editorId == authorId)
                        {
                            outcome.EditorIsAuthor = true;
                            transaction.Rollback();
                            return outcome;
                        }

                        using (MySqlCommand command = new MySqlCommand(insertReviewQuery, connection, transaction))
                        {
                            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = outcome.VersionId.ToString();
                            command.Parameters.Add("@EditorId", MySqlDbType.VarChar, 36).Value = editorId.ToString();
                            command.Parameters.Add("@Decision", MySqlDbType.VarChar, 50).Value = decision;
                            command.Parameters.Add("@Feedback", MySqlDbType.Text).Value = feedback;
                            command.ExecuteNonQuery();
                        }

                        using (MySqlCommand command = new MySqlCommand(updateStatusQuery, connection, transaction))
                        {
                            command.Parameters.Add("@Decision", MySqlDbType.VarChar, 50).Value = decision;
                            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = outcome.VersionId.ToString();
                            command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                            if (command.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The pending version status was not updated.");
                        }

                        if (decision == "Published")
                        {
                            using (MySqlCommand command = new MySqlCommand(publishQuery, connection, transaction))
                            {
                                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = outcome.VersionId.ToString();
                                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                                if (command.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("The article's published version was not set.");
                            }
                        }
                        transaction.Commit();
                        return outcome;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public static List<dtoArticleVersionHistoryResponse> GetVersionHistory(Guid articleId)
        {
            const string query = @"
                SELECT
                    BIN_TO_UUID(a.article_id, 1) AS ArticleId,
                    BIN_TO_UUID(av.version_id, 1) AS VersionId,
                    av.version_number AS VersionNumber,
                    av.title AS Title,
                    s.status_name AS Status,
                    u.username AS AuthorUsername,
                    av.created_at AS CreatedAt,
                    bt.type_name AS BlockType,
                    cb.content_data AS Content,
                    cb.sequence_order AS SequenceOrder
                FROM ARTICLE a
                INNER JOIN ARTICLE_VERSION av ON av.article_id = a.article_id
                INNER JOIN STATUS s ON s.status_id = av.status_id
                INNER JOIN `USER` u ON u.user_id = av.created_by
                LEFT JOIN CONTENT_BLOCK cb ON cb.version_id = av.version_id
                LEFT JOIN BLOCK_TYPE bt ON bt.block_type_id = cb.block_type_id
                WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                ORDER BY av.version_number DESC, cb.sequence_order ASC;";

            List<dtoArticleVersionHistoryResponse> versions =
                new List<dtoArticleVersionHistoryResponse>();
            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        dtoArticleVersionHistoryResponse current = null;
                        while (reader.Read())
                        {
                            Guid versionId = Guid.Parse(reader.GetString("VersionId"));
                            if (current == null || current.VersionId != versionId)
                            {
                                current = new dtoArticleVersionHistoryResponse
                                {
                                    ArticleId = Guid.Parse(reader.GetString("ArticleId")),
                                    VersionId = versionId,
                                    VersionNumber = reader.GetInt32("VersionNumber"),
                                    Title = reader.GetString("Title"),
                                    Status = reader.GetString("Status"),
                                    AuthorUsername = reader.GetString("AuthorUsername"),
                                    CreatedAt = reader.GetDateTime("CreatedAt")
                                };
                                versions.Add(current);
                            }

                            int typeOrdinal = reader.GetOrdinal("BlockType");
                            if (!reader.IsDBNull(typeOrdinal))
                            {
                                int contentOrdinal = reader.GetOrdinal("Content");
                                current.Blocks.Add(new dtoArticleHistoryBlockResponse
                                {
                                    Type = reader.GetString(typeOrdinal),
                                    Content = reader.IsDBNull(contentOrdinal) ? null : reader.GetString(contentOrdinal),
                                    SequenceOrder = reader.GetInt32("SequenceOrder")
                                });
                            }
                        }
                    }
                }
            }
            return versions;
        }

        public static Guid? GetAuthorIdByUsername(string username)
        {
            const string query = @"
                SELECT BIN_TO_UUID(user_id, 1)
                FROM `USER`
                WHERE username = @Username
                LIMIT 1;";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@Username", MySqlDbType.VarChar, 100)
                        .Value = username;
                    object result = command.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return null;
                    return Guid.Parse(Convert.ToString(result));
                }
            }
        }

        public static int? GetStatusIdByName(string statusName)
        {
            const string query = @"
                SELECT status_id FROM STATUS
                WHERE status_name = @StatusName LIMIT 1;";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                {
                    command.Parameters.Add("@StatusName", MySqlDbType.VarChar, 50)
                        .Value = statusName;
                    object result = command.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return null;
                    return Convert.ToInt32(result);
                }
            }
        }

        public static Dictionary<string, int> GetBlockTypeIds()
        {
            const string query = @"
                SELECT block_type_id, type_name FROM BLOCK_TYPE;";
            Dictionary<string, int> blockTypeIds =
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlCommand command = new MySqlCommand(query, connection))
                using (MySqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        blockTypeIds.Add(
                            reader.GetString("type_name"),
                            reader.GetInt32("block_type_id"));
                    }
                }
            }

            return blockTypeIds;
        }

        public static void SaveNewArticle(
            Article article, ArticleVersion version, List<ContentBlock> blocks)
        {
            const string insertArticleQuery = @"
                INSERT INTO ARTICLE (article_id, author_id)
                VALUES (UUID_TO_BIN(@ArticleId, 1),
                        UUID_TO_BIN(@AuthorId, 1));";
            const string insertVersionQuery = @"
                INSERT INTO ARTICLE_VERSION
                    (version_id, article_id, version_number,
                     title, status_id, created_by)
                VALUES (UUID_TO_BIN(@VersionId, 1),
                        UUID_TO_BIN(@ArticleId, 1),
                        @VersionNumber, @Title, @StatusId,
                        UUID_TO_BIN(@CreatedBy, 1));";
            const string insertBlockQuery = @"
                INSERT INTO CONTENT_BLOCK
                    (block_id, version_id, block_type_id,
                     content_data, sequence_order)
                VALUES (UUID_TO_BIN(@BlockId, 1),
                        UUID_TO_BIN(@VersionId, 1),
                        @BlockTypeId, @ContentData, @SequenceOrder);";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        using (MySqlCommand command = new MySqlCommand(
                            insertArticleQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36)
                                .Value = article.ArticleId.ToString();
                            command.Parameters.Add("@AuthorId", MySqlDbType.VarChar, 36)
                                .Value = article.AuthorId.ToString();
                            if (command.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException(
                                    "Article was not inserted.");
                        }

                        using (MySqlCommand command = new MySqlCommand(
                            insertVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36)
                                .Value = version.VersionId.ToString();
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36)
                                .Value = version.ArticleId.ToString();
                            command.Parameters.Add("@VersionNumber", MySqlDbType.Int32)
                                .Value = version.VersionNumber;
                            command.Parameters.Add("@Title", MySqlDbType.VarChar, 255)
                                .Value = version.Title;
                            command.Parameters.Add("@StatusId", MySqlDbType.Int32)
                                .Value = version.StatusId;
                            command.Parameters.Add("@CreatedBy", MySqlDbType.VarChar, 36)
                                .Value = version.CreatedBy.ToString();
                            if (command.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException(
                                    "Article version was not inserted.");
                        }

                        foreach (ContentBlock block in blocks)
                        {
                            using (MySqlCommand command = new MySqlCommand(
                                insertBlockQuery, connection, transaction))
                            {
                                command.Parameters.Add("@BlockId", MySqlDbType.VarChar, 36)
                                    .Value = block.BlockId.ToString();
                                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36)
                                    .Value = block.VersionId.ToString();
                                command.Parameters.Add("@BlockTypeId", MySqlDbType.Int32)
                                    .Value = block.BlockTypeId;
                                command.Parameters.Add("@ContentData", MySqlDbType.Text)
                                    .Value = block.ContentData;
                                command.Parameters.Add("@SequenceOrder", MySqlDbType.Int32)
                                    .Value = block.SequenceOrder;
                                if (command.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException(
                                        "Content block was not inserted.");
                            }
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
        public static int SaveNextVersion(
            string username, ArticleVersion version, List<ContentBlock> blocks)
        {
            const string lockArticleQuery = @"
                SELECT BIN_TO_UUID(a.author_id, 1)
                FROM ARTICLE a
                INNER JOIN `USER` u ON u.user_id = a.author_id
                WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND u.username = @Username
                FOR UPDATE;";
            const string latestVersionQuery = @"
                SELECT s.status_name
                FROM ARTICLE_VERSION av
                INNER JOIN STATUS s ON s.status_id = av.status_id
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                ORDER BY av.version_number DESC
                LIMIT 1;";
            const string activeVersionQuery = @"
                SELECT COUNT(*)
                FROM ARTICLE_VERSION av
                INNER JOIN STATUS s ON s.status_id = av.status_id
                WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
                  AND s.status_name IN ('Draft', 'Pending Editor Review');";
            const string nextNumberQuery = @"
                SELECT COALESCE(MAX(version_number), 0) + 1
                FROM ARTICLE_VERSION
                WHERE article_id = UUID_TO_BIN(@ArticleId, 1);";
            const string insertVersionQuery = @"
                INSERT INTO ARTICLE_VERSION
                    (version_id, article_id, version_number, title, status_id, created_by)
                VALUES
                    (UUID_TO_BIN(@VersionId, 1), UUID_TO_BIN(@ArticleId, 1),
                     @VersionNumber, @Title,
                     (SELECT status_id FROM STATUS WHERE status_name = 'Draft'),
                     UUID_TO_BIN(@AuthorId, 1));";
            const string insertBlockQuery = @"
                INSERT INTO CONTENT_BLOCK
                    (block_id, version_id, block_type_id, content_data, sequence_order)
                VALUES (UUID_TO_BIN(@BlockId, 1), UUID_TO_BIN(@VersionId, 1),
                        @BlockTypeId, @ContentData, @SequenceOrder);";

            using (MySqlConnection connection = DbConnection.Create())
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        Guid authorId;
                        using (MySqlCommand command = new MySqlCommand(lockArticleQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                            command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                            object result = command.ExecuteScalar();
                            if (result == null || result == DBNull.Value)
                                throw new KeyNotFoundException("Article was not found for this author.");
                            authorId = Guid.Parse(Convert.ToString(result));
                        }

                        string latestStatus;
                        using (MySqlCommand command = new MySqlCommand(latestVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                            latestStatus = Convert.ToString(command.ExecuteScalar());
                        }
                        if (latestStatus != "Published" && latestStatus != "Needs Improvement")
                            throw new InvalidOperationException("A new version can be created only after publication or Needs Improvement feedback.");

                        using (MySqlCommand command = new MySqlCommand(activeVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                            if (Convert.ToInt32(command.ExecuteScalar()) != 0)
                                throw new InvalidOperationException("This article already has a Draft or a version awaiting review.");
                        }

                        using (MySqlCommand command = new MySqlCommand(nextNumberQuery, connection, transaction))
                        {
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                            version.VersionNumber = Convert.ToInt32(command.ExecuteScalar());
                        }
                        version.CreatedBy = authorId;

                        using (MySqlCommand command = new MySqlCommand(insertVersionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = version.VersionId.ToString();
                            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                            command.Parameters.Add("@VersionNumber", MySqlDbType.Int32).Value = version.VersionNumber;
                            command.Parameters.Add("@Title", MySqlDbType.VarChar, 255).Value = version.Title;
                            command.Parameters.Add("@AuthorId", MySqlDbType.VarChar, 36).Value = authorId.ToString();
                            if (command.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("Article version was not inserted.");
                        }

                        foreach (ContentBlock block in blocks)
                        {
                            using (MySqlCommand command = new MySqlCommand(insertBlockQuery, connection, transaction))
                            {
                                command.Parameters.Add("@BlockId", MySqlDbType.VarChar, 36).Value = block.BlockId.ToString();
                                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = version.VersionId.ToString();
                                command.Parameters.Add("@BlockTypeId", MySqlDbType.Int32).Value = block.BlockTypeId;
                                command.Parameters.Add("@ContentData", MySqlDbType.Text).Value = block.ContentData;
                                command.Parameters.Add("@SequenceOrder", MySqlDbType.Int32).Value = block.SequenceOrder;
                                if (command.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("Content block was not inserted.");
                            }
                        }
                        transaction.Commit();
                        return version.VersionNumber;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
