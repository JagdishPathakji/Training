using FrameworkDemo.DbCalls;
using FrameworkDemo.Caching;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using FrameworkDemo.Models.POCO;
using System;
using System.Collections.Generic;
using System.Net;

namespace FrameworkDemo.BusinessLogic
{
    public static class BLArticle
    {
        public static List<dtoArticle> GetPublishedArticles()
        {
            return DbArticle.GetPublishedArticles();
        }

        public static dtoArticle GetPublishedArticle(Guid articleId)
        {
            return DbArticle.GetPublishedArticle(articleId);
        }

        public static List<dtoArticle> GetPublishedArticlesByUsername(string username)
        {
            return DbArticle.GetPublishedArticlesByUsername(username);
        }

        public static bool DeleteArticle(Guid articleId, string username)
        {
            if (String.IsNullOrWhiteSpace(username))
                throw new UnauthorizedAccessException("Authenticated username is missing.");
            bool deleted = DbArticle.DeleteOwnedArticle(articleId, username);
            if (deleted)
            {
                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                ApiCache.Remove(ApiCache.PublishedArticleKey(articleId));
                ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(username));
            }
            return deleted;
        }

        public static bool SubmitForReview(Guid articleId, Guid? versionId, string username)
        {
            if (String.IsNullOrWhiteSpace(username))
                throw new UnauthorizedAccessException("Authenticated username is missing.");
            return DbArticle.SubmitForReview(articleId, versionId, username) == 1;
        }

        public static List<dtoPendingReviewArticleResponse> GetPendingReviewArticles()
        {
            return DbArticle.GetPendingReviewArticles();
        }

        public static dtoArticleReviewDetailsResponse GetPendingReviewDetails(
            Guid articleId, Guid? versionId)
        {
            return DbArticle.GetPendingReviewDetails(articleId, versionId);
        }

        public static Response<dtoArticleReviewDecisionResponse> DecideReview(
            Guid articleId, Guid? versionId,
            dtoArticleReviewDecisionRequest request, string editorUsername)
        {
            if (request == null)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Request body is required.", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(request.Decision))
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "A review decision is required.", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(request.Feedback))
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Review feedback is required.", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(editorUsername))
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Authenticated username is missing.", HttpStatusCode.Unauthorized);

