# Analiza performansi serverske aplikacije (Exploration modul)

- Autor: Srećko Radulović (`srecko1234`), Exploration podtim
- Datum: 30.12.2026.
- Vrsta analize: **performanse serverske aplikacije**
- Obim: Exploration modul, sa fokusom na učitavanje podataka u memoriju pre filtriranja i agregacije
- Stanje koda: grana `exploration/analitika-lokacijskih-pretraga` posle spajanja `development`-a (PR #104)

Sve procene vremena, saobraćaja i memorije u ovom dokumentu su **grube ručne procene**, a ne
merenja. Izračunate su iz veličine redova i tipičnog ponašanja PostgreSQL-a i EF Core-a: red upita
pretrage je oko 0,4 KB (kriterijumi su JSON), a učitan i praćen EF entitet zauzima oko 1,5–2 KB.

---

## Potez 1: preciziranje obima

### Prompt

> Moj GitHub nalog: `srecko1234`
>
> Želim da sprovedemo analizu performansi serverske aplikacije u ovom repozitorijumu. Posebno me
> zanima gde se nepotrebno učitava velika količina podataka u memoriju pre filtriranja ili agregacije
> (kao npr. u analitici pretraga i Exploration modulu) i kako to utiče na vreme odziva i potrošnju
> resursa kako broj zapisa raste.
>
> Pre same analize mi treba tvoja pomoć da preciziramo šta konkretno treba da proverimo kako ne bismo
> ostali na visokom nivou i kako bi analiza dala korisne, konkretne nalaze. Objasni mi ukratko koje
> kriterijume i tačke u kodu ima smisla analizirati, bez pretrpavanja tekstom.

### Odgovor agenta

Predloženo je šest konkretnih kriterijuma, svaki sa mestom u kodu:

1. **Šta se učitava naspram onoga što se koristi.** `SearchAnalyticsQueries.GetAreaAsync` učitava sve
   `LocationSearchRecord`-e iz oblasti i perioda, sa kriterijumima u JSON-u, da bi ih domen prebrojao,
   i sve objavljene ture sa svim ključnim tačkama, iako za pokrivenost treba samo njihova lokacija.
2. **Filtriranje u bazi ili u memoriji.** `SearchZoneAnalytics` ponovo filtrira upite u memoriji, a
   `TourBrowsingQueries.GetPublishedAsync` za filter po ceni ili popustu učitava sve objavljene ture,
   pa tek onda filtrira i deli na strane.
3. **Indeksi.** Tabela `LocationSearchRecords` nema nijedan indeks, a filtrira se po `SearchedAt` i
   koordinatama. `Tours.PublishedAt` takođe nema indeks.
4. **Rast sa brojem zapisa:** procena za 1.000, 100.000 i 1.000.000 zapisa (vreme, saobraćaj
   baza → aplikacija, memorija po zahtevu).
5. **Broj poziva po zahtevu:** SQL round-trip-ovi i pozivi ka `IPaymentApi`.
6. **Kompromis rešenja:** agregacija u bazi, unapred izračunati brojevi, ili ostaviti uz zapisanu
   granicu, i šta svako košta.

Predlog obima: Exploration modul, tačke 1–3 u analitici pretraga i pretrazi tura, procena iz tačke 4
za svaki nalaz, a tačke 5 i 6 kratko uz svaki nalaz.

---

## Potez 2: analiza i predlozi rešenja

### Prompt

> Slažem se sa predloženim obimom za Exploration modul. Pokreni analizu kroz svih 6 tačaka, pri čemu
> su tačke 1–3 glavne u `SearchAnalyticsQueries.GetAreaAsync`, `SearchZoneAnalytics` i
> `TourBrowsingQueries.GetPublishedAsync` (uz napomenu ako uočiš još neko slično mesto u modulu).
> Za svaki nalaz prikaži kratko:
>
> 1. Gde se tačno dešava i šta se učitava u odnosu na ono što se stvarno koristi (uključujući JSON /
>    kolekcije / indekse).
> 2. Grubu procenu rasta za 1.000, 100.000 i 1.000.000 upita (vreme, saobraćaj baza → aplikacija,
>    memorija po zahtevu — jasno označi da je procena).
> 3. Broj poziva po zahtevu (SQL round-trip-ovi i pozivi ka `IPaymentApi`).
> 4. Kompromis rešenja (izaberi jedno od tri: agregacija u bazi, unapred izračunati brojevi, ili
>    ostaviti uz zapisanu granicu + šta konkretno košta).
>
> Na kraju izdvoji top 2–3 kandidata za dubinsku razradu u sledećem potezu.

### Odgovor agenta

#### N1. Analitika oblasti učitava sve upite kao agregate

1. **Gde i šta:** `SearchAnalyticsQueries.GetAreaAsync` → `ILocationSearchRecordRepository.GetInAsync`
   za proširenu oblast i period. Vraćaju se celi `LocationSearchRecord`-i sa JSON kolonom `Criteria`,
   a EF ih prati (nema `AsNoTracking`), iako se ništa ne menja. Koriste se samo centar, broj
   rezultata, vreme i tri filtera. **Tabela `LocationSearchRecords` nema nijedan indeks**, pa filter
   po `SearchedAt` i koordinatama čita celu tabelu.
2. **Rast** (upiti u oblasti i periodu; procena):

   | Upita | Vreme | Baza → aplikacija | Memorija po zahtevu |
   |---|---|---|---|
   | 1.000 | ~10–30 ms | ~0,4 MB | ~2 MB |
   | 100.000 | ~1–3 s | ~40 MB | ~150–250 MB |
   | 1.000.000 | ~15–60 s, verovatno istek | ~400 MB | ~1,5–2,5 GB |

   Ova tabela raste najbrže, jer se upisuje pri svakom kliku „Pretraži ovu oblast“.
3. **Pozivi:** 2 SQL (upiti, ture), 0 ka `IPaymentApi`.
4. **Kompromis: unapred izračunati brojevi.** Tabela „upiti po zoni i danu“ koja se puni pri svakoj
   pretrazi; analitika čita stotine redova umesto miliona. Cena: dodatna tabela i migracija, upis pri
   svakoj pretrazi, a promena veličine zone traži ponovno punjenje. Alternativa: agregacija u bazi
   (`GROUP BY` po redu i koloni), jeftinija za uvođenje, ali formula zone tada postoji i u domenu i
   u SQL-u.

#### N2. Algoritam u `SearchZoneAnalytics` ima kvadratnu složenost

1. **Gde i šta:** `AnalyzeZone` za svaku zonu ponovo prolazi kroz sve upite
   (`searches.Where(zone.Contains)`) i kroz sve ture, računajući zone njihovih tačaka (`ZonesOf`).
   Svaki `Contains` računa `floor` i `cos`. Složenost je O(zone × upiti + zone × ture × tačke).
2. **Rast** (procena; oko 1 zona na 50 upita):

   | Upita | Zona | Poređenja | Vreme |
   |---|---|---|---|
   | 1.000 | ~20 | ~20.000 | zanemarljivo |
   | 100.000 | ~2.000 | ~2×10⁸ | ~2–5 s |
   | 1.000.000 | ~20.000 | ~2×10¹⁰ | minuti |

3. **Pozivi:** nema, sve je u memoriji.
4. **Kompromis: ostaviti u domenu i ispraviti algoritam.** Grupisati upite jednom po zoni u rečnik i
   jednom izračunati zone svake ture: O(upiti + ture × tačke). Cena: oko 10 linija, testovi ostaju.

#### N3. Pokrivenost učitava cele ture

1. **Gde i šta:** `ITourRepository.GetPublishedInAsync` učitava cele `Tour` agregate objavljene u
   periodu, bez obzira na oblast, sa ključnim tačkama u JSON-u (detalji, dostupnost, alternative,
   izazovi). Koriste se samo `Id`, `Name`, `PublishedAt`, `SourceZone` i lokacije tačaka.
   `Tours.PublishedAt` nema indeks.
2. **Rast:** zavisi od broja tura objavljenih u periodu. Procena ~5–15 KB po turi: 1.000 tura ≈ 10 MB,
   100.000 ≈ 1 GB (nerealno za ovu aplikaciju).
3. **Pozivi:** 1 SQL.
4. **Kompromis: ostaviti uz zapisanu granicu.** Za veći obim: projekcija u read repozitorijumu i
   filter po oblasti; cena je nova metoda, mali DTO i izmena potpisa `Analyze`.

#### N4. Pretraga tura sa cenom, popustom ili krugom učitava sve ture

1. **Gde i šta:** `TourBrowsingQueries.GetPublishedAsync` prelazi na `FindAllMatchingAsync` čim postoji
   filter po ceni, popustu ili krugu: učitava sve objavljene ture kao `TourDto`, lokacije svih tačaka
   i cene svih tura iz Payment-a, pa tek onda filtrira i deli na strane. Payment u
   `GetPricesWithDiscountsByEntityIdsAsync` učitava sve proizvode i popuste, pa za svaki proizvod
   linearno traži popust (O(proizvodi × popusti)).
2. **Rast** (objavljene ture; procena):

   | Tura | Vreme | Baza → aplikacija | Memorija |
   |---|---|---|---|
   | 1.000 | ~50–150 ms | ~1–2 MB | ~5–10 MB |
   | 100.000 | ~3–10 s | ~150 MB | ~0,5–1 GB |
   | 1.000.000 | neupotrebljivo | — | — |

3. **Pozivi:** stalno ~6 po zahtevu, bez N+1 (Exploration 3, Payment ~3).
4. **Kompromis: ostaviti uz zapisanu granicu.** Broj tura ostaje u hiljadama, a kod to već komentariše.
   Za veći obim: ugovor u Payment-u koji vraća sortiran i filtriran spisak identifikatora, ili
   denormalizovana cena u Exploration-u; cena je izmena `Contracts` i dupliran podatak.

#### N5. Slično mesto: analitike tura učitavaju sva izvršavanja

1. **Gde i šta:** `NarrationAnalyticsQueries` (slušanje priča) i
   `TourAuthoringQueries.GetChallengeAnalyticsAsync` (levak izazova) učitavaju sva izvršavanja ture
   kao praćene agregate, sa svim JSON listama, uključujući `WalkedPositions` iz E42 (pozicija na
   svakih 10 sekundi). **Nema indeksa na `TourExecutions.TourId`**, samo na `TouristId`.
2. **Rast** (izvršavanja ture; procena ~20 KB po izvršavanju sa putanjom):

   | Izvršavanja | Vreme | Baza → aplikacija | Memorija |
   |---|---|---|---|
   | 1.000 | ~0,3–1 s | ~20 MB | ~60 MB |
   | 100.000 | desetine sekundi | ~2 GB | neupotrebljivo |

3. **Pozivi:** 2–3 SQL, 0 ka Payment-u.
4. **Kompromis: agregacija u bazi, ili bar indeks i projekcija.** Indeks na `TourId`, projekcija bez
   `WalkedPositions` i `AsNoTracking`; cena je read repozitorijum i lakši tip za domenski servis.

#### Kandidati za dubinsku razradu

1. **N1 + N2, analitika pretraga:** najbrži rast podataka i dva rešenja različite cene.
2. **N5:** regresija performansi nastala spajanjem dve funkcionalnosti (glasovna priča i E42).
3. **N4:** rešenje zahteva izmenu Payment ugovora.

---

## Potez 3: dubinska razrada N1 + N2 sa mojom idejom

### Prompt

> Fokusirajmo se na N1 + N2 (analitika pretraga). Detaljno mi objasni:
>
> 1. Kako tačno izgleda refaktor N2 (algoritam + složenost) i šta sve mora da ostane isto da ne
>    pokvarimo domenska pravila.
> 2. Kako bi izgledala moja ideja za N1: prvo brzi zahvat (`AsNoTracking` + indeksi na `SearchedAt` i
>    koordinatama), a zatim tabela agregata po zoni i danu (uključujući kako rešavamo promenu veličine
>    zone i eventualne duplikate pri ponovnom pokretanju).
> 3. Koji je glavni kompromis i kako bih to najjasnije branio u 3 minuta.

Moja ideja, unesena u ovaj potez: hibridni pristup. Prvo N2 (`GroupBy` u rečnik i keširanje zona po
turi) zajedno sa `AsNoTracking` i indeksima kao brzi zahvat, a zatim za N1 dnevna agregacija po zoni
(tabela ili materijalizovani pogled) uz idempotentno ažuriranje ili inkrementalni rollup samo za nove
zapise, i verzionisana definicija zone sa backfill poslom za promenu veličine zone.

### Odgovor agenta

#### 1. Refaktor N2

Sada je složenost O(Z·N + Z·T·K). Posle refaktora je jedan prolaz kroz upite i jedan kroz ture:

```csharp
// Jednom: upiti grupisani po zoni (svaki upit računa svoju zonu tačno jednom).
var searchesByZone = inPeriod
    .GroupBy(search => SearchZone.Containing(search.Center))
    .ToDictionary(group => group.Key, group => group.ToList());

// Jednom: za svaku zonu prva tura koja kroz nju prolazi (ture sortirane po objavi).
var firstTourByZone = new Dictionary<SearchZone, Tour>();
foreach (var tour in tours.OrderBy(tour => tour.PublishedAt))
{
    foreach (var zone in ZonesOf(tour).Distinct())
    {
        firstTourByZone.TryAdd(zone, tour);   // prva objavljena ostaje
    }
}

// Zone koje se prikazuju i dalje dolaze iz upita u oblasti.
var zones = inArea.Select(search => SearchZone.Containing(search.Center)).Distinct()
    .Select(zone => AnalyzeZone(zone, searchesByZone[zone], firstTourByZone.GetValueOrDefault(zone)));
```

Složenost: **O(N + T·K)**. Za 1.000.000 upita to je milion poziva `Containing` umesto ~2×10¹⁰
poređenja (procena: sekunda umesto minuta).

Šta mora da ostane isto (domenska pravila koja štite testovi iz `SearchZoneAnalyticsTests`):

- zona je istaknuta ako ima **≥ 10** upita i prosek **< 3**;
- zona na ivici broji sve svoje upite iz perioda, a ukupni brojevi i filteri samo upite u oblasti
  (rečnik od `inPeriod`, spisak zona od `inArea`);
- pokrivenost daje **prva** objavljena tura u periodu (sortiranje i `TryAdd`);
- tura pokriva zone svojih tačaka i zonu iz koje je nastala (`ZonesOf`);
- prikazuju se samo zone sa bar jednim upitom.

Javni potpis `Analyze` se ne menja, pa testovi prolaze bez izmena, što dokazuje da je ponašanje isto.

#### 2a. Brzi zahvat za N1

Indeksi u `LocationSearchRecordConfiguration` (jedna migracija):

```csharp
builder.HasIndex(record => record.SearchedAt);
builder.HasIndex("Center_Latitude", "Center_Longitude");  // nazivi kolona owned tipa
```

PostgreSQL tada bira manji skup: kratak period preko `SearchedAt`, malu oblast preko koordinata.
`AsNoTracking` u `GetInAsync` smanjuje memoriju za oko 30–50% (procena). Ovo ne rešava rast broja
učitanih redova kada su oblast i period veliki.

#### 2b. Tabela agregata po zoni i danu

Jedan red po (verzija mreže, red, kolona, dan):

| Polje | Primer | Služi za |
|---|---|---|
| `GridVersion` | 1 | promenu veličine zone |
| `Row`, `Column` | 5042, 1566 | zonu |
| `Day` | 2026-12-21 | period i nedeljni trend |
| `SearchCount` | 14 | broj upita, prag od 10 |
| `ResultSum` | 9 | prosek = ResultSum / SearchCount |
| `DifficultyCounts` (JSON) | `{"Easy":9,"Hard":2}` | najčešće težine |
| `TagCounts` (JSON) | `{"istorija":7}` | najčešće oznake |
| `PriceRangeCounts` (JSON) | `{"-500":3}` | opsezi cene |

Analitika tada čita redove zona × dana (za grad i mesec par hiljada malih redova), bez obzira na
broj upita.

Punjenje, dve varijante:

1. **U istoj transakciji sa upisom pretrage:** `LocationSearchesService` u istom `IUnitOfWork` radi
   „upsert“ reda zone i dana (`INSERT … ON CONFLICT (GridVersion, Row, Column, Day) DO UPDATE SET
   SearchCount = SearchCount + 1 …`). Upit i agregat su uvek usklađeni, a duplikat ne može da nastane.
2. **Inkrementalni rollup** kroz modul Jobs (npr. na 15 minuta), sa vodenim žigom; pretraga ostaje
   brza, ali analitika kasni.

Duplikati pri ponovnom pokretanju: rollup sa `+1` nije idempotentan. Posao zato ponovo računa ceo dan
iz sirovih upita i zamenjuje redove tog dana (`DELETE` dana pa `INSERT` zbira, u jednoj transakciji),
a jedinstveni ključ brani od dvostrukog reda.

Promena veličine zone: sirovi upiti se zadržavaju, pa je agregat samo keš. `SearchZone` dobija
verziju mreže; nova veličina je nova verzija koju backfill posao popuni iz sirovih upita dan po dan.
Analitika čita staru verziju dok backfill traje, pa prelazi na novu, a stara se briše.

Šta se menja u ponašanju:

- ukupni brojevi oblasti iz agregata mogu se sabrati samo po celim zonama (oblast se „zaokružuje“ na
  zone); opcija je da se ukupni brojevi i dalje računaju iz sirovih upita uz indeks;
- pokrivenost pre i posle objave ima preciznost od jednog dana (npr. dan objave ide u „posle“, i to
  mora da piše u kartici);
- materijalizovani pogled bi bio kraći put, ali je nova tehnologija za tim (`AGENTS.md` traži
  dogovor); tabela koju puni aplikacija koristi postojeće obrasce: agregat, repozitorijum, migraciju i
  Jobs.

#### 3. Glavni kompromis i odbrana

Kompromis: **tačnost i jednostavnost danas naspram skalabilnosti sutra.** Sirovi upiti daju tačan
rezultat za bilo koju oblast i trenutak, a kod je jednostavan i ceo u domenu. Agregat po zoni i danu
daje stalno vreme odziva, ali uvodi drugu kopiju podataka koja mora da ostane usklađena, preciznost od
jednog dana i cele zone, i posao za promenu veličine zone.

Odbrana u tri minuta:

1. **Analiza (30 s):** analiza performansi serverske aplikacije u Exploration modulu, sa fokusom na
   učitavanje podataka u memoriju pre filtriranja i agregacije; pet nalaza, a najbrže raste analitika
   pretraga, jer se upit beleži pri svakoj pretrazi.
2. **Problem (60 s):** analitika učitava sve upite iz oblasti kao praćene agregate, bez indeksa (za
   milion upita oko 400 MB), a algoritam u domenskom servisu je kvadratan (2×10¹⁰ poređenja).
3. **Rešenje (90 s):** dva koraka. Prvi je jeftin: grupisanje po zoni u rečnik daje linearnu
   složenost, a indeksi i `AsNoTracking` smanjuju čitanje; testovi ostaju isti. Drugi je tabela
   agregata po zoni i danu, puni se u istoj transakciji sa pretragom, pa analitika čita hiljade redova
   bez obzira na broj upita. Cena je druga kopija podataka i preciznost od jednog dana. Duplikate
   sprečavaju jedinstveni ključ i ponovno računanje celog dana, a promenu veličine zone verzija mreže
   sa backfill-om iz sirovih upita.

Zašto ne odmah drugi korak: prvi košta oko sat vremena i rešava problem do stotina hiljada upita;
drugi ima smisla tek kada merenje pokaže da je potreban.
