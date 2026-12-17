namespace Clims.Milk;

/// <summary>
/// The path of this program, noted in <c>milk/program.txt</c> at each start: cLiMS finds it there to open it with <c>Alt+V</c>,
/// wherever it was unpacked.
/// </summary>
internal static class ProgramNote
{
    /// <param name="program">The path of the running program; not noted when it is another one, such as <c>dotnet</c>.</param>
    public static void Write(string file, string? program)
    {
        if (program is null || !string.Equals(Path.GetFileNameWithoutExtension(program), "clims-milk", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (!File.Exists(file) || File.ReadAllText(file).Trim() != program)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, program + "\n");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("Could not note where the program is: " + e.Message);
        }
    }
}
