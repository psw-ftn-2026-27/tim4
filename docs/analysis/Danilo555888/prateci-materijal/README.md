# Prateći materijal

Tri mala programa kojima su potvrđeni nalazi iz [konverzacije](../konverzacija.md). Rade samo nad domenskim kodom: ne pokreću aplikaciju i ne koriste bazu ni mrežu. Nisu deo rešenja `Explorer.slnx`.

| Program | Šta pokazuje |
|---|---|
| [nan-koordinate](nan-koordinate/Program.cs) | JSON prihvata `"NaN"` kao koordinatu, a provera dometa u `Location` (Games) je ne odbija |
| [null-oznaka](null-oznaka/Program.cs) | Jedna pretraga sa oznakom `null` obara analitiku pretraga za tu oblast |
| [pravila-igre](pravila-igre/Program.cs) | Izmenjen kviz daje više XP nego što vredi, kvart se brani nerešenim izazovom, a povučen društveni izazov i dalje dodeljuje nagrade |

Pokretanje, iz ovog direktorijuma: `dotnet run --project pravila-igre` (isto za ostala dva).

Kada se neki nalaz ispravi, odgovarajući program treba da ispiše drugačiji rezultat ili grešku domena.

## Rezultati na dan analize

`nan-koordinate`:

```
JSON NaN bez navodnika: ODBIJENO JsonException: 'N' is an invalid start of a value. Path: $.latitude | LineNumber: 0 | BytePositionInLine: 12.
JSON "NaN" u navodnicima: P { Latitude = NaN, Longitude = NaN }
Udaljenost od Beograda: 69297.09712905566
Udaljenost od NaN: NaN
NaN odbijen kao predaleko (domet 100 m)?: False
```

`null-oznaka`:

```
JSON prihvacen, broj oznaka: 1, prva je null: True
Samo ispravne pretrage: radi
Dodata jedna pretraga sa null oznakom: PADA NullReferenceException
```

`pravila-igre`:

```
1) Kviz vredi 40 XP, igrac dobio 70 XP
2) Isti neresen izazov aktiviran 30 dana; kvart i dalje njegov: True, rok: 2026-07-02
3) Povucen izazov (Retired) i dalje dodeljuje nagrade: 2
```
