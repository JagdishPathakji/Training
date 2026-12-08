using ServiceStack.OrmLite;

namespace CSharpDemo.OrmLiteDemo;

/// <summary>Demonstrates inserting or updating tags with ORMLite Upsert.</summary>
public static class UpsertDemo
{
    /// <summary>Runs the demonstration.</summary>
    /// <param name="db">An open connection to the knowledge_base database.</param>
    public static void Run(System.Data.IDbConnection db)
    {
        Console.WriteLine("1. Upsert a new tag");
        Console.WriteLine("2. Upsert changes to an existing tag");
        Console.Write("Choose: ");

        switch (Console.ReadLine())
        {
            case "1":
                UpsertNewTag(db);
                break;
            case "2":
                UpsertExistingTag(db);
                break;
            default:
                Console.WriteLine("Invalid choice.");
                break;
        }
    }
    
    private static void UpsertNewTag(System.Data.IDbConnection db)
    {
        Console.Write("Enter the new tag name: ");
        string name = ReadRequiredInput();

        // With the default TagId, the database inserts a new row.
        db.Upsert(new Tag { Name = name });
        Console.WriteLine("Tag upserted.");
    }

    private static void UpsertExistingTag(System.Data.IDbConnection db)
    {
        List<Tag> tags = db.Select<Tag>();
        if (tags.Count == 0)
        {
            Console.WriteLine("There are no tags to update. Upsert a new tag first.");
            return;
        }

        Console.WriteLine("Existing tags:");
        foreach (Tag tag in tags)
        {
            Console.WriteLine($"{tag.TagId}. {tag.Name}");
        }

        Console.Write("Enter the tag_id to upsert: ");
        if (!int.TryParse(Console.ReadLine(), out int tagId))
        {
            Console.WriteLine("Please enter a valid numeric tag_id.");
            return;
        }

        Tag? existingTag = db.SingleById<Tag>(tagId);
        if (existingTag is null)
        {
            Console.WriteLine($"No tag exists with tag_id {tagId}.");
            return;
        }

        Console.Write($"Enter the new name for '{existingTag.Name}': ");
        existingTag.Name = ReadRequiredInput();

        // Upsert checks the primary key: a matching TagId updates that row.
        db.Upsert(existingTag);
        Console.WriteLine("Tag upserted by primary key.");
    }

    private static string ReadRequiredInput()
    {
        string? value = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("Tag name cannot be empty.");
        }

        return value.Trim();
    }
}
