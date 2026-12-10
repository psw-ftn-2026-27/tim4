# Zvuk (`shared/audio`)

Tri prikazne komponente platforme za snimanje i slušanje glasa: `AudioRecorder`
(`app-audio-recorder`) snima sa mikrofona i pokazuje jačinu zvuka, `AudioWaveform`
(`app-audio-waveform`) crta talasni oblik snimka, a `AudioPlayer` (`app-audio-player`) ga pušta,
sa dugmetom „Pusti od početka”. Uz njih idu dve funkcije: `peaks` pretvara uzorke zvuka u vrhove
talasnog oblika, a `decodePeaks` dekodira snimak ili sačuvan fajl i vraća vrhove i trajanje.

Komponente su „glupe”: stanje (snimci, verzije, skraćivanje, pozicija plejera) drži stranica
modula i predaje ga kroz ulaze. Komponente ne zovu server; snimak šalje stranica svojom
komandom, kao sliku (vidi „Image upload” u `frontend/AGENTS.md`).

Koriste se samo ugrađeni API-ji browsera (`getUserMedia`, `MediaRecorder`, `AudioContext` i
`AnalyserNode`, `decodeAudioData`, `<canvas>`, `<audio>`), bez biblioteke. Mikrofon radi samo na
bezbednoj adresi (`https` ili `localhost`).

Živi primer je stranica `/design-preview/audio` u stilskom vodiču
(`core/design-preview/audio-view/`).

## Ulazi i izlazi

### `AudioRecorder`

| Ime               | Vrsta                      | Značenje                                                                           |
| ----------------- | -------------------------- | ---------------------------------------------------------------------------------- |
| `maxSeconds`      | ulaz, podrazumevano `null` | posle ovoliko sekundi snimanje staje samo, kao na „Zaustavi”; `null` bez granice   |
| `recorded`        | izlaz, `Blob`              | gotov snimak, posle „Zaustavi” ili isteka `maxSeconds`                             |
| `recordingChange` | izlaz, `boolean`           | `true` kada snimanje počne, `false` kada stane, da stranica zaključa ostale akcije |
| `failed`          | izlaz, `string`            | poruka na srpskom kada korisnik odbije mikrofon, mikrofona nema ili ne radi        |

### `AudioWaveform`

| Ime        | Vrsta                      | Značenje                                                                      |
| ---------- | -------------------------- | ----------------------------------------------------------------------------- |
| `peaks`    | ulaz, obavezan             | `number[]`: vrhovi talasnog oblika, svaki od 0 do 1 (iz `decodePeaks`)        |
| `duration` | ulaz, obavezan             | trajanje snimka u sekundama, da se `range` i `progress` preračunaju u piksele |
| `range`    | ulaz, podrazumevano `null` | `AudioRange \| null`: deo koji ostaje posle skraćivanja; ostatak je prigušen  |
| `progress` | ulaz, podrazumevano `null` | pozicija plejera u sekundama, crta se kao uspravna linija                     |
| `seek`     | izlaz, `number`            | sekunda na koju je korisnik kliknuo                                           |

### `AudioPlayer`

| Ime        | Vrsta                      | Značenje                                                                                  |
| ---------- | -------------------------- | ----------------------------------------------------------------------------------------- |
| `src`      | ulaz, obavezan             | adresa zvuka: sačuvan fajl ili `URL.createObjectURL` snimka                               |
| `range`    | ulaz, podrazumevano `null` | `AudioRange \| null`: kada je zadat, plejer kreće od `range.start` i staje na `range.end` |
| `seekTo`   | ulaz, podrazumevano `null` | sekunda na koju plejer skoči kada se promeni; stranica tu prosleđuje `seek`               |
| `positionChange` | izlaz, `number` | pozicija puštanja u sekundama, dok svira i posle svakog skoka (za `AudioWaveform`) |
| `playbackEnd` | izlaz, `void` | snimak, ili njegov deo iz `range`, pušten je do kraja                                     |

Tip `AudioRange` (`start` i `end` u sekundama od početka snimka) izvozi `audio-player.ts`.

`positionChange` je samo izlaz: plejer nema ulaz `position`, a premotava se kroz ulaz `seekTo`.
Imena izlaza namerno nisu `progress` i `ended`, jer su to ugrađeni događaji elementa `<audio>`
(ugrađeni `progress` znači napredak učitavanja, a ne puštanja).

## Skraćivanje

Snimak se ne kodira ponovo i ne seče. Čuva se ceo, a stranica uz verziju priče čuva
`AudioRange` i predaje ga i talasnom obliku i plejeru. Talasni oblik crta deo van opsega
prigušeno, a plejer pušta samo deo u opsegu: dugme „Pusti od početka” vraća na `range.start`,
skok van opsega se pomeri na njegovu ivicu, a plejer staje na `range.end` i šalje `playbackEnd`.

## Upotreba: snimanje

Stranica čuva poslednji snimak, zaključava svoje akcije dok traje snimanje i prikazuje poruku iz
`failed` u `.error` sa `role="alert"`.

