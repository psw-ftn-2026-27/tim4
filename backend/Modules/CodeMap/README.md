# CodeMap: which modules a change affects

A platform module that reads the **compiled** module assemblies (DLL and PDB, through
Mono.Cecil) and follows calls between methods. It has no database and nothing calls it from
another module.

It answers one question in two places:

- **The pull request comment** ("Uticaj na druge module"): the `impact` job of `pr-checks.yml`
  runs `CodeMap.Cli` on the PR's changed lines. It only advises and never blocks a merge.
- **The application**, for the administrator: `/code-map` (module graph, most used and unused
  contract methods, cycles) and `/code-map/impact` (search a method, see who depends on it).

## Who calls which contract

No login or running application is needed. From `backend/`:

```
dotnet build Host.Api
dotnet run --project Modules/CodeMap/CodeMap.Cli -- map Host.Api/bin/Debug/net10.0
```

It prints every contract method that another module calls, with the calling methods. It reads the
last build, so build first. It shows which module methods call a contract, not which contract
method that call serves.

## How it decides

1. A method is changed when a line of code inside it is added or removed. Blank lines and
   comments do not count.
2. From a changed method it walks backwards, through callers and implemented interfaces,
   **inside the same module**, until it reaches a method of that module's `Contracts`.
3. It lists the calls to that contract method from **other** modules. It stops there: who calls
   the caller is the caller's concern.
4. Implementing another module's interface (a job handler) does not affect that module.

A new module needs no change here: every module with a `Contracts` assembly is read.

## What it does not see

- Changes in EF configuration, migrations, DI registration, settings and SQL, even when they
  change what a contract method returns.
- Changes in `Shared` and `Host`.
- Changes in types without method bodies: interfaces, DTO declarations, enum values.
- Calls made by reflection.
- Whether behaviour really changed. The result means "check this", not "this is broken".

"Nema uticaja" therefore means no path through method calls, not proof that nothing changed.

## Running it by hand

After `dotnet build Host.Api` and `dotnet build Modules/CodeMap/CodeMap.Cli`, from `backend/`:

```
dotnet Modules/CodeMap/CodeMap.Cli/bin/Debug/net10.0/CodeMap.Cli.dll Host.Api/bin/Debug/net10.0 files.json impact.json
```

`files.json` is the answer of GitHub's `GET /repos/{owner}/{repo}/pulls/{number}/files`.

## Tests

The integration tests read the small sample "modules" in `CodeMap.Tests/Samples`, not the real
ones, so that another team renaming a method cannot fail them.
