# Kontrolisane izmene praga za skrivenu tačku

Ovo su izdvojene komande i rezultati iz [razgovora o kvalitetu testova](analiza-kvaliteta-testova.md). Privremene izmene praga i operatora rađene su u zasebnoj kopiji. [Zakrpom sa završnim rešenjem](granica-skrivene-tacke.patch) sačuvane su lokalne izmene koje uvode opcioni prag i dodaju granične slučajeve.

## 1. Provera postojećih testova

Polazni kod za analizu je na commitu `8a03a90`. U privremenoj kopiji promenjena je konstanta `DiscoveryDistanceInMeters` u `TreasureHuntAttempt.cs` sa 20 na 30. Iz korena kopije pokrenut je sledeći filter:

```powershell
dotnet test backend/Modules/Games/Games.Tests/Games.Tests.csproj --configuration Release --filter 'FullyQualifiedName~TreasureHuntAttemptTests|FullyQualifiedName~TreasureHuntPlayingCommandTests'
```

Prošlo je svih 36 testova. Pri kontrolnoj vrednosti od 2.000 m postojeći integracioni test `Point_found_too_far_away_is_rejected_and_the_hunt_stays_in_progress` pao je na očekivanom HTTP statusu `400`, jer je dobio `204`. Integracioni testovi zahtevaju lokalnu PostgreSQL testnu bazu prema podešavanjima repozitorijuma. Kontrolna provera je ponovljena sa zasebnom testnom bazom nakon što je prethodno pokretanje isteklo pri kreiranju baze.

## 2. Privremeni test sa igračem na 25 m

Dodat je jedinični test `Player_twenty_five_meters_away_cannot_find_the_hidden_point` sa igračem udaljenim oko 25 m. Pri pragu od 20 m grupa `Games.Tests.Unit.TreasureHuntAttempts` imala je 19 prolaza. Pri pragu od 30 m ciljani test pao je na proveri `DomainException`, jer izuzetak nije bačen. Kad je prag vraćen na 20 m, svih 19 testova je ponovo prošlo. Ovaj test je kasnije zamenjen parametrizovanim testom.

## 3. Provera završnog rešenja

Kada je završna zakrpa već primenjena na polazni kod, šest parametrizovanih slučajeva može se pokrenuti ovako:

```powershell
dotnet test backend/Modules/Games/Games.Tests/Games.Tests.csproj --configuration Release --filter 'FullyQualifiedName~Hidden_point_is_found_only_within_the_discovery_distance'
```

| Prag | Prolaz ispod praga | Prolaz na pragu | Odbijanje iznad praga |
|---|---|---|---|
| 20 m | 19 m | 20 m | 21 m |
| 30 m | 29 m | 30 m | 31 m |

U privremenoj kopiji, zamena operatora `>` sa `>=` u uslovu `point.Location().DistanceTo(position) > discoveryDistanceInMeters` dala je četiri prolaza i dva pada, tačno za udaljenosti 20 m uz prag 20 m i 30 m uz prag 30 m. To potvrđuje da testovi razlikuju uključivu od isključive granice. Integracioni test odbija udaljenost od oko 21 m kada se pozove kroz HTTP sa podrazumevanim pragom.

Kompletan projekat `Games.Tests` na završnom kodu imao je **409 prolaza, 0 padova, 0 preskočenih testova**.
