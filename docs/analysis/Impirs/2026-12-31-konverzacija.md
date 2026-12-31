# Konverzacija sa agentom: analiza kvaliteta automatskih testova

- Datum: 2026-12-31
- Autor: Impirs
- Agent: Claude Code (Opus 5.5), desktop aplikacija
- Polazna grana: `development` (`1719fc8`)

Prateći dokumenti u ovom direktorijumu:

- [izvestaj-kvalitet-testova.md](izvestaj-kvalitet-testova.md): izveštaj analize
- [zahtev-platformi-kultura.md](zahtev-platformi-kultura.md): zahtev platformskom timu za grešku kulture
- [skripte/](skripte/): skripte za statički sken, mutaciono testiranje i proveru kulture

Odgovori agenta su skraćeni na suštinu. Poruke studenta su prenete doslovno.

---

## 1. Pogrešan početni prompt

**Student:**

> Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu.

**Agent:** utvrdio je korisničko ime preko `gh api user` (`Impirs`), napravio granu `analysis/Impirs` i sačuvao gotovo prazan dokument, jer pre zahteva nije bilo sadržaja. Commit je push-ovan. Ovaj dokument ga zamenjuje.

## 2. Šta analizirati

**Student:**

> Pogresio sam sa pocetnim promptom, prvo treba ovo:
>
> Želim da sprovedemo analizu kvaliteta automatskih testova u ovom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

**Agent:** pročitao je lekcije iz `docs/knowledge-base/testovi/` (aspekti kvaliteta testa, mapa testiranja, integracioni testovi) i prebrojao testove. Na backendu ih ima oko 1.450, najviše u Exploration (577), Payment (366) i Games (349). Na frontendu je 9 test fajlova, svi u `shared` i `core`.

Pokrivenost kaže samo da je red *izvršen*. Pravo pitanje glasi: *da li bi test pao kad bi se ponašanje pokvarilo, i da li testovi padaju kad ništa nije pokvareno?* Predložio je šest tačaka:

1. **Raspored po vrsti koda.** Agregati treba da imaju jedinične testove, servisi integracione testove preko kontrolera, a trivijalan kod se ne testira direktno.
2. **Kvalitet provera.** Testovi bez provere, samo `NotBeNull`, integracioni test koji proverava samo statusni kod.
3. **Pokrivenost scenarija, a ne redova.** Za svaki slučaj korišćenja uspeh i svako odbijanje, za svaki agregat svaka grana pravila.
4. **Otpornost na refaktorisanje.** Tekst poruke izuzetka, apsolutan broj redova iz početnih podataka, vezanost za unutrašnju strukturu.
5. **Nezavisnost i održavanje.**
6. **Empirijska provera** kroz mutaciono testiranje (*van baze znanja*). Ručna verzija ne zahteva novi alat. Stryker.NET bi bio nova zavisnost i ide samo kroz platformski tim.

Preporučio je da se ne čita svih 1.450 testova, nego uzorak po modulu.

## 3. Izbor obima

**Student:** *Tri velika modula. Uzorak slučajeva korišćenja i agregata iz Exploration, Games i Payment.*

**Agent** je uradio sledeće:

- **Uzorak:** agregati `Tour`, `TourExecution`, `Duel`, `TreasureHuntAttempt`, `ShoppingCart`, `Wallet`, `GiftCard` i domenski servis `Purchasing`. Slučajevi korišćenja: `TourAuthoring`, `DuelPlaying`, `CartCheckout`.
- **Statički sken** ([skripte/scan_tests.py](skripte/scan_tests.py), [skripte/rejections_without_db.py](skripte/rejections_without_db.py)):
  - nema testova bez provere ni mock objekata;
  - tekst poruke proveravaju samo 3 testa, a apsolutan broj redova 6;
  - od 158 odbijanja 400/404 samo 12 ne čita bazu, i deo njih su lažni alarmi skenera.
- **Ručni pregled:** `Tour` i `Duel` imaju test za svako pravilo i svaku vrstu odbijanja. Integracioni testovi koriste obrazac „broj pre, broj posle“, koji ne pada kad se dodaju početni podaci.
- **Kontrolno pokretanje:** na čistoj grani `development` palo je 7 testova. Uzrok je regionalno podešavanje računara (`AppleLocale = en_US@rg=rszzzz`). Uz `LANG=en_US.UTF-8` svi prolaze.
- **Mutaciono testiranje** ([skripte/mutate.py](skripte/mutate.py)): 14 mutacija pokrenuto je u pozadini.

