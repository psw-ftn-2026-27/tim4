# Frontend

Mandatory patterns for `frontend/`. The root `AGENTS.md` holds the project context and
the rules that apply to both tiers; this file adds the frontend-specific ones. If a
pattern you are about to write is not described here, stop and ask.

The guiding constraint: students are frontend novices who know HTML, CSS, JavaScript
and the basics of React, and nothing about Angular. Favour code they can read over code
that is clever. Do not mirror the backend layering — there are no invariants to protect
and no persistence to abstract. The architecture is three rules inside a module
(use-case groups, pages and presentational components, queries in the page and commands
in the group's service) plus one rule between modules: they never import from each
other. Nothing more.

## Shape

Single `ng new` workspace on the current Angular major (v22 at the time of writing).
One application. No Nx, no libraries, no `NgModule`, no component library. Standalone
components only, zoneless, `OnPush` by default (both are the `ng new` defaults; do not
opt out of either).

```
frontend/src/
  styles.scss                @use of the four partials below, nothing else   [platform]
  styles/
    _tokens.scss             colours, spacing, radius, type as CSS custom properties
    _base.scss               reset, body, headings, links
    _layout.scss             page container, stack, grid helpers
    _components.scss         global classes: button, card, form field, table
  app/
    core/                    auth (state, interceptor, requireRole, login,
                             register), home (the tourist's start page reads
                             module endpoints, see below), not-found, design-preview
                             (style guide), jobs (the administrator's jobs page),
                             notifications (every signed-in user's notifications
                             page, read by the bell in the bar, and the live
                             connection that tells both to read again), code-map (the
                             administrator's module dependencies and change impact),
                             app.routes.ts                                    [platform]
    shared/
      util/                  serverMessage; format: dates, numbers, lengths     [platform]
      image-upload/          image field for a form, see "Image upload" below  [platform]
      api/                   shared types (PageResult, ProblemDetails,
                             CoordinatesDto),
                             mirror the server, no client-only fields          [platform]
      map/                   LocationMap (Leaflet): pins in the theme's colours,
                             groups, path, picking a location, position, route
                             to a target, area circle, search "in this area";
                             see its README, example at /design-preview/map    [platform]
      analytics/             Analytics (Google Analytics 4): consent, page views,
                             the event catalog; see "Analytics" below          [platform]
      bar/                   BarRefresh: a command that changes the unread
                             notifications, the cart, the balance or the tour
                             in progress without leaving the page tells the
                             bar to read them again                            [platform]
      position/              PositionSimulation: the command that sets the tourist's
                             position; repeatEvery: a page's periodic check;
                             see its README, example at /design-preview/map    [platform]
      audio/                 AudioRecorder (microphone, loudness meter),
                             AudioWaveform (canvas), AudioPlayer (range, "Pusti
                             od početka"), peaks, decodePeaks; see its README,
                             example at /design-preview/audio                  [platform]
  environments/              environment.ts (production), environment.development.ts
                             (ng serve and tests): the GA measurement ID       [platform]
    modules/
      <name>/
        api/                 this module's DTO types, mirror the server, no client-only fields
        tour-browsing/       one folder per use-case group, named as on the backend
          tour-list/         a page: named in the routes file, declares its resource
            tour-list.ts
            tour-list.html
            tour-list.scss
          tour-card/         a presentational component, used by the pages next to it
        tour-authoring/
          create-tour/
          my-tours/
          tour-authoring.ts  the group's service: its commands, nothing else
        <name>.routes.ts     the module's routes, lazy-loaded by core/app.routes.ts; the
                             only module file imported from outside the module
```

A module is a flat list of use-case groups. A group is a flat list of component
folders plus at most one service file. That is the whole layout, and it follows the
2025 Angular style guide: organise by feature, never by type, so there are no
`pages/`, `components/` or `services/` folders. Three rules place any file:

1. A group is the set of screens serving one user goal. Reuse the backend's
   application-layer group names (`blog-reading`, `blog-authoring`). A component that
   only appears inside another group's screen lives with that screen; the frontend has
   fewer groups than the backend because it groups screens, not operations. A page's
   commands go into its own group's service even when the backend serves them from a
   different group.
2. Every component gets its own folder inside its group, exactly what
   `ng generate component` produces: `tour-list.ts`, `tour-list.html`,
   `tour-list.scss`, no `.component` suffix. Generate with `ng g c tour-browsing/tour-list`
   from the module folder. A client-only type is exported from the file of the
   component whose input or output uses it; other components import it from there.
3. Queries live in the page as an `httpResource`; commands live in the group's
   service. A page that runs a command reloads its own resource afterwards.

The smart/dumb split is visible in the code rather than in folder names: the routes
file lists every page, a page may inject services, a presentational component injects
nothing.

## Rules

- A module may import from its own folder, from `shared/`, and from `core/auth` (the
  current user). Nothing else, and never anything from another module.
- Enforced by `no-restricted-imports` in `eslint.config.js` (`angular-eslint`, flat
  config), one block per module whose regex names the sibling modules. It runs locally with `npm run lint` and in CI on every push to
  `main` or `development` and every pull request. This is a lint rule, not a compiler guarantee. Unlike
  the backend, nothing structurally prevents a violation.
- Routes are lazy-loaded per module with `loadChildren` from `core/app.routes.ts`. That
  file is platform-owned and set up once.
- A module uses another module in exactly two ways. To show the other module's screen,
  navigate to its route with `routerLink`; a URL is plain text, so nothing is imported.
  To show the other module's data, the module's own backend composes it through
  `Contracts` and returns it in the module's own DTO, so the page reads only its own
  module's endpoints, and the page's DTO is mirrored in the module's own `api/`. There
  is no third way: a module never uses another module's component or type, never calls
  another module's endpoints, and never shares state with it.
- A module's route paths are its only surface toward other modules. Renaming or
  removing a path another module links to is a cross-team change; flag it.
- The one legitimately shared state is the current user (identity, roles) in `core/`.
  Modules read it; only the platform team writes it.

## The Angular subset

Students learn exactly this subset and the code uses nothing outside it. Adding a
construct means adding a lesson, so treat it as a platform decision.

- Components: standalone, `inject()` for dependencies (never constructor injection),
  `input()` / `output()` signals (never decorators), `host` property (never
  `@HostBinding`), `protected` members read by the template, `readonly` on
  framework-initialised properties.
- Templates: built-in control flow (`@if`, `@for`, `@switch`), `class` and `style`
  bindings. No `*ngIf`, `*ngFor`, `NgClass`, `NgStyle`. No template reference
  variables (`#name`); every value the user types goes through Signal Forms.
- State: `signal()` and `computed()`. `effect()` only when a signal must
  drive something outside the component tree, and it needs a reason. Page-scoped state, including its read resources, lives in the page.
  State that outlives a page lives in a service holding signals, `providedIn: 'root'`.
- HTTP: `httpResource()` in the page for reads (it carries loading and error state as
  signals, and a fresh one is created on every visit); `HttpClient` with
  `firstValueFrom` in the group's service for writes. Functional interceptors
  (`HttpInterceptorFn`, `withInterceptors`) in `core/`.
- Forms: Signal Forms (`form()`, `FormField`, validators from
  `@angular/forms/signals`). No Reactive Forms, no template-driven forms. Platform
  exception: a field shows its error (message and `aria-invalid`) once it is `dirty()` or
  `touched()`, and a form's submit method calls `markAsTouched()` on an invalid form before
  returning without sending; the forms lesson does not cover these two yet.
- Routing: `router-outlet`, `routerLink`, `loadChildren`, route parameters bound as
  signal inputs via `withComponentInputBinding`; `inject(Router)` only for navigation
  after a command. Every route in a module's routes file names who may open it with
  `canActivate: [requireRole('explorer')]`, `[requireRole('administrator')]`, or
  `[requireRole()]` for any signed-in user (from `core/auth/require-role.ts`); a page
  open to guests has none. The role is the one the page's endpoints require. The guard
  sends a guest to the login page and back, and shows "Nemate pristup" to a wrong role,
  so a page never checks the role in its template to refuse itself.
- No RxJS in student code. `Observable` appears only as the return type of `HttpClient`
  writes, immediately awaited. No NgRx, no facades.
- The one exception to this subset is `shared/map`, which may use `inject(ElementRef)`,
  `afterNextRender`, `effect()` and `DestroyRef` to drive Leaflet, and `HttpClient` with
  `firstValueFrom` to ask the external routing service for the path; modules use only its
  inputs and outputs (see `src/app/shared/map/README.md`).
- `shared/analytics` is the second exception: its `Analytics` service subscribes to
  `Router.events` once, to record a page view on every `NavigationEnd`, and drives the
  official Google Analytics snippet through `window`. Modules use only its `track()`
  method and never see the Observable.
- The app shell's navigation bar (`app.html`) is the third: it may use `routerLinkActive`,
  with `routerLinkActiveOptions`, to highlight the current section. Modules do not use it.
- The app shell (`app.ts`) is also the one place outside a module that reads module
  endpoints: the cart count, the wallet balance and the tour in progress, three
  `httpResource`s that repeat after every navigation (`Router.lastSuccessfulNavigation`).
  It imports only those modules' `api/` types. A module never does this; a module's group
  service calls `BarRefresh.refresh()` (`shared/bar`) right after a command that changes the
  cart, the balance or the tour in progress while the user stays on the page. The shell
  reads the platform's unread notification count for the bell the same way, for every
  signed-in role, and the commands of `core/notifications` call `BarRefresh.refresh()` too.
- The tourist's start page (`core/home/tourist-start`) is the second place outside a module
  that reads module endpoints: the tour in progress, the wallet and gift cards, the
  position and preference, published tours, and the three challenge maps, to answer "what
  now?". Like the shell, it imports only those modules' `api/` types and only reads; every
  action on it is a link to the module's own page.
- `core/auth/auth-interceptor.ts` may use the RxJS `tap` operator: on a 401 to a request
  that carried the token it signs the user out and opens the login page with the
  current address to come back to.
- `shared/position` is the fourth: its `repeatEvery` may use `setInterval` and
  `inject(DestroyRef)` to repeat a page's check on an interval and stop when the page is
  destroyed; modules call only `repeatEvery` and its `stop()` (see
  `src/app/shared/position/README.md`).
- `shared/audio` is the fifth: its `AudioRecorder`, `AudioWaveform` and `AudioPlayer` may use
  `inject(ElementRef)`, `afterNextRender`, `effect()` and `DestroyRef` to drive the microphone,
  a `<canvas>` and an `<audio>` element, which live outside what the template binds, and to turn
  the microphone off when the page is left; modules use only their inputs and outputs and the
  `decodePeaks` function (see `src/app/shared/audio/README.md`).
- `core/notifications/live-notifications.ts` is the sixth: the one use of the
  `@microsoft/signalr` package. Its `LiveNotifications` service, injected by the app shell
  so it lives as long as the app, owns the SignalR connection to `/api/notifications/hub`.
  An `effect()` on `Auth.accessToken()` opens it when a user signs in (the token goes in the
  query string through `accessTokenFactory`) and closes it at once on logout. The package is
  loaded with `import('@microsoft/signalr')` only when the first connection opens, so it stays
  out of the initial bundle. A failed first start is repeated, and a dropped connection keeps
  reconnecting, every 30 seconds at the latest, while the user is signed in. The server's
  `NewNotification` carries no data, so the connection never changes the view: each message,
  each reconnect, and a first start that succeeds only after a failed one, changes its
  read-only `changed` signal. The app shell (the bell) and the notifications list (its first
  page only) answer it with an `effect()` that calls `reload()` on their `httpResource`, which
  keeps the shown value on screen while the new one loads, so nothing flickers and an open
  confirmation stays open. `reload()` does nothing while a first read is loading, so the
  effect also reads `isLoading()` and counts a change as answered only once `reload()`
  returns true. No toast and no message; a failed
  connection shows nothing. Modules never use it.

## Styling

No component library. Styling is plain SCSS, deliberately minimal: elegant defaults in
lean files that students extend, not a design system. The four global partials in
`src/styles/` are platform-owned and short. Theming means editing `_tokens.scss` and
nothing else; every colour, spacing and font value elsewhere refers to a custom property
defined there.

Where a style goes, in order:

1. A token value changes: `_tokens.scss`.
2. A class used by more than one module: `_components.scss` or `_layout.scss`. Adding a
   global class is shared code and follows the same promotion rule as `shared/`.
3. Everything else: the component's own `.scss`, under default (emulated) encapsulation.
   Never `::ng-deep`.

Do not hand-roll a design system, do not add utility-class frameworks, do not introduce
`shared/ui` wrappers unprompted. Visual consistency across modules is an open problem
assigned to the platform team, and misalignment is an accepted learning experience.

`/design-preview` (`core/design-preview/`, platform-owned) is the living style guide:
the palette with its role names, every global class, and static sketches of screens
with mock data. It is reached only by typing the URL, never linked from the app's
navigation. Before writing a style, look there for a class that already fits. When a
global class is added to `_components.scss`, show it on the overview page in the same
change. The sketches never call the server and are never imported by a module. The two
exceptions are the "Simulator pozicije", "Ruta do sledeće tačke" and "Periodična provera"
sections on `/design-preview/map`, which read and set the signed-in tourist's position through
`shared/position`, the `/design-preview/jobs` page, which schedules, moves and cancels the
platform's probe jobs through its own service, and the `/design-preview/mail` page, which asks
for a probe mail through its own service, both for the administrator only. The
`/design-preview/audio` page uses the real microphone through `shared/audio`, but calls no server.

An entity's state is always shown with a state badge from the style guide (`.badge` with
the modifier `/design-preview` lists for that state), never as its raw value.

