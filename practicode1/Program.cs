using System.CommandLine;
using System.IO;
using System.CommandLine.Invocation;

var bundleOption = new Option<FileInfo>(
    aliases: new[] { "--output", "-o" },
    description: "File path and name");
var bundleLanguage = new Option<List<string>>(
    aliases: new[] { "--languages", "-l" },
    description: "Programming language to include")
{
    AllowMultipleArgumentsPerToken = true,
    Arity = ArgumentArity.ZeroOrMore
};
bundleLanguage.IsRequired = true;
var bundleNote = new Option<string>(
    aliases: new[] { "--note", "-n" },
    description: "Notes of the file");
var bundleAuthor = new Option<string>(
    aliases: new[] { "--author", "-a" },
    description: "Author of the file");
var bundleRemoveEmptyLines = new Option<bool>(
    aliases: new[] { "--remove-empty-lines", "-rel" },
    description: "Remove-empty-lines");

var bundleCommand = new Command("bundle", "Bundle code files to a single file");

bundleCommand.AddOption(bundleOption);
bundleCommand.AddOption(bundleLanguage);
bundleCommand.AddOption(bundleNote);
bundleCommand.AddOption(bundleAuthor);
bundleCommand.AddOption(bundleRemoveEmptyLines);

bundleCommand.SetHandler(
    (FileInfo output, List<string> languages, string note, string author, bool removeEmptyLines) =>
    {
        try
        {
            Console.WriteLine($"Current directory: {Directory.GetCurrentDirectory()}");

            if (output == null)
            {
                Console.WriteLine("❌ Error: Output file not specified.");
                return;
            }
            var directory = Path.GetDirectoryName(output.FullName);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Console.WriteLine("❌ Error: Output folder does not exist.");
                return;
            }
            var allFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.*", SearchOption.TopDirectoryOnly);
            var lowerLanguages = languages?.Select(x => x.ToLower()).ToList() ?? new List<string>();

            var codeFiles = allFiles
                .Where(f =>
                {
                    var ext = Path.GetExtension(f).TrimStart('.').ToLower();
                    if (ext == "obj" || ext == "bin")
                        return false;
                    if (lowerLanguages.Contains("all"))
                        return true;
                    return lowerLanguages.Contains(ext);
                })
                .ToList();



            if (!codeFiles.Any())
            {
                Console.WriteLine("⚠ No code files found to bundle.");
                return;
            }
            codeFiles = codeFiles.OrderBy(f => Path.GetFileName(f)).ToList();
            using (var writer = new StreamWriter(output.FullName, false))
            {
                if (!string.IsNullOrWhiteSpace(author))
                {
                    writer.WriteLine($"// Author: {author}");
                    writer.WriteLine();
                }

                foreach (var file in codeFiles)
                {
                    if (!string.IsNullOrWhiteSpace(note))
                    {
                        string relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), file);
                        writer.WriteLine($"// NOTE: {note} | Source: {relativePath}");
                    }
                    var lines = File.ReadAllLines(file).ToList();
                    if (removeEmptyLines)
                        lines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
                    foreach (var line in lines)
                        writer.WriteLine(line);

                    writer.WriteLine();
                }
            }

            Console.WriteLine($"✅ Bundle created successfully at {output.FullName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
        }
    },
    bundleOption,
    bundleLanguage,
    bundleNote,
    bundleAuthor,
    bundleRemoveEmptyLines
);





var createRspCommand = new Command("create-rsp", "Create a response file with bundle command");

createRspCommand.SetHandler(() =>
{
    try
    {
        Console.WriteLine("Creating response file for 'bundle' command...");

        Console.Write("Output file path: ");
        string output = Console.ReadLine()?.Trim();

        Console.Write("Languages (comma separated, e.g., cs,py,all): ");
        string langsInput = Console.ReadLine()?.Trim();
        var languages = langsInput?.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                  .Select(x => x.Trim()).ToList() ?? new List<string>();

        Console.Write("Note (optional): ");
        string note = Console.ReadLine()?.Trim();

        Console.Write("Author (optional): ");
        string author = Console.ReadLine()?.Trim();

        Console.Write("Remove empty lines? (y/n): ");
        string relInput = Console.ReadLine()?.Trim().ToLower();
        bool removeEmptyLines = relInput == "y" || relInput == "yes";
        var argsList = new List<string>();
        if (!string.IsNullOrEmpty(output))
            argsList.Add($"--output \"{output}\"");

        if (languages.Any())
            argsList.Add($"--languages {string.Join(' ', languages)}");

        if (!string.IsNullOrEmpty(note))
            argsList.Add($"--note \"{note}\"");

        if (!string.IsNullOrEmpty(author))
            argsList.Add($"--author \"{author}\"");

        if (removeEmptyLines)
            argsList.Add("--remove-empty-lines");

        string commandLine = $"bundle {string.Join(' ', argsList)}";
        string rspFileName = "bundle.rsp";
        File.WriteAllText(rspFileName, commandLine);

        Console.WriteLine($"✅ Response file '{rspFileName}' created successfully!");
        Console.WriteLine($"Command inside file:\n{commandLine}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error: {ex.Message}");
    }
});

var rootCommand = new RootCommand("Root command for File Bundler CLI");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);
rootCommand.InvokeAsync(args);
