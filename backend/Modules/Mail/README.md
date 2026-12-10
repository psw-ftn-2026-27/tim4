# Slanje mejla (modul Mail)

Modul `Mail` je platformski modul. Šalje mejl iz šablona koji preda modul, u pozadini, kao poseban posao modula `Jobs`. Modul `Mail` ne čuva ništa svoje (nema šemu u bazi): mejl živi u svom poslu vrste `mail.send`, sa primaocem, šablonom i podacima u `Payload`-u.

Modul nikad ne referencira `Mail`, osim projekta `Mail.Contracts`. Referencu na `Mail.Contracts` u `<Ime>.Application` projektu dodaje platformski tim na zahtev.

## Šta mehanizam garantuje

- Zahtev za mejl ne čeka mail server: radnja koja ga je zatražila završava se pre slanja.
- Mejl je poseban posao, pa neuspeh slanja ne poništava promenu koja ga je zatražila, a ponovni pokušaj slanja ne pokreće ponovo radnju modula.
- Neuspešno slanje se pokuša najviše tri puta (pravila modula `Jobs`, vidi `backend/Modules/Jobs/README.md`). Posao mejla koji je jednom uspešno završen ne pokreće se ponovo. Izuzetak je retko: ako se server ugasi posle predaje mejla mail serveru, a pre nego što se upiše uspeh posla, posao se pokreće ponovo i primalac može dobiti isti mejl dvaput.
- Ako šablon traži podatak koji nije predat, ili je predat prazan, mejl se ne šalje, a greška se beleži uz pokušaj.

## Šablon

Šablon pripada modulu koji šalje mejl. To su naslov i telo, a mesto za podatak se piše kao `{ime}`. Podaci su rečnik u kome je ključ ime mesta, a vrednost tekst koji ide na to mesto.

```csharp
private const string GatheringSubject = "Okupljanje ekipe {nazivEkipe}";
private const string GatheringBody =
    "Zdravo,\n\nekipa {nazivEkipe} se okuplja {vremeOkupljanja}.\n\nVidimo se!";
```

Podatak koji šablon ne koristi se zanemaruje. Podatak koji šablon traži, a nije predat, čini mejl neuspešnim (vidi „Neuspeh“).

## Slanje: `IMailSender`

Servis modula ubacuje `IMailSender` iz `Mail.Contracts` kao i svaki drugi kontrakt i zove `RequestMailAsync(recipient, subject, body, data)`.

Adresu primaoca modul dobija od modula Identity, kroz `IIdentityApi.GetExplorersByIdsAsync` iz `Identity.Contracts`: modul čuva samo Id korisnika, a adresa je `Email` u `ExplorerSummary`.

Primer: Games, iz posla podsetnika (vidi `backend/Modules/Jobs/README.md`), šalje svakom članu ekipe obaveštenje o okupljanju.

```csharp
public async Task RunAsync(string key, string payload)
{
    var team = await _teamRepository.GetAsync(Guid.Parse(key));
    if (team is null || team.IsReminded)
    {
        return;
    }

    team.MarkReminded();
    await _unitOfWork.SaveChangesAsync();

    var members = await _identityApi.GetExplorersByIdsAsync(team.MemberIds);
    foreach (var member in members)
    {
        var data = new Dictionary<string, string>
        {
            ["nazivEkipe"] = team.Name,
            ["vremeOkupljanja"] = team.GatheringAt.ToString("dd.MM.yyyy. 'u' HH:mm")
        };
        await _mailSender.RequestMailAsync(member.Email, GatheringSubject, GatheringBody, data);
    }
}
```

Modul prvo sačuva svoju izmenu, pa tek onda zatraži mejl, jer `IMailSender` zakazuje posao mejla u sopstvenoj transakciji, kao svaki poziv kontrakta drugog modula. Svaki mejl je jedan posao, pa neuspeh jednog mejla ne utiče na ostale.

## Neuspeh

Mejl kome nedostaje podatak i mejl koji mail server nije primio postaju neuspešan pokušaj posla `mail.send`. Posle trećeg pokušaja administrator na stranici `/jobs`, pod „Neuspešni“, vidi neuspeo posao `mail.send` sa greškom svakog pokušaja i može ga pokrenuti ponovo. Primalac ne saznaje da mejl nije stigao.

## Lokalni razvoj: Mailpit

Tokom lokalnog razvoja svi mejlovi idu u Mailpit, testni mail server koji mejlove ne prosleđuje nikome, već ih prikazuje u svojoj veb stranici. Mailpit se instalira i pokreće lokalno, kao PostgreSQL, bez Dockera:

- SMTP na portu `1025` (tu ga traži `appsettings.Development.json`, u sekciji `Mail`),
- veb stranica na `http://localhost:8025`, gde se poslati mejlovi pregledaju.

Ako Mailpit nije pokrenut, aplikacija radi, a mejlovi završe kao neuspešni poslovi na `/jobs`. Integracioni testovi ne traže Mailpit: mail server u njima zamenjuje ručno napisan dvojnik.

## Probna stranica

Stranica `/design-preview/mail` (samo za administratora) šalje probni mejl obaveštenja o okupljanju ekipe preko krajnje tačke `api/mail/preview`, kroz `IMailSender`, kao svaki drugi modul. Prazan naziv ekipe pokazuje neuspeh zbog podatka koji nedostaje.
