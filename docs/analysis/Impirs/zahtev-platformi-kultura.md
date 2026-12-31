# Zahtev platformskom timu: decimalni brojevi iz forme zavise od regionalnih podešavanja servera

Vrsta zahteva: izmena zajedničkog koda (`Host.Api`), po `docs/protocols/zahtevi-platformskom-timu.md`.

## Potreba

Kada se server pokrene na računaru sa srpskim regionalnim podešavanjima, **ne mogu da se sačuvaju forme sa koordinatama**. Primeri su ključna tačka ture i izazov lokacije.

- Sa `npm start` i `dotnet run` na takvom računaru, dodavanje i izmena ključne tačke kroz aplikaciju vraća 400.
- Isto važi za kreiranje izazova lokacije i potrage, uz poruku „Koordinate lokacije nisu važeće.“
- Lokalno pada 7 integracionih testova, a na CI-u prolaze:
  - `KeyPointAuthoringCommandTests`: 3 testa
  - `LocationChallengeCommandTests` i `TreasureHuntAuthoringCommandTests`: 4 testa

Pogađa svakog člana tima čiji macOS ili Windows ima region Srbija, a to je verovatno većina tima. U Docker-u i na CI-u se ne vidi.

## Uzrok

ASP.NET Core vrednosti iz forme (`[FromForm]`) pretvara u `double` po **kulturi procesa**. Vrednosti iz putanje, upita i JSON tela se, nasuprot tome, uvek čitaju invarijantno.

| Okruženje | `CultureInfo.CurrentCulture` | `"45.25"` → `double` |
|---|---|---|
| macOS, region Srbija (`AppleLocale = en_US@rg=rszzzz`) | `en-RS`, decimalni zarez | greška u formatu |
| `LANG=en_US.UTF-8`, CI (Ubuntu), Docker (`aspnet:10.0`) | `en-US` / invarijantna | `45.25` |

Klijent uvek šalje tačku, jer `String(broj)` u JavaScript-u ne zavisi od jezika. Primeri su `frontend/src/app/modules/exploration/tour-authoring/tour-authoring.ts:290` i `treasure-hunt-authoring.ts`. Ostatak servera već svuda izričito formatira sa `CultureInfo.InvariantCulture`: `MailPreviewService`, `AzureSpeechSynthesizer`, `JobExecutionService`, `DuelOpening`. Server, dakle, već pretpostavlja invarijantnu kulturu, a samo vezivanje forme od toga odstupa.

Pogođene krajnje tačke:

- `Exploration.Api/KeyPointAuthoringController.cs`, `Add` i `Update`: `Latitude`, `Longitude`, `TourLengthInKm`
- `Games.Api/LocationChallengeAuthoringController.cs`, `Create`: početne koordinate i koordinate skrivenih tačaka
- `Games.Api/TreasureHuntAuthoringController.cs`, `Create` i `Edit`
- `Exploration.Api/NarrationAuthoringController.cs`, `AddTake`: trenutno šalje samo cele brojeve i logičke vrednosti, ali je izložena istom riziku

## Predlog ispravke

Postaviti invarijantnu kulturu za ceo proces, na početku `backend/Host.Api/Program.cs`:

```cs
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
```

Proveru sam uradio privremenom izmenom, koju sam posle vratio. Na računaru sa regionom Srbija, bez `LANG` zaobilaznice, sva tri test skupa prolaze: 27 od 27 testova u Exploration-u i 24 od 24 u Games-u.

Zašto ovaj predlog:

- **Dva reda, bez nove klase i bez novog koncepta.** Server se ponaša isto na svakom računaru, kao što se već ponaša u Docker-u i na CI-u.
- **Ne menja ništa što danas radi**, jer sva postojeća formatiranja već izričito koriste invarijantnu kulturu.
- **Važi i za testove**, jer `ExplorerApiFactory` pokreće isti `Program.cs`.

Odbačene alternative:

- **`UseRequestLocalization` sa jednom invarijantnom kulturom:** isti efekat po zahtevu, ali uvodi middleware i opcije koje projektu za sada ne trebaju.
- **Zamena `FormValueProviderFactory` fabrikom koja koristi `InvariantCulture`:** najuža izmena, jer dira samo forme, ali traži novu klasu u platformi za problem koji rešavaju dva reda.
- **`<InvariantGlobalization>true</InvariantGlobalization>` u `.csproj`:** isključuje ICU za ceo proces, pa menja i poređenje i sortiranje teksta. Preširoko je.

## Do odluke

Testovi se lokalno pokreću uz `LANG=en_US.UTF-8 LC_ALL=en_US.UTF-8 dotnet test`. Isto važi za ručno isprobavanje forme sa koordinatama uz `dotnet run`.
