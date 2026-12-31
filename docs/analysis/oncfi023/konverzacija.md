# Analiza upotrebljivosti korisničkog interfejsa

- Autor: `oncfi023`
- Datum: 31.12.2026.
- Vrsta analize: **stručni pregled upotrebljivosti**, prolaskom kroz aplikaciju kao korisnik
- Obim: kupovina ture, izvedba ture, pravljenje i objava ture
- Stanje koda: `development` na commit-u `89d335c`, uz dve lokalne nekomitovane izmene na serveru
- Alat: Claude Code; kod aplikacije tokom analize nije menjan

Dokument sadrži pitanja i odgovore iz razgovora. Kratke poruke iz toka rada su izdvojene u sklopive delove, a izlazi alata su izostavljeni. Skripte i snimci ekrana su u direktorijumu [prateci-materijal](prateci-materijal/README.md).

## Rezime

| Tok | Problema | Ozbiljnih | Najvažniji nalaz |
|---|---|---|---|
| Kupovina ture | 16 | 3 | Kupon nestaje pri povratku u korpu |
| Izvedba ture | 17 | 4 | „Pokreni turu" posle napuštanja trajno briše mogućnost nastavka |
| Pravljenje i objava ture | 18 | 5 | Tura sa kratkim opisom nikad ne može da se objavi |

**Ispravka nalaza:** u toku 2, uz nalaz 2, piše da se problem uvek javlja ako poslednja tačka ima izazov. To nije tačno, jer poslednja tačka ne sme da ima izazov. Problem važi za ranije tačke. Tekst odgovora je ostavljen kakav je bio, a ispravka je data i u potezu 5.

**Ispravka toka rada:** u potezu 4 piše da prazna forma za novu turu ćuti. Na pravi klik poruku ipak prikazuje pregledač, na svom jeziku, pa to nije uvršteno u nalaze.

Tok u kom administrator pravi kviz bio je predložen, ali nije analiziran.

---

## Potez 1: Šta se analizira

### Prompt

> Želim da sprovedemo analizu upotrebljivosti korisnickog interfejsa
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

<details>
<summary>Tok rada</summary>

- Prvo ću proveriti šta baza znanja već pokriva i koje ekrane aplikacija ima, da objašnjenje bude konkretno.

</details>

### Odgovor agenta

Van baze znanja: upotrebljivost je mera koliko **određen korisnik** uspešno obavi **određen zadatak**, uz koliko truda i grešaka. Zato „analiziraj kvalitet" ne vodi daleko: bez korisnika i zadatka dobićeš opšte primedbe o bojama i razmacima. Bolje je analizirati tokove nego pojedinačne ekrane.

#### Šta gledati dok korisnik prolazi kroz zadatak

| Pitanje | Primer u vašoj aplikaciji |
|---|---|
| **1. Snalaženje:** da li zna gde je i šta je sledeći korak? | Autor od nove ture do objave prolazi kroz tačke, naraciju, vremena i dostupnost. Vidi li šta još nedostaje? |
| **2. Povratna informacija:** da li zna šta se desilo? | Šta vidi dok se naracija generiše, a šta kad je lista tura prazna? |
| **3. Greške:** da li ih sistem sprečava i pomaže da se isprave? | Ako plaćanje ne uspe, da li piše zašto i šta dalje? Traži li se potvrda pre nepovratne radnje? |
| **4. Razumljivost:** da li su nazivi jasni korisniku? | Da li turista razlikuje kupon, popust i poklon karticu? |
| **5. Doslednost:** da li isto izgleda i radi isto? | Module prave različiti podtimovi, pa ovde očekujem najviše problema. |
| **6. Napor:** ima li suvišnih koraka, unosa i pamćenja? | Koliko klikova treba od pronađene do kupljene ture? |
| **7. Pristupačnost i uslovi korišćenja:** da li radi za svakoga i svuda? | Aktivna tura se koristi napolju: telefon, sunce, jedna ruka. Uz to idu kontrast i rad tastaturom. |

#### Šta analizu čini dobrom

- **Mali obim:** 3 do 5 ključnih tokova. Predlažem:
  - turista pronalazi i kupuje turu
  - turista prolazi kroz aktivnu turu
  - autor pravi i objavljuje turu
  - administrator pravi kviz
