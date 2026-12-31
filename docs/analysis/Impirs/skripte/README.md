# Skripte za analizu kvaliteta testova

Pokreću se iz direktorijuma `backend/`. Rezultati su opisani u [../izvestaj-kvalitet-testova.md](../izvestaj-kvalitet-testova.md).

| Skripta | Šta radi | Pokretanje |
|---|---|---|
| `scan_tests.py` | Za svaki `[Fact]`/`[Theory]` beleži signale slabih ili krhkih provera (bez provere, samo statusni kod, komanda bez provere baze, tekst poruke, apsolutan broj redova, mock, čekanje). Prepoznaje tekst, ne razume C#, pa svaki nalaz treba ručno proveriti. | `python3 ../docs/analysis/Impirs/skripte/scan_tests.py Modules Exploration Games Payment` |
| `rejections_without_db.py` | Integracioni testovi komandi koji očekuju odbijanje (400/404/409), a ne čitaju bazu posle akcije. Odbijanja 401/403 preskače. | `python3 ../docs/analysis/Impirs/skripte/rejections_without_db.py Modules Exploration Games Payment` |
| `mutate.py` | Ručno mutaciono testiranje: unese jednu grešku, pokrene test projekat modula, zabeleži broj palih testova i vrati fajl kroz `git checkout`. Traži čisto radno stablo i pokrenut PostgreSQL. Svih 14 mutacija traje oko 25 minuta. | `python3 ../docs/analysis/Impirs/skripte/mutate.py .` ili samo neke: `... mutate.py . E2 P1` |
| `culture.fsx` | Pokazuje kulturu procesa i kako se `"45.25"` pretvara u `double` (isto kao vezivanje vrednosti iz forme). | `dotnet fsi ../docs/analysis/Impirs/skripte/culture.fsx`, pa isto uz `LANG=en_US.UTF-8` |
