using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;
using FinalDemo.DbCalls;

namespace FinalDemo.BusinessLogic;

public static class BLArticleReview
{
    public static Response<bool> ValidateBeforePresave(
        dtoArticleReviewDecision objDtoArticleReviewDecision)
    {
        if (objDtoArticleReviewDecision is null)
        {
            return Response<bool>.Error(
                "Review decision input is required.");
        }

        if (objDtoArticleReviewDecision.VersionId ==
            Guid.Empty)
        {
            return Response<bool>.Error(
                "Version ID is required.");
        }

        if (objDtoArticleReviewDecision.EditorId ==
            Guid.Empty)
        {
            return Response<bool>.Error(
                "Editor ID is required.");
        }

        if (string.IsNullOrWhiteSpace(
                objDtoArticleReviewDecision.Decision))
        {
            return Response<bool>.Error(
                "Review decision is required.");
        }

        if (string.IsNullOrWhiteSpace(
                objDtoArticleReviewDecision.Feedback))
        {
            return Response<bool>.Error(
                "Review feedback is required.");
        }

        return Response<bool>.Success(true);
    }

    public static Response<EditorialReview> Presave(
        dtoArticleReviewDecision objDtoArticleReviewDecision)
    {
        string strDecision =
            objDtoArticleReviewDecision.Decision.Trim();

        if (strDecision.Equals(
                "Published",
                StringComparison.OrdinalIgnoreCase))
        {
            strDecision = "Published";
        }
        else if (strDecision.Equals(
                     "Rejected",
                     StringComparison.OrdinalIgnoreCase))
        {
            strDecision = "Rejected";
        }
        else if (strDecision.Equals(
                     "Needs Improvement",
                     StringComparison.OrdinalIgnoreCase))
        {
            strDecision = "Needs Improvement";
        }
        else
        {
            return Response<EditorialReview>.Error(
                "Decision must be Published, Rejected, " +
                "or Needs Improvement.");
        }

        EditorialReview objEditorialReview =
            new EditorialReview
            {
                ReviewId = Guid.NewGuid(),
                VersionId =
                    objDtoArticleReviewDecision.VersionId,
                EditorId =
                    objDtoArticleReviewDecision.EditorId,
                Decision = strDecision,
                Feedback =
                    objDtoArticleReviewDecision.Feedback
                        .Trim(),

                // MySQL assigns this through DEFAULT CURRENT_TIMESTAMP.
                ReviewedAt = null
            };

        return Response<EditorialReview>.Success(
            objEditorialReview);
    }

    public static Response<bool> ValidateBeforeSave(
        EditorialReview objEditorialReview)
    {
        if (objEditorialReview is null)
        {
            return Response<bool>.Error(
                "Editorial review data is required.");
        }

        if (objEditorialReview.ReviewId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Review ID is required.");
        }

        if (objEditorialReview.VersionId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Version ID is required.");
        }

        if (objEditorialReview.EditorId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Editor ID is required.");
        }

        if (string.IsNullOrWhiteSpace(
                objEditorialReview.Decision))
        {
            return Response<bool>.Error(
                "Review decision is required.");
        }

        if (string.IsNullOrWhiteSpace(
                objEditorialReview.Feedback))
        {
            return Response<bool>.Error(
                "Review feedback is required.");
        }

        return Response<bool>.Success(true);
    }

    public static Guid Save(
    EditorialReview objEditorialReview)
    {
        return DbArticleReview.SaveDecision(
            objEditorialReview);
    }

}