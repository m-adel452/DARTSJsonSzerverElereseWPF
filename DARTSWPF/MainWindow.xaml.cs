using System;
using System.Collections.Generic;
using System.Diagnostics; // Külső folyamatok (pl. böngésző) indításához szükséges névtér
using System.Net.Http; // HTTP kérések (GET, POST, PUT, DELETE) küldéséhez
using System.Net.Http.Json; // JSON adatok automatikus szerializálásához és deszerializálásához
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;// WPF alapvető ablak- és üzenetkezelő osztályai
using System.Windows.Controls;// UI vezérlők (ListBox, TextBox, Button) kezelése
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;// Képek betöltéséhez és megjelenítéséhez (BitmapImage)
using System.Windows.Navigation;// Hivatkozások (Hyperlink) kezeléséhez
using System.Windows.Shapes;

namespace DARTSWPF 
{
    /// <summary>
    /// A főablak logikája: a darts játékosok adatainak lekérése, megjelenítése és CRUD műveletek kezelése
    /// </summary>
    public partial class MainWindow : Window
    {
        // Statikus HttpClient példány: elkerüljük vele a hálózati portok kimerülését(socket exhaustion)
        private static readonly HttpClient _httpClient = new HttpClient();
        // A főablak konstruktora
        public MainWindow() 
        {
            // Betölti és felépíti a XAML-ben definiált vizuális elemeket
            InitializeComponent();
        }

        // Ha a felhasználó kiválaszt egy játékost a listából, betöltjük az adatait a mezőkbe és a képét
        private void PlayersListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Típusellenőrzés (pattern matching): megnézzük, hogy a kijelölt elem valóban DartsPlayer típusú-e
            if (PlayersListBox.SelectedItem is DartsPlayer selectedPlayer)
            {
                // Kiválasztott játékos adatainak megjelenítése a beviteli mezőkben
                NameTextBox.Text = selectedPlayer.Name;
                BirthDateTextBox.Text = selectedPlayer.BirthDate;
                // Az int értéket stringgé alakítjuk a TextBox-hoz
                WorldChWonTextBox.Text = selectedPlayer.WorldChWon.ToString();
                ProfileUrlTextBox.Text = selectedPlayer.ProfileUrl;
                ImageUrlTextBox.Text = selectedPlayer.ImageUrl;
                // Kép betöltése, ha van megadva érvényes URL
                if (!string.IsNullOrEmpty(selectedPlayer.ImageUrl))
                {
                    try
                    {
                        // Új BitmapImage létrehozása a megadott webcímről és megjelenítése az Image vezérlőben
                        PlayerImage.Source = new BitmapImage(new Uri(selectedPlayer.ImageUrl));
                    }
                    catch (Exception ex)
                    {
                        // Hibás vagy nem létező kép URL esetén figyelmeztetünk és töröljük az előző képet
                        MessageBox.Show($"Hiba a kép betöltésekor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
                        // Töröljük az előzőleg megjelenített képet
                        PlayerImage.Source = null;
                    }
                }
                else
                {
                    // Ha nincs megadva kép URL, üresen hagyjuk a képkeretet
                    PlayerImage.Source = null;
                }
            }
        }