## 4. Zašto testiranje traje dugo

**Student:** *Sačekaj rezultate mutacija pa napravi izveštaj. Što testiranje traje toliko dugo?*

**Agent:** jedna mutacija znači ponovni build i ceo test projekat modula: Exploration traje oko 2,3 minuta, a Games i Payment oko 1 minut. Za 14 mutacija to je oko 25 minuta. Razlozi:

- konstruktor `BaseIntegrationTest` puni početne podatke u tri šeme pre **svakog** testa, pa jedan integracioni test traje 200–450 ms;
- svi integracioni testovi su u istoj kolekciji `[Collection("Integration")]`, pa se ne izvršavaju paralelno;
- integracionih testova ima puno (317 u Exploration-u);
- svaki SQL upit se ispisuje u konzolu.

To je poznata cena integracionih testova (brzina naspram zaštite od regresija). Kod mutacionog testiranja se ta cena množi brojem mutacija.

## 5. Izveštaj

Kad su mutacije završile, ubijeno je **11 od 14**. Preživele su tri, i sve pomeraju granicu pravila:

- `Tour.Publish`: opis od 99 karaktera umesto 100;
- `TreasureHuntAttempt`: udvostručena dozvoljena udaljenost od skrivene tačke;
- `Wallet.Pay`: kupovina prolazi sa 1 EC manjka, pa stanje ide u minus.

Testovi odbijanja koriste vrednosti daleko od granice: opis od 12 karaktera, kupovinu od 30 EC iz novčanika od 20 EC, tačku koja je jako daleko. Zato uhvate *obrisano* pravilo, ali ne i *pogrešno napisano*. Izveštaj sa preporukama je u [izvestaj-kvalitet-testova.md](izvestaj-kvalitet-testova.md).

## 6. Greška kulture

**Student:** *Istraži grešku kulture. Pronaći gde server vezuje decimale iz forme i predložiti ispravku platformi.*

**Agent** je utvrdio sledeće:

- **Pogođene krajnje tačke:** šest akcija sa `[FromForm]`, u `KeyPointAuthoringController`, `LocationChallengeAuthoringController`, `TreasureHuntAuthoringController` i `NarrationAuthoringController`.
- **Uzrok:** ASP.NET Core vrednosti iz forme pretvara u `double` po kulturi procesa. Skripta [skripte/culture.fsx](skripte/culture.fsx) je pokazala da je na ovom računaru kultura `en-RS` sa decimalnim zarezom, pa `"45.25"` nije ispravan broj. Uz `LANG=en_US` vrednost se pročita ispravno.
- **Klijent nije uzrok:** šalje `String(broj)`, što uvek daje tačku.
- **Docker i CI:** kultura je invarijantna, pa se greška tamo ne vidi. Pri lokalnom radu sa `dotnet run` dodavanje ključne tačke ne radi ni kroz korisnički interfejs.
- **Ostatak servera:** već svuda izričito formatira sa `CultureInfo.InvariantCulture`.

Predlog: dva reda na početku `Host.Api/Program.cs` (`DefaultThreadCurrentCulture` i `DefaultThreadCurrentUICulture` na `InvariantCulture`). Agent je izmenu privremeno uneo i pokrenuo pogođene test klase: prošlo je 51 od 51 testa bez `LANG` zaobilaznice. Posle toga je fajl vratio, jer je platformski. Zahtev je napisan po `docs/protocols/zahtevi-platformskom-timu.md` i sadrži i odbačene alternative (`UseRequestLocalization`, sopstveni `FormValueProviderFactory`, `InvariantGlobalization`). Nalazi se u [zahtev-platformi-kultura.md](zahtev-platformi-kultura.md).

## 7. Čuvanje

**Student:** *Sačuvaj i push-uj.*

**Agent:** sačuvao je ovaj dokument, izveštaj, zahtev i skripte na granu `analysis/Impirs`, napravio commit i uradio push.
