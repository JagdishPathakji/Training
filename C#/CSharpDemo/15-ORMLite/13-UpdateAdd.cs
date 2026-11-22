using ServiceStack.OrmLite;

namespace CSharpDemo.OrmLiteDemo;

/// <summary>Demonstrates adding to a user's article rating with ORMLite UpdateAdd.</summary>
public static class UpdateAddDemo
{
    /// <summary>Runs the demonstration.</summary>
    /// <param name="db">An open connection to the knowledge_base database.</param>
    public static void Run(System.Data.IDbConnection db)
    {
        List<UserRating> ratings = db.Select<UserRating>();
        if (ratings.Count == 0)
        {
            Console.WriteLine("There are no user ratings to update.");
            return;
        }

        Console.WriteLine("Existing user ratings:");
        for (int index = 0; index < ratings.Count; index++)
        {
            UserRating rating = ratings[index];
            Console.WriteLine(
                $"{index + 1}. Article {Convert.ToHexString(rating.ArticleId)}, " +
                $"User {Convert.ToHexString(rating.UserId)}, " +
                $"Rating {rating.RatingValue}");
        }

        Console.Write("Select a rating to adjust: ");
        if (!int.TryParse(Console.ReadLine(), out int selection) ||
            selection < 1 ||
            selection > ratings.Count)
        {
            Console.WriteLine("Please enter a valid rating number.");
            return;
        }

        Console.Write("Enter the amount to add (negative values subtract): ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal amount))
        {
            Console.WriteLine("Please enter a valid decimal amount.");
            return;
        }

        UserRating selectedRating = ratings[selection - 1];

        // UpdateAdd runs in the database: it adds amount to RatingValue only
        // for the selected article/user key and does not insert a missing row.
        db.UpdateAdd(
            () => new UserRating { RatingValue = amount },
            where: rating =>
                rating.ArticleId == selectedRating.ArticleId &&
                rating.UserId == selectedRating.UserId);

        UserRating? updatedRating = db.Single<UserRating>(
            rating =>
                rating.ArticleId == selectedRating.ArticleId &&
                rating.UserId == selectedRating.UserId);

        if (updatedRating is null)
        {
            Console.WriteLine("The selected rating could not be found after updating.");
            return;
        }

        Console.WriteLine($"Updated rating: {updatedRating.RatingValue}");
    }
}
