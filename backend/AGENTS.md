# Backend

Mandatory patterns for `backend/`. The root `AGENTS.md` holds the project context and
the rules that apply to both tiers; this file adds the backend-specific ones. If a
pattern you are about to write is not described here, stop and ask.

## Shape

One deployable ASP.NET Core host. One database. One schema per module. No foreign keys
across schemas. A module refers to another module's data by ID only and resolves it
through that module's public surface, never with a join.

```
backend/
  Explorer.slnx                    solution (slnx format)                    [platform]
  Directory.Build.props            net10.0, Nullable, TreatWarningsAsErrors  [platform]
  Directory.Packages.props         central package versions                  [platform]
  Host.Api/                        composition root: program, JWT validation,
                                   exception middleware, OpenAPI + Scalar    [platform]
  Host.Tests/                      ArchUnitNET architecture tests            [platform]
  Shared/
    Shared.Domain/                 Entity, AggregateRoot, PageResult,
                                   DomainException, NotFoundException,
                                   ImageFile (JPEG/PNG, at most 5 MB,
                                   metadata removed), SpeechVoice            [platform]
    Shared.Domain.Tests/           Unit/ tests of Shared.Domain              [platform]
    Shared.Application/            IImageStorage, ISpeechSynthesizer         [platform]
    Shared.Api/                    ClaimsPrincipal.GetUserId()               [platform]
    Shared.Infrastructure/         AddModuleDbContext (Npgsql, schema-per-
                                   module, per-schema migrations history),
                                   disk IImageStorage, AddImageStorage,
                                   Azure and silent ISpeechSynthesizer,
                                   AddSpeechSynthesis                        [platform]
    Shared.Tests/                  ExplorerApiFactory (per-assembly test DB and
                                   image folder, reseed, test JWTs),
                                   WellKnownUsers                            [platform]
  Modules/
    Identity/
      Identity/                    single project, platform-owned, see below [platform]
      Identity.Contracts/          IIdentityApi, the read-only user contract [platform]
      Identity.Tests/                                                        [platform]
    <Name>/
      <Name>.Api/                  API controllers, speaking Application DTOs
      <Name>.Application/          services, DTOs, mapper profile (AutoMapper), port interfaces
      <Name>.Contracts/            inter-module interface, where modules interact through RPC
      <Name>.Domain/               entities, value objects, domain services, invariants
      <Name>.Infrastructure/       Persistence/ (DbContext, EF config, repositories,
                                   migrations, module initializer), DI. Future non-persistence
                                   adapters (e.g. an external API client) get sibling folders
      <Name>.Tests/                Unit/ and Integration/ folders
```

Tests live inside the module folder they test, so a team's ownership is one folder. There
is no separate tests tree; the arch tests sit in `Host.Tests` beside the host.

Five source projects per module. That is deliberate: `<Name>.Api` referencing only
`<Name>.Application` means an endpoint physically cannot name the `DbContext`, so the
usual novice shortcut of querying the database straight from an endpoint does not compile.
The compiler enforces the layering instead of a reviewer having to spot it.

## Reference rules

- `Domain` references `Shared.Domain` and nothing else. No EF Core, no ASP.NET.
- `Application` references `Domain`, its own `Contracts`, and `Shared.Application`.
  Never `Infrastructure`, never ASP.NET.
- `Contracts` references nothing. Primitives, IDs, and contract types built from them.
- `Api` references `Application` and `Shared.Api`, plus
  `<FrameworkReference Include="Microsoft.AspNetCore.App" />`.
- `Infrastructure` references `Application`, `Domain`, and `Shared.Infrastructure`.
- A module may reference another module's `Contracts` project and nothing else from it.
- No module references the `Identity` project. Other modules carry a `UserId` as a plain
  ID; a module that needs user data references `Identity.Contracts`, which references
  nothing.
- `Host.Api` references every module's `Infrastructure` (for DI) and `Api` (for controller
  discovery), plus the `Identity` project.

Verified by ArchUnitNET in `Host.Tests` and run in CI. If you add a project reference,
expect the arch tests to have an opinion about it.

