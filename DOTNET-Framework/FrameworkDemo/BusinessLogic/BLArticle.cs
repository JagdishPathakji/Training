using FrameworkDemo.DbCalls;
using FrameworkDemo.Caching;
using FrameworkDemo.Helpers;
using FrameworkDemo.Models.DTO;
using FrameworkDemo.Models.POCO;
using System;
using System.Collections.Generic;
using System.Net;
using System.ComponentModel.DataAnnotations;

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

        public static Response<bool> DeleteArticle(Guid articleId, string username)
        {
            Response<bool> dtoValidation = ValidateDeleteBeforePresave(articleId, username);
            if (dtoValidation.IsError) return dtoValidation;
            ArticleAction poco = PresaveDelete(articleId, username);
            Response<bool> pocoValidation = ValidateDeleteBeforeSave(poco);
            if (pocoValidation.IsError) return pocoValidation;
            bool deleted = Delete(poco);
            AfterDelete(deleted, poco);
            return deleted ? Response<bool>.Success(true) :
                Response<bool>.Error("The article was not found for the authenticated author.", HttpStatusCode.NotFound);
        }

        public static Response<bool> ValidateDeleteBeforePresave(Guid articleId, string username)
        {
            if (articleId == Guid.Empty)
                return Response<bool>.Error("Article ID is required.", HttpStatusCode.BadRequest);
            return ValidateAuthorIdentity(username);
        }

        public static ArticleAction PresaveDelete(Guid articleId, string username)
        {
            return new ArticleAction { ArticleId = articleId, Username = username };
        }

        public static Response<bool> ValidateDeleteBeforeSave(ArticleAction request)
        {
            return request == null || request.ArticleId == Guid.Empty || String.IsNullOrWhiteSpace(request.Username)
                ? Response<bool>.Error("Article deletion data is invalid.", HttpStatusCode.BadRequest)
                : Response<bool>.Success(true);
        }

        public static bool Delete(ArticleAction request)
        {
            return DbArticle.DeleteOwnedArticle(request.ArticleId, request.Username);
        }

        public static void AfterDelete(bool deleted, ArticleAction request)
        {
            if (!deleted) return;
            ApiCache.Remove(ApiCache.PublishedArticlesListKey);
            ApiCache.Remove(ApiCache.PublishedArticleKey(request.ArticleId));
            ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(request.Username));
        }

        public static Response<bool> SubmitForReview(Guid articleId, Guid? versionId, string username)
        {
            Response<bool> dtoValidation = ValidateSubmitBeforePresave(articleId, versionId, username);
            if (dtoValidation.IsError) return dtoValidation;
            ArticleAction poco = PresaveSubmitForReview(articleId, versionId, username);
            Response<bool> pocoValidation = ValidateSubmitBeforeSave(poco);
            if (pocoValidation.IsError) return pocoValidation;
            bool saved = SaveSubmitForReview(poco);
            AfterSubmitForReviewSave(saved, poco);
            return saved
                ? Response<bool>.Success(true)
                : Response<bool>.Error("The article may not belong to you or may no longer be a Draft.", HttpStatusCode.Conflict);
        }

        public static Response<bool> ValidateSubmitBeforePresave(Guid articleId, Guid? versionId, string username)
        {
            if (articleId == Guid.Empty)
                return Response<bool>.Error("Article ID is required.", HttpStatusCode.BadRequest);
            return ValidateAuthorIdentity(username);
        }

        public static ArticleAction PresaveSubmitForReview(Guid articleId, Guid? versionId, string username)
        {
            return new ArticleAction { ArticleId = articleId, VersionId = versionId, Username = username };
        }

        public static Response<bool> ValidateSubmitBeforeSave(ArticleAction request)
        {
            return request == null || request.ArticleId == Guid.Empty || String.IsNullOrWhiteSpace(request.Username)
                ? Response<bool>.Error("Review submission data is invalid.", HttpStatusCode.BadRequest)
                : Response<bool>.Success(true);
        }

        public static bool SaveSubmitForReview(ArticleAction request)
        {
            return DbArticle.SubmitForReview(request.ArticleId, request.VersionId, request.Username) == 1;
        }

        public static void AfterSubmitForReviewSave(bool saved, ArticleAction request)
        {
            if (!saved) return;
            ApiCache.Remove(ApiCache.PublishedArticlesListKey);
            ApiCache.Remove(ApiCache.PublishedArticleKey(request.ArticleId));
            ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(request.Username));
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
            Response<string> dtoValidation = ValidateReviewDecisionBeforePresave(request, editorUsername);
            if (dtoValidation.IsError)
                return Response<dtoArticleReviewDecisionResponse>.Error(dtoValidation.Message, dtoValidation.ErrorStatusCode.Value);
            ArticleReviewCommand poco = PresaveReviewDecision(articleId, versionId, request, editorUsername, dtoValidation.Data);
            Response<bool> pocoValidation = ValidateReviewDecisionBeforeSave(poco);
            if (pocoValidation.IsError)
                return Response<dtoArticleReviewDecisionResponse>.Error(pocoValidation.Message, pocoValidation.ErrorStatusCode.Value);
            string decision = poco.Decision;
            string feedback = poco.Feedback;
            ArticleReviewOutcome outcome = DbArticle.DecideReview(
                poco.ArticleId, poco.VersionId, poco.EditorUsername, decision, feedback);
            if (!outcome.EditorFound)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "Authenticated editor was not found.", HttpStatusCode.Unauthorized);
            if (!outcome.PendingVersionFound)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "The article version is not waiting for review.", HttpStatusCode.NotFound);
            if (outcome.EditorIsAuthor)
                return Response<dtoArticleReviewDecisionResponse>.Error(
                    "An editor cannot review their own article.", HttpStatusCode.Forbidden);

            AfterReviewDecisionSave(poco, outcome);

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
            Response<bool> identityValidation = ValidateAuthorIdentity(username);
            if (identityValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(identityValidation.Message, identityValidation.ErrorStatusCode.Value);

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
                return Response<dtoCreateArticleResponse>.Error(articleValidation.Message, articleValidation.ErrorStatusCode.Value);
            if (versionValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(versionValidation.Message, versionValidation.ErrorStatusCode.Value);
            if (blocksValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(blocksValidation.Message, blocksValidation.ErrorStatusCode.Value);

            Save(article, version, blocks);
            AfterSave(article.ArticleId, username);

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

            Response<bool> identityValidation = ValidateAuthorIdentity(username);
            if (identityValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(identityValidation.Message, identityValidation.ErrorStatusCode.Value);

            int? draftStatusId = DbArticle.GetStatusIdByName("Draft");
            if (!draftStatusId.HasValue)
                throw new InvalidOperationException("Draft status was not found.");

            Guid? authorId = DbArticle.GetAuthorIdByUsername(username);
            if (!authorId.HasValue)
                return Response<dtoCreateArticleResponse>.Error(
                    "Authenticated user was not found.", HttpStatusCode.Unauthorized);

            Dictionary<string, int> blockTypeIds = DbArticle.GetBlockTypeIds();
            ArticleVersion version = PresaveNextVersion(request, articleId, authorId.Value, draftStatusId.Value);
            List<ContentBlock> blocks = PresaveContentBlocks(
                request, version.VersionId, blockTypeIds);
            Response<bool> versionValidation = ValidateBeforeSave(version);
            if (versionValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(versionValidation.Message, versionValidation.ErrorStatusCode.Value);
            Response<bool> blocksValidation = ValidateBeforeSave(blocks);
            if (blocksValidation.IsError)
                return Response<dtoCreateArticleResponse>.Error(blocksValidation.Message, blocksValidation.ErrorStatusCode.Value);

            try
            {
                SaveNextVersion(username, version, blocks);
            }
            catch (KeyNotFoundException exception)
            {
                return Response<dtoCreateArticleResponse>.Error(exception.Message, HttpStatusCode.NotFound);
            }
            catch (InvalidOperationException exception)
            {
                return Response<dtoCreateArticleResponse>.Error(exception.Message, HttpStatusCode.Conflict);
            }
            AfterSave(articleId, username);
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
            IList<ValidationResult> annotationErrors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), annotationErrors, true))
                return Response<bool>.Error(String.Join(" ", annotationErrors), HttpStatusCode.BadRequest);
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

        public static Response<bool> ValidateAuthorIdentity(string username)
        {
            return String.IsNullOrWhiteSpace(username)
                ? Response<bool>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized)
                : Response<bool>.Success(true);
        }

        public static Response<string> ValidateReviewDecisionBeforePresave(
            dtoArticleReviewDecisionRequest request, string editorUsername)
        {
            if (request == null)
                return Response<string>.Error("Request body is required.", HttpStatusCode.BadRequest);
            IList<ValidationResult> errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
                return Response<string>.Error(String.Join(" ", errors), HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(request.Decision) || String.IsNullOrWhiteSpace(request.Feedback))
                return Response<string>.Error("Decision and feedback are required.", HttpStatusCode.BadRequest);
            if (String.IsNullOrWhiteSpace(editorUsername))
                return Response<string>.Error("Authenticated username is missing.", HttpStatusCode.Unauthorized);
            string decision = NormalizeReviewDecision(request.Decision);
            return decision == null
                ? Response<string>.Error("Decision must be Published, Rejected, or Needs Improvement.", HttpStatusCode.BadRequest)
                : Response<string>.Success(decision);
        }

        public static ArticleReviewCommand PresaveReviewDecision(Guid articleId, Guid? versionId,
            dtoArticleReviewDecisionRequest request, string editorUsername, string normalizedDecision)
        {
            return new ArticleReviewCommand
            {
                ArticleId = articleId,
                VersionId = versionId,
                EditorUsername = editorUsername,
                Decision = normalizedDecision,
                Feedback = request.Feedback
            };
        }

        public static Response<bool> ValidateReviewDecisionBeforeSave(ArticleReviewCommand request)
        {
            if (request == null || request.ArticleId == Guid.Empty ||
                String.IsNullOrWhiteSpace(request.EditorUsername) ||
                String.IsNullOrWhiteSpace(request.Feedback) ||
                NormalizeReviewDecision(request.Decision) == null)
                return Response<bool>.Error("Review decision data is invalid.", HttpStatusCode.BadRequest);
            return Response<bool>.Success(true);
        }

        public static void AfterReviewDecisionSave(ArticleReviewCommand command, ArticleReviewOutcome outcome)
        {
            if (command.Decision != "Published" || outcome == null || !outcome.PendingVersionFound) return;
            ApiCache.Remove(ApiCache.PublishedArticlesListKey);
            ApiCache.Remove(ApiCache.PublishedArticleKey(command.ArticleId));
            ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(outcome.AuthorUsername));
        }

        private static string NormalizeReviewDecision(string decision)
        {
            if (String.Equals(decision, "Published", StringComparison.OrdinalIgnoreCase)) return "Published";
            if (String.Equals(decision, "Rejected", StringComparison.OrdinalIgnoreCase)) return "Rejected";
            if (String.Equals(decision, "Needs Improvement", StringComparison.OrdinalIgnoreCase)) return "Needs Improvement";
            return null;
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

        public static ArticleVersion PresaveNextVersion(dtoCreateArticleRequest request,
            Guid articleId, Guid authorId, int draftStatusId)
        {
            return new ArticleVersion
            {
                VersionId = Guid.NewGuid(),
                ArticleId = articleId,
                Title = request.Title,
                StatusId = draftStatusId,
                CreatedBy = authorId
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

        public static void AfterSave(Guid articleId, string username)
        {
            ApiCache.Remove(ApiCache.PublishedArticlesListKey);
            ApiCache.Remove(ApiCache.PublishedArticleKey(articleId));
            ApiCache.Remove(ApiCache.PublishedArticlesByAuthorKey(username));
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
