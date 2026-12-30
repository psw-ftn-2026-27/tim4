# Analiza kvaliteta automatskih testova

Razgovor o zaštiti od regresija u projektu `psw-ftn-2026-27/tim4`. Dokument čuva korisničke poruke i završne odgovore. Linkovi ka datotekama su relativni u odnosu na repozitorijum. Rezultati se odnose na radnu kopiju iz vremena analize, uključujući lokalne izmene testa i praga opisane u nastavku.

[Izdvojene komande i rezultati eksperimenata](eksperimenti-sa-pragom.md)

## 1. Dogovor o kriterijumima

**Korisnik**

Želim da sprovedemo analizu kvaliteta automatskih testova u mom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.

Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.

Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

**Asistent**

Za analizu bih krenuo od pitanja **„Koja realna greška može da prođe dok su svi testovi zeleni?“** Coverage pokazuje koji se kod izvršio. Da bismo procenili zaštitu od regresije, treba da vidimo koji bi test pao kad se pokvari važno ponašanje i šta bi tačno izazvalo pad. [Aspekti kvaliteta testa](../../knowledge-base/testovi/2-aspekti-kvaliteta-testa.md)

1. **Koji su važni scenariji pokriveni?** Po modulu prvo izdvojiti poslovna pravila i posledice njihovog kršenja. Za objavu ture, recimo, proveriti uspeh, odbijanje kad nedostaje obavezan podatak i šta ostaje u bazi posle odbijanja. Isti princip važi za granične vrednosti i dozvole tamo gde menjaju ishod.
2. **Da li provere zaista dokazuju ishod?** Test može da dobije `200 OK` i izvrši skoro sav kod, a da propusti grešku zbog koje izmena nije sačuvana. Treba pročitati konkretne provere i početne podatke. Na primer, ako je tura već objavljena pre zahteva, provera da je na kraju objavljena ne dokazuje da je zahtev išta uradio.
3. **Da li test prolazi kroz deo sistema u kojem greška može nastati?** Jedinični test dobro proverava pravilo agregata. Za upis u PostgreSQL treba proveriti put od HTTP zahteva do baze. Za otključavanje ture kupovinom treba videti da li neki test obuhvata saradnju modula. Na klijentu vredi pogledati da li test proverava šta korisnik vidi i šta može da uradi kada zahtev uspe ili bude odbijen. [Mapa testiranja serverskih komponenti](../../knowledge-base/testovi/3-mapa-testiranja-serverskih-komponenti.md)
4. **Da li padu testa možemo da verujemo?** Proveriti da li test pada pri promeni internog redosleda poziva iako je ishod isti, da li zavisi od redosleda izvršavanja ili tuđih testnih podataka i koliko je iz pada jasno šta se pokvarilo. U procenu ulazi i koliko traje pokretanje skupa testova. [Aspekti kvaliteta testa](../../knowledge-base/testovi/2-aspekti-kvaliteta-testa.md)

Van baze znanja: Za nekoliko najvažnijih ili sumnjivih scenarija vredi probati **kontrolisanu grešku**. Privremeno izostavimo čuvanje izmene ili promenimo `>=` u `>`, pa pokrenemo postojeće testove. Ako ostanu zeleni, imamo konkretan primer regresije koja prolazi. Za tu proveru dovoljna je mala, privremena izmena koda.

Završni nalaz bih organizovao po **važnim ponašanjima**, sa tri podatka za svako: **koja greška je moguća, koji test je hvata i koja provera to dokazuje**. Tako se jasno vidi gde imate stvarnu zaštitu i koje rupe prvo imaju smisla zatvoriti.

## 2. Analiza rešenja i predlozi

**Korisnik**

Sada sprovedi analizu testova u mom rešenju po ovim kriterijumima. Pored identifikovanih problema, hocu i predlog resenja.

**Asistent**

**Backend testovi pružaju stvarnu zaštitu od regresija, naročito za naplatu, refundaciju i izvršavanje tura.** Zaštita je slabija na granicama poslovnih pravila, u pojedinim vezama između modula i u korisničkim tokovima na frontendu.

Pokrenuo sam **1.533 backend testa i 52 frontend testa**. Svi su prošli na postojećem kodu. Notifications sam pokrenuo zasebno posle obnove paketa, jer ga je prvo pokretanje sa `--no-restore` preskočilo. Ukupan coverage nisam ponovo merio. Produkcioni kod i testove nisam menjao u radnoj kopiji.

### Gde testovi stvarno štite ponašanje

