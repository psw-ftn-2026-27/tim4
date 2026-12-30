# Security review

Shared by both copies of `psw-bezbednost`: what to look for, how serious it is, and what
the report looks like. When a trial run shows a false alarm or a miss, correct it here.

## Vulnerability groups

Each group says what to look for and what is fine in this project. Rules are not repeated
here: `backend:` and `frontend:` name a heading in that tier's `AGENTS.md`, read from the
base of the change. If the base has no such heading, the convention is newer than the
change; judge the code by the text here. "Fine" describes a convention, so check that the
code in front of you really follows it before you drop a suspicion.

### 1. Authorization and other people's resources
- **Look for:** a controller, action or hub without `[Authorize]`, or with a role wider than the
  use case; an ID from the route, query or body that reaches a load, change or delete without a
  check that it belongs to the caller, or a nested ID not checked against its parent; a user ID or
  role taken from the request instead of `User.GetUserId()`; a list, count or contract method that
  returns other users' rows; a missing state check on one path, such as solving a challenge that is
  not active or opening content that was not bought or unlocked.
- **Fine:** the ownership check in the service, the domain or the query's filter instead of the
  controller; 400 instead of 404 for someone else's resource; an administrator reaching another
  user's data for the use case; published content readable by every signed-in user; login and
  registration open to guests; `requireRole` on the client as navigation only, when the endpoint
  has its own check. See backend: Identity, Controllers.

### 2. Input, upload and shown content
- **Look for:** a value from the request that neither the domain nor a database constraint limits
  and that changes what is allowed (a negative amount, a percentage over 100, an unlimited length
  or count); SQL built by joining strings (`FromSqlRaw`, `ExecuteSqlRaw`); a file path or an
  outgoing address built from user input; an upload without a limit on size and format, or stored
  under a name the user chose; user text shown as HTML: `bypassSecurityTrust*`, a direct write to
  `innerHTML`, a string given to Leaflet as a popup or icon, markdown turned into HTML without
  removing unsafe tags and links, user text in the HTML of a mail.
- **Fine:** no validation in a controller, a service or the client, because the domain is the
  authority; an image that goes through `ImageFile`; `FromSql` and `ExecuteSql` with an
  interpolated string, which send parameters; Angular interpolation and an `[innerHTML]` binding,
  which Angular cleans. See backend: Validation and errors, Image upload; frontend: Image upload.

### 3. Secrets
- **Look for:** a real password, key, token or connection string in code, configuration, seeds,
  tests, documents or workflows, and any secret in client code, which every visitor can read. Check
  the commits too, because a value deleted later stays in the history. This prints places, not
  values:
  `git log -G"(password|secret|api_?key|token)" -i --format=%h --name-only <base>..<head>`.
  The fix is to replace the secret at its source; removing it from the code alone is not enough.
- **Fine:** local development values in `appsettings.Development.json`, the CI database password,
  passwords of demo and test users, placeholders in `.env.example`, blank values in
  `appsettings.json`, the public Google Analytics measurement ID. The same value used outside local
  work, tests or CI is a finding. See backend: Conventions, Speech synthesis.

### 4. Sensitive data in DTOs and logs
- **Look for:** a response that carries more than the page needs, even if the client hides it:
  another user's email, position or balance, the correct answer or hidden location before the
  challenge is solved, an image address before its moment, a coupon code meant for someone else;
  passwords, tokens, emails or positions in logs, analytics events or job payloads; an exception's
  internal text sent to the client.
- **Fine:** the user's own data; an email shown to an administrator for the use case; a user's ID
  in a log; the message of a `DomainException`; uploaded images and narration audio, which are
  public to anyone who has the address, as long as the address is random and given out only at the
  right moment. See backend: Image upload, Visibility; frontend: Analytics.

### 5. Money and EC
- **Look for:** a price, discount, balance or recipient taken from the request instead of the
  server's own data; an amount that can be zero, negative or overflow; rounding that favours the
  user when repeated; a refund, coupon, gift card, reward or checkout that can be used twice, in a
  row or at the same moment, without a state check in the aggregate and a concurrency token or
  unique index behind it; money and its consequence saved separately, so a failure between them
  creates or loses EC; access or a reward that stays after the money was returned.
