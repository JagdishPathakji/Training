using System.Net;
using CoreDemoProject.DbCalls;
using CoreDemoProject.Helpers;
using CoreDemoProject.Models.DTO;
using CoreDemoProject.Models.POCO;

namespace CoreDemoProject.BusinessLogic;

public interface IBLArticle
{
    Task<Response<List<dtoArticle>>> GetPublishedArticlesAsync();
    Task<Response<dtoArticle>> GetPublishedArticleAsync(Guid articleId);
    Task<Response<dtoCreateArticleResponse>> CreateArticleAsync(dtoCreateArticleRequest request, string? username);
    Task<Response<bool>> DeleteArticleAsync(Guid articleId, string? username);
    Task<Response<bool>> SubmitForReviewAsync(Guid articleId, Guid? versionId, string? username);

    Task<Response<List<dtoPendingReviewArticleResponse>>> GetPendingReviewArticlesAsync();
    Task<Response<dtoArticleReviewDetailsResponse>> GetPendingReviewDetailsAsync(Guid articleId, Guid? versionId);
    Task<Response<dtoArticleReviewDecisionResponse>> DecideReviewAsync(
        Guid articleId, Guid? versionId, dtoArticleReviewDecisionRequest request, string? editorUsername);
    Task<Response<List<dtoArticleVersionHistoryResponse>>> GetVersionHistoryAsync(Guid articleId);
    Task<Response<dtoCreateArticleResponse>> CreateNextVersionAsync(
        Guid articleId, dtoCreateArticleRequest request, string? username);
}

public sealed class BLArticle : IBLArticle
{
    private readonly IDbArticle _dbArticle;
    private readonly ILogger<BLArticle> _logger;

    public BLArticle(IDbArticle dbArticle, ILogger<BLArticle> logger)
    {
        _dbArticle = dbArticle;
        _logger = logger;
    }

    public async Task<Response<List<dtoArticle>>> GetPublishedArticlesAsync()
    {
        List<dtoArticle> lstArticles = await _dbArticle.GetPublishedArticlesAsync();
        return Response<List<dtoArticle>>.Success(lstArticles);
    }

    public async Task<Response<dtoArticle>> GetPublishedArticleAsync(Guid articleId)
    {
        dtoArticle? objArticle = await _dbArticle.GetPublishedArticleAsync(articleId);
        if (objArticle == null)
        {
            return Response<dtoArticle>.Error(
                "No published article was found for the specified ID.", HttpStatusCode.NotFound);
        }

        return Response<dtoArticle>.Success(objArticle);
    }

