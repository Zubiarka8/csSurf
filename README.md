# csSurf

Surf iragarpenen aplikazioa, .NET MAUI (C# + XAML) bidez eginda. Olatuen, haizearen eta mareen datuak [Open-Meteo](https://open-meteo.com/) APIetatik hartzen ditu, eta ordu/egun bakoitzeko laburpen argi bat erakusten du.

## Aurkibidea

1. [Teknologia](#teknologia)
2. [Pantailan erakutsiko dena](#pantailan-erakutsiko-dena)
3. [Hirugarrenen zerbitzuak](#hirugarrenen-zerbitzuak)
4. [APIak nola erabili](#apiak-nola-erabili)
5. [Kokapenaren fluxua](#kokapenaren-fluxua)
6. [Ikono-iturriak](#ikono-iturriak)
7. [Atribuzioak eta lizentziak](#atribuzioak-eta-lizentziak)
8. [Oharrak](#oharrak)

## Teknologia

- .NET 9 MAUI (Android, iOS, MacCatalyst, Windows)
- C# + XAML
- `HttpClient` + `System.Text.Json` APIei deitzeko
- `Microsoft.Maui.Devices.Sensors.Geolocation` GPSerako

## Pantailan erakutsiko dena

Erreferentzia gisa surf-forecast motako bi iragarpen-taula hartu ditugu: egunaren zatika (goiza / arratsaldea / gaua) edo orduka antolatuta.

| Datua                                     | Iturria                                                      |
|-------------------------------------------|--------------------------------------------------------------|
| Olatuaren altuera (m)                     | MARINE `wave_height`                                         |
| Olatuaren norabidea                       | MARINE `wave_direction`                                      |
| Periodoa (s)                              | MARINE `wave_period` / `swell_wave_period`                   |
| Swell-a (m)                               | MARINE `swell_wave_height`                                   |
| Haizea (km/h edo kt)                      | FORECAST `wind_speed_10m`, `wind_gusts_10m`                  |
| Haizearen norabidea                       | FORECAST `wind_direction_10m`                                |
| Tenperatura (°C)                          | FORECAST `temperature_2m`                                    |
| Eguraldi-ikonoa                           | FORECAST `weather_code` (WMO kodea)                          |
| Marea (m)                                 | MARINE `sea_level_height_msl`                                |
| Pleamarra / bajamarra                     | Kalkulatua: marea-serieko gorakada eta beherakada puntuak    |
| Olatuaren potentzia (kW/m)                | Kalkulatua: `0.5 × altuera² × periodoa` gutxi gorabehera     |
| Haize-egoera (offshore / cross / onshore) | Kalkulatua: haizearen norabidea vs hondartzaren orientazioa  |
| Puntuazioa (0-10)                         | Kalkulatua: altuera, periodoa eta haize-egoera erabiliz      |

Open-Meteo APIek ez dute zuzenean potentzia, haize-egoera, puntuaziorik edo marea-puntuak ematen; aplikazioak kalkulatu behar ditu.

## Hirugarrenen zerbitzuak

Zerbitzu guztiak doakoak dira eta ez dute erregistrorik edo API gakorik behar.

| Zerbitzua | Zertarako | URL | Alternatibak |
|-----------|-----------|-----|--------------|
| Open-Meteo MARINE | Olatuak, swell-a, marea | `https://marine-api.open-meteo.com/v1/marine` | Ez dago (ikus [oharra](#mareen-oharra)) |
| Open-Meteo FORECAST | Haizea, tenperatura, eguraldi-kodea | `https://api.open-meteo.com/v1/forecast` | — |
| Open-Meteo Geocoding | Lekuen bilaketa (Bilatu) | `https://geocoding-api.open-meteo.com/v1/search` | Photon, Nominatim |
| ipwho.is | Kokapena IP bidez | `https://ipwho.is/` | FreeIPAPI, GeoJS |
| MAUI `Geolocation` | Kokapena GPS bidez | Plataformaren APIa (ez da sare-deirik) | IP, bilaketa, eskuzko koordenatuak |

### Erabiliko ditugun datuak

**MARINE** (`hourly`):

- `wave_height`, `wave_direction`, `wave_period`: olatu osoa
- `swell_wave_height`, `swell_wave_direction`, `swell_wave_period`: swell-a
- `sea_level_height_msl`: marea (mareak barne, metrotan, itsas mailaren batez bestekoaren gainean)

**FORECAST** (`hourly`):

- `wind_speed_10m`, `wind_direction_10m`, `wind_gusts_10m`: haizea
- `temperature_2m`: tenperatura
- `weather_code`: eguraldi-ikonoa aukeratzeko (WMO kodea)

### Mareen oharra

10 eguneko iragarpena, ~8 km-ko bereizmena. Kostaldean zehatza izan daiteke, baina ez da nabigaziorako egokia. Erregistrorik gabeko doako alternatibarik ez dugu aurkitu (WorldTides, Stormglass eta antzekoek gakoa behar dute); datua ez badago, marea ezkutatu egiten da.

## APIak nola erabili

### 1. Olatuak, marea eta haizea (Open-Meteo)

Bi APIek parametro berdinak erabiltzen dituzte:

| Parametroa | Balioa | Oharra |
|------------|--------|--------|
| `latitude`, `longitude` | `43.41`, `-2.70` | Derrigorrezkoak |
| `hourly` | aldagaiak komaz bereizita | Ikus [datuak](#erabiliko-ditugun-datuak) |
| `timezone` | `auto` | Orduak lekuaren ordu-zonan itzultzen ditu |
| `forecast_days` | `1` | Zenbat egun eskatu (aukerakoa) |
| `wind_speed_unit` | `kn` | Soilik FORECAST; `kn` = mugak, `kmh` = km/h |

Adibideak (Mundaka):

```
https://marine-api.open-meteo.com/v1/marine?latitude=43.41&longitude=-2.70&hourly=wave_height,wave_direction,wave_period,swell_wave_height,swell_wave_period,sea_level_height_msl&timezone=auto

https://api.open-meteo.com/v1/forecast?latitude=43.41&longitude=-2.70&hourly=wind_speed_10m,wind_direction_10m,wind_gusts_10m,temperature_2m,weather_code&wind_speed_unit=kn&timezone=auto
```

Erantzuna JSON bat da. Aldagai bakoitza zerrenda bat da, eta `time` zerrendaren posizio berean dago balioa:

```json
{
  "latitude": 43.54, "longitude": -2.70, "timezone": "Europe/Madrid",
  "hourly_units": { "time": "iso8601", "wave_height": "m" },
  "hourly": {
    "time": ["2026-12-18T00:00", "2026-12-18T01:00"],
    "wave_height": [1.4, 1.5]
  }
}
```

Kontuan hartu:

- MARINE APIak koordenatuak itsasoko gelaxkarik hurbilenera mugitzen ditu (erantzuneko `latitude`/`longitude` ez dira eskatutakoak izan behar).
- Zerrendetako balioak `null` izan daitezke.
- Parametro okerrak HTTP 400 itzultzen du, JSON batean errorearekin.

C# adibidea (`System.Text.Json`):

```csharp
public record Hourly(string[] Time, double?[] WaveHeight, double?[] SeaLevelHeightMsl);
public record MarineResponse(Hourly Hourly);

static readonly HttpClient Http = new();
static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

var url = "https://marine-api.open-meteo.com/v1/marine?latitude=43.41&longitude=-2.70"
        + "&hourly=wave_height,sea_level_height_msl&timezone=auto";
var data = await Http.GetFromJsonAsync<MarineResponse>(url, Json);
```

Gomendioak: `HttpClient` bakarra aplikazio osoan, lekuko azken erantzuna cachean gorde (pantailak "cachetik hartuta / WebAPItik lortuak" adierazten du) eta ez egin eskaerarik ordu bakoitzean.

### 2. Lekuen bilaketa (Bilatu botoia)

Open-Meteo Geocoding (lehenetsia):

```
https://geocoding-api.open-meteo.com/v1/search?name=Mundaka&count=10&language=eu
```

- `name`: bilatutako izena edo posta-kodea (gutxienez 2 karaktere; 3tik aurrera aurrizki bidez bilatzen du).
- `count`: 1-100 emaitza, `language`: izenen hizkuntza, `countryCode`: herrialde-iragazkia.
- Erantzunean `results[]`: `name`, `latitude`, `longitude`, `country`, `admin1`, `admin2`, `timezone`... Emaitza hutsik badago, `results` gakoa ez dago.
- Emaitzak modalean erakusten dira ("Aukeratu lekua"); aukeratutakoaren koordenatuak iragarpen-deietan erabiltzen dira.

Alternatibak:

| Aukera | Deia | Oharra |
|--------|------|--------|
| [Photon](https://photon.komoot.io/) | `https://photon.komoot.io/api/?q=Mundaka&limit=10` | GeoJSON; erabilera handiak mugatzen dira |
| [Nominatim](https://operations.osmfoundation.org/policies/nominatim/) | `https://nominatim.openstreetmap.org/search?q=Mundaka&format=json&limit=10` | `User-Agent` identifikagarria derrigorrezkoa, 1 eskaera/segundo, autocomplete debekatuta, emaitzak cachean |

### 3. Kokapena IP bidez

```
https://ipwho.is/
```

Erantzunean `success`, `city`, `country`, `latitude` eta `longitude` daude. `success` `false` bada, hurrengo aukerara pasatu.

| Aukera | Deia | Mugak |
|--------|------|-------|
| [ipwho.is](https://ipwhois.io/documentation) (lehenetsia) | `https://ipwho.is/` | 1.000 eskaera/egun, IP bakoitzeko |
| [FreeIPAPI](https://freeipapi.com/) | `https://free.freeipapi.com/api/v1/json/` | 60 eskaera/minutu; zerbitzariak Europan |
| [GeoJS](https://www.geojs.io/docs/v1/endpoints/geo/) | `https://get.geojs.io/v1/ip/geo.json` | Ez dago zehaztuta; erabili aurretik haien baldintzak irakurri. `latitude`/`longitude` testu gisa datoz |

Baztertuak: ip-api.com (doako planak ez du HTTPS eta erabilera ez-komertziala bakarrik), ipinfo.io (tokena behar du eta doako planak herrialdea bakarrik ematen du).

IP bidezko kokapena gutxi gorabeherakoa da (hiria), eta VPNekin edo datu mugikorrekin oker egon daiteke. Erabiltzailearen IPa hirugarren bati bidaltzen zaio.

### 4. Kokapena GPS bidez (Nire kokapena)

```csharp
var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
Location? location = await Geolocation.Default.GetLocationAsync(request);
```

Baimenak:

| Plataforma | Behar dena |
|------------|------------|
| Android | `ACCESS_COARSE_LOCATION` eta `ACCESS_FINE_LOCATION` `AndroidManifest.xml`-n |
| iOS / MacCatalyst | `NSLocationWhenInUseUsageDescription` `Info.plist`-ean |
| MacCatalyst | Gainera, `com.apple.security.personal-information.location` `Entitlements.plist`-ean |
| Windows | Ez da ezer behar |

`GetLocationAsync` `null` itzul dezake, eta `FeatureNotSupportedException`, `FeatureNotEnabledException` edo `PermissionException` bota dezake. Kasu guztietan, hurrengo aukerara pasatu.

## Kokapenaren fluxua

Lehenengoak huts egiten badu, hurrengoa erabili:

```
1. GPS (MAUI Geolocation)
      ↓ baimena ukatuta / null / ez dago
2. IP bidezko kokapena (ipwho.is → FreeIPAPI → GeoJS)
      ↓ huts egin du
3. Lekuen bilaketa (Open-Meteo Geocoding → Photon → Nominatim)
      ↓ erabiltzaileak ez du aukeratu
4. Eskuzko koordenatuak edo gordetako lehenetsitako lekua
```

Aukeratutako lekuaren koordenatuekin MARINE eta FORECAST APIei deitzen zaie.

## Ikono-iturriak

Doakoak, kode irekikoak eta lizentzia-arazorik gabekoak (erabilera komertzialean ere). Erabili aurretik, egiaztatu lizentzia-testua iturri ofizialean.

| Iturria | Lizentzia | Oharra |
|---------|-----------|--------|
| [Material Symbols](https://fonts.google.com/icons) (Google) | Apache 2.0 | Ikono asko, MAUI-rekin ondo doa |
| [Bootstrap Icons](https://icons.getbootstrap.com/) | MIT | SVG eta font formatuan |
| [Lucide](https://lucide.dev/) | ISC | Feather-en jarraitzailea, estilo garbia |
| [Tabler Icons](https://tabler.io/icons) | MIT | 5.000 ikono baino gehiago |
| [Phosphor Icons](https://phosphoricons.com/) | MIT | Hainbat pisu (thin, bold, duotone...) |
| [Remix Icon](https://remixicon.com/) | Apache 2.0 | Ikono-multzo osoa |
| [Ionicons](https://ionic.io/ionicons) | MIT | Aplikazio mugikorretarako pentsatua |
| [Weather Icons](https://erikflowers.github.io/weather-icons/) (Erik Flowers) | SIL OFL 1.1 (fontua), MIT (kodea) | Eguraldia, haizea, olatuak eta ilargi-faseak |
| [Font Awesome Free](https://fontawesome.com/license/free) | CC BY 4.0 (ikonoak), SIL OFL 1.1 (fontak), MIT (kodea) | Atribuzioa eskatzen du |

Kontuan hartu:

- **MIT / ISC / Apache 2.0**: lizentzia-oharra gorde behar da; ez da beste ezer behar.
- **SIL OFL**: fontua askatasunez erabil daiteke, baina ezin da berez saldu.
- **CC BY 4.0**: egilearen aipamena jarri behar da (adibidez, [Atribuzioak](#atribuzioak-eta-lizentziak) atalean).
- Ez erabili ikonorik lizentzia argirik gabeko webguneetatik.

## Atribuzioak eta lizentziak

- Open-Meteo: iturria aipatu behar da (CC BY 4.0). Mareen datuetarako dokumentazioak "E.U. Copernicus Marine Service Information" aipatzea eskatzen du.
- Geocoding: GeoNames datuak (Open-Meteo bidez).
- Photon eta Nominatim erabiliz gero: © OpenStreetMap contributors (ODbL).
- Ikonoak: Font Awesome Free erabiliz gero, CC BY 4.0 atribuzioa.

## Oharrak

- Open-Meteo doakoa da erabilera ez-komertzialerako; mugak eta baldintzak [hemen](https://open-meteo.com/en/terms) daude.
- Ez da API gakorik behar.
