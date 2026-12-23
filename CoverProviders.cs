using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AuroraGameHub;

public partial class MainWindow
{
    private async void CoverSearch_Click(object sender, RoutedEventArgs e)
    {
        var game = SelectedGame();
        if (game == null) { MessageBox.Show(this, "Selecione um jogo na biblioteca primeiro."); return; }
        var cfg = LoadEmulatorConfig();
        var query = new TextBox { Text = game.Name, Height = 40, Margin = new Thickness(0, 12, 0, 10), Padding = new Thickness(10) };
        var results = new ListBox { Height = 280, DisplayMemberPath = "Name", SelectedValuePath = "Id", Background = new SolidColorBrush(Color.FromRgb(18, 27, 53)), Foreground = Brushes.White, FontSize = 15 };
        var status = new TextBlock { Text = "Escolha uma fonte: Steam ou SteamGridDB. O ScreenScraper é o serviço francês para capas retrô.", Foreground = Brushes.LightSkyBlue, Margin = new Thickness(0, 9, 0, 12), TextWrapping = TextWrapping.Wrap };
        var steamSearch = new Button { Content = "BUSCAR NA STEAM", Padding = new Thickness(12, 9, 12, 9) };
        var gridSearch = new Button { Content = "BUSCAR NO STEAMGRIDDB", Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(7, 0, 0, 0) };
        var configure = new Button { Content = "CONFIGURAR API", Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(7, 0, 0, 0) };
        var screenscraper = new Button { Content = "SCREENSCAPER", Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(7, 0, 0, 0) };
        var download = new Button { Content = "APLICAR CAPA", Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(7, 0, 0, 0) };
        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        row.Children.Add(steamSearch); row.Children.Add(gridSearch); row.Children.Add(configure); row.Children.Add(screenscraper); row.Children.Add(download);
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "CENTRAL INTELIGENTE DE CAPAS", FontSize = 23, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
        panel.Children.Add(new TextBlock { Text = "Pesquise, compare resultados e aplique a arte sem editar arquivos manualmente.", Foreground = Brushes.LightGray, Margin = new Thickness(0, 6, 0, 0) });
        panel.Children.Add(query); panel.Children.Add(results); panel.Children.Add(status); panel.Children.Add(row);
        var window = new Window { Title = "Aurora · Central de capas", Width = 850, Height = 610, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)), Content = panel };
        var found = new System.Collections.Generic.List<(int Id, string Name, string Provider)>();
        configure.Click += (_, _) =>
        {
            var keyBox = new PasswordBox { Password = cfg.SteamGridDbApiKey, Height = 38, Margin = new Thickness(0, 8, 0, 12) };
            var saveKey = new Button { Content = "SALVAR CHAVE", Padding = new Thickness(14, 9, 14, 9), HorizontalAlignment = HorizontalAlignment.Right };
            var form = new StackPanel { Margin = new Thickness(20) };
            form.Children.Add(new TextBlock { Text = "CHAVE STEAMGRIDDB", FontSize = 20, Foreground = Brushes.White, FontWeight = FontWeights.Bold });
            form.Children.Add(new TextBlock { Text = "Gere uma chave nas preferências da sua conta SteamGridDB e cole aqui. Ela fica salva somente no perfil local do Windows.", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
            form.Children.Add(keyBox); form.Children.Add(saveKey);
            var keyWindow = new Window { Title = "Configurar SteamGridDB", Width = 500, Height = 230, Owner = window, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = new SolidColorBrush(Color.FromRgb(8, 14, 32)), Content = form };
            saveKey.Click += (_, _) => { cfg.SteamGridDbApiKey = keyBox.Password.Trim(); File.WriteAllText(EmulatorConfigFile, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true })); keyWindow.DialogResult = true; };
            keyWindow.ShowDialog();
        };
        screenscraper.Click += (_, _) => Process.Start(new ProcessStartInfo("https://www.screenscraper.fr/") { UseShellExecute = true });
        steamSearch.Click += async (_, _) =>
        {
            try
            {
                status.Text = "Pesquisando na Steam..."; steamSearch.IsEnabled = false;
                using var http = new HttpClient();
                var url = "https://store.steampowered.com/api/storesearch/?term=" + Uri.EscapeDataString(query.Text.Trim()) + "&l=portuguese&cc=br";
                using var response = await http.GetAsync(url); response.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                found = doc.RootElement.GetProperty("items").EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("name").GetString() ?? "", "Steam")).Take(30).ToList();
                results.ItemsSource = found.Select(x => new { x.Id, x.Name, x.Provider }).ToList();
                status.Text = found.Count == 0 ? "Nenhum resultado na Steam." : found.Count + " resultados Steam.";
            }
            catch (Exception ex) { status.Text = "Erro na Steam: " + ex.Message; }
            finally { steamSearch.IsEnabled = true; }
        };
        gridSearch.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(cfg.SteamGridDbApiKey)) { status.Text = "Configure primeiro sua chave SteamGridDB."; return; }
            try
            {
                status.Text = "Pesquisando artes comunitárias..."; gridSearch.IsEnabled = false;
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.SteamGridDbApiKey);
                var url = "https://www.steamgriddb.com/api/v2/search/autocomplete/" + Uri.EscapeDataString(query.Text.Trim());
                using var response = await http.GetAsync(url); response.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                found = doc.RootElement.GetProperty("data").EnumerateArray().Select(x => (x.GetProperty("id").GetInt32(), x.GetProperty("name").GetString() ?? "", "SteamGridDB")).Take(30).ToList();
                results.ItemsSource = found.Select(x => new { x.Id, x.Name, x.Provider }).ToList();
                status.Text = found.Count == 0 ? "Nenhum resultado no SteamGridDB." : found.Count + " resultados SteamGridDB.";
            }
            catch (Exception ex) { status.Text = "Erro SteamGridDB: " + ex.Message; }
            finally { gridSearch.IsEnabled = true; }
        };
        download.Click += async (_, _) =>
        {
            if (results.SelectedItem == null) { status.Text = "Selecione um resultado."; return; }
            try
            {
                int id = (int)results.SelectedValue;
                string provider = results.SelectedItem.GetType().GetProperty("Provider")?.GetValue(results.SelectedItem)?.ToString() ?? "Steam";
                using var http = new HttpClient();
                string imageUrl;
                if (provider == "SteamGridDB")
                {
                    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cfg.SteamGridDbApiKey);
                    using var response = await http.GetAsync("https://www.steamgriddb.com/api/v2/grids/game/" + id + "?dimensions=600x900&types=static&nsfw=false&humor=false&epilepsy=false");
                    response.EnsureSuccessStatusCode();
                    using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                    var art = doc.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
                    imageUrl = art.ValueKind == JsonValueKind.Undefined ? "" : art.GetProperty("url").GetString() ?? "";
                    if (string.IsNullOrWhiteSpace(imageUrl)) throw new InvalidDataException("Nenhuma capa vertical disponível para esse jogo.");
                }
                else imageUrl = "https://cdn.akamai.steamstatic.com/steam/apps/" + id + "/library_600x900.jpg";
                status.Text = "Baixando capa...";
                byte[] bytes = await http.GetByteArrayAsync(imageUrl);
                if (bytes.Length < 1200) throw new InvalidDataException("Imagem indisponível ou inválida.");
                Directory.CreateDirectory(CoversDir);
                string cover = Path.Combine(CoversDir, "cover-" + provider.ToLowerInvariant() + "-" + id + ".jpg");
                await File.WriteAllBytesAsync(cover, bytes);
                game.CoverPath = cover;
                if (provider == "Steam") game.SteamAppId = id.ToString();
                SaveLibrary(); RenderLibrary(); status.Text = "Capa aplicada à biblioteca!"; window.DialogResult = true;
            }
            catch (Exception ex) { status.Text = "Falha ao baixar: " + ex.Message; }
        };
        window.ShowDialog();
    }
}
