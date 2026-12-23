using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using System.Windows.Media.Animation;


namespace AuroraGameHub;

public sealed class GameEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Executable { get; set; } = "";
    public string LaunchUri { get; set; } = "";
    public string SteamAppId { get; set; } = "";
    public string StoreId { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public string Platform { get; set; } = "PC";
    public string Genre { get; set; } = "";
    public string Developer { get; set; } = "";
    public string Description { get; set; } = "";
    public string CoverPath { get; set; } = "";
    public string BackgroundPath { get; set; } = "";
    public string Collection { get; set; } = "Todos";
    public bool Favorite { get; set; }
    public bool Installed { get; set; } = true;
    public DateTime AddedAt { get; set; } = DateTime.Now;
    public DateTime? LastPlayed { get; set; }
    public long PlayTimeMinutes { get; set; }
}

public sealed class HubSettings
{
    public int InterfaceMode { get; set; }
    public int Accent { get; set; }
    public bool Fullscreen { get; set; } = true;
}

public sealed class LibraryDocument
{
    public int Version { get; set; } = 2;
    public List<GameEntry> Games { get; set; } = new();
    public HubSettings Settings { get; set; } = new();
}

public partial class MainWindow : Window
{
    private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AuroraGameHub");
    private string DataFile => Path.Combine(dataDir, "library-v2.json");
    private string CoversDir => Path.Combine(dataDir, "covers");
    private LibraryDocument library = new();
    private string? selectedId;
    private List<GameEntry> visibleGames = new();
    private bool initializing;

    private readonly string[] paletteA = { "#FFE0E0E0", "#FFD4D4D4", "#FFCACACA" };
    private readonly string[] paletteB = { "#FFBDBDBD", "#FFB3B3B3", "#FFA8A8A8" };

    public MainWindow()
    {
        InitializeComponent();
        Directory.CreateDirectory(dataDir);
        Directory.CreateDirectory(CoversDir);
        LoadLibrary();
        initializing = true;
        ModeBox.SelectedIndex = library.Settings.InterfaceMode;
        AccentBox.SelectedIndex = library.Settings.Accent;
        FullscreenBox.IsChecked = library.Settings.Fullscreen;
        initializing = false;
        if (library.Settings.Fullscreen) WindowState = WindowState.Maximized;
        RefreshFilters();
        if (library.Games.Count > 0) selectedId = library.Games[0].Id;
        ApplyMode();
        RenderLibrary();
        StatusText.Text = "Biblioteca carregada";
        _ = PlayIntroAsync();
    }

