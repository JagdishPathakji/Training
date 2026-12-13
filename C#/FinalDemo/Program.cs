using FinalDemo.Controllers;
using FinalDemo.Models;
using FinalDemo.Models.DTO;

namespace FinalDemo;

internal static class Program
{
    private static void Main()
    {
        Console.WriteLine(
            "=== KNOWLEDGE BASE: CREATE ARTICLE DRAFT ===");

        Console.WriteLine();

        Guid objAuthorId = ReadGuid(
            "Enter existing Author user ID: ");

        string strTitle = ReadRequiredText(
            "Enter article title: ");

        List<dtoContentBlock> lstContentBlock =
            ReadContentBlocks();

        dtoArticle objDtoArticle = new dtoArticle
        {
            ArticleId = null,
            AuthorId = objAuthorId,
            Title = strTitle,
            lstContentBlock = lstContentBlock,

            // Category and Tag flows come later.
            lstCategoryId = new List<int>(),
            lstTagId = new List<int>()
        };

        Response<dtoArticleSaveResult> objResponse =
            CLArticleController.CreateNewArticle(
                objDtoArticle);

        Console.WriteLine();

        if (objResponse.IsError)
        {
            Console.WriteLine(
                $"Error: {objResponse.Message}");
        }
        else
        {
            dtoArticleSaveResult objDtoArticleSaveResult =
                objResponse.Data!;

            Console.WriteLine(
                "Draft article created successfully.");

            Console.WriteLine(
                $"Article ID: {objDtoArticleSaveResult.ArticleId}");

            Console.WriteLine(
                $"Version ID: {objDtoArticleSaveResult.VersionId}");

            Console.WriteLine(
                $"Version: {objDtoArticleSaveResult.VersionNumber}");

            Console.WriteLine(
                $"Status: {objDtoArticleSaveResult.StatusName}");

            Console.WriteLine(
                $"Content blocks: {objDtoArticleSaveResult.BlockCount}");
        
            Console.WriteLine();
            Console.WriteLine(
                "Press Enter to submit this draft for editor review...");
            Console.ReadLine();

            dtoArticleReviewSubmission
                objDtoArticleReviewSubmission =
                    new dtoArticleReviewSubmission
                    {
                        VersionId =
                            objDtoArticleSaveResult.VersionId,

                        AuthorId = objAuthorId
                    };

            Response<dtoArticleReviewSubmissionResult>
                objReviewSubmissionResponse =
                    CLArticleController.SubmitForReview(
                        objDtoArticleReviewSubmission);

            Console.WriteLine();

            if (objReviewSubmissionResponse.IsError)
            {
                Console.WriteLine(
                    $"Review submission failed: " +
                    $"{objReviewSubmissionResponse.Message}");
            }
            else
            {
                dtoArticleReviewSubmissionResult
                    objDtoArticleReviewSubmissionResult =
                        objReviewSubmissionResponse.Data!;

                Console.WriteLine(
                    "Draft submitted for editor review.");

                Console.WriteLine(
                    $"Version ID: " +
                    $"{objDtoArticleReviewSubmissionResult.VersionId}");

                Console.WriteLine(
                    $"Status: " +
                    $"{objDtoArticleReviewSubmissionResult.PreviousStatusName}" +
                    $" → " +
                    $"{objDtoArticleReviewSubmissionResult.CurrentStatusName}");
                Console.WriteLine();
                Console.WriteLine(
                    "Press Enter to continue as an Editor...");
                Console.ReadLine();

                Guid objEditorId = ReadGuid(
                    "Enter existing Editor user ID: ");

                string strDecision = ReadReviewDecision();

                string strFeedback = ReadRequiredText(
                    "Enter editor feedback: ");

                dtoArticleReviewDecision objDtoArticleReviewDecision =
                    new dtoArticleReviewDecision
                    {
                        VersionId =
                            objDtoArticleReviewSubmissionResult.VersionId,

                        EditorId = objEditorId,

                        Decision = strDecision,

                        Feedback = strFeedback
                    };

                Response<dtoArticleReviewDecisionResult>
                    objReviewDecisionResponse =
                        CLArticleReviewController.DecideReview(
                            objDtoArticleReviewDecision);

                Console.WriteLine();

                if (objReviewDecisionResponse.IsError)
                {
                    Console.WriteLine(
                        $"Review decision failed: " +
                        $"{objReviewDecisionResponse.Message}");
                }
                else
                {
                    dtoArticleReviewDecisionResult
                        objDtoArticleReviewDecisionResult =
                            objReviewDecisionResponse.Data!;

                    Console.WriteLine(
                        "Editor decision saved successfully.");

                    Console.WriteLine(
                        $"Decision: " +
                        $"{objDtoArticleReviewDecisionResult.Decision}");

                    Console.WriteLine(
                        $"Article ID: " +
                        $"{objDtoArticleReviewDecisionResult.ArticleId}");

                    Console.WriteLine(
                        objDtoArticleReviewDecisionResult.IsPublished
                            ? "The article is now published."
                            : "The article is not published.");

                    if (objDtoArticleReviewDecisionResult.IsPublished)
                    {
                        CreateAndReviewAdditionalVersions(
                            objDtoArticleReviewDecisionResult.ArticleId,
                            objAuthorId,
                            objEditorId);
                    }
                }
            }
        }

        Console.WriteLine();
        Console.WriteLine("Press Enter to exit...");
        Console.ReadLine();
    }