## Project SDKs and build

Only `Host.Api` uses `Microsoft.NET.Sdk.Web`. Every other project, including `<Name>.Api`,
is a plain `Microsoft.NET.Sdk` class library. `<Name>.Api` gets the ASP.NET types through a
`FrameworkReference`, not a NuGet package, so there is no version to drift.

Central package management: `Directory.Packages.props` pins every version; project files
carry versionless `PackageReference` lines. `Directory.Build.props` turns on nullable
reference types and treats warnings as errors, solution-wide. Both files are
platform-owned.

AutoMapper is pinned to 16.1.1 and runs without a license key; this is a settled
platform decision. Do not change the version or add a license key.

## Identity

Identity is a deliberate exception to the module structure: one platform-owned project
that students use but never modify or reference. It holds ASP.NET Core Identity on the
`identity` schema, register/login endpoints issuing JWTs, and role seeding at startup
(`administrator`, `explorer`); the details live in the project itself.

What matters outside it: token validation is configured in `Host.Api`; role checks are
`[Authorize(Roles = ...)]` attributes on controllers or actions. Controllers read the
caller's ID with `User.GetUserId()` from `Shared.Api` and pass it to application
services as an explicit `Guid userId` parameter. There is no ambient current-user
abstraction.

A module that needs to know who the users are goes through `IIdentityApi` in
`Identity.Contracts`: `GetExplorersAsync(page, pageSize)` returns one page of the users
with the `explorer` role as `ExplorerPage` (items of `ExplorerSummary`, ID and email only,
sorted by email, plus the total count; clamped like any list query), and
`ExplorerExistsAsync(userId)` is true only for an explorer.
`FindExplorerByEmailAsync(email)` matches the exact email regardless of letter case and
returns the explorer's `ExplorerSummary`, or `null` for an unknown or administrator email
(no exception; the caller decides what the user sees). `GetExplorersByIdsAsync(userIds)`
returns one `ExplorerSummary` per explorer among the given IDs, in no guaranteed order,
and silently leaves out unknown and administrator IDs; it is unpaged because the input is
already one page of the caller's list. The contract is read-only and
has no HTTP endpoint. A module injects `IIdentityApi` into its queries class or command
service like any other module's contract and maps `ExplorerSummary` into its own DTO. The
reference to `Identity.Contracts` sits in the module's `Application` project and is added
by the platform team on request; `Payment.Application` already has it. Because Identity
has no Application layer, the implementation is an internal class in
`Identity/Infrastructure/` that projects over `IdentityModuleDbContext`.

Migrations are added with `dotnet ef` (tool manifest in `.config/`), e.g.
`dotnet ef migrations add X --project Modules/Identity/Identity --startup-project Host.Api --context IdentityModuleDbContext`.
`--context` is required because `Host.Api` registers every module's `DbContext`.

## Application layer patterns

**No MediatR. No CQRS in the read-model sense.** What we keep is command/query separation
as a structuring discipline: a method either changes state and returns little, or returns
data and changes nothing. Never both.

The application layer is organized by use case, not as a mirror of the domain. Below the
application layer the code is shaped by data: aggregates own the domain, the persistence,
and the test seeds. From the application layer outward it is shaped by use cases:
application classes, controllers, and integration tests.

Related use cases form a group with its own folder and use-case-named classes:

- `<UseCaseGroup>Service` for commands. Public sealed class, no interface. Constructor
  injects `I<Aggregate>Repository` and `IUnitOfWork`. A command method loads the
  aggregate, calls a method on it, and saves once.
- `<UseCaseGroup>Queries` for reads. Public sealed class, no interface. Constructor
  injects `I<Aggregate>ReadRepository`, plus `I<Aggregate>Repository` when a read needs a
  domain-computed value, plus other modules' contracts when it composes data across
  modules. Returns DTOs, never mutates, never saves (an architecture test forbids a
  `*Queries` class from depending on `IUnitOfWork`).

