# Razvojni primeri povraćaja

Podaci se dodaju kada je `SeedDemoData` ukljucen i tabela `RefundRequests` prazna. Postojece kupovine, odluke, poruke i stanja se ne prepisuju.

Lozinka demo naloga je `Password1!`. Administratorski nalog je `admin1@explorer.dev`.

| Kupac | Primer ponašanja |
|---|---|
| explorer1@explorer.dev | Ranije kupovine bez reklamacija, noviji rast i ponavljanje zahteva; žuti prikaz uz postojeće početne podatke. |
| explorer2@explorer.dev | Lični razlozi i ponovljena podnošenja; crveni prikaz. |
| explorer3@explorer.dev | Uglavnom odobrene reklamacije, istorija kroz više meseci, jedna odbijena, nova i besplatna kupovina; zeleni prikaz. |
| explorer4@explorer.dev | Tri odobrene reklamacije i kupovine bez zahteva; skor nula. |

Cetvrti nalog je opcioni dodatak. Njegovi primeri nastaju samo ako je explorer4@explorer.dev vec registrovan kada se prvi put popunjava prazna tabela zahteva. Payment ne menja Identity podatke. Ostala tri naloga su Identity demo korisnici.

Zajednički muzej i ruta imaju po jednog prodavca i reklamacije više kupaca, što daje kontekst skoru. Prodavac ne kupuje sopstveni proizvod. Kupovine, zaduženja, odobreni povraćaji i ukidanje prava pristupa nastaju istim domenskim metodama kao pri normalnom radu.

Proizvodi oznaceni sa `DEMO` nemaju odgovarajuce ture u Exploration modulu. Za nepoznatu turu `IExplorationApi.HasEverStartedTourAsync` vraca false. Za proveru zabrane povracaja po licnim okolnostima koristite stvarnu kupljenu turu koju je kupac zapoceo.

Za proveru koristite Payment → Zahtevi za povraćaj, klik na kupca za detaljnu procenu i Statistika povraćaja za pregled perioda. Primere na čekanju možete odobravati/odbijati, odgovarati na otvoreno pitanje i podnositi novi zahtev za označene nove kupovine. Brojevi i skorovi se menjaju kada obrađujete zahteve.
