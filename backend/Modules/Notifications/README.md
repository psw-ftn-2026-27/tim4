# Notifikacije (modul Notifications)

Modul `Notifications` je platformski modul. Čuva notifikacije za korisnike i prikazuje ih na stranici `/notifications`, uz zvonce sa brojem nepročitanih u traci. Modul koji želi da obavesti korisnika o događaju ne čuva i ne prikazuje ništa svoje: šalje notifikaciju jednim pozivom kroz kontrakt. Notifikacije se čuvaju u šemi `notifications`.

Modul nikad ne referencira `Notifications`, osim projekta `Notifications.Contracts`. Referencu na `Notifications.Contracts` u `<Ime>.Application` projektu dodaje platformski tim na zahtev.

## Kontrakt: `INotificationsApi`

Servis modula ubacuje `INotificationsApi` iz `Notifications.Contracts` kao i svaki drugi kontrakt i zove:

```csharp
Task SendAsync(Guid recipientId, NotificationType type, string title, string text, string? link);
```

- `recipientId` je Id korisnika kome je notifikacija namenjena. Notifikacija ima tačno jednog primaoca; da bi se obavestilo više korisnika, šalje se po jedna notifikacija svakom. Modul je odgovoran za to da primalac postoji: platforma ga ne proverava preko modula Identity.
- `type` je tip iz zatvorenog spiska (vidi „Tipovi“).
- `title` i `text` su naslov i tekst koje korisnik vidi. Ne smeju biti prazni.
- `link` je opciona putanja do stranice objekta na koji se događaj odnosi (vidi „Putanja“). Bez putanje se šalje `null`, i tada notifikacija na listi nije link.

Nova notifikacija je nepročitana i nosi vreme kreiranja.

Korisnik na stranici `/notifications/settings` može da isključi tipove koje ne želi da prima. Notifikacija tipa koji je primalac isključio se ne pravi i ne javlja uživo, a poziv `SendAsync` ipak uspeva isto kao inače: modul koji šalje ne zna i ne treba da zna za podešavanja primaoca.

Primer je skica: pokazuje redosled poziva u komandi modula koji šalje, a nazivi klasa i
metoda su izmišljeni i ne postoje u modulu Payment. Komanda koja završava kupovinu obaveštava
kupca:

```csharp
public async Task CompleteAsync(Guid userId, Guid purchaseId)
{
    var purchase = await _purchaseRepository.GetAsync(purchaseId)
        ?? throw new NotFoundException("Kupovina nije pronađena.");

    purchase.Complete(userId);
    await _unitOfWork.SaveChangesAsync();

    await _notificationsApi.SendAsync(userId, NotificationType.Payment, "Kupovina je završena",
        "Kupljene ture su dodate u vaše ture.", $"/payment/purchases/{purchase.Id}");
}
```

**Modul šalje notifikaciju tek posle sopstvenog čuvanja.** `INotificationsApi` čuva notifikaciju u sopstvenoj transakciji, kao svaki poziv kontrakta drugog modula. Ako bi modul poslao notifikaciju pre svog `SaveChangesAsync`, a njegovo čuvanje zatim ne uspe, korisnik bi dobio obaveštenje o nečemu što se nije desilo.

## Isporuka uživo

Sačuvana notifikacija se odmah i uživo javlja primaocu, ako je prijavljen: posle čuvanja, modul `Notifications` preko SignalR huba (`/api/notifications/hub`) šalje signal „stigla je nova“ svim otvorenim vezama primaoca, i nikome drugom. Signal ne nosi podatke; klijent posle njega ponovo čita broj nepročitanih i listu. Ako primalac nije prijavljen, notifikacija ga čeka sačuvana. Neuspela isporuka uživo se samo beleži u log: slanje uspeva, a primalac notifikaciju vidi pri sledećem čitanju.

Modul koji šalje za ovo ne radi ništa: poziva `SendAsync` isto kao i ranije, bez obzira na to da li je primalac prijavljen.

## Tipovi

Spisak tipova je zatvoren i vodi ga platforma, u enumu `NotificationType` u `Notifications.Contracts`:

| Tip | Značenje | Primer događaja |
|---|---|---|
| `Payment` | uplata | kupovina je završena, poklon-kartica je primljena |
| `Club` | klub | poziv u klub, nov član kluba |
| `Announcement` | oglas | obaveštenje za korisnike platforme |
| `Challenge` | izazov | nov izazov, izazov je rešen |

Nov događaj modul šalje kao postojeći tip kad god se uklapa.

### Nov tip

Nov tip dodaje samo platforma. Tim koji ga treba otvara zahtev platformskom timu (vidi `docs/protocols/zahtevi-platformskom-timu.md`) sa nazivom tipa, njegovim značenjem i događajima koje bi nosio, uz objašnjenje zašto se nijedan postojeći tip ne uklapa. Platformski tim dodaje tip u kontrakt i u domen modula `Notifications`, i u istom pull request-u dopunjuje tabelu iznad.

## Putanja

Putanja vodi korisnika na stranicu objekta u klijentu, kada klikne na notifikaciju. Pravila:

- Mora da počinje sa `/` i da bude putanja unutar aplikacije, na primer `/exploration/tours/{id}` ili `/social/{id}`.
- Spoljna adresa (`https://...`, `//primer.com/...`) i putanja bez `/` na početku se odbijaju.
- Putanja je ruta klijenta, a ne krajnja tačka servera (`/api/...`).
- Platforma ne proverava da li objekat još postoji. Ako je obrisan, klik vodi na stranicu modula, koja sama prikazuje da objekat ne postoji.

**Promena rute kvari linkove u starim notifikacijama.** Putanja se čuva kao tekst u trenutku slanja. Ako tim kasnije preimenuje ili ukloni rutu u klijentu, notifikacije poslate ranije i dalje vode na staru putanju. Zato se ruta na koju notifikacije vode menja samo kad je neophodno, i tada tim proverava kuda vode njegove već poslate notifikacije.

## Neuspeh slanja

Notifikacija sa praznim naslovom ili tekstom, ili sa putanjom koja ne poštuje pravila iznad,
odbija se sa `DomainException` i ne čuva se. To je greška programera u modulu koji šalje, a ne
greška korisnika, i izuzetak se ne hvata.

Pošto modul šalje tek posle svog čuvanja, njegova izmena je u tom trenutku već sačuvana. Korisnik
ipak vidi grešku (400) pored dugmeta komande, pa misli da radnja nije uspela, iako jeste, i može
da je ponovi (na primer, da pokuša kupovinu još jednom). Zato se ovakva greška ne sme pojaviti u
radu: naslov, tekst i putanju koje modul šalje proverava test te komande u modulu koji šalje, pre
spajanja, a ne provera u kodu pre slanja.

## Šta korisnik radi sa notifikacijama

Korisnik bilo koje uloge, preko krajnjih tačaka `api/notifications`, vidi samo svoje notifikacije, od najnovije, i broj nepročitanih u traci. Notifikaciju može da označi kao pročitanu (klikom na nju ili dugmetom), da označi sve kao pročitane i da je trajno obriše. Tuđa notifikacija se odbija kao da ne postoji (404). Ništa od ovoga ne zahteva kod u modulu koji šalje.
