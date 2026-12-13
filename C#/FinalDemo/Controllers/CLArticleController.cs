using FinalDemo.BusinessLogic;
using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;

namespace FinalDemo.Controllers;

public static class CLArticleController
{
    public static Response<dtoArticleSaveResult> CreateNewArticle(
        dtoArticle objDtoArticle)
    {
        try
        {
            Response<bool> objValidationResponse =
                BLArticle.ValidateBeforePresave(
                    objDtoArticle);

            if (objValidationResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objValidationResponse.Message!);
            }

            Response<Article> objArticleResponse =
                BLArticle.PresaveNewArticle(
                    objDtoArticle);

            if (objArticleResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objArticleResponse.Message!);
            }

            Article objArticle =
                objArticleResponse.Data!;

            Response<bool> objArticleValidationResponse =
                BLArticle.ValidateBeforeSave(
                    objArticle);

            if (objArticleValidationResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objArticleValidationResponse.Message!);
            }

            Response<int> objDraftStatusResponse =
                BLArticle.GetDraftStatusId();

            if (objDraftStatusResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objDraftStatusResponse.Message!);
            }

            Response<ArticleVersion>
                objArticleVersionResponse =
                    BLArticleVersion.PresaveFirstVersion(
                        objDtoArticle,
                        objArticle,
                        objDraftStatusResponse.Data!);

            if (objArticleVersionResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objArticleVersionResponse.Message!);
            }

            ArticleVersion objArticleVersion =
                objArticleVersionResponse.Data!;

            Response<bool>
                objArticleVersionValidationResponse =
                    BLArticleVersion.ValidateBeforeSave(
                        objArticleVersion);

            if (objArticleVersionValidationResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objArticleVersionValidationResponse.Message!);
            }

            Response<Dictionary<string, int>>
                objBlockTypeResponse =
                    BLContentBlock.GetBlockTypeId();

            if (objBlockTypeResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objBlockTypeResponse.Message!);
            }

            Response<List<ContentBlock>>
                objContentBlockResponse =
                    BLContentBlock.Presave(
                        objDtoArticle.lstContentBlock,
                        objArticleVersion.VersionId,
                        objBlockTypeResponse.Data!);

            if (objContentBlockResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objContentBlockResponse.Message!);
            }

            List<ContentBlock> lstContentBlock =
                objContentBlockResponse.Data!;

            Response<bool>
                objContentBlockValidationResponse =
                    BLContentBlock.ValidateBeforeSave(
                        lstContentBlock);

            if (objContentBlockValidationResponse.IsError)
            {
                return Response<dtoArticleSaveResult>.Error(
                    objContentBlockValidationResponse.Message!);
            }

            BLArticle.SaveNewArticle(
                objArticle,
                objArticleVersion,
                lstContentBlock);

            dtoArticleSaveResult objDtoArticleSaveResult =
                new dtoArticleSaveResult
                {
                    ArticleId = objArticle.ArticleId,
                    VersionId = objArticleVersion.VersionId,
                    VersionNumber =
                        objArticleVersion.VersionNumber,
                    StatusName = "Draft",
                    BlockCount = lstContentBlock.Count
                };

            return Response<dtoArticleSaveResult>.Success(
                objDtoArticleSaveResult);
        }
        catch (Exception objException)
        {
            return Response<dtoArticleSaveResult>.Error(
                objException.Message);
        }
    }

    public static Response<dtoArticleReviewSubmissionResult>
    SubmitForReview(
        dtoArticleReviewSubmission
            objDtoArticleReviewSubmission)
    {
        try
        {
            Response<bool> objValidationResponse =
                BLArticleVersion.ValidateBeforeSubmitForReview(
                    objDtoArticleReviewSubmission);

            if (objValidationResponse.IsError)
            {
                return Response<
                    dtoArticleReviewSubmissionResult>.Error(
                        objValidationResponse.Message!);
            }

            Response<dtoArticleReviewSubmissionResult>
                objResponse =
                    BLArticleVersion.SubmitForReview(
                        objDtoArticleReviewSubmission);

            return objResponse;
        }
        catch (Exception objException)
        {
            return Response<
                dtoArticleReviewSubmissionResult>.Error(
                    objException.Message);
        }
    }
}
