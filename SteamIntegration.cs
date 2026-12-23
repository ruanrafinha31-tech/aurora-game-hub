using System.IO;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.Windows;

namespace AuroraGameHub;

public partial class MainWindow
{
    private async void ImportSteam_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var roots = new List<string>();
            var registryPath = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null)?.ToString();
            if (!string.IsNullOrWhiteSpace(registryPath)) roots.Add(registryPath.Replace('/', '\\'));
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
            roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"));
            roots = roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (roots.Count == 0) { MessageBox.Show("Não encontrei a instalação da Steam neste Windows.", "Importar Steam"); return; }

            var libraries = new HashSet<string>(roots, StringComparer.OrdinalIgnoreCase);
            foreach (var root in roots)
            {
                var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf)) continue;
                var text = File.ReadAllText(vdf);
                foreach (Match match in Regex.Matches(text, "\\\"path\\\"\\s+\\\"([^\\\"]+)\\\""))
                {
                    var path = match.Groups[1].Value.Replace("\\\\", "\\");
                    if (Directory.Exists(path)) libraries.Add(path);
                }
            }

            int added = 0;
            var coverQueue = new List<(string appId, string coverPath)>();
            foreach (var libraryPath in libraries)
            {
                var appsPath = Path.Combine(libraryPath, "steamapps");
                if (!Directory.Exists(appsPath)) continue;
                foreach (var manifest in Directory.EnumerateFiles(appsPath, "appmanifest_*.acf"))
                {
                    var raw = File.ReadAllText(manifest);
                    string Read(string key) => Regex.Match(raw, "\\\"" + key + "\\\"\\s+\\\"([^\\\"]*)\\\"").Groups[1].Value;
                    var appId = Read("appid");
                    var name = Read("name");
                    var installDir = Read("installdir");
                    if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(name)) continue;
                    if (library.Games.Any(g => g.SteamAppId == appId)) continue;

                    var installPath = Path.Combine(appsPath, "common", installDir);
                    var coverPath = Path.Combine(CoversDir, "steam-" + appId + ".jpg");
                    library.Games.Add(new GameEntry {
                        Name = name, Platform = "Steam", Genre = "Não definido",
                        SteamAppId = appId, LaunchUri = "steam://rungameid/" + appId,
                        WorkingDirectory = installPath, Installed = Directory.Exists(installPath),
                        CoverPath = File.Exists(coverPath) ? coverPath : ""
                    });
                    if (!File.Exists(coverPath)) coverQueue.Add((appId, coverPath));
                    added++;
                }
            }

            SaveLibrary();
            RefreshFilters();
            RenderLibrary();
            StatusText.Text = $"{added} jogo(s) Steam importado(s). Baixando capas...";
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            foreach (var item in coverQueue.Take(35))
            {
                try
                {
                    var bytes = await http.GetByteArrayAsync("https://cdn.akamai.steamstatic.com/steam/apps/" + item.appId + "/library_600x900.jpg");
                    if (bytes.Length > 1200)
                    {
                        await File.WriteAllBytesAsync(item.coverPath, bytes);
                        var game = library.Games.FirstOrDefault(g => g.SteamAppId == item.appId);
                        if (game != null) game.CoverPath = item.coverPath;
                    }
                }
                catch { }
            }
            SaveLibrary();
            RenderLibrary();
            StatusText.Text = $"Steam: {added} jogo(s) importado(s); capas disponíveis atualizadas.";
        }
        catch (Exception ex) { MessageBox.Show("Falha ao importar a biblioteca Steam: " + ex.Message, "Aurora Game Hub"); }
    }
}