```ts
import { AudioRecorder } from '../../../../shared/audio/audio-recorder';

@Component({ imports: [AudioRecorder] /* ... */ })
export class AudioStudio {
  protected readonly recording = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly lastRecording = signal<Blob | null>(null);
}
```

```html
<app-audio-recorder
  [maxSeconds]="120"
  (recorded)="lastRecording.set($event)"
  (recordingChange)="recording.set($event)"
  (failed)="error.set($event)"
/>
@if (error(); as message) {
<p class="error" role="alert">{{ message }}</p>
}
<button class="button button--primary" type="button" [disabled]="recording()">Sačuvaj</button>
```

Mikrofon (svi `MediaStreamTrack`-ovi) i `AudioContext` merača gase se na „Zaustavi”, posle
`maxSeconds` i kada korisnik napusti stranicu usred snimanja, pa ikonica mikrofona u browseru ne
ostaje upaljena. Snimak napuštene stranice se ne šalje.

## Upotreba: talasni oblik i plejer zajedno

Stranica dekodira snimak jednom, funkcijom `decodePeaks(src, count)`, gde je `src` `Blob` iz
snimača ili adresa sačuvanog fajla, a `count` broj vrhova (stubića) talasnog oblika. Funkcija
vraća `{ peaks, duration }` i odbija obećanje kada zvuk ne može da se pročita.

Za snimak koji još nije sačuvan stranica pravi adresu sa `URL.createObjectURL(blob)` i, kada je
zameni novim snimkom ili ga ukloni, oslobađa staru sa `URL.revokeObjectURL(staraAdresa)`; inače
stari snimak ostaje u memoriji dok se kartica ne zatvori.

```ts
import { AudioPlayer, AudioRange } from '../../../../shared/audio/audio-player';
import { AudioWaveform } from '../../../../shared/audio/audio-waveform';
import { decodePeaks } from '../../../../shared/audio/decode-peaks';

@Component({ imports: [AudioPlayer, AudioWaveform] /* ... */ })
export class StoryListening {
  protected readonly src = signal<string | null>(null);
  protected readonly peaks = signal<number[]>([]);
  protected readonly duration = signal(0);
  // Sačuvan uz verziju priče; null je ceo snimak.
  protected readonly range = signal<AudioRange | null>({ start: 1.5, end: 42 });
  protected readonly progress = signal<number | null>(null);
  protected readonly seekTo = signal<number | null>(null);
  protected readonly error = signal<string | null>(null);

  protected async show(address: string): Promise<void> {
    try {
      const decoded = await decodePeaks(address, 160);
      this.peaks.set(decoded.peaks);
      this.duration.set(decoded.duration);
      this.src.set(address);
    } catch {
      this.error.set('Snimak nije moguće pročitati. Pokušajte ponovo.');
    }
  }
}
```

```html
@if (src(); as address) {
<app-audio-waveform
  [peaks]="peaks()"
  [duration]="duration()"
  [range]="range()"
  [progress]="progress()"
  (seek)="seekTo.set($event)"
/>
<app-audio-player
  [src]="address"
  [range]="range()"
  [seekTo]="seekTo()"
  (positionChange)="progress.set($event)"
/>
}
```

Talasni oblik je širok kao roditelj i nema margine, pa se ispod mape ili kartice iste širine
slaže bez razmaka sa strane. Ponovo se crta kada se promeni neki ulaz ili širina roditelja.
Plejer skače kada se `seekTo` promeni, pa drugi klik na potpuno istu sekundu ne radi ništa.

## Funkcija `peaks`

`peaks(samples, count)` iz `peaks.ts` deli uzorke (`Float32Array`, vrednosti od -1 do 1) na
`count` jednakih delova i za svaki vraća najglasniji uzorak bez znaka, od 0 do 1. Vrhovi se ne
normalizuju: tih snimak ima niske stubiće. Obična je funkcija, bez Angular-a, i testira se u
`peaks.spec.ts`. Merač jačine u snimaču je koristi za jedan vrh poslednjeg trenutka zvuka.

## Izuzetak od Angular podskupa

Ove tri komponente su izuzetak od Angular podskupa iz `frontend/AGENTS.md`, kao `shared/map`:

- `AudioRecorder` koristi `DestroyRef` da ugasi mikrofon i `AudioContext` kada se stranica
  napusti usred snimanja, i `requestAnimationFrame` za merač jačine.
- `AudioWaveform` koristi `inject(ElementRef)`, `afterNextRender`, `effect()` i `DestroyRef` da
  crta na `<canvas>`, koji se ne puni vezivanjem u šablonu, i da ga ponovo nacrta kada se
  promeni ulaz ili širina (`ResizeObserver`).
- `AudioPlayer` koristi iste konstrukcije da upravlja `<audio>` elementom (skok, puštanje,
  zaustavljanje na kraju opsega) i `requestAnimationFrame` za poziciju dok svira.

Izuzetak je zatvoren u `shared/audio`. Timovi modula koriste samo ulaze i izlaze komponenti i
funkciju `decodePeaks` i ne pišu ove konstrukcije u svojim modulima. Izmena komponenti je
platformska odluka.
