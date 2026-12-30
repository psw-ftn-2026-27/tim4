# Kvalitet testova izvođenja ture: nalazi i plan popravke

- Datum analize: 30.12.2026, commit `083d733` (grana `development`)
- Obim: `TourExecutions` i `TourReplanning` u modulu Exploration
- Status: **ništa još nije implementirano**; repozitorijum nije menjan

## Napomena: šta je utvrđeno

Pitanje analize: ako neko pokvari pravilo, da li će neki test pasti?

| Mera | Rezultat |
|---|---|
| Testovi modula Exploration | svih 718 prolazi |
| Pokrivenost linija (ovaj deo) | 98,1% |
| Pokrivenost grana (ovaj deo) | 87,7% |
| Uhvaćeni namerni kvarovi | 65 od 89 (73%) |

- Ubačena su 93 kvara u odvojenu kopiju koda. Četiri nisu računata, jer ne menjaju ponašanje vidljivo korisniku.
- Neuhvaćen kvar **nije greška u aplikaciji**. Kod radi po ovim pravilima, ali testovi ne bi primetili da ih neko pokvari.
- Dobro su zaštićeni: nastavljanje napuštene ture, redosled tačaka, blizina od 50 m, pristup tuđim podacima.

**Ograničenja:** kvarovi su birani ručno, pa je 73% procena za ovaj deo, a ne ocena modula. Puštani su samo testovi modula Exploration.

## Plan popravke

Putanje su u odnosu na `backend/Modules/Exploration/`. Oznake u zagradama su oznake kvarova iz analize.

### Korak 1: ispraviti dva testa koji prolaze iz pogrešnog razloga

Obe ispravke su isprobane u kopiji: test prolazi na ispravnom kodu, a pada kada se pravilo isključi.

- [ ] **Nekupljena tura** (T05), `Exploration.Tests/Integration/TourExecutions/TourExecutionsCommandTests.cs:117`
  - Problem: zahtev traži obilazak autom, a tura ima samo bicikl, pa pada zbog prevoza.
  - Ispravka: `StartOf(TourSeed.PublishedVineyards.Id, 45.2, 19.93) with { Transport = TransportMode.Bicycle }`
- [ ] **Neobjavljena tura** (S01), `Exploration.Tests/Unit/TourExecutions/TourStartingTests.cs:19`
  - Problem: plan je `null`, pa pokretanje pada zbog plana, a ne zbog statusa ture.
  - Ispravka: umesto `null` proslediti `PlanNow(CreatePublishedTour())`.

### Korak 2: dodati testove za najvažnije rupe

**Izbor turiste kada ima više upozorenja** (integracioni; potrebna je tura sa bar dva prijavljena mesta u početnim podacima)
- [ ] Prihvatanje jednog od dva upozorenja zatvara samo to mesto (N05).
- [ ] Odbijanje jednog od dva upozorenja pamti samo to odbijanje (N07).
- [ ] Pri pokretanju ture pamti se odgovor samo za mesta na koja je turista odgovorio (T04).

**Trajanje odluka i prijava**
- [ ] Odbijena prijava važi samo tog dana (E18, jedinični, `HasDeclined`).
- [ ] Odbijena izmena autora važi i narednog dana (E17, jedinični, `HasDeclined`).
- [ ] Jučerašnja prijava ne sprečava današnje obaveštenje autoru (N04, integracioni).
- [ ] Mesto se ne izostavlja na osnovu sopstvene ili jučerašnje prijave (T02, integracioni).

**Pamćenje zatvorenih mesta**
- [ ] Mesto izostavljeno pri pokretanju ne vraća se u kasniji plan (S06).
- [ ] Izmena autora ne zatvara mesto trajno, pa se ono može vratiti ako ga autor ponovo otvori (N06).

**Spoj sa drugim modulima** (integracioni)
- [ ] Tura koju turista više ne poseduje ne može da se nastavi (T06, Payment). Izvedba mora da ispuni sve ostale uslove za nastavak.
- [ ] Izazov rešen pre dolaska beleži se kao rešen pri dolasku na tačku (T07, Games).

### Korak 3: ostalo, po dogovoru

- [ ] Preostalo trajanje posle dostignute tačke (E14) i stvarno vreme dolaska u izmenjenom planu (P09).
- [ ] Izazov ne zaključava priču zamenske tačke (E15).
- [ ] Priča tačke bez izazova ne može da se otključa (U02).
- [ ] Upozorenje računa 45 minuta boravka (P06) i nosi najnoviju prijavu (P07).
- [ ] Zadržavanje i izmena plana beleže poslednju aktivnost (E12, E31).
- [ ] Istovremeni zahtevi za izmenu plana, nalaženje detalja i napuštanje (V02, V03, V04).
- [ ] Test `Two_simultaneous_unlocks_of_the_same_story_store_it_only_once` nepouzdano hvata kvar (V01): 12 od 12 puta kada se pušta sam, ali ne i u zajedničkom pokretanju. Prvo dogovoriti kako pouzdano testirati istovremenost.

## Kako proveriti svaki novi test

1. Test prolazi na ispravnom kodu.
2. Privremeno isključiti ciljano pravilo: test mora da padne.
3. Vratiti pravilo i pustiti sve testove modula.

**Pravilo za testove odbijanja:** sve osim ciljanog pravila mora da bude ispravno, da samo ono može da izazove odbijanje.

Pre pisanja pročitati odeljak Testing u `backend/AGENTS.md`. Nova biblioteka nije potrebna.
