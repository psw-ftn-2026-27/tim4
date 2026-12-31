# Prateći materijal

## Skripte

Pripremaju podatke za prolazak kroz aplikaciju preko njenog API-ja. Pokreću se samo nad praznom, zasebnom test bazom, jer prave ture, kupone i uplate.

| Skripta | Šta pravi |
|---|---|
| `skripte/kupovina-podaci.mjs` | Četiri ture sa cenom, popust, kupon od 10% i 350 EC za kupca |
| `skripte/izvedba-podaci.mjs` | Turu sa detaljima na slici, zvučnim pričama i kvizom, i još jednu kratku; obe odmah kupljene |

Pre pokretanja:

1. Pokrenite server nad posebnom bazom, preko promenljive okruženja `ConnectionStrings__Database`.
2. U promenljivu `DEMO_PASSWORD` upišite lozinku demo naloga iz glavnog README-a.
3. Pripremite jednu JPG sliku.

```
node skripte/kupovina-podaci.mjs slika.jpg
node skripte/izvedba-podaci.mjs slika.jpg sr-zenski
```

Slike i zvučni zapisi koje server sačuva ostaju na disku i posle brisanja baze.

Lozinka je u originalnim skriptama bila upisana direktno; ovde se čita iz okruženja. Ostatak skripti nije menjan.

## Snimci ekrana

| Snimak | Šta pokazuje |
|---|---|
| `snimci/izvedba-zakljucana-prica-bez-objasnjenja.jpg` | Pregled završenog obilaska u kom jedna tačka ima zaključanu priču |
| `snimci/izvedba-prekid-mreze.jpg` | Poruka o neuspeloj proveri pozicije |
| `snimci/autor-kratak-opis-blokira-objavu.jpg` | Objava je nemoguća zbog kratkog opisa, koji se više ne menja |
| `snimci/autor-objava-odbijena-sve-stiklirano.jpg` | Objava je odbijena iako je cela lista štiklirana |
| `snimci/autor-kljucne-tacke-telefon.jpg` | Ključne tačke na širini od 375 px |
| `snimci/autor-forma-tacke-telefon.jpg` | Forma ključne tačke na širini od 375 px |