- **Dokaz uz svaki nalaz:** ekran, korak, šta se desilo i kako to pogađa korisnika. „Forma je nepregledna" nije nalaz. „Posle greške forma briše uneti opis" jeste.
- **Ozbiljnost:** blokira zadatak, usporava ga ili je samo kozmetika. Na nju utiče i koliko se često problem javlja.
- **Odvojeni nalazi i rešenja:** prvo popis problema, pa odluka šta se popravlja.

#### Šta ja mogu, a šta ne

Mogu da prođem tokove u pokrenutoj aplikaciji i proverim ovih sedam pitanja. To je **stručni pregled**: dobro hvata nedoslednosti, loše poruke i nedostajuća stanja. Ne može da pokaže šta stvarne ljude zbunjuje, jer nisam prvi put pred ekranom kao oni. Zato bi bilo dobro da posle toga 3 do 5 osoba van tima uradi iste zadatke dok ih vi posmatrate bez pomaganja.

Iz analize bih izostavio `design-preview`, jer su to prototipovi, kao i kvalitet koda i nove funkcionalnosti.

Za početak predlažem **pronalaženje i kupovinu ture**: tok prolazi kroz dva modula, pa bi trebalo brzo da pokaže i nedoslednosti među timovima. Na njemu bismo proverili i da li vam format nalaza odgovara pre nego što pređemo na ostale.

Da li da krenemo od tog toka ili ti je neki drugi važniji?

---

## Potez 2: Tok 1: kupovina ture

### Prompt

> Kupovina ture
> Prolazim od pronalaženja do kupovine ture i popisujem nalaze, bez popravki

<details>
<summary>Tok rada</summary>

- Počinjem od koda ovog toka i načina pokretanja, a zatim prolazim kroz aplikaciju kao turista.
- Demo ture su sve besplatne, pa će za pravu kupovinu trebati i tura sa cenom. Prvo gledam ostatak koda i kako da koristim zasebnu bazu, da ne diram tvoje podatke.
- Kod sam pročitao. Pokrećem aplikaciju nad zasebnom bazom `explorer_usability`, tako da tvoja razvojna baza ostaje netaknuta.
- Bezbednosna provera je zaustavila pokretanje jer `grep -P` ne radi u ovom okruženju. Čitam vrednost na drugi način.
- Oba servera rade. Preko API-ja pripremam podatke samo u test bazi: ture sa cenom, popust, kupon i EC za kupca.
- Podaci su spremni, pa krećem od početne strane kao gost.
- Gost ne može da vidi ture bez naloga. Gledam još početnu stranu za gosta, pa se prijavljujem kao kupac.
- Lista radi. Sada testiram pretragu: kucanje bez kvačica, filtere, povratak sa detalja i prazan rezultat.
- Već su se pokazala dva konkretna problema: „vecernja setnja" ne nalazi „Večernja šetnja", a meniji filtera ostaju otvoreni i preklapaju se. Nastavljam na detalje, povratak i korpu.
- Filteri se pri povratku gube. Dodajem turu u korpu, pa proveravam šta se vidi kada se kupac kasnije vrati na istu turu.
- Ture u korpi nemaju nikakvu oznaku na listi ni na svojoj stranici. Sledi plaćanje: nedovoljno sredstava, pogrešan i ispravan kupon, pa kupovina.
- Kad nedostaje EC, korisnik ostaje bez jasnog puta dalje. Proveravam novčanik i da li kupon preživi izmenu korpe, pa završavam kupovinu.
- Najvažniji nalaz do sada: kupon je nestao bez upozorenja kada sam izmenio korpu, pa je plaćeno 120 umesto 108 EC. Još proveravam promenu cene tokom plaćanja, dugme Nazad, telefon i kontrast.
- Na telefonu je raspored polomljen: kupon se ne može koristiti, a naziv i cena se preklapaju. Proveravam da li je telefon uopšte u planu projekta, pa još tok besplatne ture i fokus tastature.
- Prolazak je završen. Čistim za sobom: odjavljujem demo nalog, gasim servere i uklanjam test bazu i slike koje je napravila moja skripta.

</details>

### Odgovor agenta

Kupovina na računaru uspeva od početka do kraja, ali sam našao **16 problema, od toga 3 ozbiljna**. Prošao sam tok kao gost i kao turista, na računaru i na širini telefona (375 px). Kod nisam menjao.