Exploration, for example, has `TourAuthoring` and `TourBrowsing`. Group names often
start with the aggregate name because use cases cluster around aggregates, but a group
spanning aggregates is named after the use case alone. Controllers only ever inject
these service and queries classes; command/query separation lives one level down, in
the two repository interfaces.

**DTO placement.** A DTO is born in the use-case folder that accepts or returns it and
moves to the aggregate-named folder (`Application/Tours/`, which also holds the two
repository interfaces) only when a second group needs it — the same promotion rule as
for `Shared`, one level down.

Business rules live in the domain, not in the service. A service method that contains an
`if` about business state is a smell; move it into the aggregate.

**Interfaces.** An interface earns its place when it points a dependency arrow backwards,
or when the caller lives in a different module. Otherwise write a sealed class. Do not
create `IOrderService` next to `OrderService`; `Api` already depends on `Application`, so
there is nothing to invert and the interface hides nothing.

Interfaces that do belong, all declared in `Application` and implemented in
`Infrastructure`:

- `I<Aggregate>Repository` for the write side, returning aggregates
- `I<Aggregate>ReadRepository` for the read side, returning DTOs
- `IUnitOfWork`

Plus `I<Name>Api` in `Contracts`, implemented in `Application`.

**Repositories.** One per aggregate root, concrete and named. No `IRepository<T>`, no
`Find(Expression<Func<T, bool>>)`, no `IQueryable` crossing out of `Infrastructure`. Methods
are named after what the module actually needs and return aggregates.

**Unit of work.** `IUnitOfWork` has a single `SaveChangesAsync` method. The module's
`DbContext` implements it, which requires no code because the method is already there.
Commands call it exactly once, at the end. This is the transaction boundary.

**Read side.** `I<Aggregate>ReadRepository` is implemented in `Infrastructure` by
projecting directly to DTOs. Aggregates may also expose side-effect-free
query methods that return values derived from their own state; commands use them as guards,
and a read use case may reuse them instead of duplicating the derivation in SQL.

Deciding how to answer a request, in order:

1. Does it change state? Command: the service loads the aggregate, calls a method on it,
   saves once.
2. Is it a list or view of things to display? Query: project through the read repository.
   Never load aggregates to display them.
3. Is it a derived value one aggregate can answer from its own state? Query: load the
   aggregate through `I<Aggregate>Repository` inside the queries class, call its query
   method, wrap the value in a DTO, and do not save.

The hard rule behind all three: queries never mutate and never call `SaveChangesAsync`.
Do not write a `CanX()` next to every command speculatively; the command throwing is the
check, and the query method appears only when a real read use case asks for it.