        // DARTS ADATOK BETÖLTÉSE ASZINKRON MÓDBAN
        private async Task LoadDartsDataAsync()
        {
            // Az API végpont címe
            const string url = "https://darts.sulla.hu/darts";
            try
            {
                // A szerverről érkező JSON tömböt közvetlenül DartsPlayer listává alakítjuk
                var players = await _httpClient.GetFromJsonAsync<List<DartsPlayer>>(url);
                // A kapott lista összekötése a felületen lévő ListBox-szal (ItemsSource)
                PlayersListBox.ItemsSource = players;
            }
            catch (Exception ex)
            {
                // Hálózati vagy JSON feldolgozási hiba esetén tájékoztatjuk a felhasználót
                MessageBox.Show($"Hiba az adatok lekérésekor: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Betöltés gomb eseménykezelője
        private async void FeltoltesDarts_Click(object sender, RoutedEventArgs e)
        {
            // Megvárjuk az adatok aszinkron betöltését
            await LoadDartsDataAsync();
        }

        //ÚJ JÁTEKOS HOZZÁADÁSA ASZINKRON MÓDON:
        private async Task AddNewPlayerAsync()
        {
            // Bemeneti adatok ellenőrzése (validáció): üres név és hibás számformátum kiszűrése
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Kérlek add meg a játékos nevét!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                // Megszakítjuk a futást, nem küldünk hibás kérést a szervernek
                return;
            }
            // Validáció: ellenőrizzük, hogy a világbajnoki címek mezőbe valóban egész számot írt-e a felhasználó
            if (!int.TryParse(WorldChWonTextBox.Text, out int worldChWon))
            {
                MessageBox.Show("A világbajnoki címek számához egész számot írj!", "Hibás formátum", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            // A POST végpont címe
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
                    // Sikeres mentés után ürítjük a beviteli mezőket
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
                // Hálózati kapcsolat megszakadása vagy időtúllépés kezelése
                MessageBox.Show($"Hálózati hiba: {ex.Message}", "Hiba", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Hozzáadás gomb eseménykezelője
        private void UjDarts_Click(object sender, RoutedEventArgs e)
        {
            // Új játékos hozzáadása szinkron módon
            _ = AddNewPlayerAsync();
        }

        // JÁTÉKOS MÓDOSTÁSA ASZINKRON MÓDBAN
        private async Task UpdatePlayerAsync(DartsPlayer playerToUpdate)
        {
            // Az adott játékos egyedi végpontjának összeállítása az ID alapján
            string url = $"https://darts.sulla.hu/darts/{playerToUpdate.Id}";
            try
            {
                // A frissített objektum elküldése JSON formátumban PUT kéréssel
                HttpResponseMessage response = await _httpClient.PutAsJsonAsync(url, playerToUpdate);
                // Státuszkód ellenőrzése
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Dartsos sikeresen módositva!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                    // Lista frissítése a módosított adatokkal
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

        // Módosítás gomb eseménykezelője
        private void ModositotDarts_Click(object sender, RoutedEventArgs e) 
        {
            // Ellenőrizzük, hogy van-e kiválasztott elem a listában (NullReferenceException elkerülése)
            if (PlayersListBox.SelectedItem is DartsPlayer selectedPalyer)
            {
                // Módosítás előtti adatvalidáció
                if (string.IsNullOrWhiteSpace(NameTextBox.Text))
                {
                    MessageBox.Show("A név mező nem lehet üres!", "Hiányzó adat", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // Validáció: a világbajnoki címek számának ellenőrzése
                if (!int.TryParse(WorldChWonTextBox.Text, out int worldChWon))
                {
                    MessageBox.Show("A világbajnoki címek számához egész számot írj!", "Hibás formátum", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                // A kiválasztott objektum tulajdonságainak frissítése a TextBox-okból
                selectedPalyer.Name = NameTextBox.Text.Trim();
                selectedPalyer.BirthDate = BirthDateTextBox.Text.Trim();
                selectedPalyer.WorldChWon = worldChWon;
                selectedPalyer.ProfileUrl = ProfileUrlTextBox.Text.Trim();
                selectedPalyer.ImageUrl = ImageUrlTextBox.Text.Trim();
                // Aszinkron frissítés indítása a módosított objektummal
                _ = UpdatePlayerAsync(selectedPalyer);
            }
            else
            {
                // Figyelmeztetés, ha kijelölés nélkül kattintottak a módosításra
                MessageBox.Show("Kérlek válassz ki egy játékost a modositáshoz!", "Figyelmeztetés", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // JÁTÉKOSOK TÖRLÉSE ASZINKRON MÓDBAN
        private async Task DeletePlayerAsnyc(int id)
        {
            // A törlendő rekord végpontjának összeállítása az ID-val
            string url = $"https://darts.sulla.hu/darts/{id}";
            try
            {
                // Aszinkron DELETE kérés küldése a szervernek
                HttpResponseMessage response = await _httpClient.DeleteAsync(url);
                // Sikeres törlés ellenőrzése
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Dartsos sikeresen törölve!", "Siker", MessageBoxButton.OK, MessageBoxImage.Information);
                    // Törlés után alaphelyzetbe állítjuk a képet és a beviteli mezőket
                    PlayerImage.Source = null;
                    NameTextBox.Clear();
                    BirthDateTextBox.Clear();
                    WorldChWonTextBox.Clear();
                    ProfileUrlTextBox.Clear();
                    ImageUrlTextBox.Clear();
                    // Lista frissítése, hogy a törölt elem eltűnjön a felületről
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
        // Törlés gomb eseménykezelője
        private void TorlesDarts_Click(object sender, RoutedEventArgs e)
        {
            // Ellenőrizzük, hogy ki van-e jelölve játékos a törléshez
            if (PlayersListBox.SelectedItem is DartsPlayer selectedPlayer)
            {
                // Átadjuk a kijelölt játékos ID-ját a törlő metódusnak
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