- **Fine:** the client sending the price it saw, when the server only compares it with its own; a
  conflict that ends in 409; no transaction across modules, which is an accepted trade-off unless a
  user can trigger the gap on purpose to gain. See backend: Application layer patterns, Validation
  and errors, Events.

### 6. JWT and WebSocket
- **Look for:** a weakened token check (issuer, audience, lifetime, signature); a signing key in
  the code; a token lifetime longer than 360 minutes in any `appsettings*.json` or default value; a
  role trusted from the client; a token written to a log or an address; a hub without
  `[Authorize]`, one that takes the recipient's ID from the client, or one that sends private data
  to everyone.
- **Fine:** the token in the query string of the hub's path only, because a browser cannot set a
  header there; the token in the browser's `localStorage`, when the change only keeps the client's
  existing way; a signal without data. See backend: Live delivery (SignalR).

### 7. CORS and request limits
- **Look for:** a CORS policy that allows any origin; a proxy change that opens a new path to the
  server; a new endpoint worth calling many times (signing in, paying, guessing a code, sending
  mail, calling a paid service, heavy computation) without a limit.
- **Fine:** no CORS configuration, because the client and the server share one address. If the
  server has no rate limiting at all, the missing limit is a finding only when the change adds such
  an endpoint: one finding for the whole change, `Visoko`, naming the endpoints, with a platform
  fix.

## Levels

| Level | When |
|---|---|
| `Kritično` | With an ordinary request and no extra condition, someone reads or changes another user's data, gains or spends money against the rules, or gets a secret. |
| `Visoko` | The same damage is possible, but needs an extra condition: many attempts, a stolen token, exact timing, a guessed random ID, a particular state, another user's action. |
| `Srednje` | A protection is weaker, but the flaw alone does not lead to damage. |

Being signed in with a role anyone can get by registering is not an extra condition.
Needing the administrator role is. An ID the application shows to other users is not
guessed.

## Report

In Serbian, with these headings in this order and a blank line before each. A finding is a
few sentences, not an essay.

```
Zaključak: ne spajati | Zaključak: nema prepreka za spajanje
<jedna rečenica: broj primedbi po nivou, ili da propusta nema>

Van baze znanja: bezbednosne pojmove iz ovog izveštaja lekcije ne obrađuju.
## Primedbe
### B1. <kratak naslov> (Kritično)
- **Mesto:** `<putanja>:<linija>`
- **Zašto je problem:** <ko, kojim zahtevom, do čega dolazi>
- **Kako se ispravlja:** <šta se menja i u kom sloju>
## Proveriti
### P1. <kratak naslov> (ako se potvrdi: Visoko)
- **Pregledano:** <šta je praćeno>
- **Nije potvrđeno:** <šta nedostaje i zašto>
- **Gde pogledati:** `<putanja>:<linija>`

Ako potvrdiš kritičan propust iz ovog dela, mora da se ispravi pre spajanja.
## Zatečeno
### Z1. <kratak naslov> (Srednje)
- **Mesto:** `<putanja>:<linija>`
- **Zašto je problem:** <isto kao kod primedbe>
- **Kome prijaviti:** <tim modula ili platformski tim>
## Šta je pregledano
- **Izmena:** <PR ili grana, osnova i vrh kao kratki hash, broj datoteka, izmene koje nisu commit-ovane>
- **Ulazna mesta:** <spisak>
- **Grupe:** <pregledane grupe; za grupu koju izmena ne dira, to reci>
- **Nije pregledano:** <datoteke ili vrste datoteka i razlog>
```

- `Primedbe` holds what the change introduces or worsens, `Kritično` first, then `Visoko`,
  then `Srednje`. The same cause in several places is one finding that lists them all.
- An empty section keeps its heading and says so in one line, for example "Nema primedbi."
  In an empty `Proveriti`, leave out the sentence about confirming.
- When the fix needs a platform change, say so under `Kako se ispravlja` and point to
  `docs/protocols/zahtevi-platformskom-timu.md`.
- Never write the value of a secret, not even a part of it. Write its place and what it is.
