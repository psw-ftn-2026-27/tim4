# Analiza bezbednosti kompletne aplikacije

- **Autor:** Mihailo0203, uz agenta (Claude Code)
- **Datum:** 30.12.2026.
- **Analizirana verzija:** `development`, commit `5bea091`
- **Način rada:** samo čitanje koda. Napadi nisu izvođeni, nije pregledana svaka linija i ništa u kodu nije menjano.

Zapis sadrži razgovor o analizi. Izostavljeni su delovi razgovora o drugim zadacima, pozivi alata i lični podaci, a odgovori agenta su mestimično skraćeni.

## Potez 1: Preciziranje analize

**Student:** Imamo sledeću sekciju, tu bih ja možda najradije odabrao „bezbednost cele aplikacije“.

(Student zatim šalje tekst zadatka, po kom agent pre analize objašnjava šta konkretno ima smisla analizirati.)

**Agent:** „Bezbedna aplikacija“ se svodi na pet proverljivih pitanja:

1. **Pristup tuđim podacima.** Ako u adresi promenim `id`, da li dobijam tuđu izvedbu, korpu ili povraćaj?
2. **Prava po ulozi.** Može li običan korisnik da pozove administratorsku akciju i ima li ruta bez ikakve provere?
3. **Verovanje klijentu.** Da li server prihvata cenu, vlasnika ili rezultat igre koje pošalje pregledač, umesto da ih sam odredi?
4. **Prijava i tajne.** Kako se čuvaju lozinke, koliko važi token i da li je neki ključ ostao u repozitorijumu?
5. **Opasan unos.** Šta se desi sa otpremljenom datotekom ili tekstom bloga u kom je skripta?

Predlog je da težište bude na 1 i 3. Autor i turista su kod nas ista uloga (`explorer`), pa uloga ne štiti jednog korisnika od drugog. To mora da uradi provera vlasništva u kodu.

## Potez 2: Analiza

**Student:** Super, samo što ja nemam sat vremena za to, tako da moramo to da uradimo bukvalno najbrže moguće.

**Agent:** Nalazi, po težini:

| # | Težina | Problem | Gde | Predlog rešenja |
|---|---|---|---|---|
| 1 | visoka | Docker podrazumevano pravi administratorske naloge sa javno poznatom lozinkom | `docker-compose.yml:31`, `IdentityModuleInitializer.cs:14` | Podrazumevana vrednost `false`, bez demo naloga u produkciji, a prvi administrator dobija lozinku iz `.env` |
| 2 | srednja | Prijava nema ograničenje broja pokušaja, pa lozinka može da se pogađa | `IdentityController.cs:43` | Zaključavanje naloga posle više neuspešnih pokušaja |
| 3 | srednja | Server veruje lokaciji koju pošalje klijent, pa se tura može „preći“ od kuće | `CheckPositionDto.cs`, `TourWalking.cs:18` | Razrađeno u potezu 3 |
| 4 | niska | Rang lista potrage šalje imejlove igrača svim turistima | `LeaderboardEntryDto.cs:4` | Slati ime za prikaz umesto imejla |

Na pregledanim mestima (izvedbe, korpa, povraćaji, blog) provera vlasništva postoji, a cenu određuje server.

## Potez 3: Razrada problema 3

**Student:** Biram problem 3. Može li server uopšte da proveri da li je turista stvarno na lokaciji?

**Agent:** Ne može sa sigurnošću. Može samo da oceni da li je prijavljena lokacija verovatna.

### Problem

Klijent šalje `Latitude` i `Longitude`, a `TourWalking.CheckPosition` proverava samo da li je ta pozicija na najviše 50 metara od sledeće tačke. Ne poredi je sa prethodnom pozicijom.

Primer: turista je kupio turu i pokrenuo je. Umesto da hoda, šalje zahteve na `POST /api/exploration/tour-executions/active/position-checks` sa koordinatama jedne tačke za drugom. Za nekoliko sekundi je tura kompletirana, a istorija i statistika sadrže obilazak koji se nije desio. Pozicije sa klijenta primaju i igre iz modula Games, gde se osvaja XP.

### Zašto nema potpunog rešenja

Lokaciju zna samo uređaj, a uređajem upravlja korisnik. GPS može da se lažira, a zahtev može da se pošalje i bez aplikacije. Ni čitanje sačuvane pozicije iz modula Positions ne pomaže, jer i nju postavlja korisnik.

### Predlog rešenja: provera brzine

Server već čuva svaku poziciju sa vremenom (`WalkedPositions`), pa novi podaci nisu potrebni.

1. `TourExecution` računa brzinu od poslednje zabeležene pozicije do nove. Za prvu proveru polazi od `StartLocation` i `StartedAt`.
2. Ako je brzina veća od granice (npr. 150 km/h, da vožnja kolima prođe), pozicija se odbija, uz malu toleranciju za grešku GPS-a.
3. Odbijena pozicija se **ne beleži**. Kad bi se zabeležila, drugi zahtev sa istog mesta imao bi brzinu nula i prošao bi.
4. Posle nastavka napuštene ture prva pozicija se ne poredi sa onom pre pauze.
5. `PositionCheckOutcome` dobija novu vrednost, a klijent za nju prikazuje poruku.
6. Testovi: normalan hod prolazi, skok preko grada ne prolazi, ponovljen skok ne prolazi, nastavak posle pauze prolazi.

### Ograničenja

- Ko sačeka dovoljno dugo između lažnih pozicija i dalje prolazi. Provera poskupljuje varanje, ali ga ne sprečava.
- Aplikacija trenutno koristi simulator pozicije, u kom je skok preko mape normalan. Provera bi zato morala da može da se isključi za razvoj i demonstraciju.
- Provera ne pokriva modul Games. Za njega bi odluku doneo tim koji ga održava.

### Zaključak

Za turu je ovo dovoljno, jer ko lažira obilazak kupljene ture uglavnom vara sebe. Stroža zaštita ima smisla tek ako lokacija donosi nagradu ili mesto na rang listi.
