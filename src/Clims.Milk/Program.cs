using Clims.Milk;

var options = MilkOptions.Parse(args, File.Exists(MilkPaths.Settings) ? File.ReadAllText(MilkPaths.Settings) : null);
if (options.Help)
{
    Console.WriteLine(MilkOptions.Usage);
    return 0;
}

NativeLibraries.Register();
if (!NativeLibraries.TryLoad(out var missing))
{
    Console.WriteLine("projectM is not installed: " + missing);
    Console.WriteLine(OperatingSystem.IsWindows()
        ? "Unpack the whole downloaded zip, with its native folder. Built from source: run setup.ps1 (next to the program) first."
        : "Install libprojectM 4 with the system's package manager (e.g. libprojectm-dev or projectm).");
    return 1;
}

if (options.Version)
{
    var projectM = ProjectM.Take(ProjectM.projectm_get_version_string(), ProjectM.projectm_free_string);
    Console.WriteLine($"clims-milk {typeof(MilkOptions).Assembly.GetName().Version?.ToString(3)}, projectM {projectM}");
    return 0;
}

ProgramNote.Write(MilkPaths.Program, Environment.ProcessPath);
if (options.Host is null && (options.Server is null || !options.LiveFeed))
{
    Console.WriteLine(options.LiveFeed
        ? "No player to listen to: connect cLiMS to a server once, or pass --lms or --host. Running without sound."
        : "The live feed is off in cLiMS (Settings → UI → Visualizer). Running without sound.");
}

PresetFailures.Log = message => Console.WriteLine("Preset skipped: " + message);
using var window = new MilkWindow(options);
window.Run();
return window.Failed ? 1 : 0;
