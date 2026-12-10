# Zakazani poslovi (modul Jobs)

Modul `Jobs` je platformski modul. Izvršava posao modula u zadatom trenutku (jednokratni posao) ili po rasporedu (periodični posao). Poslovi se čuvaju u bazi, u šemi `jobs`, pa restart servera ne briše nijedan posao. Modul nikad ne referencira `Jobs`, osim projekta `Jobs.Contracts`, i ne zna kako se posao izvršava.

Referencu na `Jobs.Contracts` u `<Ime>.Application` projektu dodaje platformski tim na zahtev.

## Šta mehanizam garantuje

- Posao koji se uspešno završio više se ne pokreće.
- Isti posao nikad ne radi dvaput u isto vreme.
- Posao čiji je trenutak prošao (server je bio ugašen, ili je posao zakazan ili pomeren u prošlost) izvrši se čim je moguće.
- Neuspešan posao se pokuša najviše tri puta. Drugi pokušaj kreće minut posle prve greške, a treći dva minuta posle druge, da privremena greška (na primer nedostupan mail server) stigne da prođe. Svaka greška se beleži uz pokušaj i ceo izuzetak se loguje, a posle treće posao dobija stanje neuspešan.
- Otkazan posao se ne izvršava. Pomeren posao se izvršava samo u novom trenutku.
- Periodični posao koji je propustio više termina izvrši se jednom, pa nastavlja po rasporedu.

Pozadinski radnik proverava dospele poslove na svakih 5 sekundi, pa posao može da krene nekoliko sekundi posle zadatog trenutka. Sva vremena su u UTC-u.

## Kod posla: `IJobHandler`

Kod posla živi u modulu kome posao pripada. Klasa implementira `IJobHandler` iz `Jobs.Contracts`: `Kind` je vrsta posla, jedinstvena u celom sistemu i u obliku `<modul>.<naziv>` (posao čija vrsta nema ime modula pre tačke se ne može zakazati), a `RunAsync` dobija oznaku (`key`) i podatke (`payload`) zadate pri zakazivanju.

Primer: Games podseća ekipu na okupljanje sat vremena pre početka.

```csharp
public sealed class TeamGatheringReminderHandler : IJobHandler
{
    public const string ReminderKind = "games.podsetnik-okupljanje";

    private readonly ITeamRepository _teamRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TeamGatheringReminderHandler(ITeamRepository teamRepository, IUnitOfWork unitOfWork)
    {
        _teamRepository = teamRepository;
        _unitOfWork = unitOfWork;
    }

    public string Kind => ReminderKind;

    public async Task RunAsync(string key, string payload)
    {
        var team = await _teamRepository.GetAsync(Guid.Parse(key));
        if (team is null || team.IsReminded)
        {
            return;
        }

        team.MarkReminded();
        await _unitOfWork.SaveChangesAsync();
    }
}
```

Handler je tanak kao komanda servisa: učita agregat, pozove metodu, sačuva jednom. Pravila ostaju u agregatu.

**Posao mora biti bezbedan za ponavljanje.** Mehanizam ne zna dokle je posao stigao pre greške, pa će posao koji padne na pola biti ponovo pokrenut. Zato posao pre promene proveri da li je ona već urađena (u primeru `team.IsReminded`) i tada ne radi ništa. Isto važi kad posao stigne kasno: da li podsetnik za okupljanje koje je već prošlo ima smisla, odlučuje modul u samom poslu (na primer, agregat ga odbije ili ga handler preskoči).

Izuzetak iz `RunAsync` znači neuspeh: mehanizam beleži poruku izuzetka uz pokušaj, loguje ceo izuzetak i pokušava ponovo posle pauze. Handler ne hvata izuzetke.

Handler se registruje u `AddGamesModule`, kao `IJobHandler`:

```csharp
services.AddScoped<IJobHandler, TeamGatheringReminderHandler>();
```

## Zakazivanje, pomeranje i otkazivanje: `IJobScheduler`

Servis modula ubacuje `IJobScheduler` iz `Jobs.Contracts` kao i svaki drugi kontrakt. Posao se pronalazi po vrsti i oznaci koju zadaje modul (u primeru Id ekipe), pa modul ne čuva Id posla.

```csharp
public async Task ScheduleGatheringAsync(Guid teamId, ScheduleGatheringDto dto)
{
    var team = await _teamRepository.GetAsync(teamId) ?? throw new NotFoundException("Ekipa nije pronađena.");

    team.ScheduleGathering(dto.GatheringAt);
    await _unitOfWork.SaveChangesAsync();

    await _jobScheduler.ScheduleAsync(TeamGatheringReminderHandler.ReminderKind, teamId.ToString(),
        string.Empty, dto.GatheringAt.AddHours(-1));
}
```

- `ScheduleAsync(kind, key, payload, runAt)` zakazuje posao. Ako je posao iste vrste i oznake već zakazan, upis se odbija kao konflikt (409).
- `RescheduleAsync(kind, key, runAt)` pomera zakazan posao, na primer kad kreator izmeni vreme okupljanja.
- `CancelAsync(kind, key)` otkazuje zakazan posao, na primer kad se okupljanje otkaže.

Za nepostojeći posao pomeranje i otkazivanje bacaju `NotFoundException` (404), a za posao koji više nije zakazan (izvršen, neuspešan ili otkazan) `DomainException` (400).

`IJobScheduler` upisuje posao u sopstvenoj transakciji, kao svaki poziv kontrakta drugog modula. Zato servis prvo sačuva svoju izmenu, pa tek onda zakaže posao.

`payload` je tekst, obično mali JSON, za podatke koje posao ne može da pročita iz svog agregata. Kada je dovoljna oznaka, šalje se prazan tekst.

## Periodični posao: `IRecurringJobHandler`

Periodični posao implementira `IRecurringJobHandler`, koji `IJobHandler` dopunjuje intervalom. Raspored je u kodu modula: postavlja se pri pokretanju aplikacije i menja se izmenom koda, ne otkazuje se i ne pomera u radu.

```csharp
public sealed class ExpiredGoalsCheckHandler : IRecurringJobHandler
{
    public string Kind => "games.provera-isteklih-ciljeva";

    public TimeSpan Interval => TimeSpan.FromHours(1);

    public Task RunAsync(string key, string payload)
    {
        // Pronađe ciljeve kojima je rok istekao, a još nisu označeni kao istekli, i označi ih.
        // Cilj koji je već označen preskoči, pa je posao bezbedan za ponavljanje.
        return Task.CompletedTask;
    }
}
```

Registruje se isto kao jednokratni posao, kao `IJobHandler`:

```csharp
services.AddScoped<IJobHandler, ExpiredGoalsCheckHandler>();
```

Prvi termin je trenutak pokretanja aplikacije. Svaki termin postaje jedan običan zakazan posao, pa dobija iste pokušaje i beleženje greške. Njegov `key` je vreme termina u formatu ISO 8601, a `payload` je prazan.

## Probna stranica

Stranica `/design-preview/jobs` (samo za administratora) zakazuje, pomera i otkazuje probne poslove vrste `jobs.probe` preko krajnjih tačaka `api/jobs/preview` i prikazuje poslednje izvršavanje probnog periodičnog posla `jobs.probe-recurring`, koji radi svakog minuta. Probni poslovi postoje samo kada je `Jobs:ProbeJobsEnabled` uključen, što je podešeno u `appsettings.Development.json` i u integracionim testovima; u ostalim okruženjima se ne registruju, a periodični posao čiji kod nije registrovan briše se pri pokretanju.