A list query whose result can grow unbounded returns `PageResult<T>` from `Shared.Domain`
and takes `page` and `pageSize`, clamped in the queries class; a naturally small list
(an author's own tours) may stay unpaged.

**Fat service guard.** If a service passes roughly seven public methods, raise it: the
use-case group has grown too broad and should split into smaller groups.

## Validation and errors

There is no validation layer at the API. Request binding does type-shape checking and
nothing more; the domain is the sole authority on what valid means. Invariants are
enforced in aggregate constructors and methods, which throw `DomainException` (or
`NotFoundException` where a referenced thing does not exist). One platform-owned
middleware in `Host.Api` maps `DomainException` to 400, `NotFoundException` to 404, a
write conflict (`DbUpdateConcurrencyException`, or a unique-constraint violation on save)
to 409, and anything else to a logged 500, all as ProblemDetails. Services and controllers contain no
try/catch and no validation code.

## Image upload

The image checks (size, format by content signature, server-assigned file name) and the
removal of metadata exist once, in the platform; a module never writes them again.
`new ImageFile(bytes)` drops EXIF (which carries the GPS position of a photo), XMP, IPTC,
comments, and PNG text chunks, without a third-party library, so `Content` never holds
them. The removal works on the file's structure and keeps any part it cannot read
unchanged: it protects an ordinary photo from leaking where it was taken, not against a
file built to fool it. The only piece of EXIF an image keeps is its orientation, written into
a new minimal EXIF segment (JPEG) or chunk (PNG), because phones save upright photos sideways
and browsers turn them by that value. ImageSharp is deliberately not used: its maintained versions (3.2 and
later) require a license key for Release builds, which CI runs, and the 3.1 line has known
vulnerabilities. A module that accepts an image:

1. The controller receives the image as `IFormFile` in the same request as the module's
   command, copies it to a `byte[]`, and passes the bytes to the service, because
   `Application` must not name an ASP.NET type.
2. The command service, in this order: loads the aggregate (so a request for a missing
   one ends in 404 before any file is written); builds `new ImageFile(bytes)` (it throws
   `DomainException`, which becomes 400); calls `IImageStorage.SaveAsync(image)`
   (injected like a repository) and gets back the image address; calls the aggregate's
   method with that address; calls `SaveChangesAsync` once.
3. The aggregate stores that address as a plain `string`; `ImageFile` is never persisted.
4. When the command replaces or removes an image, the service calls
   `IImageStorage.DeleteAsync(oldAddress)` after `SaveChangesAsync`, never before, so a
   failed save never leaves a record pointing at a deleted file.

The disk and the database share no transaction. If the aggregate throws or
`SaveChangesAsync` fails after `SaveAsync`, the new file stays on disk with nothing
referring to it. That leftover is invisible to users and is an accepted trade-off: the
service writes no try/catch to clean it up.

`Host.Api` serves stored images as static files under `/images` without any application
code and before authentication, so every stored image is public to anyone who has its
address. The address ends in a random `Guid` and the folder is never listed, so an image
nobody has been given the address of cannot be found. A module that must hide an image
until some moment (a challenge that is not active yet) keeps it hidden by not returning
its address before then; an address once given out cannot be taken back. Never store an
image that must stay private for good through `IImageStorage`. The host caps the request
body slightly above 5 MB; a larger request is rejected with 413. Whether an image is
required, and deleting images no longer used, are decisions of the module. Integration
tests write images to a temporary folder set by `ExplorerApiFactory`, not to
`Host.Api/images/`.

## Speech synthesis

A module that turns text into speech injects `ISpeechSynthesizer` from `Shared.Application`
(like a repository) and calls `SynthesizeAsync(text, voiceCode, speed)`. It gets back
`SynthesizedSpeech`: the audio bytes and their duration in seconds. The module stores the bytes
with its own audio storage and keeps the address, as with an uploaded recording.

The voices are `SpeechVoice.All` in `Shared.Domain`: our own codes (`sr-zenski`, `sr-muski`) with
a Serbian name to show the author. A module stores the code, never the service's voice name, and
its domain checks `SpeechVoice.IsKnown(code)` and the speed between `SpeechVoice.MinimumSpeed`
and `MaximumSpeed` (1 is normal) before calling the synthesizer.

With a key in `Speech:Key` the speech comes from Azure AI Speech (Serbian, Latin script, MP3),
called over its REST API with `HttpClient`, so there is no SDK package. Without a key a silent
stand-in returns WAV silence about as long as the text would take to say, so local work, CI and
integration tests run without an account; integration tests always get the stand-in, even when
the machine has a key. A failed call to the service is an ordinary 500. The key never goes into
`appsettings*.json`: locally it is a user secret
(`dotnet user-secrets set "Speech:Key" "<key>" --project Host.Api`, plus `Speech:Region` if the
resource is not in `westeurope`); in Docker it is `SPEECH_KEY` in `.env`.

## Events

There are none. Modules communicate synchronously through `I<Name>Api` in `Contracts`.
No domain events, no integration events, no in-process bus. If a real cross-module
reaction need appears mid-semester, introducing a bus is a platform-team decision at that
point, not machinery installed in advance.

A contract may expose commands as well as queries. A cross-module command runs in the
callee's own transaction, so there is no atomicity across modules. This is a known and
deliberately accepted trade-off: it keeps inter-module calls on the RPC model students
already know, and the consistency gap is planned course material mid-semester, alongside
distributed transactions. Do not introduce compensating machinery for it.

## Scheduled jobs

A consequence tied to a moment (a reminder before a gathering, the end of a discount, a
periodic check) is never built with a timer or a hosted service inside a feature module.
The platform module `Jobs` runs it: a module schedules, moves and cancels a one-time job
through `IJobScheduler` in `Jobs.Contracts`, puts the job's code in an `IJobHandler` (or
`IRecurringJobHandler` for a periodic job) registered in its own `AddXxxModule`, and makes
the handler check whether its change was already made, because a job may run again. The
guide, with examples, is `backend/Modules/Jobs/README.md`.

