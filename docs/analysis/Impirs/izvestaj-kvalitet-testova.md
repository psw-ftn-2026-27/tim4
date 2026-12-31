# Analiza kvaliteta automatskih testova: Exploration, Games, Payment

- Datum: 2026-12-31
- Grana: `development` (commit `1719fc8`)
- Pitanje: da li testovi stvarno štite od regresija ili samo podižu pokrivenost koda?

## Zaključak

Testovi u uzorku **stvarno štite od regresija**: nisu tu samo da podignu pokrivenost. Od 14 namerno unetih grešaka testovi su uhvatili 11.
Sve tri greške koje su prošle neprimećeno imaju isti oblik: **pomerena granica** pravila (`<` naspram `<=`, prag za 1 ili ×2).
Testovi odbijanja koriste vrednosti daleko od granice, pa proveravaju *da* pravilo postoji, ali ne i *gde tačno* važi.

Usput su nađena dva problema van samih provera: testovi zavise od regionalnih podešavanja računara, a ceo skup testova je spor.

## Obim i metod

- **Moduli:** Exploration (577 testova), Games (349), Payment (366). Otprilike pola su jedinični testovi, a pola integracioni.
- **Uzorak:** agregati `Tour`, `TourExecution`, `Duel`, `TreasureHuntAttempt`, `ShoppingCart`, `Wallet`, `GiftCard` i domenski servis `Purchasing`. Slučajevi korišćenja: `TourAuthoring`, `DuelPlaying`, `CartCheckout`.
- **Koraci:**
  1. Statički sken provera svih test metoda u tri modula (skripta u `skripte/`).
  2. Ručni pregled scenarija za izabrane agregate i slučajeve korišćenja.
  3. Ručno mutaciono testiranje: 14 namernih grešaka. Posle svake je pokrenut ceo test projekat modula.

Kriterijumi su četiri ocene kvaliteta testa i mapa testiranja iz baze znanja
(`docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md`, `3-mapa-testiranja-serverskih-komponenti.md`,
`4-integracioni-testovi.md`).

## 1. Raspored testova po vrsti koda

Raspored odgovara mapi testiranja:

- Agregati i domenski servisi imaju jedinične testove. Na primer, `Tour` ima 41 test i pravilo za svaku granu `Publish`, `Archive` i `Reactivate`.
- Aplikacioni servisi se testiraju integraciono preko HTTP-a. Jedinični testovi servisa sa lažnim repozitorijumima ne postoje (skener je našao 0 mock objekata).
- DTO strukture, mapiranja i konstruktori se ne testiraju direktno.
- Trivijalnih testova skoro nema. Jedini jasan primer je `Games.Tests/Unit/LocationChallenges/LocationChallengeActivationTests.cs`: proverava podrazumevanu vrednost 50 m klase iz aplikacionog sloja, pa po lekciji spada u testove koje ne vredi zadržati.

## 2. Kvalitet provera

| Modul | Integracioni | prosek provera | Jedinični | prosek provera |
|---|---|---|---|---|
| Exploration | 317 | 2,4 | 260 | 1,6 |
| Games | 194 | 2,6 | 155 | 1,6 |
| Payment | 185 | 3,2 | 181 | 1,8 |

- **Nema testova bez provere.**
- **Uspešni scenariji proveravaju i odgovor i bazu.** Primer je `Explorer_creates_a_draft_tour_with_a_recommended_group_size`.
- **Odbijanja proveravaju da baza ostaje nepromenjena**, kako lekcija o integracionim testovima i traži. Od 158 odbijanja 400/404 u tri modula, samo 12 ne čita bazu. Payment nema nijedno takvo.
  - Deo tih 12 su lažni alarmi skenera: test proverava bazu kroz pomoćnu metodu, kao `AssertUnchanged` u `TourReplanningCommandTests`.
  - Pravi propusti:
    - `LocationChallengePlayingCommandTests.An_explorer_cannot_check_a_point_on_another_explorers_attempt` proverava samo 404, ne i da tuđi pokušaj nije promenjen.
    - Tri testa u `LocationChallengeCommandTests` za nevažeću formu ne proveravaju da izazov nije upisan.
