# Conversation: quality of the automated tests (tim4)

Exported from the Claude Code session log. Tool calls appear as one-line notes; their output is left out.

## User

I want us to analyse the quality of the automated tests in this repository.

## Claude

> Tool: List project layout and repository status

> Tool: Read project rules and CI setup

> Tool: Count source, tests and check tooling

> Tool: Read test infrastructure and test rules

> Tool: Check database and frontend dependencies

> Tool: Check which database the tests recreate

> Tool: Copy project to scratchpad and build it there

I've built a copy of the project in the scratchpad, so your working tree stays untouched. Next I'm running the backend tests with coverage, then the frontend tests.

> Tool: Run all backend tests with coverage

> Tool: Run frontend tests in the copy

> Tool: Run frontend tests and aggregate backend coverage

> Tool: Recompute coverage and read CI coverage scripts

> Tool: Scan tests for common weaknesses

> Tool: Write mutation runner and make three copies

> Tool: Restore and build each mutation copy

> Tool: Run sampled mutation testing across modules

> Tool: Read sample tests and least covered code

> Tool: Read integration test style and clock usage

> Tool: Look at untested backend and frontend logic

I'm still working on this. The mutation run is going in the background, with about 120 planted bugs spread across the modules, and I'll write up the findings when it finishes.

So far:
- **All tests pass:** 1,810 backend and 52 frontend.
- **Backend coverage:** about 94% of lines and 84% of branches, with test files excluded.
- **A possible problem in how CI measures coverage:** the merged report counts some Games test files as uncovered code, which I'll include in the write-up.

## User

what do you think are some general flaws? Is something not taken into account completely?

## Claude

> Tool: Read partial mutation results and check blind spots

> Tool: Read partial mutation results

The biggest flaw is that the suite mostly shows that code runs, and less reliably that it's correct. The mutation run is only partly done, but so far the tests caught 16 of 22 planted bugs and missed 6.

Examples of bugs that all tests passed with:
- **Wallet:** removing the "this item was already refunded" check, or weakening the check for empty or duplicate payments.
- **District leaderboard:** breaking the rank number for everyone below first place.
- **Boundaries:** excluding the eastern edge of a search area.

I haven't checked these by hand yet, so another layer may still protect against some of them.

**What isn't really taken into account**
1. **Frontend:** 9 test files with 52 tests for about 23,000 lines of TypeScript. They cover helpers, guards and the interceptor, but no page or component.
2. **The whole application together:** I found no end-to-end tests, and nothing that checks the frontend's API types still match the backend's DTOs.
3. **Concurrency:** many tables are configured with concurrency tokens or unique indexes, but I found simultaneous-request tests only in Payment and Exploration. Games has none.
4. **Time:** the domain and application code reads the system clock directly in many places, so tests can't fix "now". Expiry and midnight edge cases are hard to test, and some tests could become flaky.
5. **Upgrading the database:** every run starts from an empty database, so migrating existing data is never tested.
6. **Background jobs:** the worker that runs scheduled jobs is switched off in tests, so its loop and error handling go largely untested.
7. **Permissions:** there are 207 endpoint declarations but only 59 checks for "forbidden". This is a rough count, but many endpoints probably have no test for the wrong role.
8. **Load and security:** I found no tests for performance, and none aimed at security beyond login and role checks.

**The measurement itself**

Some Games test files get counted as untested production code, because Exploration's tests reference the Games test project. In my local merge this moves line coverage from 93.9% to 75.5%. Your CI merges reports in a similar way, so its number is probably too low, though I haven't run the CI tool itself.

Some of these are deliberate trade-offs for a course project, such as the plain frontend and using a stand-in for the speech service. I'd deal with the missed business rules and the coverage counting first. The mutation run is still going, and I'll give you the final score and the full list of misses when it finishes.

## User

why is the mutation script that you have started is not related to infrastructure? I am referring to 'for g in exploration payment games; do python "$S/mutate.py"' part. What would you say are general guidelines to avoid the mentioned problems when coding with agent/checking by hand.

## Claude

**Why the script skips Infrastructure**

`exploration`, `payment` and `games` are just three groups of modules run in parallel (`games` also carries Social, Jobs, Notifications, Positions and Mail). The restriction is inside the script: it only plants bugs in the `Domain` and `Application` layers.

I chose that because the business rules live there, and your `AGENTS.md` says repositories and similar pass-through code get no tests of their own. I should have told you, because it leaves a real blind spot: Infrastructure and Api still hold query filtering and ordering, unique indexes, concurrency tokens and role restrictions. The score will say nothing about those, nor about CodeMap, Identity, Shared or the frontend.

**Guidelines, with an agent or by hand**

| Problem | Guideline |
|---|---|
| Rules that can be removed unnoticed | For every rule, have one test that fails without it. Break the rule on purpose once and watch the test fail. |
| Boundaries | Test exactly on the limit and just past it, not only clearly inside and outside. |
| Ordering and ranks | Use at least two or three items and assert each position. For paging, check the second page too. |
| Permissions | For each endpoint, test no login, the wrong role, and the right role acting on someone else's data. |
| Concurrency | If you add a unique index or concurrency token, send two requests at once and check the stored result. |
| Time | Pass "now" into domain methods as a parameter, and keep test dates well away from midnight and expiry unless that is what you're testing. |
| Frontend | Move decisions out of components into plain functions and test those. |
| Coverage | Use it to find code that never runs, not as proof that code is correct. |

