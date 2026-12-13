using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;
using FinalDemo.DbCalls;

namespace FinalDemo.BusinessLogic;

public static class BLArticle
{
    public static Response<bool> ValidateBeforePresave(
        dtoArticle objDtoArticle)
    {
        if (objDtoArticle is null)
        {
            return Response<bool>.Error(
                "Article input is required.");
        }

        if (objDtoArticle.AuthorId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Author ID is required.");
        }

        if (string.IsNullOrWhiteSpace(objDtoArticle.Title))
        {
            return Response<bool>.Error(
                "Article title is required.");
        }

        if (objDtoArticle.Title.Trim().Length > 255)
        {
            return Response<bool>.Error(
                "Article title cannot exceed 255 characters.");
        }

        if (objDtoArticle.lstContentBlock is null ||
            objDtoArticle.lstContentBlock.Count == 0)
        {
            return Response<bool>.Error(
                "At least one content block is required.");
        }

        for (int intIndex = 0;
             intIndex < objDtoArticle.lstContentBlock.Count;
             intIndex++)
        {
            dtoContentBlock objDtoContentBlock =
                objDtoArticle.lstContentBlock[intIndex];

            if (objDtoContentBlock is null)
            {
                return Response<bool>.Error(
                    $"Content block {intIndex + 1} is required.");
            }

            if (string.IsNullOrWhiteSpace(
                    objDtoContentBlock.BlockTypeName))
            {
                return Response<bool>.Error(
                    $"Block type is required for block {intIndex + 1}.");
            }

            string strBlockTypeName =
                objDtoContentBlock.BlockTypeName.Trim();

            bool boolIsValidBlockType =
                strBlockTypeName.Equals(
                    "Text",
                    StringComparison.OrdinalIgnoreCase) ||
                strBlockTypeName.Equals(
                    "Code",
                    StringComparison.OrdinalIgnoreCase) ||
                strBlockTypeName.Equals(
                    "Image",
                    StringComparison.OrdinalIgnoreCase);

            if (!boolIsValidBlockType)
            {
                return Response<bool>.Error(
                    $"Block {intIndex + 1} must be Text, Code, or Image.");
            }

            if (string.IsNullOrWhiteSpace(
                    objDtoContentBlock.ContentData))
            {
                return Response<bool>.Error(
                    $"Content is required for block {intIndex + 1}.");
            }
        }

        return Response<bool>.Success(true);
    }

    public static Response<Article> PresaveNewArticle(
    dtoArticle objDtoArticle)
    {
        if (objDtoArticle.ArticleId.HasValue)
        {
            return Response<Article>.Error(
                "A new article cannot already have an Article ID.");
        }

        Article objArticle = new Article
        {
            ArticleId = Guid.NewGuid(),
            AuthorId = objDtoArticle.AuthorId,
            CurrentPublishedVersionId = null,

            // MySQL assigns created_at through DEFAULT CURRENT_TIMESTAMP.
            CreatedAt = null
        };

        return Response<Article>.Success(objArticle);
    }

    public static Response<bool> ValidateBeforeSave(
    Article objArticle)
    {
        if (objArticle is null)
        {
            return Response<bool>.Error(
                "Article data is required.");
        }

        if (objArticle.ArticleId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Article ID is required.");
        }

        if (objArticle.AuthorId == Guid.Empty)
        {
            return Response<bool>.Error(
                "Author ID is required.");
        }

        if (objArticle.CurrentPublishedVersionId.HasValue)
        {
            return Response<bool>.Error(
                "A new article cannot have a published version.");
        }

        return Response<bool>.Success(true);
    }

    public static Response<int> GetDraftStatusId()
    {
        int? intDraftStatusId =
            DbStatus.GetStatusIdByName("Draft");

        if (!intDraftStatusId.HasValue)
        {
            return Response<int>.Error(
                "Draft status was not found.");
        }

        return Response<int>.Success(
            intDraftStatusId.Value);
    }

    public static void SaveNewArticle(
        Article objArticle,
        ArticleVersion objArticleVersion,
        List<ContentBlock> lstContentBlock)
    {
        DbArticle.SaveNewArticle(
            objArticle,
            objArticleVersion,
            lstContentBlock);
    }

}