- **Udeo testova odbijanja 401/403 je velik**, a oni po prirodi proveravaju samo statusni kod. U Exploration-u je to 80 od 238 provera statusa. Takvi testovi su ispravni i jeftini, ali naduvavaju broj testova u odnosu na broj zaštićenih pravila. To treba imati u vidu kad se porede brojevi testova među modulima.

## 3. Otpornost na refaktorisanje

- **Provera teksta poruke izuzetka:** samo 3 testa, svi u `Games.Tests/Unit/Districts/DistrictTests.cs`. Sve ostalo proverava samo vrstu izuzetka (`Throw<DomainException>()`).
- **Provera apsolutnog broja redova:** samo 6 testova. Novi red u početnim podacima ih obara iako je funkcionalnost ispravna. Ostali testovi koriste obrazac „broj pre, broj posle“ ili traže red po identifikatoru, pa ih proširenje podataka ne obara.
- **Testovi su spregnuti sa HTTP ugovorom i stanjem baze**, a ne sa unutrašnjim pozivima.

## 4. Mutaciono testiranje (zaštita od regresija, proverena direktno)

Svaka mutacija unosi jednu grešku u izvorni kod. Zatim se pokreće ceo test projekat modula.
„Ubijena“ znači da je bar jedan test pao. „Preživela“ znači da greška prolazi neprimećeno.

| # | Namerna greška | Palo testova | Ishod |
|---|---|---|---|
| E1 | `Tour.Publish`: uklonjeno pravilo da poslednja tačka ne sme imati izazov | 1 | ubijena |
| E2 | `Tour.Publish`: granica opisa pomerena sa 100 na 99 karaktera | 0 | **preživela** |
| E3 | `TourExecution`: prihvata se tačka van redosleda plana | 1 | ubijena |
| E4 | `TourExecution`: isti detalj može da se pronađe dvaput | 1 | ubijena |
| E5 | `TourAuthoringService`: uklonjena provera vlasništva nad turom | 3 | ubijena |
| G1 | `Duel.Join`: igrač ulazi u sopstveni duel | 1 | ubijena |
| G2 | `Duel.Cancel`: bilo ko otkazuje tuđi duel | 2 | ubijena |
| G3 | `TreasureHuntAttempt`: dozvoljena udaljenost od skrivene tačke udvostručena | 0 | **preživela** |
| G4 | `DuelPlayingService`: otkazivanje se ne čuva u bazi | 1 | ubijena |
| P1 | `Wallet.Pay`: kupovina prolazi sa 1 EC manjka, pa stanje ide u minus | 0 | **preživela** |
| P2 | `ShoppingCart.Add`: autor dodaje sopstveni proizvod | 2 | ubijena |
| P3 | `Purchasing`: isti kupon se koristi više puta | 2 | ubijena |
| P4 | `GiftCard`: istekla kartica može da se iskoristi | 2 | ubijena |
| P5 | `CartCheckoutService`: kupovina ne gasi kupčeve alarme cene | 1 | ubijena |

**Rezultat: 11 od 14 mutacija ubijeno (79%).**

### Šta je zajedničko preživelim mutacijama

Testovi odbijanja koriste vrednost daleko od granice:

- **E2:** `Tour_with_a_short_description_cannot_be_published` koristi opis „Kratak opis.“ od 12 karaktera. Jedini test na samoj granici je uspešna objava sa tačno 100 karaktera, a nijedan ne proverava da se 99 odbija.
- **P1:** test nedovoljnog stanja plaća 30 EC iz novčanika od 20 EC. Kupovina od 21 EC ili tačno 20 EC se ne proverava. Ova greška je najskuplja u uzorku, jer pušta novčanik u minus.
- **G3:** odbijanje skrivene tačke proverava samo integracioni test sa tačkom koja je jako daleko. Jedinični test udaljenosti oko praga ne postoji.
- **Isti obrazac kod duela:** `Answer_more_than_ten_seconds_after_the_round_started_is_rejected` proverava 10 s + 1 ms. Ne postoji test da se odgovor tačno na 10 s prihvata, pa bi zamena `>` sa `>=` verovatno prošla neprimećeno. Ova mutacija nije pokrenuta.

