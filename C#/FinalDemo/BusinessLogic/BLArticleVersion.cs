using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;
using FinalDemo.DbCalls;

namespace FinalDemo.BusinessLogic;

public static class BLArticleVersion
{
    public static Response<ArticleVersion> PresaveFirstVersion(
        dtoArticle objDtoArticle,
        Article objArticle,
        int intDraftStatusId)
    {
        if (objDtoArticle is null)
        {
            return Response<ArticleVersion>.Error(
                "Article input is required.");
        }

        if (objArticle is null)
        {
            return Response<ArticleVersion>.Error(
                "Article data is required.");
        }

        if (objArticle.ArticleId == Guid.Empty)
        {
            return Response<ArticleVersion>.Error(
                "Article ID is required.");
        }

        if (intDraftStatusId <= 0)
        {
            return Response<ArticleVersion>.Error(
                "Draft status ID is required.");
        }

        ArticleVersion objArticleVersion =
            new ArticleVersion
            {
                VersionId = Guid.NewGuid(),
                ArticleId = objArticle.ArticleId,
                VersionNumber = 1,
                Title = objDtoArticle.Title.Trim(),
                StatusId = intDraftStatusId,
                CreatedBy = objArticle.AuthorId,

                // MySQL assigns this through DEFAULT CURRENT_TIMESTAMP.
                CreatedAt = null
            };

        return Response<ArticleVersion>.Success(
            objArticleVersion);
    }

    public static Response<bool> ValidateBeforeSave(
        ArticleVersion objArticleVersion)
    {
        if (objArticleVersion is null)
        {
            return Response<bool>.Error(
                "Article version data is required.");
        }

        if (objArticleVersion.VersionId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Version ID is required.");
        }

        if (objArticleVersion.ArticleId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Article ID is required.");
        }

        if (objArticleVersion.VersionNumber < 1)
        {
            return Response<bool>.Error(
                "Version number must be at least 1.");
        }

        if (string.IsNullOrWhiteSpace(
                objArticleVersion.Title))
        {
            return Response<bool>.Error(
                "Version title is required.");
        }

        if (objArticleVersion.Title.Length > 255)
        {
            return Response<bool>.Error(
                "Version title cannot exceed 255 characters.");
        }

        if (objArticleVersion.StatusId <= 0)
        {
            return Response<bool>.Error(
                "Version status is required.");
        }

        if (objArticleVersion.CreatedBy == Guid.Empty)
        {
            return Response<bool>.Error(
                "Version creator is required.");
        }

        return Response<bool>.Success(true);
    }

    public static Response<bool> ValidateBeforeSubmitForReview(
    dtoArticleReviewSubmission objDtoArticleReviewSubmission)
    {
        if (objDtoArticleReviewSubmission is null)
        {
            return Response<bool>.Error(
                "Review submission data is required.");
        }

        if (objDtoArticleReviewSubmission.VersionId ==
            Guid.Empty)
        {
            return Response<bool>.Error(
                "Version ID is required.");
        }

        if (objDtoArticleReviewSubmission.AuthorId ==
            Guid.Empty)
        {
            return Response<bool>.Error(
                "Author ID is required.");
        }

        return Response<bool>.Success(true);
    }

    public static Response<dtoArticleReviewSubmissionResult>
    SubmitForReview(
        dtoArticleReviewSubmission
            objDtoArticleReviewSubmission)
    {
        int intRowsAffected =
            DbArticleVersion.SubmitForReview(
                objDtoArticleReviewSubmission.VersionId,
                objDtoArticleReviewSubmission.AuthorId);

        if (intRowsAffected != 1)
        {
            return Response<
                dtoArticleReviewSubmissionResult>.Error(
                "The version was not found, does not belong " +
                "to the author, or is no longer a Draft.");
        }

        dtoArticleReviewSubmissionResult
            objDtoArticleReviewSubmissionResult =
                new dtoArticleReviewSubmissionResult
                {
                    VersionId =
                        objDtoArticleReviewSubmission.VersionId,

                    PreviousStatusName = "Draft",

                    CurrentStatusName =
                        "Pending Editor Review"
                };

        return Response<
            dtoArticleReviewSubmissionResult>.Success(
                objDtoArticleReviewSubmissionResult);
    }

    public static Response<bool> ValidateBeforePresaveNewVersion(
    dtoArticle objDtoArticle)
    {
        if (!objDtoArticle.ArticleId.HasValue)
        {
            return Response<bool>.Error(
                "Article ID is required for a new version.");
        }

        if (objDtoArticle.ArticleId.Value == Guid.Empty)
        {
            return Response<bool>.Error(
                "Article ID is invalid.");
        }

        return Response<bool>.Success(true);
    }

    public static ArticleVersion PresaveNewVersion(
        dtoArticle objDtoArticle,
        int intNextVersionNumber,
        int intDraftStatusId)
    {
        ArticleVersion objArticleVersion =
            new ArticleVersion
            {
                VersionId = Guid.NewGuid(),

                ArticleId =
                    objDtoArticle.ArticleId!.Value,

                VersionNumber = intNextVersionNumber,

                Title = objDtoArticle.Title.Trim(),

                StatusId = intDraftStatusId,

                CreatedBy = objDtoArticle.AuthorId,

                // MySQL provides DEFAULT CURRENT_TIMESTAMP.
                CreatedAt = null
            };

        return objArticleVersion;
    }

    public static Response<bool> ValidateBeforeSaveNewVersion(
    ArticleVersion objArticleVersion)
    {
        Response<bool> objValidationResponse =
            ValidateBeforeSave(objArticleVersion);

        if (objValidationResponse.IsError)
        {
            return objValidationResponse;
        }

        if (objArticleVersion.VersionNumber < 2)
        {
            return Response<bool>.Error(
                "A new article version must be Version 2 or later.");
        }

        return Response<bool>.Success(true);
    }

    public static Response<int> GetNextVersionNumber(
        Guid objArticleId,
        Guid objAuthorId)
    {
        int? intNextVersionNumber =
            DbArticleVersion.GetNextVersionNumber(
                objArticleId,
                objAuthorId);

        if (!intNextVersionNumber.HasValue)
        {
            return Response<int>.Error(
                "Article was not found or does not belong to the author.");
        }

        return Response<int>.Success(
            intNextVersionNumber.Value);
    }

    public static void SaveNewVersion(
        ArticleVersion objArticleVersion,
        List<ContentBlock> lstContentBlock)
    {
        DbArticleVersion.SaveNewVersion(
            objArticleVersion,
            lstContentBlock);
    }
}