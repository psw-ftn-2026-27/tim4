# Prateći materijal

- `rezultati-kvarova.md`: ishod za svaki od 93 kvara.
- `skripte/`: jednokratne skripte iz analize, sačuvane kao zapis postupka. Pisane su za commit `083d733` i ne pokreću se nad pravim repozitorijumom.

| Skripta | Uloga |
|---|---|
| `mutate.js` | ugrađuje sve kvarove u kopiju koda, svaki sa svojim prekidačem |
| `Mut.cs.txt` | klasa prekidača; aktivan kvar bira promenljiva okruženja `MUT` |
| `run.js` | pušta testove za svaki kvar, paralelno i nad posebnim bazama |
| `groups.js` | pušta ostatak testova sa više uključenih kvarova odjednom |
| `race.js` | ponavlja test istovremenog otključavanja |
| `cov.js` | računa pokrivenost dela `TourExecutions` i `TourReplanning` |
| `fix.js` | isprobana ispravka dva testa koji prolaze iz pogrešnog razloga |

Skripte kao prvi argument primaju radni folder, u kome je kopija repozitorijuma u podfolderu `mut/`. Izuzetak je `fix.js`, koji se pokreće iz foldera `Exploration.Tests` te kopije.
Privremene baze `mut-*` treba posle obrisati.
