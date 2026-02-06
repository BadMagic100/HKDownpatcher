using Newtonsoft.Json;
using System.Diagnostics;
using System.Runtime.InteropServices;

if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    Console.WriteLine("Automated downpatching is not currently supported for non-Windows OSes.");
    return;
}

string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
string userPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
string lumaflySettingsPath = Path.Combine(appDataPath, "HKModInstaller", "HKInstallerSettings.json");
string defaultInstallPath = Path.Combine(userPath, "Downpatching", "Hollow Knight", "1.5.78");
if (!File.Exists(lumaflySettingsPath))
{
    Console.WriteLine("Lumafly settings not found");
    return;
}

string lumaflySettings = File.ReadAllText(lumaflySettingsPath);
Dictionary<string, object>? parsedSettings = JsonConvert.DeserializeObject<Dictionary<string, object>>(lumaflySettings);
if (parsedSettings is null || !parsedSettings.TryGetValue("ManagedFolder", out object? o))
{
    Console.WriteLine("Could not read Managed path from Lumafly settings");
    return;
}
string originalModPath = Path.Combine((string)o, "Mods");

Console.WriteLine("Lumafly settings located, proceeding with downpatching.");
Console.WriteLine("Where would you like to install the downpatched copy? Enter a path or press enter to use the default.");
Console.Write($"[{defaultInstallPath}]: ");
string? input = Console.ReadLine()?.Trim();
string installPath = string.IsNullOrEmpty(input) ? defaultInstallPath : input;
try
{
    Directory.CreateDirectory(installPath);
}
catch (Exception ex)
{
    Console.WriteLine($"Enter a valid directory path to continue. Install creation failed due to an error: {ex}");
    return;
}

Console.WriteLine("Ensuring Depot Downloader is installed...");

ProcessStartInfo runWinGet =
    new("winget", ["install", "--exact", "--id", "SteamRE.DepotDownloader"])
    {
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        CreateNoWindow = true,
    };
await RunProcessAsync(runWinGet);

Console.WriteLine($"Depot Downloader is installed. Hollow Knight 1.5.78 will be installed at {installPath}. Scan the QR code below to log in to Steam.");

ProcessStartInfo runDepotDownloader = new("depotdownloader", ["-app", "367520", "-depot", "367521", "-manifest", "4539921744901848404", "-dir", installPath, "-qr"])
{
    UseShellExecute = false,
    RedirectStandardOutput = true,
    RedirectStandardError = true,
    CreateNoWindow = true,
};
await RunProcessAsync(runDepotDownloader);

Console.WriteLine("Creating steam_appid.txt...");
File.WriteAllText(Path.Combine(installPath, "steam_appid.txt"), "367520");

Console.WriteLine("Copying mods...");
string newManagedPath = Path.Combine(installPath, "hollow_knight_Data", "Managed");
string newModPath = Path.Combine(installPath, "Mods");
CopyDirectoryRecursive(originalModPath, newModPath);

Console.WriteLine("Updating Lumafly settings to point to new directory");
parsedSettings["ManagedFolder"] = newManagedPath;
string reWrittenSettings = JsonConvert.SerializeObject(parsedSettings, Formatting.Indented);
File.WriteAllText(lumaflySettingsPath, reWrittenSettings);

Console.WriteLine("Now open Lumafly and update all mods. Afterwards, you can play the game by double-clicking the exe in the install folder.");

Process.Start("explorer.exe", installPath);


static async Task RunProcessAsync(ProcessStartInfo startInfo)
{
    using Process p = new();
    p.StartInfo = startInfo;
    p.OutputDataReceived += RedirectOutput;
    p.ErrorDataReceived += RedirectOutput;
    p.Start();
    p.BeginOutputReadLine();
    p.BeginErrorReadLine();

    await p.WaitForExitAsync();
}

static void RedirectOutput(object sender, DataReceivedEventArgs e)
{
    if (!string.IsNullOrEmpty(e.Data))
    {
        Console.WriteLine(e.Data);
    }
}

static void CopyDirectoryRecursive(string source, string destination)
{
    Directory.CreateDirectory(destination);
    foreach (string file in Directory.GetFiles(source))
    {
        string copiedPath = Path.Combine(destination, Path.GetFileName(file));
        File.Copy(file, copiedPath);
        Console.WriteLine($"Copied {file} to {copiedPath}");
    }
    foreach (string directory in Directory.GetDirectories(source))
    {
        string copiedPath = Path.Combine(destination, Path.GetFileName(directory));
        CopyDirectoryRecursive(directory, copiedPath);
    }
}