Takvi testovi uhvate grešku kad neko pravilo *obriše*, ali ne i kad ga *pogrešno napiše*. A pogrešno napisan uslov je češći oblik regresije.

## 5. Ostali nalazi

### Testovi zavise od regionalnih podešavanja računara

Na `development` grani 7 testova pada na računaru sa regionom Srbija (`AppleLocale = en_US@rg=rszzzz`). Na CI-u (Ubuntu) i uz `LANG=en_US.UTF-8` svi prolaze.

- Pogođeni su integracioni testovi koji šalju multipart formu sa koordinatama: 3 u `KeyPointAuthoringCommandTests` i 4 u Games, u autorstvu izazova i potrage.
- Klijent u testu šalje `45.2517` (u Exploration-u izričito `CultureInfo.InvariantCulture`). Server vezuje vrednosti iz forme po kulturi procesa, pa sa decimalnim zarezom odbija tačku: „Koordinate lokacije nisu važeće.“
- Ovo nije greška testova nego **servera**: test ju je ispravno otkrio. Kad se aplikacija pokrene sa `dotnet run` na takvom računaru, dodavanje ključne tačke i kreiranje izazova lokacije ne rade ni kroz korisnički interfejs. U Docker-u i na CI-u je kultura invarijantna, pa se greška tamo ne vidi.

### Brzina

- Ceo skup tri modula traje oko 4,5 minuta. Jedan integracioni test traje 200–450 ms, a jedinični nekoliko milisekundi.
- Konstruktor `BaseIntegrationTest` ponovo puni početne podatke u tri šeme pre **svakog** testa.
- Svi integracioni testovi dele kolekciju `Integration`, pa se ne izvršavaju paralelno.
- To je očekivana cena integracionih testova. Ipak, mutaciono testiranje celog modula time postaje skupo: 14 mutacija je trajalo oko 25 minuta.

### Vreme u testovima

Testovi Exploration-a 170 puta čitaju pravi sat (`DateTime.UtcNow`). Najviše ga ima u `TourExecutionSeed` i u jediničnim testovima obilaska. Domen skoro svuda prima `now` kao parametar, pa je rizik od nestabilnih testova nizak. Ipak, testovi koji grade vreme od pravog sata mogu da padnu oko ponoći ili na granici perioda. Ovo nije dalje ispitano.

## Preporuke, po vrednosti

1. **Testovi granica za pravila sa pragom:** za svaki prag po jedan test tik ispod i tik iznad. Prvo `Wallet.Pay` (tačno stanje prolazi, stanje + 1 se odbija), pa opis ture (99 i 100), udaljenost skrivene tačke i rok odgovora u duelu (tačno 10 s).
2. **Ispraviti vezivanje decimalnih vrednosti iz forme na serveru** da ne zavisi od kulture. To je odluka platformskog tima, jer dira deljeni kod. Zahtev sa uzrokom, proverenom ispravkom i alternativama je u [zahtev-platformi-kultura.md](zahtev-platformi-kultura.md).
3. **Dopuniti četiri odbijanja proverom da baza ostaje nepromenjena:** `An_explorer_cannot_check_a_point_on_another_explorers_attempt` i tri testa nevažeće forme u `LocationChallengeCommandTests`.
4. **Ukloniti `Activation_defaults_to_fifty_meters`,** jer proverava trivijalnu podrazumevanu vrednost.
5. **Mutaciono testiranje kao povremena provera,** ručno na desetak pravila po modulu. Alat kao Stryker.NET bi to automatizovao, ali je nova zavisnost i ide samo kroz platformski tim.

## Ograničenja

- Mutirano je 14 pravila od nekoliko stotina. Procenat ubijenih mutacija je pokazatelj, a ne mera celog skupa.
- Statički skener prepoznaje provere po tekstu (`.Should()`, `CreateContext<`). Ne vidi provere u pomoćnim metodama, pa daje lažne alarme. Svaki nalaz iz tabela je ručno proveren.
- Frontend nije analiziran. Moduli nemaju testove, a 9 postojećih `*.spec.ts` fajlova su u `shared` i `core`.