    // Create Article (1st Draft Version + Content Blocks)
    public async Task<Response<dtoCreateArticleResponse>> CreateArticleAsync(
    dtoCreateArticleRequest request, string? username)
    {
        Response<(Guid AuthorId, int DraftStatusId, Dictionary<string, int> BlockTypes, Dictionary<string, int> Categories)> presaveValidation =
            await ValidateCreateBeforePresaveAsync(request, username);
        if (presaveValidation.IsError)
        {
            return Response<dtoCreateArticleResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        (Article objArticle, ArticleVersion objVersion, List<ContentBlock> lstBlocks) =
            PresaveCreate(request, presaveValidation.Data);

        Response<bool> saveValidation = ValidateCreateBeforeSave(objArticle, objVersion, lstBlocks);
        if (saveValidation.IsError)
        {
            return Response<dtoCreateArticleResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        await SaveCreateAsync(objArticle, objVersion, lstBlocks);
        AfterCreateSave(objArticle, objVersion);

        List<string> lstCategoryNames = request.Categories
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Response<dtoCreateArticleResponse>.Success(new dtoCreateArticleResponse
        {
            ArticleId = objArticle.ArticleId,
            VersionId = objVersion.VersionId,
            VersionNumber = objVersion.VersionNumber,
            Status = "Draft",
            BlockCount = lstBlocks.Count,
            Categories = lstCategoryNames,
            Tags = objArticle.TagNames
        });
    }

    private async Task<Response<(Guid AuthorId, int DraftStatusId, Dictionary<string, int> BlockTypes, Dictionary<string, int> Categories)>> ValidateCreateBeforePresaveAsync(
    dtoCreateArticleRequest request, string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        Guid? authorId = await _dbArticle.GetAuthorIdByUsernameAsync(username);
        if (!authorId.HasValue)
            return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Error("Authenticated author was not found.", HttpStatusCode.Unauthorized);

        int? draftStatusId = await _dbArticle.GetStatusIdByNameAsync("Draft");
        if (!draftStatusId.HasValue)
            return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Error("Draft status is missing from STATUS.", HttpStatusCode.InternalServerError);

        Dictionary<string, int> dictBlockTypes = await _dbArticle.GetBlockTypeIdsAsync();
        foreach (dtoCreateArticleBlockRequest objBlock in request.Blocks)
        {
            if (!dictBlockTypes.ContainsKey(objBlock.Type.Trim()))
            {
                return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Error(
                    $"Invalid block type '{objBlock.Type}'. Allowed: Text, Code, Image.",
                    HttpStatusCode.BadRequest);
            }
        }

        Dictionary<string, int> dictCategories = await _dbArticle.GetCategoryIdsAsync();
        foreach (string category in request.Categories)
        {
            string trimmed = category.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
                continue;

            if (!dictCategories.ContainsKey(trimmed))
            {
                return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Error(
                    $"Invalid category '{trimmed}'.",
                    HttpStatusCode.BadRequest);
            }
        }

        return Response<(Guid, int, Dictionary<string, int>, Dictionary<string, int>)>.Success(
            (authorId.Value, draftStatusId.Value, dictBlockTypes, dictCategories));
    }

    private static (Article, ArticleVersion, List<ContentBlock>) PresaveCreate(
    dtoCreateArticleRequest request,
    (Guid AuthorId, int DraftStatusId, Dictionary<string, int> BlockTypes, Dictionary<string, int> Categories) context)
    {
        Guid articleId = Guid.NewGuid();
        Guid versionId = Guid.NewGuid();

        List<int> lstCategoryIds = request.Categories
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => context.Categories[c.Trim()])
            .Distinct()
            .ToList();

        List<string> lstTagNames = request.Tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        Article objArticle = new Article
        {
            ArticleId = articleId,
            AuthorId = context.AuthorId,
            CategoryIds = lstCategoryIds,
            TagNames = lstTagNames
        };

        ArticleVersion objVersion = new ArticleVersion
        {
            VersionId = versionId,
            ArticleId = articleId,
            VersionNumber = 1,
            Title = request.Title.Trim(),
            StatusId = context.DraftStatusId,
            CreatedBy = context.AuthorId
        };

        List<ContentBlock> lstBlocks = new List<ContentBlock>();
        for (int i = 0; i < request.Blocks.Count; i++)
        {
            dtoCreateArticleBlockRequest reqBlock = request.Blocks[i];
            lstBlocks.Add(new ContentBlock
            {
                BlockId = Guid.NewGuid(),
                VersionId = versionId,
                BlockTypeId = context.BlockTypes[reqBlock.Type.Trim()],
                ContentData = reqBlock.Content,
                SequenceOrder = i + 1
            });
        }

        return (objArticle, objVersion, lstBlocks);
    }

    private static Response<bool> ValidateCreateBeforeSave(
        Article article, ArticleVersion version, List<ContentBlock> blocks)
    {
        if (article.ArticleId == Guid.Empty ||
            article.AuthorId == Guid.Empty ||
            version.VersionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(version.Title) ||
            blocks.Count == 0)
        {
            return Response<bool>.Error("Prepared article data is invalid.", HttpStatusCode.InternalServerError);
        }

        return Response<bool>.Success(true);
    }

    private Task SaveCreateAsync(Article article, ArticleVersion version, List<ContentBlock> blocks)
    {
        return _dbArticle.SaveNewArticleAsync(article, version, blocks);
    }

    private void AfterCreateSave(Article article, ArticleVersion version)
    {
        _logger.LogInformation(
            "Created article {ArticleId} with draft version {VersionId}",
            article.ArticleId, version.VersionId);
    }

    // Delete Owned Article
    public async Task<Response<bool>> DeleteArticleAsync(Guid articleId, string? username)
    {
        Response<bool> presaveValidation = ValidateDeleteBeforePresave(articleId, username);
        if (presaveValidation.IsError)
            return presaveValidation;

        ArticleAction objPoco = PresaveDelete(articleId, username!);

        Response<bool> saveValidation = ValidateDeleteBeforeSave(objPoco);
        if (saveValidation.IsError)
            return saveValidation;

        bool deleted = await DeleteAsync(objPoco);
        AfterDelete(deleted, objPoco);

        return deleted
            ? Response<bool>.Success(true)
            : Response<bool>.Error("The article was not found for the authenticated author.", HttpStatusCode.NotFound);
    }

    private static Response<bool> ValidateDeleteBeforePresave(Guid articleId, string? username)
    {
        if (articleId == Guid.Empty)
            return Response<bool>.Error("Article ID is required.", HttpStatusCode.BadRequest);
        if (string.IsNullOrWhiteSpace(username))
            return Response<bool>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        return Response<bool>.Success(true);
    }

    private static ArticleAction PresaveDelete(Guid articleId, string username)
    {
        return new ArticleAction { ArticleId = articleId, Username = username };
    }

    private static Response<bool> ValidateDeleteBeforeSave(ArticleAction request)
    {
        if (request.ArticleId == Guid.Empty || string.IsNullOrWhiteSpace(request.Username))
            return Response<bool>.Error("Article deletion data is invalid.", HttpStatusCode.BadRequest);

        return Response<bool>.Success(true);
    }

    private Task<bool> DeleteAsync(ArticleAction request)
    {
        return _dbArticle.DeleteOwnedArticleAsync(request.ArticleId, request.Username);
    }

    private void AfterDelete(bool deleted, ArticleAction request)
    {
        if (deleted)
            _logger.LogInformation("Deleted article {ArticleId} by {Username}", request.ArticleId, request.Username);
    }

    // Submit Draft for Editor Review
    public async Task<Response<bool>> SubmitForReviewAsync(Guid articleId, Guid? versionId, string? username)
    {
        Response<bool> presaveValidation = ValidateSubmitBeforePresave(articleId, username);
        if (presaveValidation.IsError)
            return presaveValidation;

        ArticleAction objPoco = PresaveSubmitForReview(articleId, versionId, username!);

        Response<bool> saveValidation = ValidateSubmitBeforeSave(objPoco);
        if (saveValidation.IsError)
            return saveValidation;

        bool saved = await SaveSubmitForReviewAsync(objPoco);
        AfterSubmitForReviewSave(saved, objPoco);

        return saved
            ? Response<bool>.Success(true)
            : Response<bool>.Error("The article may not belong to you or may no longer be a Draft.", HttpStatusCode.Conflict);
    }

    private static Response<bool> ValidateSubmitBeforePresave(Guid articleId, string? username)
    {
        if (articleId == Guid.Empty)
            return Response<bool>.Error("Article ID is required.", HttpStatusCode.BadRequest);
        if (string.IsNullOrWhiteSpace(username))
            return Response<bool>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        return Response<bool>.Success(true);
    }

    private static ArticleAction PresaveSubmitForReview(Guid articleId, Guid? versionId, string username)
    {
        return new ArticleAction { ArticleId = articleId, VersionId = versionId, Username = username };
    }

    private static Response<bool> ValidateSubmitBeforeSave(ArticleAction request)
    {
        if (request.ArticleId == Guid.Empty || string.IsNullOrWhiteSpace(request.Username))
            return Response<bool>.Error("Review submission data is invalid.", HttpStatusCode.BadRequest);

        return Response<bool>.Success(true);
    }

    private async Task<bool> SaveSubmitForReviewAsync(ArticleAction request)
    {
        return await _dbArticle.SubmitForReviewAsync(request.ArticleId, request.VersionId, request.Username) == 1;
    }

    private void AfterSubmitForReviewSave(bool saved, ArticleAction request)
    {
        if (saved)
        {
            _logger.LogInformation(
                "Submitted article {ArticleId} (version {VersionId}) for review by {Username}",
                request.ArticleId, request.VersionId, request.Username);
        }
    }

    public async Task<Response<List<dtoPendingReviewArticleResponse>>> GetPendingReviewArticlesAsync()
    {
        List<dtoPendingReviewArticleResponse> lstPending = await _dbArticle.GetPendingReviewArticlesAsync();
        return Response<List<dtoPendingReviewArticleResponse>>.Success(lstPending);
    }

    public async Task<Response<dtoArticleReviewDetailsResponse>> GetPendingReviewDetailsAsync(
        Guid articleId, Guid? versionId)
    {
        dtoArticleReviewDetailsResponse? objDetails =
            await _dbArticle.GetPendingReviewDetailsAsync(articleId, versionId);

        if (objDetails == null)
        {
            return Response<dtoArticleReviewDetailsResponse>.Error(
                "The article is not waiting for review.", HttpStatusCode.NotFound);
        }

        return Response<dtoArticleReviewDetailsResponse>.Success(objDetails);
    }

    // Editor Review Decision
    public async Task<Response<dtoArticleReviewDecisionResponse>> DecideReviewAsync(
        Guid articleId, Guid? versionId, dtoArticleReviewDecisionRequest request, string? editorUsername)
    {
        Response<string> presaveValidation = ValidateReviewBeforePresave(articleId, request, editorUsername);
        if (presaveValidation.IsError)
        {
            return Response<dtoArticleReviewDecisionResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        ArticleReviewCommand objCommand = PresaveReview(
            articleId, versionId, request, editorUsername!, presaveValidation.Data!);

        Response<bool> saveValidation = ValidateReviewBeforeSave(objCommand);
        if (saveValidation.IsError)
        {
            return Response<dtoArticleReviewDecisionResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        ArticleReviewOutcome objOutcome = await SaveReviewDecisionAsync(objCommand);

        if (!objOutcome.EditorFound)
            return Response<dtoArticleReviewDecisionResponse>.Error("Authenticated editor was not found.", HttpStatusCode.Unauthorized);
        if (!objOutcome.PendingVersionFound)
            return Response<dtoArticleReviewDecisionResponse>.Error("The article is not waiting for review.", HttpStatusCode.NotFound);
        if (objOutcome.EditorIsAuthor)
            return Response<dtoArticleReviewDecisionResponse>.Error("An Editor cannot review their own article.", HttpStatusCode.Forbidden);

        AfterReviewSave(objCommand, objOutcome);

        return Response<dtoArticleReviewDecisionResponse>.Success(new dtoArticleReviewDecisionResponse
        {
            ArticleId = objCommand.ArticleId,
            VersionId = objOutcome.VersionId,
            Decision = objCommand.Decision,
            Feedback = objCommand.Feedback
        });
    }

    private static Response<string> ValidateReviewBeforePresave(
        Guid articleId, dtoArticleReviewDecisionRequest request, string? editorUsername)
    {
        if (articleId == Guid.Empty)
            return Response<string>.Error("Article ID is required.", HttpStatusCode.BadRequest);
        if (string.IsNullOrWhiteSpace(editorUsername))
            return Response<string>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        string trimmed = request.Decision.Trim();
        if (string.Equals(trimmed, "Published", StringComparison.OrdinalIgnoreCase))
            return Response<string>.Success("Published");
        if (string.Equals(trimmed, "Rejected", StringComparison.OrdinalIgnoreCase))
            return Response<string>.Success("Rejected");
        if (string.Equals(trimmed, "Needs Improvement", StringComparison.OrdinalIgnoreCase))
            return Response<string>.Success("Needs Improvement");

        return Response<string>.Error(
            "Decision must be Published, Rejected, or Needs Improvement.", HttpStatusCode.BadRequest);
    }

    private static ArticleReviewCommand PresaveReview(
        Guid articleId, Guid? versionId, dtoArticleReviewDecisionRequest request,
        string editorUsername, string normalizedDecision)
    {
        return new ArticleReviewCommand
        {
            ArticleId = articleId,
            VersionId = versionId,
            EditorUsername = editorUsername,
            Decision = normalizedDecision,
            Feedback = request.Feedback.Trim()
        };
    }

    private static Response<bool> ValidateReviewBeforeSave(ArticleReviewCommand command)
    {
        if (command.ArticleId == Guid.Empty ||
            string.IsNullOrWhiteSpace(command.EditorUsername) ||
            string.IsNullOrWhiteSpace(command.Decision) ||
            string.IsNullOrWhiteSpace(command.Feedback))
        {
            return Response<bool>.Error("Review decision data is invalid.", HttpStatusCode.BadRequest);
        }

        return Response<bool>.Success(true);
    }

    private Task<ArticleReviewOutcome> SaveReviewDecisionAsync(ArticleReviewCommand command)
    {
        return _dbArticle.DecideReviewAsync(
            command.ArticleId, command.VersionId, command.EditorUsername, command.Decision, command.Feedback);
    }

    private void AfterReviewSave(ArticleReviewCommand command, ArticleReviewOutcome outcome)
    {
        _logger.LogInformation(
            "Editor {Editor} decided {Decision} on article {ArticleId} version {VersionId}",
            command.EditorUsername, command.Decision, command.ArticleId, outcome.VersionId);
    }

    // Version History & Next Version
    public async Task<Response<List<dtoArticleVersionHistoryResponse>>> GetVersionHistoryAsync(Guid articleId)
    {
        List<dtoArticleVersionHistoryResponse> lstVersions = await _dbArticle.GetVersionHistoryAsync(articleId);
        return Response<List<dtoArticleVersionHistoryResponse>>.Success(lstVersions);
    }

    public async Task<Response<dtoCreateArticleResponse>> CreateNextVersionAsync(
        Guid articleId, dtoCreateArticleRequest request, string? username)
    {
        Response<Dictionary<string, int>> presaveValidation =
            await ValidateNextVersionBeforePresaveAsync(articleId, request, username);
        if (presaveValidation.IsError)
        {
            return Response<dtoCreateArticleResponse>.Error(
                presaveValidation.Message!, presaveValidation.ErrorStatusCode);
        }

        (ArticleVersion objVersion, List<ContentBlock> lstBlocks) =
            PresaveNextVersion(articleId, request, presaveValidation.Data!);

        Response<bool> saveValidation = ValidateNextVersionBeforeSave(objVersion, lstBlocks);
        if (saveValidation.IsError)
        {
            return Response<dtoCreateArticleResponse>.Error(
                saveValidation.Message!, saveValidation.ErrorStatusCode);
        }

        try
        {
            int versionNumber = await SaveNextVersionAsync(username!, objVersion, lstBlocks);
            objVersion.VersionNumber = versionNumber;
        }
        catch (KeyNotFoundException)
        {
            return Response<dtoCreateArticleResponse>.Error("The article was not found.", HttpStatusCode.NotFound);
        }
        catch (InvalidOperationException ex)
        {
            return Response<dtoCreateArticleResponse>.Error(ex.Message, HttpStatusCode.Conflict);
        }

        AfterNextVersionSave(objVersion);

        return Response<dtoCreateArticleResponse>.Success(new dtoCreateArticleResponse
        {
            ArticleId = articleId,
            VersionId = objVersion.VersionId,
            VersionNumber = objVersion.VersionNumber,
            Status = "Draft",
            BlockCount = lstBlocks.Count
        });
    }

    private async Task<Response<Dictionary<string, int>>> ValidateNextVersionBeforePresaveAsync(
        Guid articleId, dtoCreateArticleRequest request, string? username)
    {
        if (articleId == Guid.Empty)
            return Response<Dictionary<string, int>>.Error("Article ID is required.", HttpStatusCode.BadRequest);
        if (string.IsNullOrWhiteSpace(username))
            return Response<Dictionary<string, int>>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);

        Dictionary<string, int> dictBlockTypes = await _dbArticle.GetBlockTypeIdsAsync();
        foreach (dtoCreateArticleBlockRequest objBlock in request.Blocks)
        {
            if (!dictBlockTypes.ContainsKey(objBlock.Type.Trim()))
            {
                return Response<Dictionary<string, int>>.Error(
                    $"Invalid block type '{objBlock.Type}'. Allowed: Text, Code, Image.",
                    HttpStatusCode.BadRequest);
            }
        }

        return Response<Dictionary<string, int>>.Success(dictBlockTypes);
    }

    private static (ArticleVersion, List<ContentBlock>) PresaveNextVersion(
        Guid articleId, dtoCreateArticleRequest request, Dictionary<string, int> dictBlockTypes)
    {
        Guid versionId = Guid.NewGuid();

        ArticleVersion objVersion = new ArticleVersion
        {
            VersionId = versionId,
            ArticleId = articleId,
            Title = request.Title.Trim()
        };

        List<ContentBlock> lstBlocks = new List<ContentBlock>();
        for (int i = 0; i < request.Blocks.Count; i++)
        {
            dtoCreateArticleBlockRequest reqBlock = request.Blocks[i];
            lstBlocks.Add(new ContentBlock
            {
                BlockId = Guid.NewGuid(),
                VersionId = versionId,
                BlockTypeId = dictBlockTypes[reqBlock.Type.Trim()],
                ContentData = reqBlock.Content,
                SequenceOrder = i + 1
            });
        }

        return (objVersion, lstBlocks);
    }

    private static Response<bool> ValidateNextVersionBeforeSave(
        ArticleVersion version, List<ContentBlock> blocks)
    {
        if (version.ArticleId == Guid.Empty ||
            version.VersionId == Guid.Empty ||
            string.IsNullOrWhiteSpace(version.Title) ||
            blocks.Count == 0)
        {
            return Response<bool>.Error("Prepared article version data is invalid.", HttpStatusCode.InternalServerError);
        }

        return Response<bool>.Success(true);
    }

    private Task<int> SaveNextVersionAsync(string username, ArticleVersion version, List<ContentBlock> blocks)
    {
        return _dbArticle.SaveNextVersionAsync(username, version, blocks);
    }

    private void AfterNextVersionSave(ArticleVersion version)
    {
        _logger.LogInformation(
            "Created version {VersionNumber} ({VersionId}) for article {ArticleId}",
            version.VersionNumber, version.VersionId, version.ArticleId);
    }
}