A module sends a mail through `IMailSender` in `Mail.Contracts`, never with its own SMTP code;
the guide is `backend/Modules/Mail/README.md`.

A module notifies a user through `INotificationsApi` in `Notifications.Contracts`, never with
its own storage or display of notifications; the guide is `backend/Modules/Notifications/README.md`.

## Change impact

The platform module `CodeMap` reads the compiled assemblies of every module and reports which
modules a change affects, in the pull request comment and on the administrator's `/code-map`
pages. A module does nothing for it: no registration, no reference. It has no database, and its
limits are in `backend/Modules/CodeMap/README.md`.

Before changing the behaviour of a contract method, or of code behind one, see who calls it.
From `backend/`:

```
dotnet build Host.Api
dotnet run --project Modules/CodeMap/CodeMap.Cli -- map Host.Api/bin/Debug/net10.0
```

It lists each contract method with the modules and methods that call it. If another team's module
calls it, say so before changing it.

## Live delivery (SignalR)

The server pushes to the browser only through a SignalR hub, and today there is one:
`NotificationsHub` in `Notifications.Api`, mapped by `Host.Api` at `/api/notifications/hub`.
A hub is an entry point like a controller, not a command or a query: it is marked
`[Authorize]`, holds no state, reads no database, and sends a signal without data, after
which the client reads through the existing queries. SignalR identifies a connection's user
by the same claim `User.GetUserId()` reads, so `Clients.User(id)` reaches every open
connection of that user and nobody else; a user ID sent by the client is never trusted.
A browser cannot set a header on a WebSocket connection, so `Host.Api` reads the JWT from
the `access_token` query parameter, and only for the hub's path; every other request still
needs the `Authorization` header.

An application service that must push asks through a port interface declared in its
`Application` (`ILiveNotifications`), because `Application` must not name ASP.NET types
such as `IHubContext`. The adapter implementing that port is the one exception to
"implemented in `Infrastructure`": it lives in `<Name>.Api`, next to its hub, because only
`Api` may name ASP.NET types, and it is registered in `Add<Name>Controllers`. The service
calls the port after `SaveChangesAsync`. The adapter catches and logs any exception, so a
failed live delivery never fails the command; the data is already saved and the client
sees it on its next read. The adapter is a thin wrapper and gets no test of its own; the
module's integration tests connect to the hub with `Microsoft.AspNetCore.SignalR.Client`
over the test server and pass the token in the query string, as a browser does.

## Controllers

Attribute-routed API controllers in `<Name>.Api`, one per use-case group, marked
`[ApiController]` and routed under `api/<name>/...`. Controllers serving the same
aggregate share its route prefix (`TourAuthoringController` and `TourBrowsingController`
both route under `api/exploration/tours`) and must never declare the same verb and
route twice. Each `Api` project exposes one
`Add<Name>Controllers(this IMvcBuilder)` extension that registers its assembly as an
application part; `Host.Api` calls `AddControllers()` once and chains these. Controllers
inject the application service or the queries class directly. An action does exactly three
things: bind the request, call one application method, map the result to an HTTP response.

Actions return `ActionResult<T>`, never bare `IActionResult`: the OpenAPI document is
generated from the action signatures, so an untyped action documents nothing.

Controllers bind and return the module's Application DTOs directly; there is no second
set of request/response types in `Api`. The Application DTO is therefore the wire
contract, and the frontend's mirrored `api/` types change in the same commit when it
changes. An Api-local record
is the exception, introduced only when the wire shape genuinely diverges from the
application shape, and it needs a reason. DTOs never move to `Contracts`, and actions
never return domain entities (the arch tests enforce the latter).