#### Ozbiljno: korisnik gubi novac ili ne može dalje

| # | Gde | Šta se dešava | Posledica |
|---|---|---|---|
| 1 | Plaćanje → korpa → plaćanje | Primenjen kupon nestaje bez poruke. Prema kodu, nestaje i poklon kartica, čak i kad se korpa ne menja. | Platio sam 120 umesto 108 EC. |
| 2 | Korpa i plaćanje na telefonu | Kartica sa iznosom prekriva ture i polje za kupon. Na listi tura cena prelazi preko naziva. | Kupon praktično ne može da se unese. |
| 3 | Plaćanje bez dovoljno EC | Piše samo da EC uplaćuje administrator, bez načina da se zatraži uplata. Predlaže se poklon kartica i kad je kupac nema. | Kupac može samo da odustane ili izbaci turu. |

#### Srednje: usporava ili zbunjuje

| # | Gde | Šta se dešava |
|---|---|---|
| 4 | Pretraga | „vecernja setnja" ne nalazi „Večernja šetnja". |
| 5 | Povratak sa ture na listu | Pretraga i filteri se brišu. |
| 6 | Tura koja je već u korpi | Lista to ne pokazuje. Posle osvežavanja strana ture opet nudi „Dodaj u korpu", pa javlja grešku bez linka ka korpi. |
| 7 | Potvrda kupovine | „Pokreni turu" samo otvara stranu ture. Tamo je isto dugme isključeno dok se ne postavi pozicija. |
| 8 | Dugme Nazad posle kupovine | Crvena greška „Pripremljena kupovina ne postoji", iako je kupovina uspela. |
| 9 | Besplatna tura | Prolazi kroz korpu, kupon i dugme „Plati 0 EC". |
| 10 | Gost | Ne može da vidi ture ni cene bez naloga. Primeri tura na početnoj su izmišljeni i vode na registraciju. |
| 11 | Strana ture pre kupovine | Ne piše koliko tačaka se otključava ni ko je autor. |

#### Sitno

| # | Šta se dešava |
|---|---|
| 12 | Meniji filtera se ne zatvaraju klikom sa strane i preklapaju se. |
| 13 | Mešaju se „ti" i „vi" („Osveži korpu" / „Nedostaje vam"), kao i „proizvod" i „tura". |
| 14 | Posle „Dodaj u korpu" gubi se fokus tastature. Prema kodu, čitač ekrana ne dobija poruku o uspehu. |
| 15 | Naslovi „Korpa" i „Šta plaćate" su zalepljeni za kartice, a dugme za ceo ekran delom prekriva „+" na mapi. |
| 16 | Samo iz koda: za 5 i više tura piše „5 ture", a neke greške servera stižu na engleskom. |

#### Šta radi dobro
- Kada se cena promeni tokom plaćanja, kupovina se zaustavlja i traži potvrdu nove cene.
- Pre plaćanja se vidi stanje novčanika posle kupovine.
- Pogrešan kupon daje jasnu poruku, a kod može da se unese i malim slovima.

#### Ograničenja
- Poklon karticu i ceo tok samo tastaturom nisam isprobao.
- Kontrast sam merio samo na strani plaćanja i tamo je dobar.
- Dokumentacija ne kaže da li je telefon podržan. Ako nije, nalaz 2 je manje hitan.

Test bazu sam obrisao, a tvoja baza `explorer` nije dirana. Za probne ture sam uzeo prvu sliku iz `backend/Host.Api/images`. Ispostavilo se da je na njoj osoba; kopije sam obrisao, a original je ostao.

Da li da na isti način pređem na sledeći tok, prolazak kroz aktivnu turu?

---

## Potez 3: Tok 2: izvedba ture

### Prompt

> Pređi na aktivnu turu
> Prolazim tok aktivne ture i popisujem nalaze, bez popravki

<details>
<summary>Tok rada</summary>