    private static void CreateAndReviewAdditionalVersions(
        Guid objArticleId,
        Guid objAuthorId,
        Guid objEditorId)
    {
        while (ReadYesNo("Create another revised version? (Y/N): "))
        {
            string strRevisedTitle = ReadRequiredText(
                "Enter revised article title: ");

            List<dtoContentBlock> lstRevisedContentBlock =
                ReadContentBlocks();

            dtoArticle objDtoNewVersion = new dtoArticle
            {
                ArticleId = objArticleId,
                AuthorId = objAuthorId,
                Title = strRevisedTitle,
                lstContentBlock = lstRevisedContentBlock,
                lstCategoryId = new List<int>(),
                lstTagId = new List<int>()
            };

            Response<dtoArticleVersionSaveResult> objNewVersionResponse =
                CLArticleVersionController.CreateNewVersion(
                    objDtoNewVersion);

            if (objNewVersionResponse.IsError)
            {
                Console.WriteLine(
                    $"New version creation failed: " +
                    $"{objNewVersionResponse.Message}");
                return;
            }

            dtoArticleVersionSaveResult objDtoArticleVersionSaveResult =
                objNewVersionResponse.Data!;

            Console.WriteLine();
            Console.WriteLine(
                $"Version {objDtoArticleVersionSaveResult.VersionNumber} " +
                "created as Draft.");

            Console.WriteLine(
                "Press Enter to submit this version for editor review...");
            Console.ReadLine();

            dtoArticleReviewSubmission objDtoArticleReviewSubmission =
                new dtoArticleReviewSubmission
                {
                    VersionId = objDtoArticleVersionSaveResult.VersionId,
                    AuthorId = objAuthorId
                };

            Response<dtoArticleReviewSubmissionResult>
                objReviewSubmissionResponse =
                    CLArticleController.SubmitForReview(
                        objDtoArticleReviewSubmission);

            if (objReviewSubmissionResponse.IsError)
            {
                Console.WriteLine(
                    $"Review submission failed: " +
                    $"{objReviewSubmissionResponse.Message}");
                return;
            }

            Console.WriteLine(
                "Version submitted for editor review.");

            Console.WriteLine(
                "Press Enter for the editor's decision...");
            Console.ReadLine();

            string strDecision = ReadReviewDecision();
            string strFeedback = ReadRequiredText(
                "Enter editor feedback: ");

            dtoArticleReviewDecision objDtoArticleReviewDecision =
                new dtoArticleReviewDecision
                {
                    VersionId = objDtoArticleVersionSaveResult.VersionId,
                    EditorId = objEditorId,
                    Decision = strDecision,
                    Feedback = strFeedback
                };

            Response<dtoArticleReviewDecisionResult>
                objReviewDecisionResponse =
                    CLArticleReviewController.DecideReview(
                        objDtoArticleReviewDecision);

            if (objReviewDecisionResponse.IsError)
            {
                Console.WriteLine(
                    $"Review decision failed: " +
                    $"{objReviewDecisionResponse.Message}");
                return;
            }

            dtoArticleReviewDecisionResult objDtoArticleReviewDecisionResult =
                objReviewDecisionResponse.Data!;

            Console.WriteLine(
                objDtoArticleReviewDecisionResult.IsPublished
                    ? $"Version {objDtoArticleVersionSaveResult.VersionNumber} is now the published version."
                    : "This version was not published; the prior published version remains live.");
        }
    }