## Visibility

`Contracts` faces other modules, `Api` faces the outside world; keep the two public
surfaces separate. A module's own DTOs never belong in `Contracts` — contract types are
separate, negotiated, and deliberately minimal. A module that receives another module's
contract type maps it into its own Application DTO; a contract type never crosses the
module's HTTP API, so the frontend only ever mirrors the module's own DTOs.

`Infrastructure` types are `internal` except the `AddXxxModule` extension method. The
`DbContext`, repositories, query implementations, and EF configurations are all internal,
with `InternalsVisibleTo` for the module's test project (declared in the `.csproj`).
Domain and Application types are public because sibling projects in the same module need
them.

## Testing

xUnit with FluentAssertions, pinned to FluentAssertions 7 (the last Apache-licensed line;
do not bump to 8 without a licensing discussion). One test project per module with
`Unit/` and `Integration/` folders. Test projects are exempt from the module reference
rules; they may reference `Host.Api`, `Shared.Tests`, and other modules' test projects.

**What gets a test.** Decided before any test is written:
- Domain rules or complex algorithms with few collaborators (aggregates, domain services,
  complex local technical experts): unit tests.
- Coordination of collaborators (application services): integration tests through HTTP,
  never unit tests with mocked repositories.
- Trivial or pass-through code (properties, DTOs, mapping, repositories, unit of work,
  controllers, thin library wrappers): no test of its own.
- A class that both coordinates and holds a rule: move the rule into the domain first.

Each rule is tested once, at the lowest level where it lives. A command's integration
tests cover the success case and one rejection per layer that can reject the request
(authentication, role, application service, domain).

**What a test asserts.** Keep a test only if a plausible code change could break it;
coverage is not a goal. Assert what the caller observes (return value, state, exception
type, status code, body, stored row), never implementation details (exception messages,
private state, call order). Test through the public entry point another layer calls;
objects an aggregate creates and owns are tested through the aggregate.

**Shape.** Names are domain sentences in snake_case, with no class, method, HTTP verb, or
status code. Arrange, Act, and Assert are separated by blank lines, without comments. Act
is one call, or one HTTP request; needing two means the aggregate lacks a method,
otherwise split the test. Repeated unit-test setup goes into a private method of the test
class; variations of primitive inputs use `[Theory]`. Tests share no mutable state.

**Integration tests.** Each concern has one channel. State enters only through seeds,
restored by `Reseed` before every test. The action is the single HTTP request.
Observation goes through `Factory.CreateContext<TContext>()`, read-only, opened in a
`using` where it is needed and never reused across Act. Never prepare state through
another endpoint or by writing through a context.

A contract with no endpoint is tested in its own module by calling it from a DI scope:
Arrange opens `Factory.Services.CreateScope()` in a `using` and resolves `I<Name>Api`
from it, and Act is one call on the contract.

A command whose consequence is a job scheduled through `IJobScheduler` observes that job the
same way, through `Factory.CreateContext<JobsDbContext>()`, read-only. This is the one
context of another module a test may open: `Jobs.Infrastructure` lists the module's test
project in `InternalsVisibleTo`, added by the platform team on request (today
`Payment.Tests` and `Mail.Tests`). Observe a job by its kind and key, or by a value read
from its deserialized payload, never by searching the payload text.

**Seeds.** `Integration/Seeds/` holds one static class of named instances per aggregate
and a module class gathering them in `All`. Instances are built only through
constructors and domain methods, as linear statements without branching, helpers, or
parameters; the name states the state, and a variation is a new instance. Tests refer to
rows by instance ID. Seed instances belong to integration tests and are never mutated
outside their static constructor.

**Assertions.** Commands: assert the response, then the database. Success requires the
written consequence; a rejection that reached the application layer requires its
absence; authentication and role rejections check only the response. Counts are
relative to a count read in Arrange. Queries: HTTP only, never a literal count; derive
expectations from seed `All`, or assert shape and membership by seeded ID. Read bodies
with the base class's `JsonOptions`.

