# Konverzacija: kvalitet automatskih testova (izvođenje ture)

Izvoz iz dnevnika sesije Claude Code. Pozivi alata su prikazani jednim redom, bez njihovog izlaza.

## Korisnik

Želim da sprovedemo analizu kvaliteta automatskih testova u ovom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.

Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

## Claude

Prvo ću proveriti šta baza znanja kaže o testiranju i kako su testovi u rešenju organizovani, da kriterijumi budu konkretni za ovaj projekat.

> Alat: Read knowledge base index and survey test layout

> Alat: Check CI, test libraries, and test counts

> Alat: Find testing lessons, testing conventions, test folders

> Alat: Read testing rules and test quality lessons

> Alat: Sample one integration and one unit test file

Glavno pitanje analize treba da bude: **„Ako neko sutra pokvari ovo pravilo, da li će neki test pasti?“** „Analiziraj kvalitet“ lako odvuče pažnju na imena, format i procente, a oni na to ne odgovaraju.

Pregledao sam pravila testiranja, lekcije i dva test fajla, ali još ništa nisam ocenjivao. Na serveru ima oko 1.400 test metoda, najviše u modulima Exploration (577), Payment (366) i Games (285).

#### Šta analizirati, po važnosti

**1. Da li provere hvataju grešku?** Pokrivenost beleži da je red izvršen, a ne da je rezultat proveren. Tražimo testove koji:
- proveravaju samo statusni kod, a ne i upisanu posledicu u bazi
- proveravaju previše blago (`NotBeNull`, „lista nije prazna“)
- računaju očekivanu vrednost istom logikom kao i kod, pa ponavljaju njegovu grešku

**2. Da li odbijanja padaju iz pravog razloga?** Naša pravila traže proveru tipa izuzetka, a ne poruke. To je dobro za refaktorisanje, ali mnoga pravila bacaju isti `DomainException`. Ako priprema slučajno prekrši neko drugo pravilo, test prolazi i kada ciljano pravilo obrišemo.

**3. Koja pravila nemaju test?** Polazimo od koda, a ne od testova: popišemo grananja i pravila u domenu, pa za svako tražimo test. Posebno gledamo:
- granične vrednosti (`<` naspram `<=`)
- nedozvoljene prelaze stanja
- pristup tuđim podacima
- posledice između modula, npr. kupovina otključava turu

**4. Da li je test na pravom nivou?** Pravila idu u jedinične testove, a koordinacija u integracione. Pravilo zalutalo u servis je problem dizajna, a ne samo testa.

**5. Da li test pada bez razloga?** Vezanost za detalje implementacije, stvarno vreme ili redosled izvršavanja stvara lažne uzbune, pa tim prestane da veruje testovima.

#### Kako to dokazati

Van baze znanja: najjači dokaz je **mutaciono testiranje**. Namerno pokvarimo kod (obrnemo uslov, obrišemo proveru, preskočimo upis) i pokrenemo testove. Ako svi prođu, našli smo rupu, čak i uz pokrivenost od 100%. Bez toga je ocena samo mišljenje na osnovu čitanja.

#### Na šta ne trošiti pažnju

- **Ukupan procenat pokrivenosti:** koristan je samo kao mapa netestiranih delova.
- **Trivijalan kod bez svog testa** (DTO, mapiranje, kontroleri): to je naša namerna odluka.
- **Klijent:** ima samo 48 testova, jer se po konvenciji ne testira. Navedimo to kao poznat rizik.
- **Stil i imenovanje:** važni su za održavanje, ali ne govore o zaštiti od regresije.

#### Predlog obima

Bolje je ići duboko na malom uzorku nego plitko kroz svih 1.400 testova:

1. Izaberemo 3–4 toka gde je greška najskuplja, npr. plaćanje i povraćaj novca, izvođenje ture i bodovanje u igrama.
2. Za svaki popišemo pravila i povežemo ih sa testovima.
3. Ubacimo 10–15 ručnih kvarova po toku, u odvojenoj kopiji koda, bez nove biblioteke.
4. Za svaki nalaz zabeležimo pravilo, kvar koji je prošao neopaženo, posledicu i test koji nedostaje.