- Ponovo podižem zasebnu test bazu, ovog puta sa neutralnom slikom, i čitam kod aktivne ture.
- Kod je jasan. Za realan prolazak treba tura sa detaljima na slici, zvučnom pričom i zaključanim poglavljem, pa gledam kako da je pripremim.
- Kvizu trebaju bar četiri pitanja, a kod glasa je drugačiji. Ispravljam skriptu i pravim novu turu.
- Tura sa pričama, kvizom i detaljima je spremna. Prijavljujem se i pokrećem je kao turista.
- Klikćem poziciju malo dalje od prve tačke i pokrećem turu.
- Dobar prvi utisak, ali dugmad za zum su pod panelom „Priče tačaka". Klikćem na samu oznaku tačke, što bi korisnik verovatno prvo probao.
- Dolazak na tačku lepo radi, ali prozor ne pominje da na slici ima detalja za pronalaženje. Slušam priču, pa otvaram „Priču ture".
- Osvežavanje strane čuva napredak. Sada idem na drugu tačku, čija je priča zaključana kvizom, i pratim ceo odlazak na kviz i povratak.
- Kviz je rešen, ali njegova strana ne kaže da je priča u turi sada spremna. Vraćam se na turu i proveravam da li se išta vidi, a uzgred gledam i prikaz na telefonu.
- Na telefonu se ne vide ni moja pozicija ni put do tačke, a donja dva panela stoje jedan preko drugog. Proveravam to, pa napuštanje i nastavak ture.
- Ovo je važno: posle napuštanja se prvo nudi „Pokreni turu", a nastavak je negde u kartici „Istorija". Proveravam šta se desi sa napretkom ako korisnik klikne na to dugme.
- Potvrđeno: „Pokreni turu" pravi novu izvedbu sa 0 od 4, a dugme za nastavak stare nestaje. Napredak od 50% je trajno izgubljen, bez upozorenja. Sada završavam turu.
- Zaključana priča se na kraju prikazuje kao prazna stavka, bez objašnjenja. Proveravam može li se otključati naknadno, šta ostaje posle osvežavanja i kako izgleda pad servera tokom ture.
- Još jedna provera: šta korisnik vidi kada na terenu izgubi mrežu i kada se ona vrati. Simuliram prekid samo u pregledaču.
- Greška ostaje i posle povratka mreže. Prolazak je završen, pa čistim test okruženje.
- Tri zvučna fajla su iz moje skripte: folder je pre nje bio prazan, a vremena se poklapaju. Brišem njih i test bazu.

</details>

### Odgovor agenta

Na računaru tura može da se prođe od pokretanja do završetka, ali sam našao **17 problema, od toga 4 ozbiljna**. Turista tu može trajno da izgubi napredak i priče, a na telefonu ne vidi kuda ide. Prošao sam turu sa četiri tačke, zvučnim pričama, detaljima na slici i kvizom. Kod nisam menjao.

#### Ozbiljno: gubi se sadržaj ili tura ne može da se prati

| # | Gde | Šta se dešava | Posledica |
|---|---|---|---|
| 1 | Posle napuštanja ture | Otvara se strana ture sa dugmetom „Pokreni turu", koje počinje od nule. Stara izvedba više ne može da se nastavi. | Izgubio sam 50% napretka bez upozorenja. |
| 2 | Završetak ture sa zaključanom pričom | Tura se završava čim stignete do poslednje tačke. Zaključana priča ostaje prazna stavka, bez objašnjenja i dugmeta. | Priča u toj izvedbi više ne može da se otključa. Prema kodu, ako poslednja tačka ima izazov, to važi uvek. |
| 3 | Mapa na telefonu | Na ekranu se ne vide ni moja pozicija, ni put, ni ijedna tačka. | Turista ne vidi kuda da ide, a tura se prolazi napolju. |
| 4 | Donji paneli na telefonu | „Priče tačaka" potpuno prekrivaju „Priču ture". | Dok je tako, tajne, detalji i otključavanje nisu dostupni. |

#### Srednje: usporava ili zbunjuje

| # | Gde | Šta se dešava |
|---|---|---|
| 5 | Nastavak napuštene ture | Dugme „Nastavi" je tek u tabeli, u kartici „Istorija". Vrh strane „Moja putovanja" ga ne pominje. |
| 6 | Povratak sa rešenog kviza | Ništa ne kaže da priča sada može da se otključa. Treba otvoriti panel i kliknuti „Otključaj". |
| 7 | Ponovni prolazak ture | Za već rešen kviz i dalje piše „Priča je zaključana" i „Reši izazov". |
| 8 | Dolazak na tačku | Prozor ne pominje detalje za pronalaženje, pa se lako propuste. |
| 9 | Prekid mreže | „Provera pozicije nije uspela" ostaje i kad se mreža vrati. Ne piše ni da se provera sama ponavlja. |
| 10 | Dolazak na tačku preko reda | Stajao sam kod tačke 2 dok je sledeća bila 1, a aplikacija to nije objasnila. Ne piše ni da je dovoljno prići na 50 m. |
| 11 | Pokretanje druge ture | Javlja „Već vam je u toku druga tura", bez njenog imena i linka u poruci. |
| 12 | Kraj ture | Nema trajanja, pređenog puta ni linka ka pregledu obilaska. Posle osvežavanja piše „Nemate turu u toku". |

