# Analiza efektivnosti automatskih testova: Payment modul

**Autor:** Luka Avramović (`bogasamai`), Payment tim
**Datum:** 30.12.2026.
**Vrsta analize:** efektivnost automatskih testova da pronađu regresije
**Analizirani kod:** backend Payment modula, grana `payment/notifikacije-o-dogadjajima`, commit `7817b01` (PR #109)

Ovaj dokument je zapis razgovora sa agentom (Claude Code) kroz tri poteza iz zadatka: preciziranje analize,
sprovođenje analize i produbljivanje jednog problema. Prateći materijal je u `prateci-materijal/`:
skripta kojom je analiza sprovedena (`mutacije.sh`) i prototip testa koji rešava izabrani problem
(`storno-test.cs`).

---

## Potez 1: šta konkretno analizirati

**Ja:** Izabrao sam analizu efektivnosti automatskih testova. Pre analize želim da razumem šta treba
uzeti u obzir, da ne ostanemo na „koliki je coverage“.

**Agent:** Predložio je obim i šest kriterijuma.

**Obim:** backend Payment modula, jer je to moj kod. Ima 21 fajl jediničnih testova i 36 fajlova
integracionih testova, ukupno 473 izvršena testa. Frontend nema testove.

**Pitanje na koje analiza odgovara:** ako neko slučajno pokvari pravilo, da li će neki test pasti?
Coverage na to ne odgovara: linija koja se izvrši u testu nije isto što i linija čiji ishod test
proverava.

**Kriterijumi:**

1. **Zaštita od regresija** (pojam iz lekcije `testovi/2-aspekti-kvaliteta-testa.md`). Namerno se
   ubaci mala greška u kod (okrene se uslov, izbaci čuvanje, pomeri granica), pokrenu se testovi i
   gleda se da li neki pada. Ako nijedan ne pada, ta greška bi prošla neprimećeno.
2. **Snaga provera.** Da li test proverava sve bitne ishode (statusni kod, stanje u bazi i ono što je
   moralo da ostane isto), ili samo statusni kod?
3. **Pravila bez testa.** Svako pravilo iz specifikacija i svaki `DomainException` u domenu uparuje se
   sa testom koji ga čuva. Ono što ostane bez para je rupa.
4. **Granice.** Pravila sa brojem su mesta gde se lako omaši za jedan: storno do 24 sata, podsetnik
   30 dana pre isteka, najviše 10 obaveštenja o ceni. Da li postoji test tačno na granici?
5. **Otpornost na refaktorisanje** (ista lekcija). Da li neki test pada kad se kod promeni, a ponašanje
   ostane isto?
6. **Slepe tačke.** Ono što testovi strukturno ne vide: tekst notifikacija, ponovljeni posao posle
   greške i istovremene izmene.

> Van baze znanja: kriterijum 1 je ručna verzija tehnike koja se zove *mutaciono testiranje*. Za
> nju postoje alati (za .NET je to Stryker), ali bi to bila nova tehnologija u projektu, pa su greške
> ubacivane ručno, privremeno, a posle svake je kod vraćen kakav je bio.

---

## Potez 2: sprovođenje analize

**Ja:** Pokreni analizu po ovim kriterijumima, a uz probleme daj i predlog rešenja.

**Agent:** Skripta `prateci-materijal/mutacije.sh` je ubacila 15 grešaka u Payment, jednu po jednu.
Posle svake je pokrenula svih 473 testa, a zatim vratila kod. **Testovi su uhvatili 9 od 15 grešaka.**

| # | Ubačena greška | Ishod |
|---|---|---|
| M01 | Storno ne proverava da li bi stanje bilo negativno | **preživela** |
| M02 | Storno ne označava uplatu kao storniranu | uhvaćena (13 testova) |
| M03 | Dozvoljeno 11. aktivno obaveštenje o ceni | uhvaćena |
| M04 | Zadata cena jednaka trenutnoj se prihvata | uhvaćena |
| M05 | Obaveštenje okida kad je cena jednaka zadatoj | uhvaćena |
| M06 | Granica od 30 dana za podsetnik pomerena za dan | uhvaćena |
| M07 | Podsetnik se šalje više puta za istu karticu | uhvaćena |
| M08 | Korpa javlja i stavke kojima cena nije pala | uhvaćena |
| M09 | Kupon se ne oduzima od plaćene cene | uhvaćena |
| M10 | Kupovina ne gasi kupčevo obaveštenje o ceni | uhvaćena |
| M11 | Notifikacija o prodaji ide kupcu umesto vlasniku | **preživela** |
| M12 | Pogrešan link u notifikaciji o popustu | **preživela** |
| M13 | Korpa se ne čuva pre slanja notifikacije | **preživela** |
| M14 | Notifikacija o stornu ide administratoru | **preživela** |
| M15 | Pogrešan iznos u notifikaciji o poklon kartici | **preživela** |

Uz mutacije je urađen i pregled strukture testova:

- 82 provere u jediničnim testovima očekuju `DomainException`, a nijedna ne proverava poruku
  (`WithMessage`);
- svi integracioni testovi komandi proveravaju stanje u bazi kroz `Factory.CreateContext`, a ne samo
  statusni kod.

### Šta je dobro

- **Granice su odlično pokrivene.** 10 obaveštenja, 30 dana, „strogo ispod“, jednaka cena: tačno ona
  mesta gde se omaši za jedan, i sve te greške su uhvaćene (M03–M07).
- **Integracioni testovi komandi proveravaju stanje u bazi**, ne samo statusni kod.
- **Testovi su otporni na refaktorisanje.** Gledaju kroz HTTP i bazu i ne lažiraju repozitorijume.
  Ovo je procena iz strukture testova, nije mereno.

### Problemi i predlozi rešenja

1. **Pravilo bez ijednog testa (M01).** Uslov `if (Balance < transaction.Amount)` u
   `Wallet.ReversePayment` može da se izbriše, a svi testovi i dalje prolaze.
   *Rešenje:* jedinični test u `WalletTests`: uplati 100, plati 80, pokušaj storno, pa proveri da je
   odbijeno i da se ništa nije promenilo.
2. **Nijedan test odbijanja ne proverava razlog.** Bez `WithMessage`, test za jedno pravilo prolazi i
   kad zahtev odbije neko drugo pravilo. Dodatno, `WalletTransaction.Reverse` spaja četiri pravila u
   jedan `if` sa jednom porukom.
   *Rešenje:* u testovima odbijanja dodati `.WithMessage(...)`. Kod mesta gde je više pravila u jednom
   uslovu, razmisliti o razdvajanju poruka.
3. **Sadržaj notifikacija nije proveren (M11, M12, M14, M15).** Pogrešan primalac, link ili iznos
   prolaze neprimećeno. Pravila testova dozvoljavaju čitanje samo sopstvenog konteksta i
   `JobsDbContext`, pa test ne vidi šta je modul Notifications sačuvao.
   *Rešenje:* test zamena za `INotificationsApi`, ručno napisana klasa koja samo pamti pozive i
   registruje se u test fabrici. Za to treba odluka platformskog tima, jer `backend/AGENTS.md` izbor
   test zamena drži otvorenim.
4. **Bezbedno ponavljanje posla nije provereno (M13).** Ako se izbriše čuvanje korpe pre slanja
   notifikacije, posao u testu i dalje radi, jer ono što se gubi vidi se tek kad slanje pukne usred
   posla.
   *Rešenje:* ista test zamena kao u 3, podešena da pukne posle prvog poziva. Test onda proverava da
   je prva korpa sačuvana i da ponovljen posao ne šalje duplikat.

---

## Potez 3: produbljivanje problema „storno bez testa“

**Ja:** Hoću da produbimo problem 1, storno bez testa.

### Zašto je greška prošla neprimećeno

`Wallet.ReversePayment` ima dve provere, jednu za drugom:

```csharp
if (Balance < transaction.Amount)
    throw new DomainException("Uplata ne može da se stornira jer bi stanje novčanika bilo negativno.");

transaction.Reverse(administratorId, now);   // samo uplata, ne u budućnosti, ne posle 24 h, ne već stornirana
```

Svi postojeći testovi odbijanja storna (uplata starija od 24 sata, povraćaj, plaćanje kupovine, već
stornirana uplata) imaju dovoljno novca na stanju. Zato prođu prvu proveru i padnu tek na drugoj.
Nijedan test ne dolazi u situaciju „uplata je ispravna, ali je novac već potrošen“, pa brisanje prve
provere ne menja ishod nijednog testa.

Posledica nije teorijska. Bez tog pravila administrator stornira uplatu od 100 EC turisti koji je već
potrošio 80, i stanje novčanika ode na -80 EC.

**Zašto coverage ovo ne otkriva:** linija sa uslovom izvršava se u svakom testu storna, pa je coverage
broji kao pokrivenu, iako nijedan test ne zavisi od njenog ishoda.

### Rešenje

Pravilo živi u agregatu `Wallet`, pa po lekciji `testovi/3-mapa-testiranja-serverskih-komponenti.md`
dobija jedinični test, ne integracioni. Test je u `prateci-materijal/storno-test.cs`:

```csharp
[Fact]
public void A_payment_cannot_be_reversed_when_the_credit_is_already_partly_spent()
{
    var wallet = new Wallet(Guid.NewGuid());
    wallet.Credit(100, AdministratorId, SubmittedAt);
    wallet.Pay(Guid.NewGuid(), [new PurchasePayment(Guid.NewGuid(), 80)], SubmittedAt.AddMinutes(10));
    var payment = wallet.Transactions.Single(transaction => transaction.Kind == TransactionKind.Credit);

    var reverse = () => wallet.ReversePayment(payment.Id, AdministratorId, SubmittedAt.AddHours(1));

    reverse.Should().Throw<DomainException>().WithMessage("*negativno*");
    wallet.Balance.Should().Be(20);
    payment.CancelledAt.Should().BeNull();
}
```

- **Postavka** pravi baš situaciju koja nedostaje: uplata je ispravna (sveža, nije stornirana), ali je
  80 od 100 EC već potrošeno.
- **`WithMessage("*negativno*")`** obezbeđuje da je zahtev odbilo baš ovo pravilo. Bez te provere test
  bi prolazio i kad bi postavka slučajno napravila uplatu stariju od 24 sata, jer bi zahtev odbilo
  drugo pravilo. Taj isti nedostatak je razlog zbog kog M01 nije primećen.
- **Poslednje dve provere** potvrđuju da odbijanje ništa nije promenilo: stanje je i dalje 20 EC, a
  uplata nije stornirana.

Granični slučaj, kad je stanje tačno jednako iznosu uplate, već pokriva postojeći test
`Reversing_a_payment_reduces_credit_and_preserves_the_payment_and_audit` (uplata 50 EC, stanje posle
storna 0), pa drugi test nije potreban.

### Provera rešenja

Test je privremeno dodat u `WalletTests` i pokrenut dva puta:

| Kod | Rezultat `WalletTests` |
|---|---|
| originalni | 15 od 15 prolazi |
| sa greškom M01 | 1 pada (novi test), 14 prolazi |

Dakle, test prolazi kad je pravilo na mestu i pada kad se pravilo izbriše. To je upravo ono što
„zaštita od regresija“ traži. Posle provere test je uklonjen; u kod ga dodaje Payment tim, uz PR #109
na koji se storno odnosi.

---

## Sažetak za odbranu

1. **Kakva analiza:** efektivnost testova Payment modula, ručnim mutacionim testiranjem. U kod je
   ubačeno 15 malih grešaka, i testovi su uhvatili 9.
2. **Problem:** pravilo „storno ne sme da obori stanje ispod nule“ nema nijedan test. Svi testovi
   storna padaju na drugom pravilu, a nijedan ne proverava razlog odbijanja (`WithMessage`), pa
   brisanje pravila prolazi neprimećeno, iako coverage tu liniju broji kao pokrivenu.
3. **Rešenje:** jedan jedinični test na agregatu `Wallet`, koji pravi situaciju „uplata ispravna, novac
   potrošen“ i proverava baš poruku tog pravila i da se stanje nije promenilo. Proveren je tako da
   pada kad se pravilo izbriše.
