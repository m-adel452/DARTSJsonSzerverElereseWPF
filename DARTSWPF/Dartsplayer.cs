using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
// JSON adatok kezeléséhez szükséges névtér
using System.Text.Json.Serialization; 
using System.Threading.Tasks;

namespace DARTSWPF 
{
    // Modell osztály az API-ból érkező adatok kezeléséhez
    public class DartsPlayer 
    {
        // Összeköti a JSON mező nevét az osztály ID tulajdonságával
        [JsonPropertyName("id")]
        // A játékos egyedi azonositója properti létrehozása
        public int Id { get; set; }

        [JsonPropertyName("name")]
        // Játékos neve (üres string kezdőértékkel a null érték elkerülésére)
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("birth_date")]
        // Születési dátum szöveges formátumban
        public string BirthDate { get; set; } = string.Empty;

        [JsonPropertyName("world_ch_won")]
        // Megnyert világbajnoki cimek száma
        public int WorldChWon { get; set; }

        [JsonPropertyName("profile_url")]
        // URL profil linkje
        public string ProfileUrl { get; set; } = string.Empty;

        [JsonPropertyName("image_url")]
        // Játékos képének az URL-je
        public string ImageUrl { get; set; } = string.Empty;
    }
}