# UI review

Read by `psw-pregled-ekrana`: what to look for, what is fine, the levels and the report. When a
run gives a false alarm or misses something, correct it here.

Rules are not repeated here: `UI rules` means `frontend/AGENTS.md` → `## UI rules` at `<head>`,
and `/design-preview` is the living style guide that shows each global class.

## Nivoi

- **greška** — something is broken for the user: a layout that jumps or overflows, text or a
  button cut off or covered, sideways scroll, a button that does nothing, a state that never
  shows, an error in the console, a command that ends silently.
- **nedoslednost** — it works, but it differs from `UI rules`, from `/design-preview`, or from
  how another module solved the same thing.
- **sitnica** — wording, a missing diacritic, spacing that only a careful eye sees.

## Šta se traži

### 1. Stabilnost rasporeda posle radnje
- **Look for:** after a click (a confirmation opens, an error appears under a button, a row
  expands) the columns of a table move (a `th` changes its `x` or `width` by more than a few
  pixels), other rows change height or move their buttons, the page gets sideways scroll, a
  block grows outside its cell or card.
- **Typical cause:** a block with text placed in a cell that is made for one button:
  `.table .col-actions` is `white-space: nowrap; width: 0` with a fixed height, so a `.confirm`
  or an `.error` inside it pushes the column wide. Compare with modules that override it in
  their own `.scss`.
- **Fine:** the row that holds the opened confirmation gets taller; the confirmation itself
  takes more space than the button. The other columns and rows must stay where they were.

### 2. Prelivanje i odsecanje
- **Look for:** long text (300 characters, a word without spaces) that leaves its box, is cut
  without "…", or pushes buttons off the screen; anything wider than the window at 390 px.
- **Typical cause:** a layout of two columns (`grid-template-columns` with a fixed `minmax(18rem, …)`)
  and no `@media` for a narrow screen, so one column is pushed off the screen.
- **Fine:** text that wraps; a table inside `.table-wrap` that scrolls sideways when it has no
  `.table--cards` (phone support is not required, UI rules → Table actions).

### 3. Stanja stranice i komande
- **Look for:** a page without one of the five states (loading, empty, error with "Pokušaj
  ponovo"…); a command without a disabled button while pending, without a success notice or
  without an error next to its button; something that cannot be undone without `.confirm`.
- See UI rules → Page states, After a command, Confirmation.

### 4. Doslednost sa pravilima i sa drugim modulima
- **Look for:** anything the UI rules name: the page header and its one primary action, links
  vs buttons (a `.button` that is underlined, "text →"), raw dates, enums or English, a hex
  colour or a pixel value in the component's `.scss`, badges, pagination, page width.
- **Also:** the same global class used differently in two modules, or one module fixing a
  global class locally while another does not. Then the fix belongs in the global class, and
  the report says so.

### 5. Konzola i mreža
- **Look for:** an error in the console, a failed request (4xx/5xx) that the screen does not
  explain to the user.

### 6. Koraci jednog toka
- **Look for:** in a flow with steps (rounds, a wizard, a checkout) the main buttons change
  their y between the states of one step; the last step goes straight to the final screen and
  skips the result every other step shows.
- **Fine:** the content of a step changes while its frame stays where it was.

### 7. Vidljivost posle komande
- **Look for:** an error or a notice that exists in the page but is outside the visible part of
  the window or of the panel that scrolls (`.split__list`), so the user sees nothing happen.
- **Also:** a rule checked only by the server (a format, a length) while the client checks less,
  so one field shows two kinds of errors in two places.

### 8. Tekst i podaci
- **Look for:** a form sent empty that shows the browser's own bubble ("Please fill out this
  field.", in English) instead of the form's message, or both at once: the `<form>` has no
  `novalidate`, while the field has `required` from Signal Forms. Text without diacritics
  ("povracaj", "Jos nema").
- **Look for:** "ti" next to "vi" (UI rules → Language), a sentence that assumes the user's
  gender, the same person or thing shown differently on two screens (a full e-mail here, a name
  in the top bar there), a word that breaks in the middle on a phone.

### 9. Održivost stila (pregled celog projekta)
- **Look for:** a component `.scss` that redefines a global class (`.button`, `.table`,
  `.col-actions`, `.confirm`, `.page-header`, `.badge`): a local patch for something the
  global class lacks, so the fix belongs in `_components.scss` and the patches go away; a
  colour, spacing or font value written by hand instead of a custom property from
  `_tokens.scss` (Styling); `::ng-deep`; a `style="…"` in a template; a class defined in two
  modules under two names for the same thing.
- **Look for:** the same kind of screen built differently in two modules: a list of things as
  a `.table` here and as cards there, two forms of the empty state, a command's error in two
  places, two wordings for one action ("Obriši" / "Ukloni"). Each one is a finding with every
  place listed.
- **Look for:** the space under `.page-header` that differs between pages (measure the bottom of
  the header to the next element), `.tabs` above the header on one page and below it on
  another, a navigation copied into several templates; a `box-shadow` or another colour written
  by hand while `_tokens.scss` has no token for it.
- **Look for:** a global class used against its meaning (a state badge modifier for another
  state), a global class that `/design-preview` does not show, a global class no module uses.
- **Fine:** a component's own layout that no global class covers; a difference the module's
  domain explains.

## Izveštaj

```
# Pregled ekrana: <PR #N | grana | oblast>

Kod: <head hash>, pregledano <datum>. Ekrani: <ruta (uloga)>, … Širine: 1280 i 390.
Nije pregledano: <stanje i zašto> (ili "sve je pregledano").

| # | Nivo | Ekran | Ukratko |
|---|---|---|---|
| 1 | greška | /notifications | Potvrda brisanja razvlači kolonu "Radnje" |

## 1. <Naslov> (greška)

**Koraci:** 1. … 2. …
**Šta se vidi:** <one or two sentences, with the measured numbers>
**Slike:** ![pre](slike/…) ![posle](slike/…)
**Pravilo:** <AGENTS.md heading or criterion>
**Uzrok:** `<file>:<line>` — <why>
**Šta ispraviti:** <what the result must be, and where the change belongs: the component or a
global class>

**Prompt za agenta:**
    <a ready prompt in Serbian: the screen, the steps, what is wrong, what the result must be,
    which files, which rule; it does not dictate code line by line>
```

A finding on a global class names every screen that uses that class (`git grep`), because
the fix changes all of them.
