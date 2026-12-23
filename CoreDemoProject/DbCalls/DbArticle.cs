using CoreDemoProject.Models.DTO;
using CoreDemoProject.Models.POCO;
using MySqlConnector;

namespace CoreDemoProject.DbCalls;

public interface IDbArticle
{
    Task<List<dtoArticle>> GetPublishedArticlesAsync();
    Task<dtoArticle?> GetPublishedArticleAsync(Guid articleId);
    Task<Guid?> GetAuthorIdByUsernameAsync(string username);
    Task<int?> GetStatusIdByNameAsync(string statusName);
    Task<Dictionary<string, int>> GetBlockTypeIdsAsync();
    Task<Dictionary<string, int>> GetCategoryIdsAsync();
    Task SaveNewArticleAsync(Article article, ArticleVersion version, List<ContentBlock> blocks);
    Task<bool> DeleteOwnedArticleAsync(Guid articleId, string username);
    Task<int> SubmitForReviewAsync(Guid articleId, Guid? versionId, string username);
    Task<List<dtoPendingReviewArticleResponse>> GetPendingReviewArticlesAsync();
    Task<dtoArticleReviewDetailsResponse?> GetPendingReviewDetailsAsync(Guid articleId, Guid? versionId);
    Task<ArticleReviewOutcome> DecideReviewAsync(
        Guid articleId, Guid? requestedVersionId, string editorUsername, string decision, string feedback);
    Task<List<dtoArticleVersionHistoryResponse>> GetVersionHistoryAsync(Guid articleId);
    Task<int> SaveNextVersionAsync(string username, ArticleVersion version, List<ContentBlock> blocks);
}

public sealed class DbArticle : IDbArticle
{
    private readonly IDbConnectionFactory _connectionFactory;

    public DbArticle(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<dtoArticle>> GetPublishedArticlesAsync()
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

        List<dtoArticle> lstArticles = new List<dtoArticle>();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@PublishedStatus", MySqlDbType.VarChar, 50).Value = "Published";

        await using (MySqlDataReader reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                lstArticles.Add(ReadArticle(reader));
            }
        }