    private static bool ReadYesNo(string strPrompt)
    {
        while (true)
        {
            Console.Write(strPrompt);

            string strInput =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (strInput.Equals("Y", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (strInput.Equals("N", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            Console.WriteLine("Enter Y or N.");
        }
    }

    private static Guid ReadGuid(
        string strPrompt)
    {
        while (true)
        {
            Console.Write(strPrompt);

            string strInput =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (Guid.TryParse(
                    strInput,
                    out Guid objGuid))
            {
                return objGuid;
            }

            Console.WriteLine(
                "Enter a valid GUID.");
        }
    }

    private static string ReadRequiredText(
        string strPrompt)
    {
        while (true)
        {
            Console.Write(strPrompt);

            string strInput =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(strInput))
            {
                return strInput;
            }

            Console.WriteLine(
                "This value is required.");
        }
    }

    private static List<dtoContentBlock>
        ReadContentBlocks()
    {
        List<dtoContentBlock> lstContentBlock =
            new List<dtoContentBlock>();

        while (true)
        {
            Console.WriteLine();

            Console.WriteLine(
                $"--- Content Block {lstContentBlock.Count + 1} ---");

            string strBlockTypeName = ReadBlockType();

            string strContentData = ReadRequiredText(
                "Content: ");

            dtoContentBlock objDtoContentBlock =
                new dtoContentBlock
                {
                    BlockTypeName = strBlockTypeName,
                    ContentData = strContentData
                };

            lstContentBlock.Add(objDtoContentBlock);

            Console.Write(
                "Add another block? (Y/N): ");

            string strAddAnother =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (!strAddAnother.Equals(
                    "Y",
                    StringComparison.OrdinalIgnoreCase))
            {
                return lstContentBlock;
            }
        }
    }

    private static string ReadBlockType()
    {
        while (true)
        {
            Console.Write(
                "Block type (Text / Code / Image): ");

            string strBlockTypeName =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (strBlockTypeName.Equals(
                    "Text",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Text";
            }

            if (strBlockTypeName.Equals(
                    "Code",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Code";
            }

            if (strBlockTypeName.Equals(
                    "Image",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Image";
            }

            Console.WriteLine(
                "Choose Text, Code, or Image.");
        }
    }

    private static string ReadReviewDecision()
    {
        while (true)
        {
            Console.Write(
                "Decision (Published / Rejected / Needs Improvement): ");

            string strDecision =
                Console.ReadLine()?.Trim() ?? string.Empty;

            if (strDecision.Equals(
                    "Published",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Published";
            }

            if (strDecision.Equals(
                    "Rejected",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Rejected";
            }

            if (strDecision.Equals(
                    "Needs Improvement",
                    StringComparison.OrdinalIgnoreCase))
            {
                return "Needs Improvement";
            }

            Console.WriteLine(
                "Choose Published, Rejected, or Needs Improvement.");
        }
    }
}