## UI rules

These rules keep screens from different modules looking like one application. Each names
its class and the `/design-preview` section, by heading, that shows it; when a rule and the
preview disagree, fix the preview.

- Language: every text a PR adds or changes is Serbian, Latin script, with diacritics
  (č, ć, š, ž, đ). Existing English text the PR does not touch is not a reason to reject it.
  Sentences and messages address the user formally with "vi" ("Pokušajte ponovo kasnije.",
  "Prijavite se da vidite svoje ture."); a button's label is always the short form, never
  "vi" ("Sačuvaj", not "Sačuvajte"; "Pokušaj ponovo", not "Pokušajte ponovo"), so one
  element never mixes the two.
- Page header: `.page-header` holds the `h1` and, right after it, the page's one primary action
  (example: `/design-preview`, Zaglavlje stranice).
- Back link: a page with a parent has `.back-link` above its header, "← Moje ture"
  (example: `/design-preview`, Link nazad).
- Navigation: the top bar is the only navigation; a page never adds its own links to sections
  in the bar, only its `.back-link` and its one primary action in `.page-header`
  (example: `/design-preview`, Navigacija). A link to the next step inside a `.notice` or a
  `.state` ("Otvori korpu", "Pretraži ture") is allowed; a block of section links is not. The
  bar holds the sections of the role; the user's own pages that are not sections
  (preferences, gift cards) are in the user menu. A new section is a platform change to
  `app.html`.
