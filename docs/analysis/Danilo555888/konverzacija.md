# Analiza bezbednosti aplikacije

- Autor: `Danilo555888`
- Datum: 30. i 31.12.2026.
- Stanje koda: commit `64074d1` (grana `games/otvaranje-duela`)
- Alat: Claude Code; kod aplikacije tokom analize nije menjan

Dokument sadrži pitanja i odgovore iz razgovora, bez izmena teksta. Kratke poruke iz toka rada su u sklopivim delovima, a izlazi alata su izostavljeni. Programi kojima su potvrđeni pojedini nalazi su u direktorijumu [prateci-materijal](prateci-materijal/README.md).

**Kako čitati nalaze:** većina je zaključena čitanjem koda. Samo nalazi označeni kao provereni ili potvrđeni su i pokrenuti. Ozbiljnost je procenjena kao da aplikacija ide pred prave korisnike.

**Šta nije pokriveno:** platformski moduli Notifications, Jobs, Mail i Positions, i oblasti 3 i 4 u modulu Payment.

**Ispravka:** u odgovorima piše da grana sa duelom još nije spojena. Spojena je u `development` 30.12.2026. (PR #112), pa nalazi o duelu važe za kod koji je već na `development`, a ne za izmene pre spajanja. Tekst odgovora je ostavljen kakav je bio.

## 1. Šta treba analizirati

**Pitanje**

> Želim da sprovedemo analizu bezbednosti nase aplikacije
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

<details>
<summary>Poruke iz toka rada</summary>

- Pogledaću prvo šta baza znanja pokriva i kako aplikacija izgleda, da bi pregled bio konkretan za vaš projekat.

</details>

**Odgovor**

Van baze znanja:

„Proveri bezbednost" je preširoko jer usmerava pažnju na lako uočljive stvari, kao što su zaglavlja i verzije paketa. Najskuplji propusti su obično u pravilima koja samo vaša aplikacija ima. Zato bih pitao: **ko bi, sa kojim nalogom, mogao da uradi ili sazna nešto što ne sme?**

### Šta štitimo i od koga

- **Vrednosti:** nalozi, novac (novčanik, poklon kartice, refundacije), plaćen sadržaj, lokacije korisnika i poštenje igara.
- **Napadači:** neprijavljen posetilac, **prijavljen istraživač** i autor ture. Drugi je najvažniji: registracija je otvorena, a zahteve može da šalje i mimo Angular aplikacije.

### Šta analizirati, po prioritetu

| # | Oblast | Konkretno pitanje | Gde kod vas |
|---|---|---|---|
| 1 | **Pristup tuđim podacima** | Ako promenim ID u adresi, dobijam li tuđi resurs? `[Authorize]` proverava ulogu, ne vlasništvo. | Ture, blogovi, refundacije, dueli |
| 2 | **Zloupotreba poslovnih pravila** | Mogu li dvaput da iskoristim karticu ili refundaciju, i pomoću dva istovremena zahteva? Ko računa cenu? | Payment |
| 3 | **Poverenje u klijenta** | Šta server prihvata bez provere? | Koordinate, vreme i rezultat u igrama |
| 4 | **Curenje podataka** | Vraća li odgovor više nego što ekran prikazuje? | Tačni odgovori, skrivene lokacije, neplaćen sadržaj, emailovi |
| 5 | **Prijava i token** | Može li lozinka da se pogađa bez ograničenja? Koliko token važi? | Identity, `Program.cs` |
| 6 | **Opasan unos** | Može li tekst ili fajl da se izvrši kao kod? | Blog, komentari, mapa, mejlovi, otpremanje |
| 7 | **Konfiguracija i paketi** | Ima li tajni u repozitorijumu, demo naloga u produkciji ili ranjivih paketa? | Docker, `appsettings`, npm/NuGet |

Prve četiri oblasti traže najviše pažnje: alati ih teško nalaze jer ne znaju vaša pravila. Za sedmu su alati dobri.

### Šta već vidim

Ovo su tragovi iz kratkog pregleda, a ne potvrđeni nalazi:

- **Pogađanje lozinke:** `IdentityController.cs:43` proverava lozinku, ali ne broji neuspešne pokušaje. Nisam našao ni ograničenje broja zahteva.
- **Demo podaci:** `.env.example` uključuje demo korisnike i uz `Production`. Treba proveriti da li tako nastaje administrator sa poznatom lozinkom.
- **Lokacija:** otvaranje duela i pridruživanje primaju koordinate od klijenta, pa lokacija može da se lažira. Možda je to prihvatljivo, ali treba svesno odlučiti.
- **Audio snimci:** dostupni su bez prijave svakome ko zna adresu. To je dokumentovana odluka, pa je pitanje samo da li adresa stiže do nekoga ko turu nije platio.

### Kako da analiza ostane fokusirana

1. **Jedna oblast po prolazu**, kroz sve module.
2. **Nalaz mora da ima scenario:** ko šalje koji zahtev, šta dobija i u kojoj liniji koda je uzrok. Bez toga je samo sumnja.
3. **Ozbiljnost = šteta × lakoća napada**, a ne koliko zvuči strašno.
4. **Beleži se i šta je provereno i ispravno**, da se vidi pokrivenost.
5. **Svesni kompromisi se izdvajaju od propusta**, jer je ovo edukativni projekat.

### Predlog

Počeo bih oblastima 1 i 2 u modulu Payment, jer je tu šteta najveća, pa iste provere proširio na ostale module. Prvi prolaz bi samo čitao kod, a ispravke u tuđim modulima bi išle kroz dogovor sa tim timovima.

Pre početka mi treba tvoja odluka: **analiziramo li aplikaciju kao da sutra ide pred prave korisnike, ili kao školski projekat koji radi lokalno?** Predlažem prvo, uz posebnu oznaku za ono što je za kurs prihvatljivo. Odgovor najviše menja ozbiljnost oblasti 5 i 7.

## 2. Payment, oblasti 1 i 2

**Pitanje**

> oke mozemo krenuti

<details>
<summary>Poruke iz toka rada</summary>

- Krećem od modula Payment, oblasti 1 (tuđi podaci) i 2 (poslovna pravila). Samo čitam kod, a ozbiljnost merim kao da aplikacija ide pred prave korisnike.
- Novčanik, kartice i refundacije izgledaju dobro zaštićeno. Čitam ostatak: korpu, kupone, popuste, administraciju i spoj sa Exploration, gde se plaćen sadržaj zaista otključava.

</details>

**Odgovor**

Prvi prolaz je gotov: Payment, oblasti 1 i 2. **Payment je dobro zaštićen: nisam našao način da istraživač dođe do tuđih podataka ili napravi novac iz ničega.** Našao sam jedan ozbiljan problem u konfiguraciji, jednu rupu u refundaciji i tri sitnije stvari.

Zaključci su iz čitanja koda; ništa nisam menjao, pokretao ni napadao uživo.

### Nalazi

**1. Demo administrator sa javnom lozinkom: kritično za javni server, prihvatljivo lokalno**
- **Scenario:** ko podigne Docker sa podrazumevanim `.env`, dobija nalog `admin1@explorer.dev` sa lozinkom koja piše u README-u. Napadač se prijavi i uplati EC na bilo koji nalog istraživača.
- **Uzrok:** `.env.example` ima `SEED_DEMO_DATA=true` uz `Production`, a lozinka je u `IdentityModuleInitializer.cs:14`.
- **Ispravka:** podrazumevano `false`, a demo podaci samo uz izričito uključivanje (platformski tim).

**2. Odigrana potraga može da se refundira kao da nije započeta: srednje**
- **Scenario:** istraživač kupi potragu, završi je i dobije XP, pa u roku od 7 dana traži povraćaj zbog ličnih okolnosti. Pravilo kaže da to nije moguće posle početka.
- **Uzrok:** `RefundService.cs:35` pita samo Exploration da li je započeta *tura*. Za potragu je odgovor uvek „nije". Istu pogrešnu informaciju dobija i administrator koji odlučuje, pa ga odobravanje ne štiti pouzdano.
- **Ispravka:** Payment treba da pita i Games. `IGamesApi` danas nema takvu metodu, pa je potreban dogovor timova Payment i Games.

**3. Sitnije stvari: nisko**
- **Provera tuđih emailova:** kupovina kartice sa iznosom 0 vraća 404 za nepoznat email, a 400 za postojeći. Tako se besplatno saznaje ko ima nalog.
- **Refundacija bez ograničenja teksta:** opis i poruke nemaju najveću dužinu, a broj poruka kupca nije ograničen dok je zahtev otvoren.
- **Zamrznuta cena:** pripremljena kupovina ne ističe i ne preuzima novu redovnu cenu. Danas se ne može iskoristiti, jer `UpdateProductPriceAsync` niko ne poziva, ali postaje propust čim se uvede promena cene.

### Provereno i ispravno

| Pokušaj | Šta ga zaustavlja |
|---|---|
| Tuđa kupovina, korpa, refundacija ili obaveštenje o ceni | Upiti traže i ID vlasnika, koji dolazi iz tokena |
| Izmena tuđeg popusta ili kupon za tuđ proizvod | Provera vlasništva u domenu |
| Slanje lažne cene | Server je sam računa; poslati iznos služi samo za poređenje |
| Dva istovremena plaćanja ili trošenja kartice | `Version` na novčaniku, korpi i kartici: drugi zahtev dobija 409 |
| Dvostruka refundacija | Jedinstveni indeks i provera u novčaniku |
| Ponovno korišćenje kupona | Provera ranijih kupovina, a `Version` korpe pokriva istovremene zahteve |
| Istraživač na administratorskim putanjama | Uloga na kontroleru |

### Sledeći korak

Predlažem oblasti 3 i 4 u modulu Games: tu si ti u timu, pa ispravke možete sami da uradite. Već imam jedan trag: rang-lista potrage vraća email adrese igrača svim istraživačima.

Želiš li da nastavim sa Games, ili da prvo pripremim tekst nalaza 1 i 2 za platformski i Payment tim?

## 3. Games, oblasti 3 i 4

**Pitanje**

> ajde

<details>
<summary>Poruke iz toka rada</summary>

- Nastavljam sa Games, oblasti 3 (poverenje u klijenta) i 4 (curenje podataka). I dalje samo čitam.
- Dva ozbiljna traga: `Duel` nema zaštitu od istovremenih izmena, a duel posle runde otkriva tačne odgovore kviza koji i dalje nosi XP. Proveravam ostatak domena i čitanja.
- Još jedan ozbiljan trag: `GET .../rivals/{opponentId}` izgleda kao da vraća email za bilo koji ID. Proveravam to, i da li su vaše specifikacije neke od ovih stvari već svesno prihvatile.

</details>

**Odgovor**

Drugi prolaz je gotov: Games, oblasti 3 i 4. **Server sam računa XP i ne šalje tačne odgovore ni skrivene koordinate, ali se neka od tih pravila mogu zaobići.** Dva nalaza su u duelima, na tvojoj trenutnoj grani, pa ih je najbolje rešiti pre spajanja.

I ovo su zaključci iz čitanja koda; ništa nisam menjao ni napadao uživo.

### Nalazi

**1. Duel otkriva odgovore kviza koji nosi XP: srednje**
- **Scenario:** dva druga odigraju duel na kvizu koji nisu rešili. Posle svake runde vide tačne odgovore, pa sami reše isti kviz za pun XP i bodove u kvartu.
- **Uzrok:** `DuelPlayingQueries.cs:80-84` vraća tačne odgovore, a `DuelOpening` ne proverava da li je igrač već rešio kviz. Specifikacija kaže da duel ne donosi XP upravo da drugovi ne bi skupljali XP, a ovo je zaobilazni put.
- **Ispravka:** duel samo na kvizu koji su oba igrača već rešila.

**2. Dva igrača mogu istovremeno da se pridruže istom duelu: srednje**
- **Scenario:** dva zahteva sa istim kodom stignu u istom trenutku i oba prođu. Ostaje poslednji protivnik, a runde se upišu dvaput. Prvi dobije potvrdu, ali mu duel posle „ne postoji".
- **Uzrok:** `Duel` nema `Version`, za razliku od novčanika ili kvarta. Time se krši vaše pravilo P3 (tačno dva učesnika).
- **Ispravka:** `Version` koji se menja pri pridruživanju i otkazivanju, ali ne pri odgovaranju, jer bi se inače istovremeni odgovori igrača odbijali. Potrebna je migracija.

**3. Email adrese igrača vide i nepoznati: srednje**
- Rang-lista potrage vraća `UserId` i email svakog ko je završio potragu, i to svim istraživačima.
- Kod duela ima samo 4 cifre, a pokušaji nisu ograničeni. Ko pogodi kod otvorenog duela, vidi email protivnika.
- **Ispravka:** na rang-listi nadimak, koji kvartovi već koriste.

**4. Skrivena lokacija može da se pogodi skriptom: srednje**
- **Scenario:** igrač dobija poluprečnik oblasti, pa skripta šalje tačke mreže dok jedna ne upadne u 20 m. Za poluprečnik od 300 m to je oko 300 zahteva.
- **Uzrok:** `CheckLocation` ne ograničava pokušaje, ni u izazovu ni u potrazi.
- **Ispravka:** kratka pauza između neuspešnih pokušaja.

**5. Sitnije: nisko**
- **Probni prolaz potrage:** igrač nauči rešenja, napusti potragu i krene iznova sa novim vremenom, pa lakše osvaja zlatni bedž. Novi pokušaj je vaša svesna odluka, ali ova posledica nije zapisana.
- **Dva istovremena početka potrage:** nastaju dva aktivna pokušaja, pa komande vraćaju 500 dok jedan ne istekne. Igrač time šteti samo sebi.

### Svesni kompromis

Lažna lokacija ne može pouzdano da se spreči u veb aplikaciji, a vi ionako koristite simulator pozicije. Predlažem samo da se to zapiše kao prihvaćen rizik.

### Provereno i ispravno

| Pokušaj | Šta ga zaustavlja |
|---|---|
| Čitanje tačnih odgovora tokom kviza ili runde | Odgovor servera ih ne sadrži |
| Čitanje skrivenih koordinata | Igraču se šalje samo slika |
| Slanje lažnog rezultata ili vremena | Server računa oba |
| XP dvaput za isti izazov | Jedinstveni indeks |
| Dva odgovora u istoj rundi | Ključ po rundi i igraču |
| Tuđi duel, cilj ili skor | Provera učesnika ili vlasnika |
| Sadržaj neplaćene potrage | Ne šalje se pre kupovine |

### Sledeći korak

Predlažem da prvo ispravimo nalaze 1 i 2, uz test za svaki, pa nastavimo analizu na Exploration i Social. Za nalaz 1 mi treba tvoja odluka, jer menja pravilo iz specifikacije.

Želiš li da duel bude dozvoljen samo na kvizu koji su oba igrača već rešila, i da zatim ispravim nalaze 1 i 2 na grani `games/otvaranje-duela`?

## 4. Exploration i Social, oblasti 1–4

**Pitanje**

> ne za sada samo analiziramo, ne ispravljamo nista, moze dalje

<details>
<summary>Poruke iz toka rada</summary>

- Važi, samo analiza. Nastavljam na Exploration i Social, oblasti 1–4, samo čitanjem.
- Kod oba modula je pročitan. Ostaje da proverim nekoliko sumnji koje prelaze granicu modula.
- Još jedna provera: može li se zatražiti refundacija, pa zatim pokrenuti tura. Prethodni prolazi to nisu pokrili iz ugla Explorationa.

</details>

**Odgovor**

Treći prolaz je gotov: Exploration i Social, oblasti 1–4. **Pristup tuđim podacima je dobro zaštićen u oba modula. Slabosti su u kupovini arhivirane ture, u dva curenja plaćenog sadržaja i u izostanku ograničenja količine.**

I ovo su zaključci samo iz čitanja koda. Ništa nisam menjao ni pokretao.

### Nalazi

**1. Arhivirana tura i dalje može da se kupi: srednje**
- **Scenario:** autor povuče turu iz ponude. Ko zna njen ID ili je već ima u korpi, i dalje može da je plati i dobije.
- **Uzrok:** `TourAuthoringService.ArchiveAsync` ne javlja ništa Paymentu, `AddToCartAsync` ne proverava status ture, a `Product` nema oznaku da je povučen.
- **Ispravka:** Exploration može da proveri status pri dodavanju u korpu. Za ture koje su već u korpi potreban je dogovor sa Paymentom.

**2. Zaključana priča može da se presluša: srednje**
- **Scenario:** turista stigne do tačke sa izazovom i vidi „Priča je zaključana”. Dugme „Slušaj” ipak radi, a server šalje i zvuk i ceo tekst.
- **Uzrok:** `NarrationPlaybackQueries.cs` proverava samo da li je tačka dostignuta, ne i da li je otključana. Tajna iste tačke se pravilno krije.
- **Napomena:** nema testa za ovaj slučaj, pa verujem da je propust nastao spajanjem dve funkcionalnosti. Exploration tim treba da potvrdi da nije namerno.

**3. Analitika pretraga otkriva gde su skrivene tačke: nisko do srednje**
- **Scenario:** istraživač sam upiše pretrage po delovima grada, pa otvori analitiku. Ona za zonu od oko 1 km² navodi turu koja tuda prolazi, računajući i tačke skrivene do kupovine.
- **Uzrok:** `SearchZoneAnalytics.ZonesOf` uzima sve ključne tačke. To krši vaše pravilo da mapa ne otkriva nekupljenu lokaciju.
- **Ispravka:** za tuđe ture računati samo javno vidljive tačke.

**4. Nema ograničenja količine: srednje za javni server**
- **Blogovi:** tekst i komentari nemaju najveću dužinu (jedini limit je 6 MB po zahtevu), a lista vraća sve komentare. Nekoliko ogromnih komentara može da uspori ili obori listu svima.
- **Generisanje govora:** svaki korisnik može bez kraja da generiše i briše priče. Ako je Azure ključ podešen, to troši vaš novac.
- **Fajlovi:** slika i zvuk se snimaju pre provere da li tura sme da se menja. Odbijeni zahtevi zato ostavljaju do 5 MB na disku.
- **Analitika:** period nije ograničen, pa jedan zahtev može da traži hiljade godina po nedeljama.

**5. Sitnije: nisko**
- **Lažne pretrage:** jedan korisnik može da ih upiše koliko želi i tako iskrivi analitiku autorima.
- **Istovremena izmena i objava:** `Tour` nema `Version`, pa autor može da izmeni tačku dok objava traje i zaobiđe njene provere.
- **Autori komentara:** odgovor sadrži `UserId`. Uz rang-listu potrage iz Games, on može da se poveže sa email adresom.

### Provereno i ispravno

| Pokušaj | Šta ga zaustavlja |
|---|---|
| Tuđa tura, izvedba ili nacrt bloga | Provera vlasnika, odgovor 404 |
| Izmena ili brisanje tuđeg komentara | Provera autora komentara |
| Tajne i skrivene tačke na strani ture | Uklanjaju se pre slanja |
| Pokretanje nekupljene ture | Provera kupovine |
| Zahtev za povraćaj, pa pokretanje ture | Ponovna provera pri odobravanju, za lične okolnosti |
| Dve ture u toku istovremeno | Jedinstveni indeks |
| Čitanje drugih fajlova preko imena zvuka | Koristi se samo ime fajla |

Proverio sam i da li predlozi izazova autoru otkrivaju skrivenu lokaciju preko udaljenosti. **Ne otkrivaju**, jer se udaljenost meri do javne početne tačke.

### Sledeći korak

Od funkcionalnih modula time su pokrivene oblasti 1–4 u Explorationu i Socialu, 1–2 u Paymentu i 3–4 u Games. Predlažem da sledeće bude oblast 5, prijava i token. Tu već imamo dva signala: neuspešne prijave se ne broje, a token stoji u `localStorage`. Posle toga ostaju oblasti 6 i 7, platformski moduli i preostale oblasti u Paymentu i Games.

Da li da nastavim sa oblašću 5?

## 5. Oblast 5: prijava i token

**Pitanje**

> moze, nastavi sa prijavom i tokenom

**Odgovor**

Četvrti prolaz je gotov: oblast 5, prijava i token. **Sam token je ispravno napravljen i proveren. Slabo je ono oko njega: lozinka može da se pogađa bez ograničenja, email se ne potvrđuje, a ukraden token ne može da se poništi.**

I dalje samo čitam kod; ništa nisam menjao ni napadao uživo.

### Nalazi

**1. Aplikacija prihvata javni JWT ključ iz šablona: kritično za javni server**
- **Scenario:** neko kopira `.env.example` i zaboravi da promeni `JWT_KEY`. Ko pročita repozitorijum može sam da napravi važeći administratorski token, bez naloga i lozinke.
- **Uzrok:** ključ iz šablona ima više od 32 znaka, pa prolazi. README traži da se promeni, ali to niko ne proverava. Ovo ide uz raniji nalaz o demo administratoru sa javnom lozinkom.
- **Ispravka:** da se server ne pokrene sa ključem iz šablona, ili da šablon ostavi to polje prazno. Compose tada već prijavljuje grešku.

**2. Lozinka može da se pogađa bez ograničenja: visoko**
- **Scenario:** skripta šalje hiljade pokušaja na jedan nalog, uključujući administratorski.
- **Uzrok:** `IdentityController.cs` koristi `CheckPasswordAsync`, koji ne broji neuspehe i ne zaključava nalog. Ne postoji ni ograničenje broja zahteva. Pravilo od najmanje 6 znakova dodatno olakšava pogađanje.
- **Ispravka:** ASP.NET Identity već ima brojanje neuspeha i privremeno zaključavanje, pa nova biblioteka nije potrebna.

**3. Email se ne potvrđuje: srednje**
- **Scenario:** napadač se registruje sa tuđom adresom pre vlasnika. Poklon kartice poslate na tu adresu stižu njemu, a pravi vlasnik više ne može da se registruje.
- **Uzrok:** `Register` odmah izdaje token, a Payment primaoca kartice traži samo po emailu.
- **Ispravka:** potvrda adrese linkom. Mail modul već postoji, ali je ovo nova funkcionalnost.

**4. Ukraden token važi do 6 sati i ne može da se poništi: srednje**
- **Uzrok:** odjava samo briše token iz pregledača, a server ga i dalje prihvata. Trajanje je 360 minuta (`appsettings.json`), dok je u razvoju 60.
- **Povezano:** ne postoje promena lozinke, reset ni blokiranje naloga. Žrtva zato ne može da izbaci napadača koji zna lozinku.
- **Ispravka:** kraće trajanje, zatim promena lozinke. Poništavanje tokena traži veću izmenu.

**5. Nema HTTPS-a u Docker postavci: visoko za javni server**
- **Uzrok:** nginx sluša samo port 80, pa lozinka i token putuju nešifrovano. Na svom računaru to nije problem.
- **Ispravka:** HTTPS ispred aplikacije pre javnog postavljanja.

**6. Može da se sazna ko ima nalog: nisko**
- Registracija javlja da je email zauzet. Prijava vraća istu poruku u oba slučaja, ali za nepostojeći nalog verovatno odgovara brže, jer preskače proveru lozinke. To nisam merio.

### Svesni kompromis: token u `localStorage`

Van baze znanja: token u `localStorage` može da pročita svaki skript koji se izvrši na stranici. Kolačić sa oznakom `HttpOnly` to sprečava, ali traži zaštitu od lažnih zahteva sa drugih sajtova (CSRF).

Za kurs bih ostavio `localStorage`. Rizik zavisi od toga da li tuđ skript može da se izvrši. Do sada nisam našao takvo mesto, a detaljno to proveravam u oblasti 6. Google Analytics je jedini spoljni skript koji sam video, i učitava se tek uz pristanak.

### Provereno i ispravno

| Pokušaj | Šta ga zaustavlja |
|---|---|
| Izmenjen ili istekao token | Provera potpisa, izdavaoca, publike i roka |
| Registracija kao administrator | Uloga je na serveru uvek `explorer` |
| Izmena uloge u pregledaču | Server ponovo proverava ulogu |
| Pristup bez prijave | Zaštićeni su svi kontroleri osim prijave i zvuka priča, koji su namerno javni |
| Slanje tokena spoljnim servisima | Ide samo na adrese koje počinju sa `/api/` |
| Preusmeravanje na tuđ sajt posle prijave | `safeReturnUrl` |
| Token u logu zbog obaveštenja uživo | nginx za tu adresu ne piše pristupni log |

Nedostaje i jedna zaštita za ubuduće: endpoint bez `[Authorize]` je automatski javan. Podrazumevano pravilo „prijava je obavezna” sprečilo bi da ga neko zaboravi.

### Sledeći korak

Sve ispravke odavde pripadaju platformskom timu, a najisplativije su 1 i 2, jer su male. Ostaju oblast 6 (opasan unos), oblast 7 (konfiguracija i paketi), platformski moduli i preostale oblasti u Paymentu i Games.

Da li da nastavim sa oblašću 6?

## 6. Oblast 6: opasan unos

**Pitanje**

> ajde nastavi

<details>
<summary>Poruke iz toka rada</summary>

- `NaN` je potvrđen: zapisan u navodnicima, prolazi i JSON i proveru udaljenosti. Još proveravam da li neko polje sa istim problemom može da pokvari stranicu *drugom* korisniku.
- Našao sam ozbiljniji slučaj iste vrste: oznaka `null` u zabeleženoj pretrazi. Ona se nigde ne odbija, a analitika nad svakom oznakom poziva `Trim()`. Proveravam i to na istom privremenom programu.

</details>

**Odgovor**

Peti prolaz je gotov: oblast 6, opasan unos. **Klasični napadi ne prolaze: nisam našao mesto za SQL injection, XSS ni opasan fajl. Našao sam ipak dva neobična unosa koja server prihvata, a ne bi smeo.**

Ovog puta sam oba sumnjiva mesta i pokrenuo, u dva mala programa van projekta, nad vašim prevedenim domenskim kodom. Celu aplikaciju nisam pokretao, a u repozitorijumu ništa nije promenjeno.

### Nalazi

**1. Jedna pretraga može da obori analitiku svim autorima: srednje**
- **Scenario:** istraživač zabeleži pretragu sa oznakom `null` (`"tags": [null]`). Svaki autor koji potom otvori analitiku za tu oblast i period dobija grešku 500, dok se taj red ne obriše iz baze.
- **Uzrok:** `LocationSearchCriteria` ne proverava oznake, a `SearchZoneAnalytics.TopTags` nad svakom poziva `Trim()`.
- **Provereno:** JSON prihvata takvu oznaku, a analitika sa njom puca. Upis u bazu nisam probao, ali u kodu ne vidim šta bi ga zaustavilo.
- **Ispravka:** odbiti praznu oznaku, kao što `PreferenceCriteria` već radi.

**2. `"NaN"` umesto koordinate prolazi proveru udaljenosti: nisko**
- **Scenario:** igrač pošalje `"latitude": "NaN"` i započne kviz, duel ili potragu sa bilo kog mesta.
- **Uzrok:** `Location` u Games proverava samo granice, a svako poređenje sa `NaN` je netačno. Zato ni „predaleko si” nikad nije tačno.
- **Provereno:** `NaN` prolazi i JSON i proveru dometa.
- **Zašto nisko:** isto se već postiže slanjem lažne lokacije. Skrivene tačke nisu pogođene, jer `ChallengeLocation` odbija `NaN`.
- **Ispravka:** `double.IsFinite` u `Location`, kao u Explorationu. `Coordinates` u modulu Positions ima isti propust.

**3. Sitnije: nisko**
- **Ogroman broj strane:** deo listi (ture, blogovi, novčanik, obaveštenja) nema gornju granicu, pa broj može da se prelije i verovatno vrati 500. Games to već rešava.
- **Nepostojeća težina ili prevoz:** `Tour` i `TransportTime` ne proveravaju da li vrednost postoji, pa broj 99 može da završi u javnoj turi.
- **Zaštitna zaglavlja:** nginx ne šalje `Content-Security-Policy` ni `X-Content-Type-Options`. To nije rupa, ali bi ublažilo buduću grešku, posebno zato što je token u `localStorage`.

### Provereno i ispravno

| Pokušaj | Šta ga zaustavlja |
|---|---|
| SQL injection | Sirov SQL postoji samo u testovima |
| Skript u nazivu, komentaru ili opisu | Angular ga prikazuje kao tekst |
| Skript u nazivu na mapi | Mapa ga ubacuje kao tekst (`textContent`, `escapeHtml`) |
| HTML ili SVG predstavljen kao slika | Provera početka fajla; ekstenziju bira server |
| Izlazak iz foldera preko imena fajla | Koristi se samo ime fajla, a novo ime je nasumično |
| GPS lokacija u fotografiji | Server briše metapodatke |
| Link obaveštenja ka drugom sajtu | `NotificationLink` prima samo unutrašnje putanje |
| Ubacivanje koda u tekst za Azure govor | Tekst se pravilno kodira |
| Navođenje servera da zove tuđu adresu | Korisnik ne može da zada adresu |

Time se potvrđuje i pretpostavka iz prošlog prolaza: nisam našao mesto na kom bi tuđ skript mogao da ukrade token.

**Napomena o privatnosti:** kada mapa crta rutu do cilja, pregledač šalje polaznu poziciju i cilj javnom OSRM servisu. To je očekivano, ali korisnici treba da znaju.

### Sledeći korak

Ostaju oblast 7 (konfiguracija i paketi), platformski moduli i preostale oblasti u Paymentu i Games. Posle toga bih sve nalaze spojio u jednu listu po prioritetu i timu.

Da li da nastavim sa oblašću 7? Za proveru ranjivosti paketa pokrenuo bih `dotnet list package --vulnerable` i `npm audit`, koji javnim servisima šalju spisak paketa i verzija, ali ne i vaš kod.

## 7. Oblast 7: konfiguracija i paketi

**Pitanje**

> može, nastavi sa konfiguracijom i paketima

<details>
<summary>Poruke iz toka rada</summary>

- Puna provera npm paketa je istekla bez rezultata, pa je ponavljam. Uporedo proveravam šta tačno pogađaju pronađene ranjivosti.

</details>

**Odgovor**

Šesti prolaz je gotov: oblast 7, konfiguracija i paketi. **U repozitorijumu i njegovoj istoriji nisam našao nijednu pravu tajnu. Glavni problem je što je Docker postavka pravljena za lokalni rad, pa nije spremna za javni server.**

Pokrenuo sam provere ranjivosti za NuGet i npm. Pakete nisam menjao, a Docker nisam pokretao.

### Nalazi

**1. Baza i server su otvoreni prema mreži: visoko za javni server**
- **Scenario:** ko dođe do adrese servera može da se povezuje direktno na bazu (port 5433). Lozinka iz šablona je `change-me`.
- **Uzrok:** `docker-compose.yml` otvara portove baze i servera na svim adresama računara. Aplikacija uz to radi pod glavnim nalogom baze (`POSTGRES_USER`), koji sme sve.
- **Ispravka:** vezati ih za `127.0.0.1`. pgAdmin na istom računaru i dalje radi.

**2. Zastareli razvojni alati: srednje, za računare tima**

`npm audit` prijavljuje 37 ranjivih paketa: 4 kritična, 13 visokih i 20 srednjih. Broj zvuči gore nego što jeste:

| Deo | Stanje |
|---|---|
| Kritični (`vite`, `piscina`, `cross-spawn`, `@angular/build`) | Razvojni alati, ne stižu do korisnika |
| `@angular/router` | Propusti pogađaju renderovanje na serveru, koje ne koristite |
| `ws`, `zod` | Po opisu propusta ne vidim da pogađaju klijent u pregledaču |

- **Najvažnije:** jedan propust u `vite` dozvoljava izvršavanje koda ako je razvojni server otvoren prema mreži. Vaš po podrazumevanom sluša samo lokalno, pa do ispravke ne pokrećite `ng serve --host 0.0.0.0`.
- **Ispravka:** `npm audit fix`, pa build i testovi. Menja `package-lock.json`, dakle ide preko platformskog tima.

**3. CI ne proverava npm pakete: nisko**
- NuGet nove ranjivosti prijavljuje pri buildu, a vi upozorenja tretirate kao greške. Za npm takve provere nema, pa se ovih 37 nakupilo neprimećeno.

**4. Sitnije: nisko**
- `/design-preview` je javno dostupan i u produkciji. Stranice za poslove i mejl traže administratora, pa je ovo više neuredno nego opasno.
- Slanje mejla ne uključuje šifrovanu vezu ka mail serveru. To je važno tek kada se poveže pravi server.

### Van bezbednosti: Docker možda ne može da se pokrene

`DiskAudioStorage` pri pokretanju pravi folder `/app/audio`, a kontejner radi pod ograničenim korisnikom kome je dodeljen samo folder `images`. **Očekujem da server zato padne pri startu, ali to nisam proverio.** I ako se pokrene, snimci priča nestaju pri ponovnom pravljenju kontejnera, jer za njih nema volumena.

### Svesni kompromis: AutoMapper 16.1.1

Verzija ima dve prijavljene ranjivosti visokog nivoa, a tim ih je svesno prihvatio. **Za vaš kod se slažem s tom odlukom.** Obe traže duboko ugnežđene podatke koji se preslikavaju rekurzivno, a vaša četiri mapiranja (ture i blogovi) nisu takva. Odluku treba ponovo pogledati ako neko doda rekurzivno mapiranje.

### Provereno i ispravno

| Provera | Rezultat |
|---|---|
| Ključevi i lozinke u kodu i istoriji konfiguracije | Samo razvojne i demo vrednosti |
| `.env` u repozitorijumu | Nikad nije dodat |
| Detalji greške ka korisniku | Neočekivane greške daju samo opštu poruku |
| Scalar i OpenAPI | Samo u razvoju |
| Server u kontejneru | Ne radi kao `root` |
| Ostali NuGet paketi | U prikazanom rezultatu nema drugih ranjivosti |
| Naslov ili opis PR-a kao komanda u CI | Ne ubacuju se u skripte |

### Sledeći korak

Prošli smo svih sedam oblasti, ali ne svaku u svakom modulu. Ostaju oblasti 1–2 u Games, 3–4 u Paymentu i platformski moduli (Notifications, Positions, Jobs, Mail).

Predlažem da prvo završim taj ostatak, pa sve nalaze spojim u jednu listu po prioritetu i timu. Da li da nastavim tako?

## 8. Games, dubinska analiza

**Pitanje**

> ocu da analiziramo dublje games, reci mi sve probleme i potencijalna resenja

<details>
<summary>Poruke iz toka rada</summary>

- Čitam ceo Games modul redom: servise, domen, bazu i pozadinske poslove, uključujući oblasti 1–2 koje su ostale.
- Pročitao sam servise, domen i bazu, i već vidim nekoliko novih problema. Pre izveštaja proveravam kvartove i Payment deo korpe, jer od njih zavise dva sumnjiva nalaza.
- Domen je pročitan. Tri nova nalaza mogu da dokažem na samom domenskom kodu, pa ih pokrećem u privremenom programu van projekta.

</details>

**Odgovor**

Games je pregledan do kraja, za svih šest oblasti koje se tiču koda. **Nema kritičnih rupa: igrač ne može da menja tuđe pokušaje, ciljeve ni XP. Slabosti su u pravilima igre, istovremenim zahtevima i privatnosti.**

Nalaze 3, 4 i 8 i `NaN` iz nalaza 9 potvrdio sam pokretanjem domenskog koda van projekta. Ostalo je zaključeno čitanjem. Ništa nije menjano.

### Srednje

**1. Duel otkriva odgovore kviza koji još nosi XP**
- **Problem:** posle svake runde vide se tačni odgovori. Igrač odigra duel, pa reši isti kviz za pun XP. Može i sam, sa dva naloga.
- **Rešenje:** duel dozvoliti samo igračima koji su taj kviz već rešili (pravilo u `DuelOpening`). Samo sakrivanje odgovora nije dovoljno, jer se pitanja i dalje vide unapred.

**2. Mejlovi igrača su vidljivi drugima**
- **Problem:** rang-lista potrage prikazuje mejlove svakom istraživaču. Kod duela ima 4 cifre i neograničeno pokušaja, pa stranac može da pogodi otvoren duel, uđe i vidi mejl.
- **Rešenje:** prikazivati nadimak, koji već postoji u `DistrictParticipant`. Za duel uz to duži kod ili ograničen broj pokušaja.

**3. Izmena kviza daje više XP nego što kviz vredi** (novo, potvrđeno)
- **Problem:** igrač odgovori na 3 od 4 pitanja, a administrator vrati kviz u nacrt, izmeni ga i objavi. Pitanja dobijaju nove ID-jeve, a stari odgovori se i dalje broje. U probi je kviz od 40 XP dao 70.
- **Rešenje:** pri završetku sabirati samo odgovore na trenutna pitanja. Alternativa je zabrana vraćanja u nacrt dok ima započetih pokušaja.

**4. Kvart se brani bez ijednog rešenog izazova** (novo, potvrđeno)
- **Problem:** ponovna aktivacija istog društvenog izazova računa se kao odbrana. U probi je vlasnik tako zadržao kvart 30 dana. Isto važi za potragu: započni, napusti, ponovi.
- **Rešenje:** kao odbranu računati samo prvu aktivaciju svakog izazova. Prvo proverite specifikaciju, jer je pravilo možda namerno blago.

**5. Povučena potraga i dalje može da se kupi** (novo)
- **Problem:** `AddToCartAsync` ne proverava stanje potrage, a započeti se može samo objavljena. Kupac plati nešto što ne može da igra.
- **Rešenje:** proveriti stanje u Games pre poziva Paymenta. Pošto korpa može da se pozove i direktno preko Paymenta, potpuno rešenje je dogovor o povlačenju proizvoda.

**6. Odigrana potraga može da se refundira**
- **Problem:** Payment pita samo Exploration da li je sadržaj započet. Novo: posle refundacije započeta potraga može i da se završi, jer se kupovina proverava samo na početku.
- **Rešenje:** Games kroz `IGamesApi` odgovara da li je potraga započeta, a Payment to pita. To je promena ugovora između timova.

**7. Istovremeni zahtevi prepisuju jedan drugi** (prošireno)

`Version` štiti kvartove, ciljeve i lokacijske izazove, ali ne i ovo:

| Gde | Šta može da se desi |
|---|---|
| Duel | Dvoje uđu istovremeno, a jedan bude prepisan |
| Društveni izazov | Nastanu dve izvedbe, pa se ekipa podeli; ili prijava jednog igrača obriše drugog |
| Potraga | Dva pokušaja u toku, pa svaki sledeći zahtev vraća 500 |

- **Najvažniji je društveni izazov**, jer se igrači tu po prirodi javljaju u istom trenutku.
- **Rešenje:** `Version` na `Duel`, `SocialChallengeRun` i `TreasureHuntAttempt`, plus jedinstven indeks za jednu aktivnu izvedbu i jedan pokušaj u toku. Potrebna je migracija. Klijent na 409 treba da ponovi prijavu lokacije.

### Nisko

**8. Društveni izazov:** povučen izazov i dalje dodeljuje nagrade (potvrđeno), a isto važi i posle isteka vremena. Uz to, vreme se računa po zoni servera, a Docker postavka je ne zadaje, pa bi termini verovatno kasnili sat ili dva. **Rešenje:** proveriti stanje i vreme i u `ReportLocation`, i koristiti zonu `Europe/Belgrade` kao `DistrictCalendar`.

**9. Neispravan unos:** `"NaN"` prolazi proveru dometa, `SelectedOptions: null` u duelu daje 500, kao i predugačak naziv kviza. **Rešenje:** `double.IsFinite` u `Location`, `?? []` kao u kvizu i provera dužine naziva.

**10. Skrivene tačke:** skripta može da ih traži neograničenim pokušajima. **Rešenje:** ograničiti učestalost provera.

**11. Proba potrage:** igrač nauči rešenja, napusti potragu, pa je ponovi za najbolje vreme i bedž. **Rešenje:** vreme računati od prvog pokušaja.

**12. Zaglavljen pokušaj potrage:** ako server padne između čuvanja i zakazivanja roka, pokušaj ostaje „u toku”, pa potraga ne može da se arhivira. **Rešenje:** periodični posao, kao za kvartove.

**13. Dueli se učitavaju svi:** završen duel u bazi ostaje `InProgress`, pa svako otvaranje učitava celu istoriju igrača. **Rešenje:** u upitu ograničiti na skorije duele.

### Svesni kompromis

Lokaciju šalje pregledač i može da se lažira. Zato jedna osoba sa više naloga može sama da reši društveni izazov. Bez potvrde mejla to se ne može pouzdano sprečiti.

### Kojim redom

1. **Pre spajanja grane sa duelom:** 1, duel iz 2 i 7, `null` iz 9 i 13.
2. **Male izmene u vašem modulu:** 3, 8 i ostatak 9.
3. **Uz migraciju:** ostatak 7.
4. **Uz dogovor:** 4 sa autorom kvartova, 5 i 6 sa Payment timom.

Da li želiš da krenem u ispravke za duel na trenutnoj grani, ili da prvo završim analizu Paymenta i platformskih modula?
