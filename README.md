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

**FORECAST** (`hourly`):

- `wind_speed_10m`, `wind_direction_10m`, `wind_gusts_10m`: haizea
- `temperature_2m`: tenperatura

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

Open-Meteo APIek ez dute zuzenean potentzia, haize-egoera edo puntuaziorik ematen; aplikazioak kalkulatu behar ditu. Mareak ez dira kontuan hartu bi APIekin (ez dago zehaztuta aplikazioaren lehen bertsiorako).

## Teknologia

- .NET 9 MAUI (Android, iOS, MacCatalyst, Windows)
- C# + XAML
- `HttpClient` + `System.Text.Json` APIei deitzeko

## Oharrak

- Open-Meteo doakoa da erabilera ez-komertzialerako; mugak eta baldintzak [hemen](https://open-meteo.com/en/terms) daude.
- Ez da API gakorik behar.