#### Sitno

| # | Šta se dešava |
|---|---|
| 13 | „Priča ture" i „Priče tačaka" zvuče isto, a prvo je tekst, drugo zvuk. |
| 14 | Oznaka „Bez izazova" stoji uz priču i ne govori turisti ništa korisno. |
| 15 | Panel „Priče tačaka" prekriva dugmad za zum i na računaru. |
| 16 | Prozor za dolazak na tačku ne zatvara Escape i ne preuzima fokus tastature. |
| 17 | „Pronašao sam" pretpostavlja muški rod. |

#### Šta radi dobro
- Sledeća tačka, udaljenost i vreme hoda vide se na prvi pogled.
- Osvežavanje strane čuva napredak.
- Traka „Tura u toku" vraća na turu sa drugih strana.
- Zvučna priča ima i tekst.

#### Zajedničko sa kupovinom
Tri obrasca se ponavljaju u oba toka:
- **Gubitak bez upozorenja:** kupon tamo, napredak ovde.
- **Raspored na telefonu:** oba toka su na njemu polomljena.
- **Poruke bez sledećeg koraka:** kažu šta ne može, ali ne i šta dalje.

#### Ograničenja
- Poziciju sam postavljao klikom na mapu, jer GPS još ne postoji.
- Prekid mreže sam simulirao u pregledaču.
- Alternativne i sezonski nedostupne tačke nisam proverio.

Test bazu, slike i zvučne fajlove sam obrisao.

Da li da pređem na sledeći tok, u kom autor pravi i objavljuje turu?

---

## Potez 4: Tok 3: autor pravi i objavljuje turu

### Prompt

> Pređi na tok autora
> Prolazim od nove ture do objave i popisujem nalaze, bez popravki

<details>
<summary>Tok rada</summary>

- Treći tok prolazim kao autor koji kreće od prazne ture. Podižem test bazu i čitam ekrane za pravljenje i objavu.
- Kod već nagoveštava ćorsokak: opis kraći od 100 znakova može da se sačuva, a posle ne može ni da se izmeni. Proveravam to uživo, kao novi autor.
- Skraćeni opis je prošao i tura je napravljena. Prazna forma nije pokazala nijednu grešku, pa to proveravam ponovo pravim klikom, a zatim dodajem tačke.
- Prazna forma zaista ćuti: prva greška se vidi tek kad se neko polje dotakne. Potvrđujem pravim klikom, pa dodajem tačke i proveravam gubitak unosa.
- Dve provere koje mnogo znače: šta se desi kad priča nije izabrana, a lista „Pre objave" je cela štiklirana, i koliko lako tura ode u objavu kao besplatna.
- Tura je objavljena kao besplatna jednim klikom, bez potvrde. Ostaju telefon, dostupnost i greške.
- Domen ima promenu cene, pa proveravam da li autor do nje može da dođe. Uz to završavam prolaz crtanjem detalja i odjavljujem demo nalog.
- Novi fajlovi su tačno četiri moje iste nacrtane slike i jedan generisan zvuk. Brišem samo njih i test bazu.

</details>

### Odgovor agenta

Autor može da stigne od prazne ture do objave, ali sam našao **18 problema, od toga 5 ozbiljnih**. Glavni obrazac je da se rane greške kasnije ne mogu ispraviti, a aplikacija to kaže prekasno ili nikako. Napravio sam dve ture i jednu objavio. Kod nisam menjao.

#### Ozbiljno: rad propada ili greška ostaje trajno