            string decision = request.Decision.Trim();
            if (String.Equals(decision, "Published", StringComparison.OrdinalIgnoreCase))
                decision = "Published";
            else if (String.Equals(decision, "Rejected", StringComparison.OrdinalIgnoreCase))
                decision = "Rejected";
            else if (String.Equals(decision, "Needs Improvement", StringComparison.OrdinalIgnoreCase))
                decision = "Needs Improvement";
            else
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Decision must be Published, Rejected, or Needs Improvement.",
                    HttpStatusCode.BadRequest);

            string feedback = request.Feedback.Trim();
            ArticleReviewOutcome outcome = DbArticle.DecideReview(
                articleId, versionId, editorUsername, decision, feedback);
            if (!outcome.EditorFound)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Authenticated editor was not found.", HttpStatusCode.Unauthorized);
            if (!outcome.PendingVersionFound)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "The article version is not waiting for review.", HttpStatusCode.NotFound);
            if (outcome.EditorIsAuthor)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "An editor cannot review their own article.", HttpStatusCode.Forbidden);

            if (decision == "Published")
            {
                ApiCache.Remove(ApiCache.PublishedArticlesListKey);
                ApiCache.Remove(ApiCache.PublishedArticleKey(articleId));
                ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(outcome.AuthorUsername));
            }

            return Response<dtoArticleReviewDecisionResponse>.Success(
                new dtoArticleReviewDecisionResponse
                {
                    ArticleId = articleId,
                    VersionId = outcome.VersionId,
                    Decision = decision,
                    Feedback = feedback
                });
        }

        public static List<dtoArticleVersionHistoryResponse> GetVersionHistory(Guid articleId)
        {
            return DbArticle.GetVersionHistory(articleId);
        }

        public static Response<dtoCreateArticleResponse> CreateNewArticle(
            dtoCreateArticleRequest request, string username)
        {
            Response<bool> dtoValidation = ValidateBeforePresave(request);
            if (dtoValidation.IsError)
            {
                return Response<dtoCreateArticleResponse>.Error(
                    dtoValidation.Message, dtoValidation.ErrorStatusCode.Value);
            }

            // The JWT created by server contains the username claim.
            // The author ID is looked up from that authenticated username,
            // rather than accepted from the request body.
            Guid? authorId = DbArticle.GetAuthorIdByUsername(username);
            if (!authorId.HasValue)
            {
                return Response<dtoCreateArticleResponse>.Error(
                    "Authenticated user was not found.",
                    HttpStatusCode.Unauthorized);
            }

            int? draftStatusId = DbArticle.GetStatusIdByName("Draft");
            if (!draftStatusId.HasValue)
            {
                throw new InvalidOperationException("Draft status was not found.");
            }

            Dictionary<string, int> blockTypeIds = DbArticle.GetBlockTypeIds();
            Article article = PresaveArticle(authorId.Value);
            ArticleVersion version = PresaveFirstVersion(
                request, article, draftStatusId.Value);
            List<ContentBlock> blocks = PresaveContentBlocks(
                request, version.VersionId, blockTypeIds);

            Response<bool> articleValidation = ValidateBeforeSave(article);
            Response<bool> versionValidation = ValidateBeforeSave(version);
            Response<bool> blocksValidation = ValidateBeforeSave(blocks);

            if (articleValidation.IsError)
                throw new InvalidOperationException(articleValidation.Message);
            if (versionValidation.IsError)
                throw new InvalidOperationException(versionValidation.Message);
            if (blocksValidation.IsError)
                throw new InvalidOperationException(blocksValidation.Message);

            Save(article, version, blocks);

            return Response<dtoCreateArticleResponse>.Success(
                new dtoCreateArticleResponse
                {
                    ArticleId = article.ArticleId,
                    VersionId = version.VersionId,
                    VersionNumber = version.VersionNumber,
                    Status = "Draft",
                    BlockCount = blocks.Count
                });
        }

        public static Response<dtoCreateArticleResponse> CreateNextVersion(
            Guid articleId, dtoCreateArticleRequest request, string username)
        {
            Response<bool> dtoValidation = ValidateBeforePresave(request);
            if (dtoValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(
                    dtoValidation.Message, dtoValidation.ErrorStatusCode.Value);

            int? draftStatusId = DbArticle.GetStatusIdByName("Draft");
            if (!draftStatusId.HasValue)
                throw new InvalidOperationException("Draft status was not found.");

            Guid? authorId = DbArticle.GetAuthorIdByUsername(username);
            if (!authorId.HasValue)
                return Response<dtoCreateArticleResponse>.Error(
                    "Authenticated user was not found.", HttpStatusCode.Unauthorized);

            Dictionary<string, int> blockTypeIds = DbArticle.GetBlockTypeIds();
            ArticleVersion version = new ArticleVersion
            {
                VersionId = Guid.NewGuid(),
                ArticleId = articleId,
                Title = request.Title.Trim(),
                StatusId = draftStatusId.Value,
                CreatedBy = authorId.Value
            };
            List<ContentBlock> blocks = PresaveContentBlocks(
                request, version.VersionId, blockTypeIds);
            Response<bool> versionValidation = ValidateBeforeSave(version);
            if (versionValidation.IsError)
                throw new InvalidOperationException(versionValidation.Message);
            Response<bool> blocksValidation = ValidateBeforeSave(blocks);
            if (blocksValidation.IsError)
                throw new InvalidOperationException(blocksValidation.Message);

            SaveNextVersion(username, version, blocks);
            return Response<dtoCreateArticleResponse>.Success(
                new dtoCreateArticleResponse
                {
                    ArticleId = articleId,
                    VersionId = version.VersionId,
                    VersionNumber = version.VersionNumber,
                    Status = "Draft",
                    BlockCount = blocks.Count
                });
        }
        public static Response<bool> ValidateBeforePresave(
            dtoCreateArticleRequest request)
        {
            if (request == null)
                return Response<bool>.Error(
                    "Request body is required", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(request.Title))
                return Response<bool>.Error(
                    "Title is required", HttpStatusCode.BadRequest);
            if (request.Title.Length > 255)
                return Response<bool>.Error(
                    "Title must not exceed 255 characters.",
                    HttpStatusCode.BadRequest);
            if (request.Blocks == null || request.Blocks.Count == 0)
                return Response<bool>.Error(
                    "At least one block is required", HttpStatusCode.BadRequest);

            foreach (dtoCreateArticleBlockRequest block in request.Blocks)
            {
                if (block == null ||
                    String.IsNullOrWhiteSpace(block.Type) ||
                    String.IsNullOrWhiteSpace(block.Content))
                    return Response<bool>.Error(
                        "Each block must have a type and content",
                        HttpStatusCode.BadRequest);

                if (NormalizeBlockType(block.Type) == null)
                    return Response<bool>.Error(
                        String.Format("Invalid block type: {0}", block.Type),
                        HttpStatusCode.BadRequest);
            }

            return Response<bool>.Success(true);
        }

        public static Article PresaveArticle(Guid authorId)
        {
            return new Article
            {
                ArticleId = Guid.NewGuid(),
                AuthorId = authorId,
                CurrentPublishedVersionId = null
            };
        }

        public static ArticleVersion PresaveFirstVersion(
            dtoCreateArticleRequest request, Article article, int draftStatusId)
        {
            return new ArticleVersion
            {
                VersionId = Guid.NewGuid(),
                ArticleId = article.ArticleId,
                VersionNumber = 1,
                Title = request.Title,
                StatusId = draftStatusId,
                CreatedBy = article.AuthorId
            };
        }

        public static List<ContentBlock> PresaveContentBlocks(
            dtoCreateArticleRequest request, Guid versionId,
            Dictionary<string, int> blockTypeIds)
        {
            List<ContentBlock> blocks = new List<ContentBlock>();

            for (int index = 0; index < request.Blocks.Count; index++)
            {
                dtoCreateArticleBlockRequest dtoBlock = request.Blocks[index];
                string blockType = NormalizeBlockType(dtoBlock.Type);
                int blockTypeId;

                if (!blockTypeIds.TryGetValue(blockType, out blockTypeId))
                    throw new InvalidOperationException(
                        String.Format("Block type '{0}' was not found.", blockType));

                blocks.Add(new ContentBlock
                {
                    BlockId = Guid.NewGuid(),
                    VersionId = versionId,
                    BlockTypeId = blockTypeId,
                    ContentData = dtoBlock.Content,
                    SequenceOrder = index + 1
                });
            }

            return blocks;
        }

        public static Response<bool> ValidateBeforeSave(Article article)
        {
            if (article == null || article.ArticleId == Guid.Empty ||
                article.AuthorId == Guid.Empty ||
                article.CurrentPublishedVersionId.HasValue)
                return Response<bool>.Error(
                    "Article data is invalid.",
                    HttpStatusCode.InternalServerError);

            return Response<bool>.Success(true);
        }

        public static Response<bool> ValidateBeforeSave(ArticleVersion version)
        {
            if (version == null || version.VersionId == Guid.Empty ||
                version.ArticleId == Guid.Empty || version.VersionNumber < 0 ||
                String.IsNullOrWhiteSpace(version.Title) ||
                version.StatusId <= 0 || version.CreatedBy == Guid.Empty)
                return Response<bool>.Error(
                    "Article version data is invalid.",
                    HttpStatusCode.InternalServerError);

            return Response<bool>.Success(true);
        }

        public static Response<bool> ValidateBeforeSave(List<ContentBlock> blocks)
        {
            if (blocks == null || blocks.Count == 0)
                return Response<bool>.Error(
                    "At least one content block is required.",
                    HttpStatusCode.InternalServerError);

            for (int index = 0; index < blocks.Count; index++)
            {
                ContentBlock block = blocks[index];
                if (block == null || block.BlockId == Guid.Empty ||
                    block.VersionId == Guid.Empty || block.BlockTypeId <= 0 ||
                    String.IsNullOrWhiteSpace(block.ContentData) ||
                    block.SequenceOrder != index + 1)
                    return Response<bool>.Error(
                        String.Format("Content block {0} is invalid.", index + 1),
                        HttpStatusCode.InternalServerError);
            }

            return Response<bool>.Success(true);
        }

        public static void Save(Article article, ArticleVersion version,
            List<ContentBlock> blocks)
        {
            DbArticle.SaveNewArticle(article, version, blocks);
        }

        public static int SaveNextVersion(string username, ArticleVersion version,
            List<ContentBlock> blocks)
        {
            return DbArticle.SaveNextVersion(username, version, blocks);
        }

        private static string NormalizeBlockType(string blockType)
        {
            if (String.Equals(blockType.Trim(), "Text",
                StringComparison.OrdinalIgnoreCase)) return "Text";
            if (String.Equals(blockType.Trim(), "Code",
                StringComparison.OrdinalIgnoreCase)) return "Code";
            if (String.Equals(blockType.Trim(), "Image",
                StringComparison.OrdinalIgnoreCase)) return "Image";
            return null;
        }
    }
}