    private async Task PlayIntroAsync()
    {
        IntroBrand.Text = "XBOX";
        IntroSub.Text = "ENTERTAINMENT";
        IntroAurora.Opacity = 0;
        IntroLoading.Text = "INICIANDO O GAME HUB";
        IntroProgress.Value = 8;
        await Task.Delay(700);
        IntroBrand.Text = "AURORA";
        IntroSub.Text = "GAME HUB";
        IntroAurora.Opacity = 1;
        IntroLoading.Text = "CARREGANDO SUA BIBLIOTECA";
        IntroProgress.Value = 38;
        await Task.Delay(450);
        IntroProgress.Value = 72;
        IntroLoading.Text = $"PREPARANDO {library.Games.Count} JOGOS";
        await Task.Delay(550);
        IntroProgress.Value = 100;
        IntroLoading.Text = "PRONTO";
        await Task.Delay(250);
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500));
        fade.Completed += (_, _) => IntroOverlay.Visibility = Visibility.Collapsed;
        IntroOverlay.BeginAnimation(OpacityProperty, fade);
    }

    private void LoadLibrary()
    {
        try
        {
            if (File.Exists(DataFile))
            {
                library = JsonSerializer.Deserialize<LibraryDocument>(File.ReadAllText(DataFile)) ?? new();
                library.Games ??= new();
                library.Settings ??= new();
            }
            else
            {
                var oldFile = Path.Combine(dataDir, "library.json");
                if (File.Exists(oldFile))
                {
                    var oldGames = JsonSerializer.Deserialize<List<LegacyGame>>(File.ReadAllText(oldFile)) ?? new();
                    foreach (var old in oldGames.Where(g => !string.IsNullOrWhiteSpace(g.Name) && !g.Name.StartsWith("Adicione seu primeiro")))
                        library.Games.Add(new GameEntry { Name = old.Name, Executable = old.Executable, Platform = old.Platform, Genre = old.Genre });
                    SaveLibrary();
                }
            }
        }
        catch (Exception ex) { MessageBox.Show("Não foi possível ler a biblioteca. Uma biblioteca vazia serÃ¡ aberta.\n" + ex.Message, "Aurora Game Hub"); library = new(); }
    }

    private sealed class LegacyGame { public string Name { get; set; } = ""; public string Executable { get; set; } = ""; public string Platform { get; set; } = "PC"; public string Genre { get; set; } = ""; }

    private void SaveLibrary()
    {
        Directory.CreateDirectory(dataDir);
        File.WriteAllText(DataFile, JsonSerializer.Serialize(library, new JsonSerializerOptions { WriteIndented = true }));
    }

    private List<GameEntry> GetFilteredGames()
    {
        IEnumerable<GameEntry> q = library.Games;
        if (favoritesOnly) q = q.Where(g => g.Favorite);
        string search = SearchBox.Text.Trim();
        if (search.Length > 0) q = q.Where(g => g.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || g.Platform.Contains(search, StringComparison.OrdinalIgnoreCase) || g.Genre.Contains(search, StringComparison.OrdinalIgnoreCase) || g.Developer.Contains(search, StringComparison.OrdinalIgnoreCase));
        string platform = (PlatformFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todas plataformas";
        string genre = (GenreFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todos os gêneros";
        if (platform != "Todas plataformas") q = q.Where(g => g.Platform.Equals(platform, StringComparison.OrdinalIgnoreCase));
        if (genre != "Todos os gêneros") q = q.Where(g => g.Genre.Equals(genre, StringComparison.OrdinalIgnoreCase));
        switch (SortBox.SelectedIndex)
        {
            case 1: q = q.OrderByDescending(g => g.Name); break;
            case 2: q = q.OrderByDescending(g => g.AddedAt); break;
            case 3: q = q.OrderByDescending(g => g.Favorite).ThenBy(g => g.Name); break;
            default: q = q.OrderBy(g => g.Name); break;
        }
        return q.ToList();
    }

    private void RefreshFilters()
    {
        string oldPlatform = (PlatformFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todas plataformas";
        string oldGenre = (GenreFilter.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Todos os gêneros";
        PlatformFilter.Items.Clear(); PlatformFilter.Items.Add(new ComboBoxItem { Content = "Todas plataformas" });
        foreach (var p in library.Games.Select(g => g.Platform).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s)) PlatformFilter.Items.Add(new ComboBoxItem { Content = p });
        GenreFilter.Items.Clear(); GenreFilter.Items.Add(new ComboBoxItem { Content = "Todos os gêneros" });
        foreach (var g in library.Games.Select(g => g.Genre).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s)) GenreFilter.Items.Add(new ComboBoxItem { Content = g });
        PlatformFilter.SelectedIndex = FindItem(PlatformFilter, oldPlatform);
        GenreFilter.SelectedIndex = FindItem(GenreFilter, oldGenre);
        if (SortBox.SelectedIndex < 0) SortBox.SelectedIndex = 0;
    }

    private static int FindItem(ComboBox box, string value)
    {
        for (int i = 0; i < box.Items.Count; i++) if ((box.Items[i] as ComboBoxItem)?.Content?.ToString() == value) return i;
        return 0;
    }

    private void RenderLibrary()
    {
        visibleGames = GetFilteredGames();
        if (selectedId == null || !visibleGames.Any(g => g.Id == selectedId))
            selectedId = visibleGames.FirstOrDefault()?.Id;
        var selected = visibleGames.FirstOrDefault(g => g.Id == selectedId);
        int favoriteCount = library.Games.Count(g => g.Favorite);
        CountText.Text = $"{visibleGames.Count} EXIBIDOS";
        LibraryStats.Text = $"{library.Games.Count} JOGOS  •  {favoriteCount} FAVORITOS";
        BandStats.Text = $"{visibleGames.Count} EXIBIDOS   •   {library.Games.Count} NA BIBLIOTECA   •   {favoriteCount} FAVORITOS";
        CoverStrip.Children.Clear(); ModernGrid.Children.Clear();
        if (selected == null)
        {
            SelectedTitle.Text = visibleGames.Count == 0 ? "SUA BIBLIOTECA ESTÁ VAZIA" : "NENHUM JOGO ENCONTRADO";
            CoverGameTitle.Text = "ADICIONE SEU PRIMEIRO JOGO";
            CoverGameMeta.Text = "A • INICIAR     B • VISUALIZAR     X • BUSCA RÁPIDA     Y • DETALHES";
            SelectedMeta.Text = "Use ADICIONAR JOGO para cadastrar um título ou arraste um executável para esta janela.";
            FooterHint.Text = "AURORA  •  ADICIONE SEU PRIMEIRO JOGO";
            StatusText.Text = "Nenhum resultado";
            return;
        }
        int center = visibleGames.FindIndex(g => g.Id == selectedId);
        for (int offset = -4; offset <= 4; offset++)
        {
            int index = center + offset;
            if (index < 0 || index >= visibleGames.Count)
            {
                CoverStrip.Children.Add(new Border { Width = 132, Height = 192, Opacity = 0, IsHitTestVisible = false });
                continue;
            }
            bool active = offset == 0;
            var card = CreateCoverCard(visibleGames[index], active);
            card.Width = active ? 204 : 132;
            card.Height = active ? 294 : 192;
            card.Margin = new Thickness(active ? 5 : 3, 0, active ? 5 : 3, 0);
            CoverStrip.Children.Add(card);
        }
        foreach (var game in visibleGames) ModernGrid.Children.Add(CreateModernCard(game));
        CoverGameTitle.Text = selected.Name;
        CoverGameMeta.Text = $"{selected.Platform.ToUpperInvariant()}   •   {(string.IsNullOrWhiteSpace(selected.Genre) ? "GAME LIBRARY" : selected.Genre.ToUpperInvariant())}";
        SelectedTitle.Text = selected.Name;
        string genre = string.IsNullOrWhiteSpace(selected.Genre) || selected.Genre.Equals("Não definido", StringComparison.OrdinalIgnoreCase) ? "" : "  •  " + selected.Genre;
        SelectedMeta.Text = selected.Platform + genre + (selected.Favorite ? "  •  ★ FAVORITO" : "");
        FooterHint.Text = selected.Installed ? "AURORA  •  PRONTO PARA JOGAR" : "AURORA  •  NÃO INSTALADO";
        StatusText.Text = selected.Installed ? "Pronto para iniciar" : "Marcado como não instalado";
    }
    private Border CreateCoverCard(GameEntry game, bool active)
    {
        int accent = Math.Abs(game.Name.GetHashCode()) % paletteA.Length;
        var card = new Border
        {
            Width = active ? 204 : 132, Height = active ? 294 : 192,
            Margin = new Thickness(active ? 9 : 6, 0, active ? 9 : 6, 0),
            CornerRadius = new CornerRadius(5),
            BorderThickness = new Thickness(active ? 3 : 1),
            BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(active ? "#FFB8B8B8" : "#66999999")),
            Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(paletteA[accent]), (Color)ColorConverter.ConvertFromString(paletteB[accent]), 90),
            Effect = active ? new DropShadowEffect { Color = Colors.Gray, BlurRadius = 16, ShadowDepth = 0, Opacity = .65 } : null,
            Cursor = Cursors.Hand
        };
        var grid = new Grid();
        if (File.Exists(game.CoverPath))
        {
            try { grid.Children.Add(new Image { Source = LoadBitmap(game.CoverPath), Stretch = Stretch.UniformToFill }); } catch { }
        }
        if (grid.Children.Count == 0)
        {
            grid.Children.Add(new TextBlock { Text = "SEM CAPA", Foreground = new SolidColorBrush(Color.FromRgb(120,120,120)), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        }
        card.Child = grid;
        card.MouseLeftButtonUp += (_, _) => { selectedId = game.Id; RenderLibrary(); };
        return card;
    }

    private Border CreateModernCard(GameEntry game)
    {
        var card = new Border { Width = 175, Height = 245, Margin = new Thickness(9), CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromArgb(90,10,15,40)), BorderBrush = new SolidColorBrush(Color.FromArgb(90,255,255,255)), BorderThickness = new Thickness(1), Cursor = Cursors.Hand };
        var grid = new Grid();
        if (File.Exists(game.CoverPath)) { try { grid.Children.Add(new Image { Source = LoadBitmap(game.CoverPath), Stretch = Stretch.UniformToFill }); } catch { } }
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        panel.Children.Add(new TextBlock { Text = game.Name, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = game.Platform + "  " + (game.Favorite ? "★" : ""), Foreground = Brushes.LightBlue, FontSize = 10, Margin = new Thickness(0,4,0,0) });
        grid.Children.Add(new Border { Child = panel, Background = new SolidColorBrush(Color.FromArgb(210,10,14,35)), Padding = new Thickness(9), VerticalAlignment = VerticalAlignment.Bottom }); card.Child = grid;
        card.MouseLeftButtonUp += (_, _) => { selectedId = game.Id; RenderLibrary(); };
        return card;
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.UriSource = new Uri(path); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.EndInit(); bitmap.Freeze(); return bitmap;
    }

    private GameEntry? SelectedGame() => library.Games.FirstOrDefault(g => g.Id == selectedId);

    private void AddGame_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Selecione o executável do jogo", Filter = "Executáveis (*.exe)|*.exe|Todos os arquivos (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;
        var game = new GameEntry { Name = Path.GetFileNameWithoutExtension(dlg.FileName), Executable = dlg.FileName, WorkingDirectory = Path.GetDirectoryName(dlg.FileName) ?? "", Platform = "PC" };
        if (new GameEditorWindow(game, CoversDir).ShowDialog() == true) { library.Games.Add(game); selectedId = game.Id; SaveLibrary(); RefreshFilters(); RenderLibrary(); }
    }

    private void EditGame_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame(); if (game == null) return;
        var copy = JsonSerializer.Deserialize<GameEntry>(JsonSerializer.Serialize(game))!;
        if (new GameEditorWindow(copy, CoversDir).ShowDialog() == true)
        {
            int index = library.Games.FindIndex(g => g.Id == game.Id); library.Games[index] = copy; selectedId = copy.Id;
            SaveLibrary(); RefreshFilters(); RenderLibrary();
        }
    }

    private void RemoveGame_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame(); if (game == null) return;
        if (MessageBox.Show($"Remover {game.Name} da biblioteca? O jogo não serÃ¡ desinstalado.", "Confirmar remoção", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        library.Games.Remove(game); selectedId = null; SaveLibrary(); RefreshFilters(); RenderLibrary();
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame(); if (game == null) return;
        game.Favorite = !game.Favorite; SaveLibrary(); RenderLibrary();
    }

    private void Launch_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame();
        if (game == null) return;
        if (!string.IsNullOrWhiteSpace(game.LaunchUri)) { Process.Start(new ProcessStartInfo(game.LaunchUri) { UseShellExecute = true }); game.LastPlayed = DateTime.Now; SaveLibrary(); StatusText.Text = "Jogo iniciado: " + game.Name; return; }
        if (string.IsNullOrWhiteSpace(game.Executable) || !File.Exists(game.Executable))
        { MessageBox.Show("Este jogo não possui um executável vÃ¡lido. Use EDITAR para corrigir o caminho.", "Aurora Game Hub"); return; }
        try
        {
            var start = new ProcessStartInfo(game.Executable) { UseShellExecute = true, WorkingDirectory = string.IsNullOrWhiteSpace(game.WorkingDirectory) ? Path.GetDirectoryName(game.Executable)! : game.WorkingDirectory, Arguments = game.Arguments };
            Process.Start(start); game.LastPlayed = DateTime.Now; SaveLibrary(); StatusText.Text = "Jogo iniciado: " + game.Name;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Falha ao iniciar jogo"); }
    }

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        var g = SelectedGame(); if (g == null) return;
        MessageBox.Show($"{g.Name}\nPlataforma: {g.Platform}\nGênero: {g.Genre}\nDesenvolvedor: {g.Developer}\nColeção: {g.Collection}\nFavorito: {g.Favorite}\nTempo registrado: {g.PlayTimeMinutes} minutos\nÚltima execuÃ§Ã£o: {g.LastPlayed}\nExecutÃ¡vel: {g.Executable}\nArgumentos: {g.Arguments}\n\n{g.Description}", "Detalhes do jogo");
    }

    private void ScanFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Selecione uma pasta para procurar jogos", Multiselect = false };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var files = Directory.EnumerateFiles(dlg.FolderName, "*.exe", SearchOption.AllDirectories).Take(500).ToList();
            int added = 0;
            foreach (var file in files)
            {
                if (library.Games.Any(g => string.Equals(g.Executable, file, StringComparison.OrdinalIgnoreCase))) continue;
                var name = Path.GetFileNameWithoutExtension(file);
                if (new[] { "unins", "setup", "install", "crash", "unitycrashhandler", "vc_redist" }.Any(x => name.Contains(x, StringComparison.OrdinalIgnoreCase))) continue;
                library.Games.Add(new GameEntry { Name = name, Executable = file, WorkingDirectory = Path.GetDirectoryName(file) ?? "", Platform = "PC" }); added++;
            }
            SaveLibrary(); RefreshFilters(); RenderLibrary(); StatusText.Text = $"{added} executável(is) adicionado(s). Revise os resultados.";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Erro ao procurar jogos"); }
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Importar biblioteca Aurora", Filter = "Biblioteca JSON (*.json)|*.json" };
        if (dlg.ShowDialog() != true) return;
        try
        {
            var imported = JsonSerializer.Deserialize<LibraryDocument>(File.ReadAllText(dlg.FileName));
            if (imported?.Games == null) throw new InvalidDataException("Arquivo de biblioteca invÃ¡lido.");
            int count = 0;
            foreach (var g in imported.Games) if (!library.Games.Any(x => x.Id == g.Id || (x.Name == g.Name && x.Executable == g.Executable))) { library.Games.Add(g); count++; }
            SaveLibrary(); RefreshFilters(); RenderLibrary(); StatusText.Text = $"{count} jogo(s) importado(s).";
        }
        catch (Exception ex) { MessageBox.Show("Falha ao importar: " + ex.Message, "Aurora Game Hub"); }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Title = "Exportar biblioteca Aurora", Filter = "Biblioteca JSON (*.json)|*.json", FileName = "AuroraGameHub-Library.json" };
        if (dlg.ShowDialog() != true) return;
        try { File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(library, new JsonSerializerOptions { WriteIndented = true })); StatusText.Text = "Biblioteca exportada."; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Falha ao exportar"); }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (IsInitialized) RenderLibrary(); }
    private void QuickBrowse_Click(object sender, RoutedEventArgs e) { SearchBox.Focus(); SearchBox.SelectAll(); }
    private void Filter_Changed(object sender, SelectionChangedEventArgs e) { if (IsInitialized && !initializing) RenderLibrary(); }
    private void Previous_Click(object sender, RoutedEventArgs e) => MoveSelection(-1);
    private void Next_Click(object sender, RoutedEventArgs e) => MoveSelection(1);
    private void MoveSelection(int direction)
    {
        if (visibleGames.Count == 0) return;
        int index = visibleGames.FindIndex(g => g.Id == selectedId);
        index = (index + direction + visibleGames.Count) % visibleGames.Count;
        selectedId = visibleGames[index].Id; RenderLibrary();
    }

    private void ApplyMode()
    {
        bool modern = library.Settings.InterfaceMode == 1;
        AuroraView.Visibility = modern ? Visibility.Collapsed : Visibility.Visible;
        ModernView.Visibility = modern ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsPanel.Visibility = Visibility.Visible;
    private void CloseSettings_Click(object sender, RoutedEventArgs e) => SettingsPanel.Visibility = Visibility.Collapsed;
    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        library.Settings.InterfaceMode = ModeBox.SelectedIndex < 0 ? 0 : ModeBox.SelectedIndex;
        library.Settings.Accent = AccentBox.SelectedIndex < 0 ? 0 : AccentBox.SelectedIndex;
        library.Settings.Fullscreen = FullscreenBox.IsChecked == true;
        SaveLibrary(); ApplyMode(); SettingsPanel.Visibility = Visibility.Collapsed;
        WindowState = library.Settings.Fullscreen ? WindowState.Maximized : WindowState.Normal;
        StatusText.Text = "Preferências salvas";
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
        int added = 0;
        foreach (var path in paths.Where(p => File.Exists(p) && Path.GetExtension(p).Equals(".exe", StringComparison.OrdinalIgnoreCase)))
        {
            if (library.Games.Any(g => string.Equals(g.Executable, path, StringComparison.OrdinalIgnoreCase))) continue;
            library.Games.Add(new GameEntry { Name = Path.GetFileNameWithoutExtension(path), Executable = path, WorkingDirectory = Path.GetDirectoryName(path) ?? "", Platform = "PC" }); added++;
        }
        if (added > 0) { selectedId = library.Games[^1].Id; SaveLibrary(); RefreshFilters(); RenderLibrary(); StatusText.Text = $"{added} jogo(s) adicionado(s) por arrastar e soltar."; }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Left) MoveSelection(-1);
        else if (e.Key == Key.Right) MoveSelection(1);
        else if (e.Key == Key.Enter) Launch_Click(this, new RoutedEventArgs());
        else if (e.Key == Key.F2) EditGame_Click(this, new RoutedEventArgs());
        else if (e.Key == Key.Delete) RemoveGame_Click(this, new RoutedEventArgs());
        else if (e.Key == Key.Escape) { if (SettingsPanel.Visibility == Visibility.Visible) SettingsPanel.Visibility = Visibility.Collapsed; else WindowState = WindowState.Minimized; }
    }
}