- **Payment.** Dve paralelne potvrde iste kupovine proveravaju da je uspela tačno jedna, da je novčanik zadužen jednom, da postoji jedna kupovina i da je korpa prazna. Test neuspele refundacije proverava da su zahtev, stavka kupovine i novčanik ostali u prethodnom stanju. To su provere poslovnih posledica kroz HTTP i PostgreSQL. [Checkout testovi](../../../backend/Modules/Payment/Payment.Tests/Integration/CartCheckout/CartCheckoutCommandTests.cs#L359) · [Refund testovi](../../../backend/Modules/Payment/Payment.Tests/Integration/RefundAdministration/RefundAdministrationCommandTests.cs#L47)
- **Exploration i Games.** Exploration proverava kroz stvarni Payment ugovor da kupac može da krene na turu, a da se za korisnika bez kupovine sesija ne upisuje. Proverava i da li rešeni Games izazov otključava priču, uz upis načina otključavanja. To su dobri uzori za testove saradnje modula. [Testovi izvršavanja ture](../../../backend/Modules/Exploration/Exploration.Tests/Integration/TourExecutions/TourExecutionsCommandTests.cs#L19)

### Šta bih popravio, po redosledu

1. **Pristup plaćenoj potrazi u Games.** Jedinični test pokriva zabranu pokretanja neplaćene potrage, a integracioni test uspešnog pokretanja koristi besplatnu potragu. Tako ostaje rupa u proveri kako Games koristi cenu i vlasništvo iz Paymenta. **Predlog:** za istu plaćenu potragu proveriti oba korisnika. Korisnik bez kupovine ne vidi početnu tačku i pokušaj se ne upisuje. Kupac vidi početnu tačku i uspešno pokreće potragu. Koristiti stvarni Payment ugovor i testnu bazu, po uzoru na Exploration. [Pravilo pristupa](../../../backend/Modules/Games/Games.Tests/Unit/TreasureHuntAttempts/HuntAccessTests.cs#L11) · [Pokretanje potrage](../../../backend/Modules/Games/Games.Tests/Integration/TreasureHuntPlaying/TreasureHuntPlayingCommandTests.cs#L23)
2. **Ishod kupovine na frontendu.** Svih devet test fajlova je u `core` i `shared`. Checkout može da prestane da prikazuje grešku ili da navigira na pogrešnu stranicu, a suite ostane zelen. **Predlog:** dodati dva testa stranice u postojećem Angular/Vitest okruženju. Posle uspeha proveriti navigaciju na konkretnu kupovinu. Posle odbijanja proveriti da korisnik vidi grešku i može ponovo da potvrdi osveženu cenu. [Checkout komponenta](../../../frontend/src/app/modules/payment/cart-checkout/checkout/checkout.ts#L133)
3. **Van baze znanja: Kontrolisana izmena je potvrdila rupu oko granice od 20 m.** U privremenoj kopiji povećao sam limit na **30 m** i svih **36 ciljanih Games testova** je prošlo. Sa limitom od **2.000 m**, postojeći test je pao jer je API prihvatio udaljenu tačku. Testovi dakle hvataju veliko odstupanje, ali propuštaju promenu sa 20 na 30 m. Uspešni slučaj koristi samu tačku, a neuspešni lokaciju udaljenu oko 1,1 km. **Predlog:** dodati jedinični test sa pozicijama oko 19 m i 21 m, uz proveru napretka samo u dozvoljenom slučaju. [Postojeći testovi udaljenosti](../../../backend/Modules/Games/Games.Tests/Integration/TreasureHuntPlaying/TreasureHuntPlayingCommandTests.cs#L153)
4. **Komentarisanje nacrta u Social.** Postoji provera da nacrt ne može da se čita, ali nisam našao test koji pokušava da mu doda komentar. **Predlog:** poslati zahtev za komentar na postojeći nacrt, očekivati `400` i iz baze potvrditi da nacrt nema novi komentar. [Pravilo za komentare](../../../backend/Modules/Social/Social.Domain/Blogs/Blog.cs#L54)
5. **Automatsko pokretanje poslova.** Jobs testovi proveravaju izvršavanje, ponavljanje i oporavak, ali direktno pozivaju servis dok je pozadinski radnik u testovima isključen. Greška u registraciji radnika ili izboru dospelih poslova može da prođe. **Predlog:** dodati jedan integracioni test sa uključenim radnikom koji čeka evidentiran ishod za dospeli probni posao, uz vremensko ograničenje čekanja. [Testovi izvršavanja poslova](../../../backend/Modules/Jobs/Jobs.Tests/Integration/JobExecution/JobExecutionCommandTests.cs#L16) · [Podešavanje testnog hosta](../../../backend/Shared/Shared.Tests/ExplorerApiFactory.cs#L44)

Za održavanje vredi zadržati postojeći obrazac provere kroz HTTP i svež kontekst baze. On omogućava refaktorisanje unutrašnjosti modula uz iste provere ishoda. Trošak se vidi u lokalnom izvršavanju, gde su skupovi Payment, Games i Exploration trajali po oko dva minuta. Zato granične vrednosti poput radijusa vredi proveravati brzim jediničnim testovima, a integracione testove koristiti tamo gde greška može nastati u upisu ili povezivanju modula.

U reviziji PR-a bih uz coverage tražio **naziv testa i jednu konkretnu regresiju koju njegova provera hvata**. Postojeći prag od 70% novih izvršivih linija već služi kao upozorenje. Gornji eksperiment pokazuje zašto je dokaz o ponašanju važniji od podizanja tog praga. [PR provera pokrivenosti](../../../.github/workflows/pr-checks.yml#L7)

## 3. Detalji o granici za pronalaženje skrivene tačke

**Korisnik**

3. Van baze znanja, taj problem me interesuje, objasni mi ga detaljnije i kazi kako bi resenje za to izgledalo.

**Asistent**

Problem je u tome što postojeći testovi proveravaju **da postoji ograničenje udaljenosti**, ali praktično ne proveravaju **gde je granica tog ograničenja**. Pravilo u `CheckLocation` dozvoljava pronalaženje skrivene tačke na udaljenosti **do 20 m, uključujući 20 m**. Jedan postojeći test šalje igrača tačno na skrivenu tačku, na **0 m**, a drugi ga postavlja na oko **1.100 m**. Oba daju isti očekivani rezultat i sa limitom od 20 m i sa limitom od 30 m. [Pravilo u `CheckLocation`](../../../backend/Modules/Games/Games.Domain/TreasureHuntAttempts/TreasureHuntAttempt.cs#L89) · [Postojeći integracioni testovi](../../../backend/Modules/Games/Games.Tests/Integration/TreasureHuntPlaying/TreasureHuntPlayingCommandTests.cs#L153)

Van baze znanja: U privremenoj kopiji promenio sam samo limit sa **20 m na 30 m** i svih **36 ciljanih testova** je prošlo. Igrač na 25 m bi posle te promene mogao da završi izazov i osvoji XP. Kada sam podigao limit na **2.000 m**, postojeći test je pao. Dakle, test hvata grešku koja dopušta pronalaženje sa velike udaljenosti, ali propušta pomeranje granice koje bi igrač primetio. Čak i ako testovi izvrše obe grane uslova, coverage ne razlikuje poziciju na 1.100 m od pozicije tik izvan dozvoljenog radijusa.

### Kako bih dopunio testove

Dodao bih **dva jedinična testa** u `TreasureHuntAttemptTests`. Oba bi koristila postojeći `StartAtLastChallenge` da pripreme važeći pokušaj pre isteka roka, sa jednom preostalom skrivenom tačkom. Zatim bi pozvala `CheckLocation` sa različitim pozicijama igrača. [Postojeći obrazac testa](../../../backend/Modules/Games/Games.Tests/Unit/TreasureHuntAttempts/TreasureHuntAttemptTests.cs#L77)

| Pozicija igrača | Šta test treba da proveri |
|---|---|
| Oko **19,9 m** od tačke | Pokušaj je završen i metoda vraća očekivanu XP nagradu. Ovaj test hvata prestrogu granicu, recimo promenu na 19 m. |
| Oko **20,1 m** od tačke | Metoda baca `DomainException`, pokušaj ostaje `InProgress` i vreme završetka ostaje prazno. Ovaj test hvata preširoku granicu, recimo promenu na 30 m. |

Van baze znanja: Za ulaze bih koristio **fiksne koordinate** na istoj geografskoj dužini, sa malim pomakom geografske širine. Tako očekivani ishod ostaje vezan za poslovno pravilo od 20 m. Ako test izračuna poziciju kao *trenutni limit iz produkcionog koda plus malo*, pozicija će se pomeriti zajedno s greškom i test će opet proći. Slučajevi na 19,9 m i 20,1 m proveravaju obe strane praga uz dovoljno prostora za zaokruživanje. Za zasebnu proveru razlike između `>` i `>=` trebalo bi pouzdano dobiti izračunatu udaljenost od **tačno** 20 m.

Postojeće integracione testove bih zadržao jer proveravaju HTTP odgovor, upis završetka i XP u bazi. **Kriterijum da je dopuna uspela:** oba nova testa prolaze sa pravilom od 20 m, a test za 20,1 m pada kada u privremenoj kopiji ponovimo promenu na 30 m.

## 4. Jednostavan primer

**Korisnik**

Ne razumem problem

**Asistent**

Zamisli da promenimo pravilo sa **„moraš biti najviše 20 m od blaga“** na **„moraš biti najviše 30 m od blaga“**. Da li bi postojeći testovi primetili promenu?

| Gde je igrač? | Sa pravilom od 20 m | Sa pravilom od 30 m |
|---|---|---|
| Tačno na blagu — postojeći test | Uspeva | Uspeva |
| Kilometar od blaga — postojeći test | Odbijen | Odbijen |
| **25 m od blaga — slučaj koji nedostaje** | **Odbijen** | **Uspeva** |

**Problem je što oba postojeća testa ostaju zelena i kad promenimo pravilo.** Igrač na 25 m bi tada mogao da pokupi blago iako po pravilu igre mora da priđe bliže.

Najjednostavnija dopuna je test **„igrač na 25 m ne može da pokupi blago“**. Danas bi prošao. Ako neko promeni granicu na 30 m, taj test bi pao.

## 5. Dodavanje testa za 25 m

**Korisnik**

Sad razumem. Dodaj test za igrača na 25 m i proveri da prolazi sa granicom od 20 m, a pada kad je privremeno promeniš na 30 m.

**Asistent**

Dodat je test koji proverava da je igrač na oko **25 m** od skrivene tačke odbijen i da potraga ostaje u toku. [TreasureHuntAttemptTests.cs](../../../backend/Modules/Games/Games.Tests/Unit/TreasureHuntAttempts/TreasureHuntAttemptTests.cs)

- **Prag 20 m:** prošlo je svih 19 jediničnih testova iz grupe.
- **Privremeni prag 30 m:** novi test je pao jer igrač na 25 m više nije bio odbijen.
- **Po vraćanju praga na 20 m:** ponovo je prošlo svih 19 testova.

Prag od 30 m isproban je u privremenoj kopiji. U repozitorijumu je dodat samo test.

## 6. Slučajevi na 19 m i 21 m

**Korisnik**

Da li ce situacija biti ista ako su drugi brojevi u pitanju? Recimo da je granica 20m, a igrac stane na 19m i na 21m?

**Asistent**

Da. Sa granicom od **20 m**, igrač na **19 m** može da pronađe tačku, a igrač na **21 m** mora da bude odbijen.

| Udaljenost igrača | Granica 20 m | Ako se granica greškom poveća na 30 m |
|---|---|---|
| 19 m | Prihvaćen | Prihvaćen |
| 21 m | Odbijen | Prihvaćen |

Van baze znanja: Test koji očekuje odbijanje na **21 m** pao bi pri promeni granice na 30 m, kao i test koji smo dodali za 25 m. Prednost slučaja na 21 m je što bi uhvatio i manju promenu, recimo sa 20 m na **22 m**. Test na 25 m bi tada i dalje prošao. Slučaj na **19 m** štiti drugu stranu pravila i pao bi, recimo, ako bi granica greškom bila smanjena na **18 m**.

## 7. Parametrizovani test za dva praga

**Korisnik**

Izmeni kod da može da primi prag i zameni test na 25 m parametrizovanim testom koji za pragove 20 m i 30 m proverava slučajeve ispod, tačno na i iznad praga. Pokreni testove.

**Asistent**

`CheckLocation` sada prima opcioni prag udaljenosti. Podrazumevana vrednost je **20 m**.

Test na 25 m zamenio sam [parametrizovanim testom](../../../backend/Modules/Games/Games.Tests/Unit/TreasureHuntAttempts/TreasureHuntAttemptTests.cs) koji proverava svih šest slučajeva:

| Prag | Prihvaćeno | Odbijeno |
|---|---|---|
| 20 m | 19 i tačno 20 m | 21 m |
| 30 m | 29 i tačno 30 m | 31 m |

Integracioni test sada proverava i da zahtev sa oko 21 m bude odbijen kada se koristi podrazumevani prag.

**Prošlo je svih 409 Games testova.** U privremenoj kopiji promenio sam `>` u `>=`. Pala su tačno dva slučaja na granici, što potvrđuje da test proverava da su i **tačno 20 m i tačno 30 m dozvoljeni**.

## 8. Zahtev za arhiviranje

**Korisnik**

Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.

Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12