Rezultat je onda konkretan, npr. „od 45 kvarova testovi su uhvatili 36, a ovo je 9 rupa“.

Za dublje razumevanje pročitaj `docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md` i narednu lekciju, `3-mapa-testiranja-serverskih-komponenti.md`.

Koji tokovi su vama najvažniji? Ako nemaš jasnu prednost, predlažem da počnemo od plaćanja i povraćaja novca, jer je tu greška najskuplja, a tok zahvata i druge module.

## Korisnik

predlazem deo modula exploration

## Claude

Važi, Exploration. Prvo ću pogledati od kojih se delova sastoji i gde su pravila najgušća, da izaberemo deo koji može da se obradi temeljno.

> Alat: Map rule density, tests, and churn in Exploration

> Alat: Check whether tests can run locally

> Alat: Read the tour execution aggregate

> Alat: Read tour execution domain services

> Alat: Read execution and replanning services

> Alat: Read execution unit tests

> Alat: Read test infrastructure and integration test names

> Alat: Copy repo to scratchpad and run baseline tests with coverage

> Alat: Read rest of the aggregate tests

> Alat: Read starting, resuming, unlocking tests

> Alat: Read walking, detail, and planning tests

> Alat: Read replanning tests and supporting types

> Alat: Summarize coverage and read repositories

> Alat: Find tests touching remaining rules

Python ne postoji, pa koristim Node. Pravim kvarove sistematski, po jedan za svako pravilo iz koda, a ne samo tamo gde već sumnjam. U suprotnom bi rezultat bio namešten.

> Alat: Insert switchable faults in the copy, build, summarize coverage

Pokrivenost ovog dela je odlična: **98,1% linija i 87,7% grana**. Sada proveravamo koliko vredi. Ugrađena su 93 kvara. Prvo za svaki puštam jedinične testove, uz kontrolu bez kvara.

> Alat: Run unit tests against every fault, six at a time

> Alat: Run integration tests on first half of survivors

> Alat: Run integration tests on second half of survivors

> Alat: Rebuild and run remaining integration tests on grouped survivors

> Alat: Inspect tests that missed faults and the queries class

> Alat: Read execution and purchase seeds

Pregled tri stvari pre zaključka: ko je od `Q03`/`Q04` uhvaćen, da li test istovremenosti ikada uhvati `V01`, i zašto testovi za kupovinu i neobjavljenu turu prolaze kad pravila nema.

> Alat: Check seeds and usages behind false-passing tests

> Alat: Attribute grouped failure and repeat the concurrency test

> Alat: Prove corrected tests catch faults, drop temporary databases, confirm repo clean

Testovi izvođenja ture su **stvarno dobri za osnovna pravila domena, ali imaju ozbiljne rupe u ponovnom planiranju i u spoju sa drugim modulima**. Pokrivenost te rupe ne pokazuje.

Izabrao sam izvođenje ture (`TourExecutions` i `TourReplanning`), jer posle klase `Tour` ima najviše pravila i često se menja.

| Mera | Rezultat |
|---|---|
| Pokrivenost linija | 98,1% |
| Pokrivenost grana | 87,7% |
| **Uhvaćeni kvarovi** | **65 od 89 (73%)** |

Ubacio sam 93 kvara, po jedan za skoro svako pravilo. Četiri nisam računao jer ne menjaju ponašanje koje korisnik može da vidi.

#### Šta je dobro
Uhvaćeni su svi kvarovi u nastavljanju napuštene ture (uključujući granicu od tačno 7 dana), redosledu tačaka, blizini od 50 m i pristupu tuđim podacima.

#### Dva testa prolaze iz pogrešnog razloga
Oba prolaze i kada pravilo potpuno isključimo:

- **Nekupljena tura ne može da se pokrene** (`TourExecutionsCommandTests.cs:111`): test traži obilazak autom, a tura ima samo bicikl. Zahtev padne zbog prevoza, ne zbog kupovine.
- **Neobjavljena tura ne može da se pokrene** (`TourStartingTests.cs`, prvi test): test ne prosleđuje plan, pa tura padne zbog toga.