| # | Gde | Šta se dešava | Posledica |
|---|---|---|---|
| 1 | Kratak opis | Tura sa opisom od 31 znaka može da se napravi, za objavu treba 100, a opis se posle ne menja. | Tura nikad ne može da se objavi. Dodao sam i tačke i vreme pre nego što me je to zaustavilo. |
| 2 | Objava | „Besplatna" je unapred izabrana, a „Objavi turu" objavljuje odmah, bez potvrde. | Cena posle ne može da se promeni, a ni ključne tačke. Autor lako greškom pokloni turu. |
| 3 | Redosled tačaka | Nova tačka ide uvek na kraj i ne može da se pomeri. | Za zaboravljenu tačku u sredini moraju da se obrišu i ponovo unesu sve posle nje. |
| 4 | Nesačuvana forma tačke | Klik na drugi korak briše naziv, opis, tajnu i sliku, bez upozorenja. | Unos je izgubljen. |
| 5 | Ključne tačke na telefonu | Forma i mapa stoje jedna pored druge, široke oko 150 px. | Unos je jedva upotrebljiv, a „Sačuvaj" je skoro dva ekrana niže. |

#### Srednje: usporava ili zbunjuje

| # | Gde | Šta se dešava |
|---|---|---|
| 6 | Lista „Pre objave" | Sve je štiklirano, a objava se ipak odbija jer priča nije izabrana. Poruka ne kaže koja tačka je u pitanju. |
| 7 | Nova zvučna priča | I jedina verzija mora ručno da se izabere kao aktivna. |
| 8 | Kartica tačke | Ne vidi se da li tačka ima priču, detalje ili alternative. Mora da se otvara jedna po jedna. |
| 9 | Vreme obilaska | Uneo sam 600 minuta umesto 60. To ne može ni da se izmeni ni da se ukloni. |
| 10 | Pogrešna tura | Tura u pripremi ne može da se obriše, pa neuspeli pokušaj ostaje u studiju. |
| 11 | Pregled pre objave | Nema „Pogledaj kao turista" dok je tura u pripremi, iako se posle objave malo šta menja. |
| 12 | Poruke o greškama | Neke su na engleskom, na primer „A tour requires at least one tag." |
| 13 | Oznake ture | Bar jedna je obavezna, ali to piše tek posle slanja forme. |

#### Sitno

| # | Šta se dešava |
|---|---|
| 14 | Stavke bez kvačice u listi „Pre objave" nisu linkovi ka koraku koji treba završiti. |
| 15 | Kad se obeleži detalj na slici, forma se otvori ispod vidljivog dela ekrana. |
| 16 | Forma tačke ima svoj klizač unutar strane, pa su slika i „Sačuvaj" skriveni. |
| 17 | Korak „Dostupnost" nikad ne dobija kvačicu, a ne piše da nije obavezan. |
| 18 | Piše „2 tačaka" i „31 znakova". |

#### Šta radi dobro
- Koraci su jasni i mogu da se otvaraju bilo kojim redom.
- Studio za svaku turu u pripremi pokazuje šta još nedostaje.
- Mapa odmah crta putanju i računa dužinu.
- Strana za novu turu najavljuje da se naziv i opis posle ne menjaju. Ipak, ne sprečava nalaz 1.

#### Zajedničko za sva tri toka
- **Gubitak bez upozorenja:** kupon, napredak u turi i nesačuvana tačka.
- **Telefon:** raspored puca u sva tri toka.
- **Poruke bez sledećeg koraka:** kažu šta ne može, ali ne i gde se to rešava.

#### Ograničenja
- Nalaz 3 i nepromenljivost cene potvrdio sam u kodu: te mogućnosti nema na ekranima.
- Nisam proverio snimanje u studiju, skraćivanje zvuka, vezivanje izazova, unos alternativa ni čuvanje dostupnosti.
- Objavio sam samo besplatnu turu, ne i onu koja se plaća.

Test bazu, slike i zvuk sam obrisao.

Da li da pređem na poslednji tok, u kom administrator pravi kviz?

---

## Potez 5: Objašnjenje tri ozbiljna problema

### Prompt

> Ne sada zelim da mi objasnis probleme i resenja bez kucanja koda: 1. Problem kod ozbiljno u kupovini ture,
> 2. problem kod ozbiljno u izvedbi ture, 4. problem kod ozbiljno u pravljenju ture

<details>
<summary>Tok rada</summary>

- Prvo proveravam tačan redosled nalaza iz kupovine i kako se ova tri mesta ponašaju u kodu, da objašnjenje ne bude napamet.

</details>

### Odgovor agenta