- Page width: a page's content either fills the width or sits centred; it never stops at a
  fixed width against the left edge with empty space on the right. Lists, tables and maps use
  the full width. A page whose content is one form (create, preferences) is `.page--narrow` and
  sits against the left edge, in line with its header. An outcome or entry with nothing to line
  up with (a finished purchase or quiz, login, a missing page) is `.page--center`. A block
  inside a page follows the same rule: a `max-width` without `margin-inline: auto` is a bug
  (example: `/design-preview`, Širina stranice).
- List beside a map: a page whose items have a place (tours, challenges) is `.split`: the list
  on the left, the map as a vertical column on the right with `[fill]="true"`, both as tall as
  the window; only `.split__list` scrolls. Never a wide map above or below the list. The card
  under the mouse and its pin highlight each other (`activeIndex`, `locationHover`), and a
  card's "⌖ Na mapi" sets `focusIndex` (example: `/design-preview/map`, Spisak i mapa).
- Links: going to another page is either a `.button` whose text is a verb ("Otvori novčanik",
  "Pretraži ture"), or a whole card or row that is the link, `.link-card`, whose title is the
  thing's name. Underlined text is a link only inside a sentence (in a `.notice` or a `.state`),
  as the `.back-link`, and as an item's name in a table or a list. A standalone text with an
  arrow ("Otvori →", "Sve ture →") is never used; the guest's landing page (`core/home` hero
  and closing) is the one place with arrows, as part of its buttons (example: `/design-preview`,
  Linkovi i prelazi).
