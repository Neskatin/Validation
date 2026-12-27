using SecureHive.ErrorOr;

namespace SecureHive.Validation.Sample;

internal static class SampleOutput
{
    public static void PrintErrors(string title, ErrorOr<Success> result)
    {
        Console.WriteLine(title);

        if (!result.IsError)
        {
            Console.WriteLine("- Valid");
            Console.WriteLine();
            return;
        }

        foreach (var error in result.Errors)
            Console.WriteLine($"- {error.Code}: {error.Description}");

        Console.WriteLine();
    }
}
