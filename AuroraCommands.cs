using System.IO;
using System.Diagnostics;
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
        public Dictionary<string, string> Paths { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public string RetroArch { get; set; } = "";
        public string PCSX2 { get; set; } = "";
        public string RPCS3 { get; set; } = "";
        public string Dolphin { get; set; } = "";
        public string PPSSPP { get; set; } = "";
        public string SteamGridDbApiKey { get; set; } = "";
    }

    private sealed record EmulatorSystem(string Name, string Suggested, string Extensions);
    private static readonly EmulatorSystem[] EmulatorSystems =
    {
        new("Atari 2600", "Stella / RetroArch", ".a26;.bin;.zip"),
        new("Atari 5200", "kat5200 / RetroArch", ".a52;.bin;.zip"),
        new("Atari 7800", "ProSystem / RetroArch", ".a78;.bin;.zip"),
        new("Atari Lynx", "Handy / RetroArch", ".lnx;.zip"),
        new("Atari Jaguar", "BigPEmu", ".j64;.jag;.abs;.rom"),
        new("Arcade / MAME", "MAME", ".zip;.7z"),
        new("Nintendo NES", "Mesen / RetroArch", ".nes;.unf;.zip;.7z"),
        new("Super Nintendo", "Snes9x / RetroArch", ".sfc;.smc;.zip;.7z"),
        new("Game Boy", "SameBoy / RetroArch", ".gb;.zip;.7z"),
        new("Game Boy Color", "SameBoy / RetroArch", ".gbc;.gb;.zip;.7z"),
        new("Game Boy Advance", "mGBA / RetroArch", ".gba;.zip;.7z"),
        new("Nintendo 64", "simple64 / RetroArch", ".z64;.n64;.v64;.zip"),
        new("Nintendo DS", "melonDS", ".nds;.zip;.7z"),
        new("Nintendo 3DS", "Azahar", ".3ds;.cia;.cci"),
        new("Nintendo GameCube", "Dolphin", ".iso;.gcm;.rvz;.ciso"),
        new("Nintendo Wii", "Dolphin", ".iso;.wbfs;.rvz;.wad"),
        new("Nintendo Wii U", "Cemu", ".wud;.wux;.rpx;.wua"),
        new("Sega Master System", "Emulicious / RetroArch", ".sms;.zip;.7z"),
        new("Sega Mega Drive / Genesis", "BlastEm / RetroArch", ".md;.gen;.bin;.smd;.zip"),
        new("Sega 32X", "Kronos / RetroArch", ".32x;.bin;.zip"),
        new("Sega Saturn", "Mednafen / Kronos", ".cue;.chd;.iso"),
        new("Sega Dreamcast", "Flycast", ".cdi;.gdi;.chd;.cue"),
        new("PlayStation", "DuckStation", ".cue;.bin;.iso;.chd;.pbp"),
        new("PlayStation 2", "PCSX2", ".iso;.chd;.cso;.bin;.gz"),
        new("PlayStation Portable", "PPSSPP", ".iso;.cso;.pbp"),
        new("PlayStation 3", "RPCS3", ".iso;.pkg"),
        new("PlayStation Vita", "Vita3K", ".zip;.vpk"),
        new("Xbox", "xemu", ".iso;.xiso"),
        new("Xbox 360", "Xenia", ".iso;.xex;.god"),
        new("PC Engine / TurboGrafx-16", "Mednafen / RetroArch", ".pce;.cue;.chd;.zip"),
        new("Neo Geo", "FinalBurn Neo / RetroArch", ".zip;.7z"),
        new("WonderSwan", "Mednafen / RetroArch", ".ws;.wsc;.zip"),
        new("MS-DOS", "DOSBox Staging", ".exe;.com;.bat;.zip")
    };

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
        RenderLibrary();
    }

    private EmulatorConfig LoadEmulatorConfig()
    {
        if (!File.Exists(EmulatorConfigFile)) return new();
        var cfg = JsonSerializer.Deserialize<EmulatorConfig>(File.ReadAllText(EmulatorConfigFile)) ?? new();
        cfg.Paths ??= new(StringComparer.OrdinalIgnoreCase);
        MigrateLegacy("RetroArch", cfg.RetroArch);
        MigrateLegacy("PlayStation 2", cfg.PCSX2);
        MigrateLegacy("PlayStation 3", cfg.RPCS3);
        MigrateLegacy("Nintendo GameCube", cfg.Dolphin);
        MigrateLegacy("Nintendo Wii", cfg.Dolphin);
        MigrateLegacy("PlayStation Portable", cfg.PPSSPP);
        return cfg;
        void MigrateLegacy(string key, string value) { if (!string.IsNullOrWhiteSpace(value) && !cfg.Paths.ContainsKey(key)) cfg.Paths[key] = value; }
    }

    private void Emulators_Click(object sender, RoutedEventArgs e)
    {
        var cfg = LoadEmulatorConfig();
        var panel = new DockPanel { Margin = new Thickness(22) };
        var save = new Button { Content = "SALVAR TODOS OS EMULADORES", Padding = new Thickness(18, 12, 18, 12), Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(save, Dock.Bottom);
        panel.Children.Add(save);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var body = new StackPanel();
        scroll.Content = body;
        panel.Children.Add(scroll);
        body.Children.Add(new TextBlock { Text = "CENTRAL DE EMULADORES", FontSize = 25, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        body.Children.Add(new TextBlock { Text = "Configure o executável de cada sistema. Você pode usar o mesmo RetroArch em vários sistemas, mas para obter compatibilidade ideal escolha o emulador recomendado.", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 16) });
        var fields = new Dictionary<string, TextBox>(StringComparer.OrdinalIgnoreCase);
        foreach (var system in EmulatorSystems)
        {
            body.Children.Add(new TextBlock { Text = system.Name + "   ·   " + system.Suggested, Foreground = Brushes.LightSkyBlue, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4) });
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
            var browse = new Button { Content = "LOCALIZAR EXE", Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(8, 0, 0, 0) };
            var box = new TextBox { Text = cfg.Paths.GetValueOrDefault(system.Name, ""), Height = 36, Padding = new Thickness(9, 7, 9, 7) };
            browse.Click += (_, _) =>
            {
                var d = new OpenFileDialog { Filter = "Executável (*.exe)|*.exe", Title = "Localizar emulador — " + system.Name };
                if (d.ShowDialog(this) == true) box.Text = d.FileName;
            };
            DockPanel.SetDock(browse, Dock.Right); row.Children.Add(browse); row.Children.Add(box); body.Children.Add(row);
            fields[system.Name] = box;
        }
        var window = new Window { Title = "Aurora · Emuladores", Width = 900, Height = 780, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(7, 15, 34)), Content = panel };
        save.Click += (_, _) =>
        {
            foreach (var pair in fields)
            {
                var path = pair.Value.Text.Trim();
                if (path.Length > 0 && !File.Exists(path)) { MessageBox.Show(window, "O executável não foi encontrado: " + path); return; }
                if (path.Length == 0) cfg.Paths.Remove(pair.Key); else cfg.Paths[pair.Key] = path;
            }
            Directory.CreateDirectory(dataDir);
            File.WriteAllText(EmulatorConfigFile, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
            StatusText.Text = "Configurações de emuladores salvas.";
            window.DialogResult = true;
        };
        window.ShowDialog();
    }

    private void ImportRoms_Click(object sender, RoutedEventArgs e)
    {
        var cfg = LoadEmulatorConfig();
        var dialog = new Window { Title = "Importar jogos de emulador", Width = 560, Height = 310, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)) };
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "IMPORTAR JOGOS RETRÔ", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        panel.Children.Add(new TextBlock { Text = "Escolha o sistema e a pasta das ROMs. O Aurora associa os arquivos ao executável configurado.", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 14) });
        var platform = new ComboBox { Height = 40, FontSize = 15, Margin = new Thickness(0, 0, 0, 14) };
        foreach (var item in EmulatorSystems) platform.Items.Add(item.Name);
        platform.SelectedIndex = 0;
        var import = new Button { Content = "ESCOLHER PASTA E IMPORTAR", Padding = new Thickness(16, 12, 16, 12) };
        import.Click += (_, _) =>
        {
            var selected = EmulatorSystems.First(x => x.Name == platform.SelectedItem?.ToString());
            if (!cfg.Paths.TryGetValue(selected.Name, out var emulator) || string.IsNullOrWhiteSpace(emulator) || !File.Exists(emulator))
            {
                MessageBox.Show(dialog, "Configure o executável para " + selected.Name + " na Central de Emuladores primeiro.");
                return;
            }
            var folder = new OpenFolderDialog { Title = "Selecione a pasta com as ROMs de " + selected.Name, Multiselect = false };
            if (folder.ShowDialog() != true) return;
            int added = 0;
            var extensions = selected.Extensions.Split(';', StringSplitOptions.RemoveEmptyEntries);
            foreach (var rom in Directory.EnumerateFiles(folder.FolderName, "*.*", SearchOption.AllDirectories)
                .Where(f => extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).Take(3000))
            {
                if (library.Games.Any(g => g.Executable.Equals(emulator, StringComparison.OrdinalIgnoreCase) && g.Arguments.Contains(rom, StringComparison.OrdinalIgnoreCase))) continue;
                string args = selected.Name switch
                {
                    "PlayStation 2" => "--fullscreen \"" + rom + "\"",
                    "PlayStation 3" => "--no-gui \"" + rom + "\"",
                    "Nintendo GameCube" or "Nintendo Wii" => "-e \"" + rom + "\"",
                    "PlayStation Portable" => "--fullscreen \"" + rom + "\"",
                    _ => "\"" + rom + "\""
                };
                library.Games.Add(new GameEntry { Name = Path.GetFileNameWithoutExtension(rom), Platform = selected.Name, Genre = "Emulação", Executable = emulator, Arguments = args, WorkingDirectory = Path.GetDirectoryName(rom) ?? "", Installed = true });
                added++;
            }
            SaveLibrary(); RefreshFilters(); favoritesOnly = false; RenderLibrary();
            StatusText.Text = added + " jogo(s) importado(s) de " + selected.Name + ".";
            dialog.Close();
        };
        panel.Children.Add(platform); panel.Children.Add(import);
        dialog.Content = panel; dialog.ShowDialog();
    }

    private async void CoverSearchSteamLegacy_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame();
        if (game == null) { MessageBox.Show(this, "Selecione um jogo na biblioteca primeiro."); return; }
        var query = new TextBox { Text = game.Name, Height = 40, Margin = new Thickness(0, 12, 0, 10), Padding = new Thickness(10) };
        var results = new ListBox { Height = 290, DisplayMemberPath = "Name", SelectedValuePath = "Id", Background = new SolidColorBrush(Color.FromRgb(18, 27, 53)), Foreground = Brushes.White, FontSize = 15 };
        var status = new TextBlock { Text = "Pesquisa Steam disponível agora. ScreenScraper é o serviço francês de capas retrô; integração via API requer credenciais de desenvolvedor aprovadas.", Foreground = Brushes.LightSkyBlue, Margin = new Thickness(0, 9, 0, 12), TextWrapping = TextWrapping.Wrap };
        var search = new Button { Content = "PESQUISAR NA STEAM", Padding = new Thickness(14, 10, 14, 10) };
        var screenscraper = new Button { Content = "ABRIR SCREENSCAPER", Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(8, 0, 0, 0) };
        var download = new Button { Content = "BAIXAR E APLICAR CAPA", Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(8, 0, 0, 0) };
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(screenscraper); row.Children.Add(search); row.Children.Add(download);
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "CENTRAL INTELIGENTE DE CAPAS", FontSize = 23, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        panel.Children.Add(new TextBlock { Text = "Pesquise pelo nome do jogo, confirme a edição correta e aplique a arte à biblioteca.", Foreground = Brushes.LightGray, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(query); panel.Children.Add(results); panel.Children.Add(status); panel.Children.Add(row);
        var window = new Window { Title = "Aurora · Central de capas", Width = 760, Height = 570, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)), Content = panel };
        List<(int Id, string Name)> found = new();
        screenscraper.Click += (_, _) => Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.screenscraper.fr/") { UseShellExecute = true });
        search.Click += async (_, _) =>
        {
            try
            {
                status.Text = "Pesquisando títulos..."; search.IsEnabled = false;
                using var http = new HttpClient();
                var url = "https://store.steampowered.com/api/storesearch/?term=" + Uri.EscapeDataString(query.Text.Trim()) + "&l=portuguese&cc=br";
                using var response = await http.GetAsync(url); response.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                found = doc.RootElement.GetProperty("items").EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("name").GetString() ?? "")).Take(30).ToList();
                results.ItemsSource = found.Select(x => new { x.Id, x.Name }).ToList();
                status.Text = found.Count == 0 ? "Nenhum resultado encontrado." : found.Count + " resultados. Escolha a edição correta.";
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
                using var http = new HttpClient();
                Directory.CreateDirectory(CoversDir);
                string cover = Path.Combine(CoversDir, "steam-" + id + "-library.jpg");
                byte[] bytes = await http.GetByteArrayAsync("https://cdn.akamai.steamstatic.com/steam/apps/" + id + "/library_600x900.jpg");
                if (bytes.Length < 1200) throw new InvalidDataException("Capa indisponível para este jogo.");
                await File.WriteAllBytesAsync(cover, bytes);
                game.CoverPath = cover; game.SteamAppId = id.ToString();
                string hero = Path.Combine(CoversDir, "steam-" + id + "-hero.jpg");
                try { var heroBytes = await http.GetByteArrayAsync("https://cdn.akamai.steamstatic.com/steam/apps/" + id + "/library_hero.jpg"); if (heroBytes.Length > 1200) { await File.WriteAllBytesAsync(hero, heroBytes); game.BackgroundPath = hero; } } catch { }
                SaveLibrary(); RenderLibrary(); status.Text = "Capa aplicada à biblioteca!"; window.DialogResult = true;
            }
            catch (Exception ex) { status.Text = "Falha ao baixar: " + ex.Message; }
        };
        window.ShowDialog();
    }
}
