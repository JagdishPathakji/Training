using FinalDemo.Models;
using FinalDemo.Models.DTO;
using FinalDemo.Models.POCO;
using FinalDemo.DbCalls;

namespace FinalDemo.BusinessLogic;

public static class BLContentBlock
{
    public static Response<List<ContentBlock>> Presave(
        List<dtoContentBlock> lstDtoContentBlock,
        Guid objVersionId,
        Dictionary<string, int> dicBlockTypeId)
    {
        if (lstDtoContentBlock is null ||
            lstDtoContentBlock.Count == 0)
        {
            return Response<List<ContentBlock>>.Error(
                "At least one content block is required.");
        }

        if (objVersionId == Guid.Empty)
        {
            return Response<List<ContentBlock>>.Error(
                "Version ID is required.");
        }

        if (dicBlockTypeId is null ||
            dicBlockTypeId.Count == 0)
        {
            return Response<List<ContentBlock>>.Error(
                "Block type lookup data is required.");
        }

        List<ContentBlock> lstContentBlock =
            new List<ContentBlock>();

        for (int intIndex = 0;
             intIndex < lstDtoContentBlock.Count;
             intIndex++)
        {
            dtoContentBlock objDtoContentBlock =
                lstDtoContentBlock[intIndex];

            string strBlockTypeName =
                objDtoContentBlock.BlockTypeName.Trim();

            if (!dicBlockTypeId.TryGetValue(
                    strBlockTypeName,
                    out int intBlockTypeId))
            {
                return Response<List<ContentBlock>>.Error(
                    $"Block type '{strBlockTypeName}' was not found.");
            }

            ContentBlock objContentBlock =
                new ContentBlock
                {
                    BlockId = Guid.NewGuid(),
                    VersionId = objVersionId,
                    BlockTypeId = intBlockTypeId,
                    ContentData =
                        objDtoContentBlock.ContentData.Trim(),

                    // Console list position decides article display order.
                    SequenceOrder = intIndex + 1
                };

            lstContentBlock.Add(objContentBlock);
        }

        return Response<List<ContentBlock>>.Success(
            lstContentBlock);
    }

    public static Response<bool> ValidateBeforeSave(
        List<ContentBlock> lstContentBlock)
    {
        if (lstContentBlock is null ||
            lstContentBlock.Count == 0)
        {
            return Response<bool>.Error(
                "At least one content block is required.");
        }

        for (int intIndex = 0;
             intIndex < lstContentBlock.Count;
             intIndex++)
        {
            ContentBlock objContentBlock =
                lstContentBlock[intIndex];

            if (objContentBlock.BlockId == Guid.Empty)
            {
                return Response<bool>.Error(
                    $"Block ID is required for block {intIndex + 1}.");
            }

            if (objContentBlock.VersionId == Guid.Empty)
            {
                return Response<bool>.Error(
                    $"Version ID is required for block {intIndex + 1}.");
            }

            if (objContentBlock.BlockTypeId <= 0)
            {
                return Response<bool>.Error(
                    $"Block type is required for block {intIndex + 1}.");
            }

            if (string.IsNullOrWhiteSpace(
                    objContentBlock.ContentData))
            {
                return Response<bool>.Error(
                    $"Content is required for block {intIndex + 1}.");
            }

            if (objContentBlock.SequenceOrder !=
                intIndex + 1)
            {
                return Response<bool>.Error(
                    "Content block sequence order is invalid.");
            }
        }

        return Response<bool>.Success(true);
    }

    public static Response<Dictionary<string, int>>
    GetBlockTypeId()
    {
        Dictionary<string, int> dicBlockTypeId =
            DbBlockType.GetAllBlockTypeId();

        if (dicBlockTypeId.Count == 0)
        {
            return Response<Dictionary<string, int>>.Error(
                "No block types were found.");
        }

        return Response<Dictionary<string, int>>.Success(
            dicBlockTypeId);
    }
}