**Wiring.** One `BaseIntegrationTest.cs` per test project: factory subclass, the
`Integration` collection fixture, and the abstract base class. Integration folders
mirror the application layer's use-case groups, with `<Group>CommandTests` and
`<Group>QueryTests` side by side. Feature-module tests authenticate with
`Factory.CreateClientFor(userId, role)` and `WellKnownUsers`; only `Identity.Tests`
uses the real register and login endpoints. `WellKnownUsers` carries the IDs of demo users
that `IdentityModuleInitializer` creates in every test database, so a test that reaches
`IIdentityApi` finds them as real explorers and an administrator; a module never seeds
the `identity` schema itself.

**Test doubles.** Only for an out-of-process dependency whose effects other systems see
and that has no test instance. Never for the database or the module's own classes.

Architecture tests in `Host.Tests` use ArchUnitNET and encode the reference rules above.
The module list in `BaseArchitectureTests` is the only place they change when a module
is added.

## Conventions

- Each module wires itself through exactly two extensions, both called by `Host.Api` and
  nothing else: `AddXxxModule(IServiceCollection, IConfiguration)` in `Infrastructure`
  (which registers the module's `DbContext` on its own schema via `AddModuleDbContext`)
  and `Add<Name>Controllers(IMvcBuilder)` in `Api`.
- EF mapping configuration is one static class per aggregate, `<Aggregate>Configuration`,
  exposing a `Configure<Aggregates>(this ModelBuilder)` extension and holding one private
  method per mapped type. `OnModelCreating` calls one extension per aggregate; inner
  entities never get a configuration class of their own.
- Aggregates generate their ID in the constructor (`base(Guid.NewGuid())`), never via EF
  value generation; seed data and tests depend on IDs existing before save.
- Local development configuration (connection string with `postgres`/`admin`, dev JWT
  key) lives in `appsettings.Development.json`. Production values are deliberately blank
  in `appsettings.json` and come from environment variables (`ConnectionStrings__Database`,
  `Jwt__Key`), as `docker-compose.yml` sets them.
- A module initializer inserts its demo data only when the setting `SeedDemoData` is true
  and its table is empty. `SeedDemoData` is true in `appsettings.Development.json` (so local
  runs and the test databases get the demo users) and false in `appsettings.json`; Docker
  sets it from `.env`. The initializer receives `IConfiguration`, not `IHostEnvironment`.
- The OpenAPI document is at `/openapi/v1.json`; Scalar's browsable UI is at `/scalar`
  in development.
- No C# primary constructors. Dependencies are assigned to `readonly` fields in an
  explicitly written constructor, because constructor injection in that form is the
  prior knowledge students arrive with.
- No `CancellationToken` parameters in our own code, and tokens are not forwarded to
  framework calls. They appear only where a framework interface forces them into a
  signature (e.g. `IHostedService`), where they are accepted and ignored.

## Migrations

Each module's migrations live in `<Name>.Infrastructure/Persistence/Migrations/` and are
applied by the module initializer at startup; there is no `database update` step. A
migration and the model snapshot are only ever added and removed through `dotnet ef`
(`--context <Name>DbContext`), never written, edited, or merged by hand. The steps are
in `docs/protocols/migracije-lokalni-rad.md`.

Several branches may change the same module's model at once. Before merging the target
branch into a branch that carries a migration, check whether the target branch received a
migration of the same module in the meantime. If it did, or if a merge reports a conflict
on the snapshot, do not resolve it: follow `docs/protocols/migracije-resavanje-konflikata.md`,
which removes the branch's migration, merges, and regenerates it on top. A snapshot that
merges without a conflict is not evidence that the migrations are compatible. CI rejects a
pull request whose migration was generated without a migration of the same module that is
already on the target branch.

## Still open, ask before choosing

- **Mocking library.** Chosen when the first dependency that warrants a test double
  (see Testing) appears.