Ova tri problema imaju isti obrazac: korisnik nešto uradi, a aplikacija to odbaci i ne kaže mu.

#### 1. Kupovina: kupon nestaje

**Šta korisnik doživi.** Unese kupon i vidi 108 EC. Vrati se u korpu da nešto proveri, ponovo klikne „Nastavi na plaćanje" i plati 120 EC.

**Zašto se dešava.** Svaki prelazak na plaćanje pravi novu pripremu kupovine. Korpa tada osveži cene, ali usput obriše i kupon i poklon karticu, čak i kad se ništa nije promenilo.

**Rešenje:**
- **Tura na koju važi kupon je i dalje u korpi:** kupon ostaje, a popust se računa prema novoj ceni.
- **Ta tura je izbačena:** kupon se uklanja, uz poruku zašto.
- **Poklon kartica:** ostaje dok ima šta da se plati, a iznos se ponovo računa.

Rizik je mali, jer pri plaćanju već postoji provera kupona i ukupne cene. Pravilo pripada korpi u modulu Payment, a ekran samo prikazuje poruku.

#### 2. Izvedba ture: priča ostaje zauvek zaključana

**Šta korisnik doživi.** Preskoči kviz na drugoj tački i planira da ga reši kasnije. Kada stigne do poslednje tačke, tura se odmah završi. Umesto priče vidi samo naziv tačke, a rešavanje kviza više ne pomaže.

**Zašto se dešava.** Priča može da se otključa samo dok je tura u toku, a poslednja tačka je automatski završava. Ekran uz to ne kaže da je priča zaključana.

**Rešenje:**
- **Pravilo:** otključavanje se dozvoljava i u završenoj turi, ali ne i u napuštenoj. Kviz i dalje mora da se reši. Isto pravilo već važi za pronalaženje detalja na slici.
- **Ekran:** na kraju ture i u pregledu obilaska piše „Priča je zaključana", uz „Reši izazov" i „Otključaj". Pregled je važan jer završni ekran nestaje posle osvežavanja.

Ne bih odlagao završetak ture dok se svi kvizovi ne reše. Turista koji je prešao ceo put tada ne bi mogao da završi turu.

**Ispravka:** ranije sam naveo da se ovo uvek dešava ako poslednja tačka ima izazov. To nije tačno, jer poslednja tačka ne sme da ima izazov. Problem važi za ranije tačke.

#### 4. Pravljenje ture: nesačuvana tačka nestaje

**Šta korisnik doživi.** Popuni naziv, opis, tajnu i sliku, pa klikne na „Vreme obilaska". Kada se vrati, forma je zatvorena, a unos izgubljen.

**Zašto se dešava.** Unos do klika na „Sačuvaj" postoji samo na otvorenoj strani. Prelazak na drugi korak zatvara tu stranu, a niko ne proverava ima li nesačuvanih izmena.

**Rešenje:**
- Ako je nešto uneto, pojavi se pitanje: „Tačka nije sačuvana. Ostani ili odbaci izmene?"
- Ako je forma prazna ili nepromenjena, pitanja nema.
- Isto važi za korake, glavni meni i dugme Nazad. Za osvežavanje i zatvaranje kartice pregledač prikazuje svoje upozorenje.

Van baze znanja: Angular ima ugrađenu proveru pre napuštanja strane, koja može da zaustavi prelazak dok korisnik ne odgovori. Projekat sada ima samo proveru pri ulasku na stranu, pa bi ovo bio nov obrazac i treba ga dogovoriti sa timom za platformu.

Automatsko čuvanje nacrta bilo bi udobnije, ali je mnogo veći posao, posebno zbog slike.

#### Kojim redom

| Redosled | Problem | Zašto | Obim |
|---|---|---|---|
| 1. | Kupon | Korisnik gubi novac. | Mali |
| 2. | Zaključana priča | Kupljeni sadržaj ostaje nedostupan. | Srednji |
| 3. | Nesačuvana tačka | Gubi se rad, ali može ponovo da se unese. | Mali, uz dogovor oko obrasca |

Da li da krenem sa popravkom kupona?

---

## Potez 6: Odluka: bez popravki

### Prompt

> Nemoj nista da popravljas

### Odgovor agenta

U redu, ništa ne popravljam. Kod je ostao kakav je bio, a nalazi i predlozi rešenja ostaju ovde u razgovoru ako ti zatrebaju.
