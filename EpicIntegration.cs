using System.IO;
using System.Text.Json;
using System.Windows;

namespace AuroraGameHub;

public partial class MainWindow
{
    private void ImportEpic_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var manifests = new List<string>();
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var manifestDir = Path.Combine(programData, "Epic", "EpicGamesLauncher", "Data", "Manifests");
            if (Directory.Exists(manifestDir)) manifests.AddRange(Directory.EnumerateFiles(manifestDir, "*.item", SearchOption.TopDirectoryOnly));
            if (manifests.Count == 0)
            {
                MessageBox.Show("Não encontrei manifestos locais da Epic Games. Instale/abra o Epic Games Launcher e tente novamente.", "Importar Epic");
                return;
            }

            int added = 0;
            foreach (var manifest in manifests)
            {
                try
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
                    var root = doc.RootElement;
                    string Read(string key) => root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
                    var appName = Read("AppName");
                    var displayName = Read("DisplayName");
                    var installLocation = Read("InstallLocation");
                    var launchExecutable = Read("LaunchExecutable");
                    if (string.IsNullOrWhiteSpace(appName) || string.IsNullOrWhiteSpace(displayName)) continue;
                    if (library.Games.Any(g => g.Platform == "Epic Games" && g.StoreId.Equals(appName, StringComparison.OrdinalIgnoreCase))) continue;

                    string executable = "";
                    if (!string.IsNullOrWhiteSpace(installLocation) && !string.IsNullOrWhiteSpace(launchExecutable))
                    {
                        var relative = launchExecutable.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                        var candidate = Path.Combine(installLocation, relative);
                        if (File.Exists(candidate)) executable = candidate;
                    }

                    library.Games.Add(new GameEntry
                    {
                        Name = displayName,
                        Platform = "Epic Games",
                        Genre = "Não definido",
                        StoreId = appName,
                        LaunchUri = "com.epicgames.launcher://apps/" + Uri.EscapeDataString(appName) + "?action=launch&silent=true",
                        Executable = executable,
                        WorkingDirectory = installLocation,
                        Installed = !string.IsNullOrWhiteSpace(installLocation) && Directory.Exists(installLocation)
                    });
                    added++;
                }
                catch { }
            }

            SaveLibrary();
            RefreshFilters();
            RenderLibrary();
            StatusText.Text = $"Epic Games: {added} jogo(s) importado(s).";
            if (added == 0) MessageBox.Show("Nenhum jogo novo foi encontrado. Os jogos já importados foram ignorados.", "Importar Epic");
        }
        catch (Exception ex) { MessageBox.Show("Falha ao importar a biblioteca Epic: " + ex.Message, "Aurora Game Hub"); }
    }
}