**Extra care with an agent**
- **List the cases first.** Ask for the rules and edge cases from the requirement, and check that list before any code is written.
- **Don't let the code define the expected result.** A test written from the implementation can lock in its bugs.
- **Ask for proof.** For example: "For each new rule, disable it, show me which test fails, then restore it."
- **Review changed tests closely.** A weakened assertion or an edited seed can turn a failing test green.
- **Check the assertions yourself.** Ask of each test: which realistic bug would make it fail?

Do you want me to also plant bugs in the Infrastructure and Api layers once the current run finishes?

## User

Don't do anything, we are just talking. Let's talk about frontend bugs. We are using Vitest if I recall correctly, what do you think of those?

## Claude

Yes, it's Vitest (4.x), run through Angular's own test builder with jsdom. I think it's a good choice. It's fast (your 52 tests finish in about two seconds), its syntax is familiar if you've seen Jest, and Angular supports it directly. The weakness I see is in what gets tested, not in the tool.

**What it suits**
- Plain logic such as formatting, path length, audio peaks and analytics rules, which is mostly what you test now.
- Guards and interceptors, also already covered.
- Component behaviour through Angular's `TestBed`: a button is disabled, an error message appears, the right request is sent. This is the missing part.

**What it won't catch**
jsdom only imitates a browser and doesn't lay anything out. Broken styling, Leaflet map interaction, audio recording and playback, and geolocation-style behaviour need a real browser or heavy faking. A faked backend also won't tell you that a DTO has changed on the server.

**Where I'd expect your frontend bugs**
- Loading, empty and error states that nobody clicked through.
- Double submits, or stale data after an action.
- A slower, older response overwriting a newer one.
- State left over after switching users or navigating back. One of your recent commits fixed a search that carried over to another user in the same tab.

For your project I wouldn't aim to test every page. Your guidelines keep the frontend deliberately plain, so I'd move decisions into plain functions, test those, and add component tests only for risky flows such as checkout, tour execution and quiz solving. A few real-browser tests would help too, but that means a new tool such as Playwright, which your team rules say to agree on first.

## User

what would you say are top 5 underappreciated habits to make better tests, to make better tests with AI? How much more time would mutation run?

## Claude

> Tool: Check mutation run progress without changing anything

**Time left:** about 11 minutes. The run is at 97 of 116 planted bugs: payment is done, games has about 3 minutes left and exploration about 11. So far the tests caught 67 of 88 valid ones (76%), and the other 9 didn't compile. An extra Infrastructure and Api round of similar size would probably take another 20–30 minutes.

**Five underappreciated habits**

1. **See every new test fail.** A test that has never failed hasn't shown it can. With AI, have it break the rule, run the test, show the failure and restore the code.
2. **Write the expected values yourself.** You don't need to write the test code, just examples such as "balance 100, price 100, purchase succeeds; price 101, rejected". That keeps the AI from copying whatever the code does now.
3. **Choose data that tells right from wrong.** One item can't reveal bad sorting, equal prices can't reveal that the wrong one was used, and a zero discount can't reveal broken discount math. AI-written test data often looks realistic but distinguishes nothing.
4. **Assert what must not happen.** After a rejection, check that no money moved and nothing was saved. After an update, check that other users' data is unchanged. Your guidelines already require the first, so hold the AI to it.
5. **Have someone else try to break it.** Ask a fresh AI session, without the history of how the code was written: "What bug could I introduce that these tests wouldn't catch?" The session that wrote the code tends to share its own blind spots.

If you only adopt one, take the first. It costs a minute or so per rule and exposes many weak tests.

## User

mutation is already running for 27 minutes? What does it even do?

## Claude

Yes, that's expected. It checks whether your tests notice when the code is wrong.

For each planted bug it:
1. Changes one thing in a copy of the code, such as `>=` to `>`, `&&` to `||`, or removing a `throw`.
2. Rebuilds that module.
3. Runs all of that module's tests, unit and integration, against PostgreSQL.
4. Records the result. A failing test means the bug was **caught**, all passing means it **survived**, and code that doesn't build is thrown out.
5. Puts the original line back and moves to the next one.

It's slow because of steps 2 and 3, repeated about 120 times. One round takes about half a minute in payment and games and about a minute in Exploration, which has the most tests (660). Three groups run in parallel, so the total time is set by the slowest, Exploration, at roughly half an hour.

It works only on copies in the scratchpad, so your source files aren't touched. It does keep recreating the local `explorer-test-*` databases, so **avoid running your own tests until it finishes**, or the two runs may break each other.

It should be nearly done. If you'd rather not wait, I can stop it and report from the results so far.

## User

At the end school requires me to do this:
Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.

Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12

## Claude

> Tool: Check account, remote, branches and run status

> Tool: Confirm username and summarise mutation results

> Tool: Create analysis worktree and write the documents