        await LoadArticleTaxonomyAsync(connection, lstArticles);
        return lstArticles;
    }

    public async Task<dtoArticle?> GetPublishedArticleAsync(Guid articleId)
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

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
        command.Parameters.Add("@PublishedStatus", MySqlDbType.VarChar, 50).Value = "Published";

        dtoArticle? objArticle = null;
        await using (MySqlDataReader reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
                objArticle = ReadArticle(reader);
        }

        if (objArticle != null)
            await LoadArticleTaxonomyAsync(connection, new List<dtoArticle> { objArticle });

        return objArticle;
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

    private static async Task LoadArticleTaxonomyAsync(MySqlConnection connection, List<dtoArticle> lstArticles)
    {
        if (lstArticles.Count == 0)
            return;

        Dictionary<Guid, dtoArticle> dictArticles = lstArticles.ToDictionary(a => a.ArticleId);

        const string categoriesQuery = @"
            SELECT BIN_TO_UUID(ac.article_id, 1) AS article_id, c.name
            FROM ARTICLE_CATEGORY ac
            INNER JOIN CATEGORY c ON c.category_id = ac.category_id
            ORDER BY c.name;";

        await using (MySqlCommand cmd = new MySqlCommand(categoriesQuery, connection))
        await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                Guid articleId = Guid.Parse(reader.GetString("article_id"));
                if (dictArticles.TryGetValue(articleId, out dtoArticle? objArticle))
                    objArticle.Categories.Add(reader.GetString("name"));
            }
        }

        const string tagsQuery = @"
            SELECT BIN_TO_UUID(atg.article_id, 1) AS article_id, t.name
            FROM ARTICLE_TAG atg
            INNER JOIN TAG t ON t.tag_id = atg.tag_id
            ORDER BY t.name;";

        await using (MySqlCommand cmd = new MySqlCommand(tagsQuery, connection))
        await using (MySqlDataReader reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                Guid articleId = Guid.Parse(reader.GetString("article_id"));
                if (dictArticles.TryGetValue(articleId, out dtoArticle? objArticle))
                    objArticle.Tags.Add(reader.GetString("name"));
            }
        }
    }

    public async Task<Guid?> GetAuthorIdByUsernameAsync(string username)
    {
        const string query = @"
            SELECT BIN_TO_UUID(user_id,1)
            FROM `USER`
            WHERE username = @Username
            LIMIT 1;
        ";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;

        object? result = await command.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
        {
            return null;
        }

        return Guid.Parse(Convert.ToString(result)!);
    }

    public async Task<int?> GetStatusIdByNameAsync(string statusName)
    {
        const string query = @"
            SELECT 
                status_id FROM STATUS
            WHERE status_name = @StatusName 
            LIMIT 1;
        ";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();
        
        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@StatusName", MySqlDbType.VarChar, 50).Value = statusName;
        
        object? result = await command.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value)
            return null;
        
        return Convert.ToInt32(result);
    }

    public async Task<Dictionary<string, int>> GetBlockTypeIdsAsync()
    {
        const string query = @"SELECT 
            block_type_id, type_name 
            FROM BLOCK_TYPE;
        ";

        Dictionary<string, int> dictBlockTypes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        
        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();
        
        await using MySqlCommand command = new MySqlCommand(query, connection);
        await using MySqlDataReader reader = await command.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            dictBlockTypes.Add(
                reader.GetString("type_name"),
                reader.GetInt32("block_type_id"));
        }
        
        return dictBlockTypes;
    }

    public async Task<Dictionary<string, int>> GetCategoryIdsAsync()
    {
        const string query = "SELECT category_id, name FROM CATEGORY;";

        Dictionary<string, int> dictCategories =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        await using MySqlDataReader reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            dictCategories.Add(
                reader.GetString("name"),
                reader.GetInt32("category_id"));
        }

        return dictCategories;
    }

    public async Task SaveNewArticleAsync(Article article, ArticleVersion version, List<ContentBlock> blocks)
    {
        const string insertArticleQuery = @"
            INSERT INTO 
                ARTICLE (article_id, author_id)
            VALUES (UUID_TO_BIN(@ArticleId, 1), UUID_TO_BIN(@AuthorId, 1));
        ";

        const string insertVersionQuery = @"
            INSERT INTO 
                ARTICLE_VERSION
                (version_id, article_id, version_number, title, status_id, created_by)
            VALUES (UUID_TO_BIN(@VersionId, 1), UUID_TO_BIN(@ArticleId, 1),
                    @VersionNumber, @Title, @StatusId, UUID_TO_BIN(@CreatedBy, 1));
        ";

        const string insertBlockQuery = @"
            INSERT INTO CONTENT_BLOCK
                (block_id, version_id, block_type_id, content_data, sequence_order)
            VALUES (UUID_TO_BIN(@BlockId, 1), UUID_TO_BIN(@VersionId, 1),
                    @BlockTypeId, @ContentData, @SequenceOrder);
        ";

        const string insertArticleCategoryQuery = @"
            INSERT INTO ARTICLE_CATEGORY (article_id, category_id)
            VALUES (UUID_TO_BIN(@ArticleId, 1), @CategoryId);";

        const string insertTagIgnoreQuery = @"
            INSERT IGNORE INTO TAG (name)
            VALUES (@TagName);";

        const string getTagIdQuery = @"
            SELECT tag_id FROM TAG
            WHERE name = @TagName
            LIMIT 1;";

        const string insertArticleTagQuery = @"
            INSERT INTO ARTICLE_TAG (article_id, tag_id)
            VALUES (UUID_TO_BIN(@ArticleId, 1), @TagId);";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();
        
        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            await using (MySqlCommand articleCmd = new MySqlCommand(insertArticleQuery, connection, transaction))
            {
                articleCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = article.ArticleId.ToString();
                articleCmd.Parameters.Add("@AuthorId", MySqlDbType.VarChar, 36).Value = article.AuthorId.ToString();
                await articleCmd.ExecuteNonQueryAsync();
            }

            await using (MySqlCommand versionCmd = new MySqlCommand(insertVersionQuery, connection, transaction))
            {
                versionCmd.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = version.VersionId.ToString();
                versionCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                versionCmd.Parameters.Add("@VersionNumber", MySqlDbType.Int32).Value = version.VersionNumber;
                versionCmd.Parameters.Add("@Title", MySqlDbType.VarChar, 255).Value = version.Title;
                versionCmd.Parameters.Add("@StatusId", MySqlDbType.Int32).Value = version.StatusId;
                versionCmd.Parameters.Add("@CreatedBy", MySqlDbType.VarChar, 36).Value = version.CreatedBy.ToString();
                await versionCmd.ExecuteNonQueryAsync();
            }

            foreach (ContentBlock objBlock in blocks)
            {
                await using MySqlCommand blockCmd = new MySqlCommand(insertBlockQuery, connection, transaction);
                blockCmd.Parameters.Add("@BlockId", MySqlDbType.VarChar, 36).Value = objBlock.BlockId.ToString();
                blockCmd.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = objBlock.VersionId.ToString();
                blockCmd.Parameters.Add("@BlockTypeId", MySqlDbType.Int32).Value = objBlock.BlockTypeId;
                blockCmd.Parameters.Add("@ContentData", MySqlDbType.Text).Value = objBlock.ContentData;
                blockCmd.Parameters.Add("@SequenceOrder", MySqlDbType.Int32).Value = objBlock.SequenceOrder;
                await blockCmd.ExecuteNonQueryAsync();
            }

            foreach (int categoryId in article.CategoryIds)
            {
                await using MySqlCommand catCmd = new MySqlCommand(insertArticleCategoryQuery, connection, transaction);
                catCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = article.ArticleId.ToString();
                catCmd.Parameters.Add("@CategoryId", MySqlDbType.Int32).Value = categoryId;
                await catCmd.ExecuteNonQueryAsync();
            }

            foreach (string tagName in article.TagNames)
            {
                await using (MySqlCommand tagInsertCmd = new MySqlCommand(insertTagIgnoreQuery, connection, transaction))
                {
                    tagInsertCmd.Parameters.Add("@TagName", MySqlDbType.VarChar, 100).Value = tagName;
                    await tagInsertCmd.ExecuteNonQueryAsync();
                }

                int tagId;
                await using (MySqlCommand tagIdCmd = new MySqlCommand(getTagIdQuery, connection, transaction))
                {
                    tagIdCmd.Parameters.Add("@TagName", MySqlDbType.VarChar, 100).Value = tagName;
                    tagId = Convert.ToInt32(await tagIdCmd.ExecuteScalarAsync());
                }

                await using (MySqlCommand articleTagCmd = new MySqlCommand(insertArticleTagQuery, connection, transaction))
                {
                    articleTagCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = article.ArticleId.ToString();
                    articleTagCmd.Parameters.Add("@TagId", MySqlDbType.Int32).Value = tagId;
                    await articleTagCmd.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
   
    public async Task<bool> DeleteOwnedArticleAsync(Guid articleId, string username)
    {
        const string clearPublishedVersionQuery = @"
            UPDATE ARTICLE a
            INNER JOIN `USER` u ON u.user_id = a.author_id
            SET a.current_published_version_id = NULL
            WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
              AND u.username = @Username;
        ";

        const string deleteArticleQuery = @"
            DELETE a FROM ARTICLE a
            INNER JOIN `USER` u ON u.user_id = a.author_id
            WHERE a.article_id = UUID_TO_BIN(@ArticleId, 1)
              AND u.username = @Username;
        ";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();
        
        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            await using (MySqlCommand clearCmd = new MySqlCommand(clearPublishedVersionQuery, connection, transaction))
            {
                clearCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                clearCmd.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                await clearCmd.ExecuteNonQueryAsync();
            }
        
            int affectedRows;
            await using (MySqlCommand deleteCmd = new MySqlCommand(deleteArticleQuery, connection, transaction))
            {
                deleteCmd.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                deleteCmd.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                affectedRows = await deleteCmd.ExecuteNonQueryAsync();
            }
            
            await transaction.CommitAsync();
            return affectedRows > 0;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
  
    public async Task<int> SubmitForReviewAsync(Guid articleId, Guid? versionId, string username)
    {
        const string query = @"
            UPDATE ARTICLE_VERSION av
            INNER JOIN `USER` u ON u.user_id = av.created_by
            SET av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @ReviewStatus)
            WHERE av.article_id = UUID_TO_BIN(@ArticleId, 1)
              AND (@VersionId IS NULL OR av.version_id = UUID_TO_BIN(@VersionId, 1))
              AND u.username = @Username
              AND av.status_id = (SELECT status_id FROM STATUS WHERE status_name = @DraftStatus);
        ";

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();
        
        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
        command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value =
            versionId.HasValue ? (object)versionId.Value.ToString() : DBNull.Value;
        command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
        command.Parameters.Add("@ReviewStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
        command.Parameters.Add("@DraftStatus", MySqlDbType.VarChar, 50).Value = "Draft";
        
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<List<dtoPendingReviewArticleResponse>> GetPendingReviewArticlesAsync()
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

        List<dtoPendingReviewArticleResponse> lstArticles = new List<dtoPendingReviewArticleResponse>();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";

        await using MySqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lstArticles.Add(new dtoPendingReviewArticleResponse
            {
                ArticleId = Guid.Parse(reader.GetString("ArticleId")),
                VersionId = Guid.Parse(reader.GetString("VersionId")),
                Title = reader.GetString("Title"),
                AuthorUsername = reader.GetString("AuthorUsername"),
                VersionCreatedAt = reader.GetDateTime("VersionCreatedAt")
            });
        }

        return lstArticles;
    }

    public async Task<dtoArticleReviewDetailsResponse?> GetPendingReviewDetailsAsync(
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

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        dtoArticleReviewDetailsResponse? objResponse = null;
        await using (MySqlCommand command = new MySqlCommand(articleQuery, connection))
        {
            command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value =
                versionId.HasValue ? (object)versionId.Value.ToString() : DBNull.Value;
            command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";

            await using MySqlDataReader reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                objResponse = new dtoArticleReviewDetailsResponse
                {
                    ArticleId = articleId,
                    VersionId = Guid.Parse(reader.GetString("VersionId")),
                    Title = reader.GetString("Title"),
                    AuthorUsername = reader.GetString("AuthorUsername"),
                    VersionCreatedAt = reader.GetDateTime("VersionCreatedAt")
                };
            }
        }

        if (objResponse == null)
            return null;

        await using (MySqlCommand command = new MySqlCommand(blocksQuery, connection))
        {
            command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = objResponse.VersionId.ToString();
            await using MySqlDataReader reader = await command.ExecuteReaderAsync();
            int contentOrdinal = reader.GetOrdinal("Content");

            while (await reader.ReadAsync())
            {
                objResponse.Blocks.Add(new dtoArticleReviewContentBlockResponse
                {
                    Type = reader.GetString("BlockType"),
                    Content = reader.IsDBNull(contentOrdinal) ? null : reader.GetString(contentOrdinal),
                    SequenceOrder = reader.GetInt32("SequenceOrder")
                });
            }
        }

        return objResponse;
    }

    public async Task<ArticleReviewOutcome> DecideReviewAsync(
        Guid articleId, Guid? requestedVersionId, string editorUsername, string decision, string feedback)
    {
        const string editorQuery = @"
            SELECT BIN_TO_UUID(user_id, 1) FROM `USER`
            WHERE username = @Username LIMIT 1;";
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

        ArticleReviewOutcome objOutcome = new ArticleReviewOutcome();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            Guid editorId;
            await using (MySqlCommand command = new MySqlCommand(editorQuery, connection, transaction))
            {
                command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = editorUsername;
                object? result = await command.ExecuteScalarAsync();
                if (result == null || result == DBNull.Value)
                {
                    await transaction.RollbackAsync();
                    return objOutcome;
                }
                editorId = Guid.Parse(Convert.ToString(result)!);
                objOutcome.EditorFound = true;
            }

            Guid authorId;
            await using (MySqlCommand command = new MySqlCommand(pendingVersionQuery, connection, transaction))
            {
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value =
                    requestedVersionId.HasValue ? (object)requestedVersionId.Value.ToString() : DBNull.Value;
                command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";

                await using MySqlDataReader reader = await command.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await transaction.RollbackAsync();
                    return objOutcome;
                }

                objOutcome.VersionId = Guid.Parse(reader.GetString("VersionId"));
                authorId = Guid.Parse(reader.GetString("AuthorId"));
                objOutcome.AuthorUsername = reader.GetString("AuthorUsername");
                objOutcome.PendingVersionFound = true;
            }

            if (editorId == authorId)
            {
                objOutcome.EditorIsAuthor = true;
                await transaction.RollbackAsync();
                return objOutcome;
            }

            await using (MySqlCommand command = new MySqlCommand(insertReviewQuery, connection, transaction))
            {
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = objOutcome.VersionId.ToString();
                command.Parameters.Add("@EditorId", MySqlDbType.VarChar, 36).Value = editorId.ToString();
                command.Parameters.Add("@Decision", MySqlDbType.VarChar, 50).Value = decision;
                command.Parameters.Add("@Feedback", MySqlDbType.Text).Value = feedback;
                await command.ExecuteNonQueryAsync();
            }

            await using (MySqlCommand command = new MySqlCommand(updateStatusQuery, connection, transaction))
            {
                command.Parameters.Add("@Decision", MySqlDbType.VarChar, 50).Value = decision;
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = objOutcome.VersionId.ToString();
                command.Parameters.Add("@PendingStatus", MySqlDbType.VarChar, 50).Value = "Pending Editor Review";
                if (await command.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("The pending version status was not updated.");
            }

            if (decision == "Published")
            {
                await using MySqlCommand command = new MySqlCommand(publishQuery, connection, transaction);
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = objOutcome.VersionId.ToString();
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();
                if (await command.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("The article's published version was not set.");
            }

            await transaction.CommitAsync();
            return objOutcome;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<dtoArticleVersionHistoryResponse>> GetVersionHistoryAsync(Guid articleId)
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

        List<dtoArticleVersionHistoryResponse> lstVersions = new List<dtoArticleVersionHistoryResponse>();

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlCommand command = new MySqlCommand(query, connection);
        command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = articleId.ToString();

        await using MySqlDataReader reader = await command.ExecuteReaderAsync();
        int typeOrdinal = reader.GetOrdinal("BlockType");
        int contentOrdinal = reader.GetOrdinal("Content");

        dtoArticleVersionHistoryResponse? current = null;
        while (await reader.ReadAsync())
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
                lstVersions.Add(current);
            }

            if (!reader.IsDBNull(typeOrdinal))
            {
                current.Blocks.Add(new dtoArticleHistoryBlockResponse
                {
                    Type = reader.GetString(typeOrdinal),
                    Content = reader.IsDBNull(contentOrdinal) ? null : reader.GetString(contentOrdinal),
                    SequenceOrder = reader.GetInt32("SequenceOrder")
                });
            }
        }

        return lstVersions;
    }

    public async Task<int> SaveNextVersionAsync(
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

        await using MySqlConnection connection = _connectionFactory.Create();
        await connection.OpenAsync();

        await using MySqlTransaction transaction = await connection.BeginTransactionAsync();
        try
        {
            Guid authorId;
            await using (MySqlCommand command = new MySqlCommand(lockArticleQuery, connection, transaction))
            {
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                command.Parameters.Add("@Username", MySqlDbType.VarChar, 100).Value = username;
                object? result = await command.ExecuteScalarAsync();
                if (result == null || result == DBNull.Value)
                    throw new KeyNotFoundException("Article was not found for this author.");

                authorId = Guid.Parse(Convert.ToString(result)!);
            }

            string? latestStatus;
            await using (MySqlCommand command = new MySqlCommand(latestVersionQuery, connection, transaction))
            {
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                latestStatus = Convert.ToString(await command.ExecuteScalarAsync());
            }

            if (latestStatus != "Published" && latestStatus != "Needs Improvement")
                throw new InvalidOperationException("A new version can be created only after publication or Needs Improvement feedback.");

            await using (MySqlCommand command = new MySqlCommand(activeVersionQuery, connection, transaction))
            {
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                if (Convert.ToInt32(await command.ExecuteScalarAsync()) != 0)
                    throw new InvalidOperationException("This article already has a Draft or a version awaiting review.");
            }

            await using (MySqlCommand command = new MySqlCommand(nextNumberQuery, connection, transaction))
            {
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                version.VersionNumber = Convert.ToInt32(await command.ExecuteScalarAsync());
            }
            version.CreatedBy = authorId;

            await using (MySqlCommand command = new MySqlCommand(insertVersionQuery, connection, transaction))
            {
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = version.VersionId.ToString();
                command.Parameters.Add("@ArticleId", MySqlDbType.VarChar, 36).Value = version.ArticleId.ToString();
                command.Parameters.Add("@VersionNumber", MySqlDbType.Int32).Value = version.VersionNumber;
                command.Parameters.Add("@Title", MySqlDbType.VarChar, 255).Value = version.Title;
                command.Parameters.Add("@AuthorId", MySqlDbType.VarChar, 36).Value = authorId.ToString();
                if (await command.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("Article version was not inserted.");
            }

            foreach (ContentBlock objBlock in blocks)
            {
                await using MySqlCommand command = new MySqlCommand(insertBlockQuery, connection, transaction);
                command.Parameters.Add("@BlockId", MySqlDbType.VarChar, 36).Value = objBlock.BlockId.ToString();
                command.Parameters.Add("@VersionId", MySqlDbType.VarChar, 36).Value = version.VersionId.ToString();
                command.Parameters.Add("@BlockTypeId", MySqlDbType.Int32).Value = objBlock.BlockTypeId;
                command.Parameters.Add("@ContentData", MySqlDbType.Text).Value = objBlock.ContentData;
                command.Parameters.Add("@SequenceOrder", MySqlDbType.Int32).Value = objBlock.SequenceOrder;
                if (await command.ExecuteNonQueryAsync() != 1)
                    throw new InvalidOperationException("Content block was not inserted.");
            }

            await transaction.CommitAsync();
            return version.VersionNumber;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}