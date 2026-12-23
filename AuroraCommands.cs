using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AuroraGameHub;

public partial class MainWindow
{
    private bool favoritesOnly;
    private string EmulatorConfigFile => Path.Combine(dataDir, "emulators.json");
    private sealed class EmulatorConfig
    {
        public string RetroArch { get; set; } = "";
        public string PCSX2 { get; set; } = "";
        public string RPCS3 { get; set; } = "";
        public string Dolphin { get; set; } = "";
        public string PPSSPP { get; set; } = "";
    }

    private void LibraryNav_Click(object sender, RoutedEventArgs e)
    {
        favoritesOnly = false;
        SearchBox.Text = "";
        PlatformFilter.SelectedIndex = 0;
        GenreFilter.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;
        RenderLibrary();
    }

    private void FavoritesNav_Click(object sender, RoutedEventArgs e)
    {
        favoritesOnly = true;
        SearchBox.Text = "";
        SortBox.SelectedIndex = 3;
        StatusText.Text = "Favoritos primeiro — use o filtro de ordenação";
        RenderLibrary();
    }

    private void Emulators_Click(object sender, RoutedEventArgs e)
    {
        EmulatorConfig cfg = File.Exists(EmulatorConfigFile)
            ? JsonSerializer.Deserialize<EmulatorConfig>(File.ReadAllText(EmulatorConfigFile)) ?? new()
            : new();
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "GERENCIADOR DE EMULADORES", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        panel.Children.Add(new TextBlock { Text = "Aponte para o executável de cada emulador. Depois importe a pasta com suas ROMs.", Foreground = Brushes.LightGray, Margin = new Thickness(0, 5, 0, 14), TextWrapping = TextWrapping.Wrap });
        var fields = new List<(string Name, TextBox Box)>();
        foreach (var item in new[] { ("RetroArch", cfg.RetroArch), ("PCSX2", cfg.PCSX2), ("RPCS3", cfg.RPCS3), ("Dolphin", cfg.Dolphin), ("PPSSPP", cfg.PPSSPP) })
        {
            panel.Children.Add(new TextBlock { Text = item.Item1, Foreground = Brushes.LightSkyBlue, Margin = new Thickness(0, 8, 0, 3) });
            var box = new TextBox { Text = item.Item2, Height = 32, Padding = new Thickness(8) };
            fields.Add((item.Item1, box));
            var row = new DockPanel();
            var browse = new Button { Content = "PROCURAR", Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(8, 0, 0, 0) };
            browse.Click += (_, _) => { var d = new OpenFileDialog { Filter = "Executável (*.exe)|*.exe", Title = "Localizar " + item.Item1 }; if (d.ShowDialog(this) == true) box.Text = d.FileName; };
            DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(box); panel.Children.Add(row);
        }
        var window = new Window { Title = "Aurora · Emuladores", Width = 690, Height = 650, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)), Content = panel };
        var save = new Button { Content = "SALVAR CONFIGURAÇÕES", Padding = new Thickness(14, 10, 14, 10), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        save.Click += (_, _) =>
        {
            cfg.RetroArch = fields[0].Box.Text.Trim(); cfg.PCSX2 = fields[1].Box.Text.Trim(); cfg.RPCS3 = fields[2].Box.Text.Trim(); cfg.Dolphin = fields[3].Box.Text.Trim(); cfg.PPSSPP = fields[4].Box.Text.Trim();
            Directory.CreateDirectory(dataDir); File.WriteAllText(EmulatorConfigFile, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
            StatusText.Text = "Configurações dos emuladores salvas."; window.DialogResult = true;
        };
        panel.Children.Add(save); window.ShowDialog();
    }

    private void ImportRoms_Click(object sender, RoutedEventArgs e)
    {
        EmulatorConfig cfg = File.Exists(EmulatorConfigFile) ? JsonSerializer.Deserialize<EmulatorConfig>(File.ReadAllText(EmulatorConfigFile)) ?? new() : new();
        var dialog = new Window { Title = "Importar jogos de emulador", Width = 460, Height = 270, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)) };
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "ADICIONAR ROMS À BIBLIOTECA", FontSize = 19, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        var platform = new ComboBox { Height = 34, Margin = new Thickness(0, 18, 0, 14) };
        foreach (var p in new[] { "RetroArch", "PCSX2", "RPCS3", "Dolphin", "PPSSPP" }) platform.Items.Add(p);
        platform.SelectedIndex = 0;
        var import = new Button { Content = "ESCOLHER PASTA E IMPORTAR", Padding = new Thickness(14, 10, 14, 10) };
        import.Click += (_, _) =>
        {
            string selected = platform.SelectedItem?.ToString() ?? "RetroArch";
            string emulator = selected switch { "PCSX2" => cfg.PCSX2, "RPCS3" => cfg.RPCS3, "Dolphin" => cfg.Dolphin, "PPSSPP" => cfg.PPSSPP, _ => cfg.RetroArch };
            if (string.IsNullOrWhiteSpace(emulator) || !File.Exists(emulator)) { MessageBox.Show(dialog, "Configure o executável deste emulador primeiro."); return; }
            var folder = new OpenFolderDialog { Title = "Selecione a pasta com suas ROMs", Multiselect = false };
            if (folder.ShowDialog() != true) return;
            var extensions = selected switch
            {
                "PCSX2" => new[] { ".iso", ".chd", ".cso", ".bin" },
                "RPCS3" => new[] { ".pkg", ".iso", ".rap" },
                "Dolphin" => new[] { ".iso", ".gcm", ".wbfs", ".rvz" },
                "PPSSPP" => new[] { ".iso", ".cso", ".pbp" },
                _ => new[] { ".nes", ".sfc", ".smc", ".gba", ".gbc", ".gb", ".n64", ".z64", ".nds", ".3ds", ".cue", ".iso", ".chd", ".zip", ".7z" }
            };
            int added = 0;
            foreach (var rom in Directory.EnumerateFiles(folder.FolderName, "*.*", SearchOption.AllDirectories).Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).Take(2000))
            {
                if (library.Games.Any(g => string.Equals(g.Executable, emulator, StringComparison.OrdinalIgnoreCase) && g.Arguments.Contains(rom, StringComparison.OrdinalIgnoreCase))) continue;
                string args = selected == "PCSX2" ? "--fullscreen \"" + rom + "\"" : selected == "RPCS3" ? "--no-gui \"" + rom + "\"" : "\"" + rom + "\"";
                library.Games.Add(new GameEntry { Name = Path.GetFileNameWithoutExtension(rom), Platform = selected, Genre = "Emulação", Executable = emulator, Arguments = args, WorkingDirectory = Path.GetDirectoryName(rom) ?? "", Installed = true });
                added++;
            }
            SaveLibrary(); RefreshFilters(); RenderLibrary(); StatusText.Text = $"{added} jogo(s) de {selected} adicionados."; dialog.Close();
        };
        panel.Children.Add(platform); panel.Children.Add(import); dialog.Content = panel; dialog.ShowDialog();
    }

    private async void CoverSearch_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame();
        if (game == null) { MessageBox.Show(this, "Selecione um jogo na biblioteca primeiro."); return; }
        var query = new TextBox { Text = game.Name, Height = 34, Margin = new Thickness(0, 10, 0, 10), Padding = new Thickness(8) };
        var results = new ListBox { Height = 270, DisplayMemberPath = "Name", SelectedValuePath = "Id", Background = new SolidColorBrush(Color.FromRgb(18, 27, 53)), Foreground = Brushes.White };
        var status = new TextBlock { Text = "Pesquise o título na base da Steam para localizar artes.", Foreground = Brushes.LightSkyBlue, Margin = new Thickness(0, 8, 0, 10) };
        var search = new Button { Content = "PESQUISAR", Padding = new Thickness(12, 8, 12, 8) };
        var download = new Button { Content = "BAIXAR E APLICAR CAPA", Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(8, 0, 0, 0) };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(search); row.Children.Add(download);
        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock { Text = "CENTRAL DE CAPAS", FontSize = 21, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        panel.Children.Add(query); panel.Children.Add(results); panel.Children.Add(status); panel.Children.Add(row);
        var window = new Window { Title = "Aurora · Central de capas", Width = 560, Height = 470, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)), Content = panel };
        List<(int Id, string Name)> found = new();
        search.Click += async (_, _) =>
        {
            try
            {
                status.Text = "Pesquisando..."; search.IsEnabled = false;
                using var http = new HttpClient();
                var url = "https://store.steampowered.com/api/storesearch/?term=" + Uri.EscapeDataString(query.Text.Trim()) + "&l=portuguese&cc=br";
                using var response = await http.GetAsync(url); response.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                found = doc.RootElement.GetProperty("items").EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("name").GetString() ?? "")).Take(30).ToList();
                results.ItemsSource = found.Select(x => new { x.Id, x.Name }).ToList();
                status.Text = found.Count == 0 ? "Nenhum resultado." : $"{found.Count} resultados. Escolha o título correto.";
            }
            catch (Exception ex) { status.Text = "Erro na pesquisa: " + ex.Message; }
            finally { search.IsEnabled = true; }
        };
        download.Click += async (_, _) =>
        {
            if (results.SelectedItem == null) { status.Text = "Selecione um resultado."; return; }
            try
            {
                int id = (int)results.SelectedValue;
                var selected = found.First(x => x.Id == id);
                status.Text = "Baixando arte...";
                using var http = new HttpClient();
                Directory.CreateDirectory(CoversDir);
                string cover = Path.Combine(CoversDir, "steam-" + id + "-library.jpg");
                byte[] bytes = await http.GetByteArrayAsync($"https://cdn.akamai.steamstatic.com/steam/apps/{id}/library_600x900.jpg");
                if (bytes.Length < 1200) throw new InvalidDataException("Capa indisponível para este jogo.");
                await File.WriteAllBytesAsync(cover, bytes);
                game.CoverPath = cover; game.SteamAppId = id.ToString();
                string hero = Path.Combine(CoversDir, "steam-" + id + "-hero.jpg");
                try { var heroBytes = await http.GetByteArrayAsync($"https://cdn.akamai.steamstatic.com/steam/apps/{id}/library_hero.jpg"); if (heroBytes.Length > 1200) { await File.WriteAllBytesAsync(hero, heroBytes); game.BackgroundPath = hero; } } catch { }
                SaveLibrary(); RenderLibrary(); status.Text = "Capa aplicada à biblioteca!"; window.DialogResult = true;
            }
            catch (Exception ex) { status.Text = "Falha ao baixar: " + ex.Message; }
        };
        window.ShowDialog();
    }
}