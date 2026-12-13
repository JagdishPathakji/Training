using FinalDemo.BusinessLogic;
using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;

namespace FinalDemo.Controllers;

public static class CLArticleVersionController
{
    public static Response<dtoArticleVersionSaveResult>
        CreateNewVersion(
            dtoArticle objDtoArticle)
    {
        try
        {
            Response<bool> objArticleValidationResponse =
                BLArticle.ValidateBeforePresave(
                    objDtoArticle);

            if (objArticleValidationResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objArticleValidationResponse.Message!);
            }

            Response<bool> objVersionValidationResponse =
                BLArticleVersion
                    .ValidateBeforePresaveNewVersion(
                        objDtoArticle);

            if (objVersionValidationResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objVersionValidationResponse.Message!);
            }

            Response<int> objDraftStatusResponse =
                BLArticle.GetDraftStatusId();

            if (objDraftStatusResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objDraftStatusResponse.Message!);
            }

            Response<int> objNextVersionNumberResponse =
                BLArticleVersion.GetNextVersionNumber(
                    objDtoArticle.ArticleId!.Value,
                    objDtoArticle.AuthorId);

            if (objNextVersionNumberResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objNextVersionNumberResponse.Message!);
            }

            ArticleVersion objArticleVersion =
                BLArticleVersion.PresaveNewVersion(
                    objDtoArticle,
                    objNextVersionNumberResponse.Data!,
                    objDraftStatusResponse.Data!);

            Response<bool>
                objArticleVersionValidationResponse =
                    BLArticleVersion.ValidateBeforeSaveNewVersion(
                        objArticleVersion);

            if (objArticleVersionValidationResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objArticleVersionValidationResponse.Message!);
            }

            Response<Dictionary<string, int>>
                objBlockTypeResponse =
                    BLContentBlock.GetBlockTypeId();

            if (objBlockTypeResponse.IsError)
            {
                return Response<
                    dtoArticleVersionSaveResult>.Error(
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
                return Response<
                    dtoArticleVersionSaveResult>.Error(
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
                return Response<
                    dtoArticleVersionSaveResult>.Error(
                        objContentBlockValidationResponse.Message!);
            }

            BLArticleVersion.SaveNewVersion(
                objArticleVersion,
                lstContentBlock);

            dtoArticleVersionSaveResult
                objDtoArticleVersionSaveResult =
                    new dtoArticleVersionSaveResult
                    {
                        ArticleId = objArticleVersion.ArticleId,
                        VersionId = objArticleVersion.VersionId,
                        VersionNumber =
                            objArticleVersion.VersionNumber,
                        StatusName = "Draft",
                        BlockCount = lstContentBlock.Count
                    };

            return Response<
                dtoArticleVersionSaveResult>.Success(
                    objDtoArticleVersionSaveResult);
        }
        catch (Exception objException)
        {
            return Response<
                dtoArticleVersionSaveResult>.Error(
                    objException.Message);
        }
    }
}