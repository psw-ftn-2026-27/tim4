## Granice Novog Sada

`novi-sad-boundaries.ts` sadrži 32 mesne zajednice užeg gradskog područja i Petrovaradina
iz [OpenStreetMap-a](https://www.openstreetmap.org/copyright). Izvoz relacija
`boundary=administrative` i `admin_level=10` preuzet je 29. decembra 2026. kroz Overpass.
Zapisi zadržavaju identifikatore izvornih OSM relacija i tačke granica. Gradska prikazna
oblast ne obuhvata sva prigradska naselja.

Zbirka koordinata je © OpenStreetMap contributors, pod
[Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
Ova licenca važi za zbirku podataka u navedenoj datoteci.

Poligon Grbavice prati Futošku, Bulevar oslobođenja, Bulevar cara Lazara, Đorđa
Servickog, Atanasija Gereskog i Vojvode Knićanina. Granica je spojena od OSM tačaka
tih ulica na zajedničkim raskrsnicama. Opis podele je dostupan u
[članku o Grbavici](https://www.mojnovisad.com/upoznajte-grbavicu-kvart-u-kom-se-spomenici-kulture-sudaraju-s-novogradnjom-foto/).

## Granice Srbije

`serbia-boundaries.ts` sadrži sloj od 145 opština i gradova iz
[geoBoundaries SRB ADM2](https://www.geoboundaries.org/api/current/gbOpen/SRB/ADM2/).
Prikaz koristi pojednostavljene poligone pod ODbL 1.0, za administrativnu podelu iz
2017. godine. Izvorni podaci su OpenStreetMap i Wambacher. Koordinate su zaokružene
na pet decimalnih mesta za prikaz na mapi.

## Kvartovi i gradske oblasti

`serbia-city-boundaries.ts` sadrži zatvorene, imenovane OSM poligone delova naselja
u Srbiji i poligone manjih mesnih zajednica u odabranim gradovima. Granice mesne
zajednice ulaze u ovaj sloj kada se ne preklapaju sa mapiranom granicom kvarta.
Mesta koja u OSM-u imaju samo tačku sa imenom izostavljena su. Granice se prikazuju
od nivoa uvećanja 11, kada administrativni sloj opština prestaje da se prikazuje.
Koordinate su zaokružene na pet decimalnih mesta. Zbirka je © OpenStreetMap contributors,
pod [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
