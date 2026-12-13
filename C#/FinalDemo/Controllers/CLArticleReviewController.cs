using FinalDemo.BusinessLogic;
using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;

namespace FinalDemo.Controllers;

public static class CLArticleReviewController
{
    public static Response<dtoArticleReviewDecisionResult>
        DecideReview(
            dtoArticleReviewDecision
                objDtoArticleReviewDecision)
    {
        try
        {
            Response<bool> objValidationResponse =
                BLArticleReview.ValidateBeforePresave(
                    objDtoArticleReviewDecision);

            if (objValidationResponse.IsError)
            {
                return Response<
                    dtoArticleReviewDecisionResult>.Error(
                        objValidationResponse.Message!);
            }

            Response<EditorialReview>
                objEditorialReviewResponse =
                    BLArticleReview.Presave(
                        objDtoArticleReviewDecision);

            if (objEditorialReviewResponse.IsError)
            {
                return Response<
                    dtoArticleReviewDecisionResult>.Error(
                        objEditorialReviewResponse.Message!);
            }

            EditorialReview objEditorialReview =
                objEditorialReviewResponse.Data!;

            Response<bool>
                objEditorialReviewValidationResponse =
                    BLArticleReview.ValidateBeforeSave(
                        objEditorialReview);

            if (objEditorialReviewValidationResponse.IsError)
            {
                return Response<
                    dtoArticleReviewDecisionResult>.Error(
                        objEditorialReviewValidationResponse.Message!);
            }

            Guid objArticleId =
                BLArticleReview.Save(
                    objEditorialReview);

            dtoArticleReviewDecisionResult
                objDtoArticleReviewDecisionResult =
                    new dtoArticleReviewDecisionResult
                    {
                        ArticleId = objArticleId,
                        VersionId = objEditorialReview.VersionId,
                        Decision = objEditorialReview.Decision,
                        IsPublished =
                            objEditorialReview.Decision ==
                            "Published"
                    };

            return Response<
                dtoArticleReviewDecisionResult>.Success(
                    objDtoArticleReviewDecisionResult);
        }
        catch (Exception objException)
        {
            return Response<
                dtoArticleReviewDecisionResult>.Error(
                    objException.Message);
        }
    }
}