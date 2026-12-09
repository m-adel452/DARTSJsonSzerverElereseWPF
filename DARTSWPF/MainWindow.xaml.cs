using System;
using System.Collections.Generic;
using System.Diagnostics; 
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace DARTSWPF 
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window 
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        public MainWindow()
        {
            InitializeComponent();
        }

        private void PlayersListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PlayersListBox.SelectedItem is DartsPlayer selectedPlayer)
            {
                NameTextBox.Text = selectedPlayer.Name;
                BirthDateTextBox.Text = selectedPlayer.BirthDate;
                WorldChWonTextBox.Text = selectedPlayer.WorldChWon.ToString();
                ProfileUrlTextBox.Text = selectedPlayer.ProfileUrl;
                ImageUrlTextBox.Text = selectedPlayer.ImageUrl;
                if(!string.IsNullOrEmpty(selectedPlayer.ImageUrl))
                {
                    try
                    {
                        PlayerImage.Source = new BitmapImage(new Uri(selectedPlayer.ImageUrl));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Hiba a kép betöltésekor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                        PlayerImage.Source = null;
                    }
                }
                else
                {
                    PlayerImage.Source = null;
                }
            }
        }

        // DARTS ADATOK BETÖLTÉSE ASZINKRON MÓDBAN
        private async Task LoadDartsDataAsync()
        {
            const string url = "https://darts.sulla.hu/darts";
            try
            {
                var players = await _httpClient.GetFromJsonAsync<List<DartsPlayer>>(url);
                PlayersListBox.ItemsSource = players;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hiba az adatok lekérésekor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void FeltoltesDarts_Click(object sender, RoutedEventArgs e)
        {
            await LoadDartsDataAsync();
        }

        //ÚJ JÁTEKOS HOZZÁADÁSA ASZINKRON MÓDON:
        private async Task AddNewPlayerAsync()
        {
            if(string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Kérlek add meg a játékos nevét!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(WorldChWonTextBox.Text, out int worldChWon))
            {
                MessageBox.Show("A világbajnoki címek számához egész számot írj!", "Hibás formátum", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            const string url = "https://darts.sulla.hu/darts";
            // Új játékos összeállítása
            var newPlayer = new DartsPlayer
            {
                Name = NameTextBox.Text.Trim(),
                BirthDate = BirthDateTextBox.Text.Trim(),
                WorldChWon = worldChWon,
                ProfileUrl = ProfileUrlTextBox.Text.Trim(),
                ImageUrl = ImageUrlTextBox.Text.Trim()
            };
            try
            {
                // Elküldi az objektumot JSON-ként a szervernek
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync(url, newPlayer);
                // Ellenőrizzük, hogy a szerver elfogadta-e (200 OK vagy 201 Created)
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Új dartsos sikeresen hozzáadva!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                    NameTextBox.Clear();
                    BirthDateTextBox.Clear();
                    WorldChWonTextBox.Clear();
                    ProfileUrlTextBox.Clear();
                    ImageUrlTextBox.Clear();
                    // Frissítjük a listát, hogy megjelenjen az új elem is
                    await LoadDartsDataAsync();
                }
                else
                {
                    // Ha a szerver valamilyen hibakóddal (pl. 400, 405, 500) utasítja el
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Szerver hiba ({response.StatusCode}): {errorDetails}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hálózati hiba: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UjDarts_Click(object sender, RoutedEventArgs e)
        {
            // Új játékos hozzáadása szinkron módon
            _ = AddNewPlayerAsync();
        }

        // JÁTÉKOS MÓDOSTÁSA ASZINKRON MÓDBAN
        private async Task UpdatePlayerAsync(DartsPlayer playerToUpdate)
        {
            string url = $"https://darts.sulla.hu/darts/{playerToUpdate.Id}";
            try
            {
                HttpResponseMessage response = await _httpClient.PutAsJsonAsync(url, playerToUpdate);
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Dartsos sikeresen módositva!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadDartsDataAsync();
                }
                else
                {
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Szerver hiba({response.StatusCode}):{errorDetails}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hálozati hiba: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ModositotDarts_Click(object sender, RoutedEventArgs e) 
        {
            if(PlayersListBox.SelectedItem is DartsPlayer selectedPalyer)
            {
                if(string.IsNullOrWhiteSpace(NameTextBox.Text))
                {
                    MessageBox.Show("A név mező nem lehet üres!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if(!int.TryParse(WorldChWonTextBox.Text, out int worldChWon))
                {
                    MessageBox.Show("A világbajnoki címek számához egész számot írj!", "Hibás formátum", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                selectedPalyer.Name = NameTextBox.Text.Trim();
                selectedPalyer.BirthDate = BirthDateTextBox.Text.Trim();
                selectedPalyer.WorldChWon = worldChWon;
                selectedPalyer.ProfileUrl = ProfileUrlTextBox.Text.Trim();
                selectedPalyer.ImageUrl = ImageUrlTextBox.Text.Trim();
                _ = UpdatePlayerAsync(selectedPalyer);
            }
            else
            {
                MessageBox.Show("Kérlek válassz ki egy játékost a modositáshoz!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // JÁTÉKOSOK TÖRLÉSE ASZINKRON MÓDBAN
        private async Task DeletePlayerAsnyc(int id)
        {
            string url = $"https://darts.sulla.hu/darts/{id}";
            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Dartsos sikeresen törölve!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                    PlayerImage.Source = null;
                    NameTextBox.Clear();
                    BirthDateTextBox.Clear();
                    WorldChWonTextBox.Clear();
                    ProfileUrlTextBox.Clear();
                    ImageUrlTextBox.Clear();
                    await LoadDartsDataAsync();
                }
                else
                {
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Szerver hiba({response.StatusCode}),{errorDetails}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show($"Hálózati hiba!,{ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void TorlesDarts_Click(object sender, RoutedEventArgs e)
        {
            if (PlayersListBox.SelectedItem is DartsPlayer selectedPlayer)
            {
                _ = DeletePlayerAsnyc(selectedPlayer.Id);
            }
            else
            {
                MessageBox.Show("Kérlek válassz ki egy játékost a törléshez!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Link megnyitása az alapértelmezett böngészőben (.NET Core / .NET 5+ kompatibilis)
        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}