# csSurf

Surf iragarpenen aplikazioa, .NET MAUI (C# + XAML) bidez eginda. Olatuen eta haizearen datuak [Open-Meteo](https://open-meteo.com/) APIetatik hartzen ditu, eta ordu/egun bakoitzeko laburpen argi bat erakusten du.

## APIak

| Izena    | URL                                       | Zertarako                         |
|----------|-------------------------------------------|-----------------------------------|
| MARINE   | `https://marine-api.open-meteo.com/v1/marine` | Olatuak eta swell-a           |
| FORECAST | `https://api.open-meteo.com/v1/forecast`  | Haizea eta tenperatura            |

Bi APIek `latitude` eta `longitude` parametroak behar dituzte, eta `hourly` parametroan eskatutako aldagaiak itzultzen dituzte.

### Erabiliko ditugun datuak

**MARINE** (`hourly`):

- `wave_height`, `wave_direction`, `wave_period`: olatu osoa
- `swell_wave_height`, `swell_wave_direction`, `swell_wave_period`: swell-a
- `sea_level_height_msl`: itsas maila (mareak kalkulatzeko)

**FORECAST** (`hourly`):

- `wind_speed_10m`, `wind_direction_10m`, `wind_gusts_10m`: haizea
- `temperature_2m`: tenperatura
- `precipitation`, `weather_code`: eguraldi-ikonoak (oskarbi, lainotuta, euria, elurra...)

**GEOCODING** (`https://geocoding-api.open-meteo.com/v1/search?name=...`): leku-izen batetik koordenatuak lortzeko.

Adibidea:

```
https://marine-api.open-meteo.com/v1/marine?latitude=43.37&longitude=-2.5&hourly=wave_height,wave_direction,wave_period,swell_wave_height,swell_wave_period&timezone=auto

https://api.open-meteo.com/v1/forecast?latitude=43.37&longitude=-2.5&hourly=wind_speed_10m,wind_direction_10m,wind_gusts_10m,temperature_2m&wind_speed_unit=kn&timezone=auto
```

## Pantailan erakutsiko dena

Erreferentzia gisa surf-forecast motako bi iragarpen-taula hartu ditugu: egunaren zatika (goiza / arratsaldea / gaua) edo orduka antolatuta.

| Datua                   | Iturria                                              |
|-------------------------|------------------------------------------------------|
| Olatuaren altuera (m)   | MARINE `wave_height`                                 |
| Olatuaren norabidea     | MARINE `wave_direction`                              |
| Periodoa (s)            | MARINE `wave_period` / `swell_wave_period`           |
| Haizea (km/h edo kt)    | FORECAST `wind_speed_10m`, `wind_gusts_10m`          |
| Haizearen norabidea     | FORECAST `wind_direction_10m`                        |
| Tenperatura (°C)        | FORECAST `temperature_2m`                            |
| Olatuaren potentzia (kW/m) | Kalkulatua: `0.5 × altuera² × periodoa` gutxi gorabehera |
| Haize-egoera (offshore / cross / onshore) | Kalkulatua: haizearen norabidea vs hondartzaren orientazioa |
| Puntuazioa (0-10)       | Kalkulatua: altuera, periodoa eta haize-egoera erabiliz |

Open-Meteo APIek ez dute zuzenean potentzia, haize-egoera edo puntuaziorik ematen; aplikazioak kalkulatu behar ditu. Mareak MARINE APIaren `sea_level_height_msl` aldagaitik kalkulatzen dira: itsas mailaren kurbaren maximo lokalak itsasgorak dira eta minimoak itsasbeherak (ordu zehatzagoa lortzeko parabola bidezko interpolazioarekin).

## Eskakizunak eta non dauden

| Maila | Eskakizuna | Non |
|-------|------------|-----|
| Oinarrizkoa | Zein lekuren informazioa den argi erakutsi | Goiburua (`lblLekua`, herrialdea eta koordenatuak) |
| Oinarrizkoa | Lekua izenez edo koordenatuz eman | Bilatzailea (`OnBilatuClicked`) + "📍 Nire kokapena" |
| Oinarrizkoa | Defektuzko kokapena, lehenbizi ikusten dena | ⭐ Lehenetsi botoia, `Preferences`-en gordeta |
| Oinarrizkoa | Uneko itsas egoera | "Uneko itsas egoera" txartela |
| Oinarrizkoa | Orduz ordu zer datorren | Orduz orduko taula (`cvOrduak`) |
| Oinarrizkoa | Datozen egunetako mareak | "Datozen egunetako mareak" (`cvMareak`) |
| Oinarrizkoa | Leku berria begiratu, aurrekoak gorde | Ezkerreko zerrenda (`listaKokapenak`) |
| Oinarrizkoa | Olatua, swell-a, periodoa, haizea (norabidea eta indarra) | Txartela + taula (gezi biratuak) |
| Oinarrizkoa | Grafikoa Canvas gainean marraztuta | `Grafikoak/IragarpenGrafikoa.cs` (`IDrawable` + `GraphicsView`) |
| Ertaina | Itsasgora eta itsasbehera | Grafikoan ▲/▼ + egunetako txartelak + "hurrengo marea" |
| Ertaina | Parametroak koloreekin | `Laguntzaileak/KoloreEskala.cs` |
| Ertaina | Ikonoak: lainotuta, euria, elurra, haizetsu | `OrdukoDatua.Ikonoa` (WMO `weather_code` + haizea) |
| Aurreratua | Cache sistema | `EguraldiaService` (memoria + diskoa, 30 min) |

## Proiektuaren egitura

```
csSurf/
├── Models/          Kokapena, OrdukoDatua, Marea (MareaGertaera, EgunekoMarea), Iragarpena
├── Services/        EguraldiaService (WebAPI deiak, JSON analisia, mareak, cachea)
├── Grafikoak/       IragarpenGrafikoa (Canvas marrazkia)
├── Laguntzaileak/   KoloreEskala (parametroen koloreak)
├── MainPage.xaml    Interfazea (Master-Detail + overlay modala)
└── paketatu.bat     Windows-erako .exe sortzeko scripta
```

## Paketatzea (.exe Windows-erako)

Proiektua `WindowsPackageType=None` moduan dago (paketerik gabeko aplikazioa), beraz `.exe` arrunt bat sortzen da, MSIX instalatzailerik gabe.

**Aukera 1: scripta.** Proiektuaren karpetan `paketatu.bat` exekutatu (klik bikoitza). Emaitza:

- `publish\csSurf-win-x64\csSurf.exe`: exekutagarria
- `publish\csSurf-win-x64.zip`: karpeta osoa, entregatzeko

**Aukera 2: eskuz** (Visual Studio-ko *Developer PowerShell*-ean, `.csproj` dagoen karpetan):

```
dotnet publish csSurf.csproj -f net9.0-windows10.0.19041.0 -c Release -r win-x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -o publish\csSurf-win-x64
```

Oharrak:

- `.exe`-ak karpetako gainerako DLLekin batera funtzionatzen du: karpeta osoa (edo zip-a) entregatu behar da, ez `.exe` bakarrik.
- *Self-contained* denez, .NET eta Windows App SDK barnean doaz: beste ordenagailu batean ez da ezer instalatu behar.
- `publish/` karpeta `.gitignore`-an dago, ez da repora igotzen.

## Teknologia

- .NET 9 MAUI (Android, iOS, MacCatalyst, Windows)
- C# + XAML
- `HttpClient` + `System.Text.Json` APIei deitzeko

## Oharrak

- Open-Meteo doakoa da erabilera ez-komertzialerako; mugak eta baldintzak [hemen](https://open-meteo.com/en/terms) daude.
- Ez da API gakorik behar.
