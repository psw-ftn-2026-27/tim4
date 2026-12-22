namespace Payment.Domain.Refunds;

public sealed class RefundRiskNarrative
{
    public string Describe(RefundRiskPattern pattern)
    {
        if (pattern.RequestedItems == 0)
            return "U poslednjih 180 dana nema zahteva za povraćaj.";
        if (pattern.PaidItems < 5 || pattern.RequestedItems < 3)
            return "Postoje zahtevi za povraćaj, ali uzorak je premali za pouzdan zaključak o obrascu ponašanja.";

        var frequent = pattern.UnapprovedItems >= 3 && (double)pattern.UnapprovedItems / pattern.PaidItems >= 0.4;
        var personal = pattern.PersonalItems >= 2 && (double)pattern.PersonalItems / pattern.UnapprovedItems >= 0.6;
        var repeated = pattern.RepeatedRequests > 0;
        var growing = pattern.ComparablePeriods && Math.Round(pattern.RecentRate - pattern.PreviousRate, 6) >= 0.2;
        var mostlyApproved = pattern.ApprovedItems >= 2 && (double)pattern.ApprovedItems / pattern.RequestedItems >= 0.6;
        var peerContext = pattern.PeerSupportedItems >= 2
            && (double)pattern.PeerSupportedItems / pattern.UnapprovedItems >= 0.5;

        string main;
        if (pattern.UnapprovedItems == 0)
            main = "Za sve reklamirane stavke povraćaj je odobren; te reklamacije ne povećavaju skor.";
        else if (frequent && personal)
            main = "Korisnik traži povraćaj za veliki deo kupovina; među zahtevima koji nisu odobreni preovlađuju lični razlozi.";
        else if (frequent && growing)
            main = "Korisnik traži povraćaj za veliki deo kupovina, a ta učestalost je porasla u poslednjih 30 dana.";
        else if (frequent && repeated)
            main = "Korisnik traži povraćaj za veliki deo kupovina i ponovo podnosi zahteve za iste stavke.";
        else if (personal && repeated)
            main = "Među zahtevima koji nisu odobreni preovlađuju lični razlozi, uz ponovno podnošenje zahteva za iste stavke.";
        else if (personal && growing)
            main = "Među zahtevima koji nisu odobreni preovlađuju lični razlozi, a ukupna učestalost zahteva je porasla.";
        else if (repeated && growing)
            main = "Korisnik ponavlja zahteve za iste stavke, uz porast učestalosti povraćaja u poslednjih 30 dana.";
        else if (frequent)
            main = "Korisnik traži povraćaj za veliki deo kupljenih stavki.";
        else if (personal)
            main = "Među zahtevima koji nisu odobreni preovlađuju lični razlozi.";
        else if (repeated)
            main = "Korisnik ponovo podnosi zahteve za iste kupljene stavke.";
        else if (growing)
            main = "Učestalost zahteva porasla je u odnosu na prethodnih 30 dana.";
        else
            main = "Nema izražene kombinacije učestalih, ponovljenih ili rastućih zahteva za povraćaj.";

        List<string> sentences = [main];
        if (growing && personal && (frequent || repeated))
            sentences.Add("Učestalost je dodatno porasla u poslednjih 30 dana.");
        if (repeated && frequent && (personal || growing))
            sentences.Add("Postoje i ponovljeni zahtevi za iste stavke.");
        if (mostlyApproved && pattern.UnapprovedItems > 0)
            sentences.Add("Većina reklamiranih stavki ima odobren povraćaj i ne povećava skor.");
        if (peerContext)
            sentences.Add("Na isti sadržaj žale se i drugi kupci, što ublažava doprinos tih zahteva skoru.");
        if (pattern.OnlyOlderClaims && pattern.UnapprovedItems > 0)
            sentences.Add("Zahtevi koji doprinose skoru stariji su od 30 dana i imaju manju težinu.");
        return string.Join(" ", sentences);
    }
}