- Views of one page are `.tabs`, filters that apply at once are `.chips`
  (example: `/design-preview`, Jezičci, Čipovi).
- Control height: buttons, inputs and selects share `--control-height`, already set by
  `.button` and `.field`; never set it again (example: `/design-preview`, Visina kontrola).
- Values in a component's `.scss`: no hex colours and no pixel or rem values for spacing,
  radius or font size; use a token. A `1px` border is the one allowed pixel value
  (example: `/design-preview`, Paleta).
- Buttons: one `.button--primary` per form or page area, `.button` for secondary actions,
  `.button--danger` only for what cannot be undone; a button's text is a verb
  (example: `/design-preview`, Dugmad).
- Confirmation: an action that cannot be undone asks right next to its button in `.confirm`,
  the question, then `.button--danger` and "Odustani"; never a dialog, never a form at the
  bottom of the page (example: `/design-preview`, Potvrda na mestu).
- Editing in place: a form that changes one item opens where its button is (the row or the
  card expands) or on its own page with a `.back-link`; never under a table, far from the
  button that opened it.
- After a command: success shows a `.notice--success` under the page header ("✓ Tura je
  objavljena."), failure shows `serverMessage` in `.error` with `role="alert"` next to the
  button. A command that changes the list never finishes silently.
- Form actions: the buttons of a form or a filter sit in `.form-actions` under the fields,
  never as another cell of the field grid (example: `/design-preview`, Dugmad forme).
- Tables: a column holding a date, an amount, a count or a badge is `.col-fit` on its `th` and
  every `td` (never wraps, as narrow as its content); text columns take the rest and wrap; a
  button in a cell never wraps its label (example: `/design-preview`, Tabela).
- Table actions: the last column, one `td.col-actions` per action under one `th` with
  `colspan`; an action the state does not allow leaves its cell empty, never a sentence.
  Phone support is not required. A table with actions may add `.table--cards` with a
  `data-label` on every data cell, so below 48rem each row becomes a card with its actions
  at the bottom and nothing scrolls sideways (example: `/design-preview`, Kolona „Radnje“).
- Pagination: `.pagination` with "Prethodna", "Strana X od Y", "Sledeća", shown only when
  there is more than one page (example: `/design-preview`, Paginacija).
- Page states: a page that loads data shows exactly one of five, each a `.state`: loading
  (`role="status"`), empty, not logged in, not allowed, and an error with `.state--error`,
  `role="alert"` and "Pokušaj ponovo" (example: `/design-preview`, Stanja stranice).
- State, difficulty, EC and XP are always badges: the state badge above,
  `.badge--easy/--moderate/--hard`, `.badge--ec`, `.badge--xp` (examples: `/design-preview`,
  Oznake stanja, Oznake težine, EC i XP).
- A count in a flow ("2 od 5 tačaka") is `.progress`, bar and text
  (example: `/design-preview`, Napredak).
- Dates and numbers: through `shared/util/format.ts`, never raw: a date `21.11.2026.`, with
  the time `21.11.2026. 14:05`, a decimal with a comma and at most one decimal ("37,5 XP"), a
  length `1,4 km`, a duration `1 h 30 min`. Coordinates are never shown to the user.
- Enum values: never shown raw ("Easy", "Walking"). A state, difficulty or kind is a badge; any
  other enum goes through a `Record<Enum, string>` of Serbian labels exported from the file of
  the component that shows it.

### A new page, checklist

1. The route in the module's routes file, with `requireRole(...)`.
2. `.back-link` if the page has a parent, then `.page-header` with the `h1` and at most one
   primary action.
3. The width: full, `.split` for a list with places, `.page--narrow` for one form,
   `.page--center` for an outcome.
4. Exactly one of the five states while the data is not there.
5. States, difficulty, EC and XP as badges; dates and numbers through `format.ts`; no raw enum
   value, no coordinates, no English.
6. Every command: a disabled button while pending, a success notice or an error next to the
   button; what cannot be undone asks in `.confirm`.
7. No link to a section of the bar; the next step only inside a notice or a state. Every other
   way to another page is a `.button` or a `.link-card`, never "text →".
8. Compare with `/design-preview`. The prototypes on `/design-preview/prototype` are a snapshot
   of the redesign (November 2026) and are not kept up to date: they show the intent of a
   screen, but when a prototype and a rule or the real screen disagree, the rule and the screen
   win, and the prototype is not changed.

## Image upload

`shared/image-upload/` is the one image field in the app. It checks size (at most 5 MB)
and format (JPEG or PNG) before anything is sent, shows the reason when it rejects a
file, and shows a client-only preview. A module never writes these checks again; the
server repeats them regardless (`backend/AGENTS.md`, "Image upload"). A page that takes
an image:

1. Places `<app-image-upload (imageChange)="image.set($event)" />` inside its form and
   keeps the emitted `File | null` in a signal, `image = signal<File | null>(null)`.
   The field emits `null` when a file is rejected or the user removes it with its
   "Ukloni sliku" button. The field knows only a newly chosen file: an edit page shows
   the already stored image itself, with `<img [src]>` of its address above the field.
2. On submit calls its group's service, which sends the form fields and the image
   together in one request: build a `FormData`, `append` each field and the file, and
   post it with `HttpClient` and `firstValueFrom` like any command. The image is sent
   only then, never on selection.
3. A server rejection shows through `serverMessage` above the button like any command
   error; the entered values and the chosen image stay.

The server returns the image address (`/images/<guid>.jpg`), which the DTO carries as a
`string` and the template shows with `<img [src]>`.

## Analytics

`shared/analytics/` is the one way to record usage in Google Analytics 4. Nothing is
sent until the visitor accepts on the banner in the app shell, and nothing is ever sent
locally or in tests, because those environments have no measurement ID. To record an
event, the group's service calls `analytics.track('<name>', { ... })` right after the
command's `await` succeeds, never from a component and never from an `effect()`. The
name must be in the catalog `events.ts`; a new event is requested from the platform
team. Which features record events is the module team's decision. See
`src/app/shared/analytics/README.md`.

## Conventions

- In feature modules, DTO types mirror the backend's Application DTOs one to one: one
  file per module in `modules/<name>/api/`, shared envelope types in `shared/api/`, so
  the import boundary covers types as well. Client-only types follow rule 2 above.
  There is no `models/` folder; a client-only type with no single owning component is
  a case to raise, not a reason to invent one. There is no generator. The change that alters a DTO on the
  backend also updates the mirrored type in the same commit, and nothing else ever
  touches these files: no client-only fields, no renames, no extra types. Mapping
  rules: enum to a union of string literals, `Guid` and `DateTime` to `string`,
  nullable to `| null`, nested DTO to a nested interface, collection to an array.
  A field the client does not use is still mirrored.
- A page component owns the interaction: it declares its read resource, injects its
  group's service for commands, and passes plain values down to presentational
  components, which take `input()`s and raise `output()`s and inject nothing.
- Do not produce Vitest tests unless specifically instructed. Frontend testing is not
  taught; it is a platform-team assignment.