public sealed class GameEditorWindow : Window
{
    private readonly GameEntry game;
    private readonly string coversDir;
    private readonly TextBox name = new();
    private readonly TextBox exe = new();
    private readonly TextBox args = new();
    private readonly TextBox platform = new();
    private readonly TextBox genre = new();
    private readonly TextBox developer = new();
    private readonly TextBox collection = new();
    private readonly TextBox description = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 76, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBox cover = new();
    private readonly CheckBox favorite = new() { Content = "Favorito", Foreground = Brushes.White };
    private readonly CheckBox installed = new() { Content = "Instalado", Foreground = Brushes.White };

    public GameEditorWindow(GameEntry entry, string coversFolder)
    {
        game = entry; coversDir = coversFolder;
        Title = "Editar jogo — Aurora Game Hub"; Width = 600; Height = 690; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(20,28,57)); Foreground = Brushes.White; Owner = Application.Current.MainWindow;
        name.Text = game.Name; exe.Text = game.Executable; args.Text = game.Arguments; platform.Text = game.Platform;
        genre.Text = game.Genre; developer.Text = game.Developer; collection.Text = game.Collection;
        description.Text = game.Description; cover.Text = game.CoverPath; favorite.IsChecked = game.Favorite; installed.IsChecked = game.Installed;
        var root = new DockPanel { Margin = new Thickness(22) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "CANCELAR", Padding = new Thickness(16,9,16,9), Margin = new Thickness(5) }; cancel.Click += (_,_) => { DialogResult = false; };
        var save = new Button { Content = "SALVAR JOGO", Padding = new Thickness(16,9,16,9), Margin = new Thickness(5), IsDefault = true }; save.Click += (_,_) => Save();
        buttons.Children.Add(cancel); buttons.Children.Add(save); DockPanel.SetDock(buttons, Dock.Bottom); root.Children.Add(buttons);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var form = new StackPanel(); scroll.Content = form; root.Children.Add(scroll);
        form.Children.Add(new TextBlock { Text = "DADOS DO JOGO", FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,0,0,16) });
        AddField(form, "Nome", name); AddField(form, "ExecutÃ¡vel", exe, true); AddField(form, "Argumentos de inicializaÃ§Ã£o", args);
        AddField(form, "Plataforma / loja", platform); AddField(form, "Gênero (opcional)", genre); AddField(form, "Desenvolvedor", developer);
        AddField(form, "Coleção", collection); AddField(form, "Caminho da capa", cover, true);
        AddField(form, "DescriÃ§Ã£o", description); form.Children.Add(favorite); form.Children.Add(installed);
        Content = root;
    }

    private void AddField(Panel parent, string label, TextBox input, bool browse = false)
    {
        parent.Children.Add(new TextBlock { Text = label, Foreground = new SolidColorBrush(Color.FromRgb(190,204,245)), Margin = new Thickness(0,8,0,4) });
        if (!browse) { input.Height = input.AcceptsReturn ? input.Height : 32; input.Padding = new Thickness(8,5,8,5); parent.Children.Add(input); return; }
        var row = new DockPanel(); var button = new Button { Content = "PROCURAR", Padding = new Thickness(10,5,10,5), Margin = new Thickness(6,0,0,0) };
        button.Click += (_,_) => Browse(input, label.Contains("capa")); DockPanel.SetDock(button, Dock.Right); row.Children.Add(button);
        input.Height = 32; input.Padding = new Thickness(8,5,8,5); row.Children.Add(input); parent.Children.Add(row);
    }

    private void Browse(TextBox target, bool image)
    {
        var dlg = new OpenFileDialog { Title = image ? "Escolher imagem da capa" : "Escolher executável", Filter = image ? "Imagens|*.png;*.jpg;*.jpeg;*.webp;*.bmp" : "Executáveis|*.exe|Todos os arquivos|*.*" };
        if (dlg.ShowDialog(this) != true) return;
        if (image)
        {
            Directory.CreateDirectory(coversDir);
            string dest = Path.Combine(coversDir, Guid.NewGuid().ToString("N") + Path.GetExtension(dlg.FileName));
            File.Copy(dlg.FileName, dest, true); target.Text = dest;
        }
        else target.Text = dlg.FileName;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(name.Text)) { MessageBox.Show(this, "Informe o nome do jogo."); return; }
        game.Name = name.Text.Trim(); game.Executable = exe.Text.Trim(); game.Arguments = args.Text.Trim();
        game.Platform = string.IsNullOrWhiteSpace(platform.Text) ? "PC" : platform.Text.Trim();
        game.Genre = genre.Text.Trim();
        game.Developer = developer.Text.Trim(); game.Collection = string.IsNullOrWhiteSpace(collection.Text) ? "Todos" : collection.Text.Trim();
        game.Description = description.Text; game.CoverPath = cover.Text.Trim(); game.Favorite = favorite.IsChecked == true; game.Installed = installed.IsChecked == true;
        if (File.Exists(game.Executable) && string.IsNullOrWhiteSpace(game.WorkingDirectory)) game.WorkingDirectory = Path.GetDirectoryName(game.Executable) ?? "";
        DialogResult = true;
    }
}