U kopiji sam ispravio po jedan red u oba testa i oni sada hvataju kvar.

#### Najvažnije rupe (24 neuhvaćena kvara)

1. **Izbor turiste pri izmeni plana:** ako prihvati ili odbije jedno upozorenje, kod može da primeni odgovor na sva. Testovi uvek imaju samo jedno upozorenje. Ista rupa postoji pri pokretanju ture.
2. **Trajanje odluka:** nije provereno da odbijena prijava važi samo taj dan, a odbijena izmena autora do kraja ture. Nije provereno ni da jučerašnja prijava ne sprečava današnje obaveštenje autoru.
3. **Pamćenje zatvorenih mesta:** mesto izostavljeno pri pokretanju može da se vrati u plan. Izmena autora može trajno da zatvori mesto.
4. **Spoj sa drugim modulima:** nije provereno da nastavak ture zaista pita Payment, ni da se rešen izazov iz modula Games beleži pri dolasku.
5. **Istovremeni zahtevi:** zaštita je testirana samo za otključavanje priče, a taj test kvar nekad uhvati, nekad ne. Za izmenu plana, napuštanje i nalaženje detalja testa nema.
6. **Preostalo trajanje ture:** može da bude pogrešno posle dostignute tačke.

Ostalo su sitnije stvari, npr. beleženje poslednje aktivnosti.

**Ovo nisu greške u aplikaciji.** Kod sada radi po ovim pravilima, ali testovi ne bi primetili da ih neko pokvari.

#### Ograničenja
Kvarove sam birao ja, pa je 73% procena za ovaj deo, a ne ocena celog modula. Puštao sam samo testove modula Exploration. Tvoj repozitorijum nije menjan, a privremene baze su obrisane.

#### Predlog
Prvo ispraviti dva lažna testa, pa dodati testove za rupe 1–4. Za tim je najkorisnija pouka: **kod testa odbijanja sve ostalo mora da bude ispravno, da samo ciljano pravilo može da ga obori.**

Da ispravim ta dva testa i dodam testove za rupe 1–4 u modulu Exploration?

## Korisnik

okej, umesto da sada implementiramo, sacuvaj neki md fajl za napomenu i plan popravke tipa .md fajl na osnovu analize, a u sledecoj poruci poslacu ti instrukciju za sazetak ovog razgovora

## Claude

> Alat: Check workspace folder and exact test lines

> Alat: Write .workspace\plan-popravke-testova-izvodjenje-ture.md

Sačuvao sam napomenu i plan popravke u jedan fajl: `.workspace/plan-popravke-testova-izvodjenje-ture.md`.

- **Napomena:** rezultati analize, šta je dobro zaštićeno i ograničenja.
- **Plan u tri koraka, sa kućicama za praćenje:**
  1. ispravka dva testa koji prolaze iz pogrešnog razloga, sa tačnim redovima i izmenama
  2. testovi za najvažnije rupe
  3. ostalo, po dogovoru
- **Provera novih testova:** kako potvrditi da svaki zaista hvata kvar.

Folder `.workspace/` je u `.gitignore`, pa fajl ostaje samo kod tebe. Ako plan treba da vidi i tim, treba ga prebaciti na drugo mesto ili kopirati u issue.

Kod i testovi nisu menjani. Možeš da pošalješ instrukciju za sažetak.

## Korisnik

Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.

Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12

## Claude

> Alat: Find GitHub username, remote, existing analysis branches, and scripts

`gh` nije instaliran, pa tražim tvoje GitHub ime u lokalnim podešavanjima, bez čitanja lozinki ili tokena.

> Alat: Look up GitHub account name without reading secrets

> Alat: Locate this session's transcript and see a teammate's format

Jedini sačuvan nalog za GitHub je `MikiKenpachi`. Proveravam da li odgovara autoru commita na repozitorijumu, pa pravim izvoz u odvojenom radnom stablu, da tvoja grana ostane netaknuta.

> Alat: Create analysis branch worktree and export conversation and materials
