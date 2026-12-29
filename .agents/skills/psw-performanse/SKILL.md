---
name: psw-performanse
description: Pregleda izmene jednog pull request-a i ispisuje probleme sa performansama, svaki sa mestom u kodu, razlogom, ispravkom i oznakom obavezno ili predlog. Ne menja kod i ne objavljuje ništa na GitHub-u. Pokreće se samo kada student pozove $psw-performanse.
---

# Performanse

Input: whatever the student wrote after `$psw-performanse` in the message that invoked this
skill: the number of a pull request.

The student is reviewing a pull request and may have no experience with performance. Find
the performance problems it brings in and explain each one so that the student can judge it
and pass it on in their own words. Report only what you have confirmed in the code, or what
you can tell them exactly how to check.

Everything here is read-only. Do not switch branches, create a worktree, or change, stage
or commit any file: the student may have unfinished work. Do the phases in order.

## 1. Fetch the changes

Use only `git`, never `gh`. The commands work in both Git Bash and PowerShell. Replace
`<n>`, `<head>` and `<base>` with the literal number and shas, because shell variables do
not survive between calls. Never use `FETCH_HEAD`: another session in the same repository
can overwrite it, and you would review the wrong pull request.

1. Take the pull request number from the input. If it is missing, ask for it and wait.
2. Run `git ls-remote origin refs/pull/<n>/head`. The printed sha is `<head>`. If it prints
   nothing, say that pull request `<n>` does not exist and stop. Then run
   `git fetch origin development` and `git fetch origin refs/pull/<n>/head`. For any
   failure (no network, no access), report the error and stop.
3. Find `<base>`, the state of `development` before the merge. Run
   `git rev-list --first-parent --merges --parents "<head>..origin/development"`. Each
   line holds a merge commit, its first parent and its second parent.
   - A line whose second parent is `<head>`: the pull request is merged. `<base>` is the
     output of `git merge-base <first parent> <head>`. Do not compare with today's
     `development`; it already contains the changes, so the diff would be empty.
   - No such line: `<base>` is the output of `git merge-base origin/development <head>`.
     If that is `<head>` itself, say that the changes cannot be separated from
     `development` and stop.
4. Run `git diff --name-only <base> <head>` and
   `git log --no-merges --reverse --format=%s "<base>..<head>"`. The first line it prints is
   the first commit of the pull request, which describes the change best; later ones are
   often small fixes. Tell the student the pull request number, that title and the number of
   changed files. Then read the changes with `git diff <base> <head>`, file by file if it is
   large.

From here on, read code only at the pull request's version, never from the disk:
`git show "<head>:<path>"` for a file, `git grep -n "<pattern>" <head> -- "<path>"` for a
search. `git show "<base>:<path>"` gives the file before the change.

## 2. Read the rules

Read, at `<head>`, `backend/AGENTS.md` if the pull request changes files in `backend/`, and
`frontend/AGENTS.md` if it changes files in `frontend/`. Do not read the file of a tier it
does not touch. Note what they require for performance (paging, projection to DTOs) and
what they allow, because phase 4 depends on both.

## 3. Follow the code

For every changed query, command, loop and page, follow the calls to the end: controller,
service or queries class, repository, index configuration, even when those files are
outside the diff. For a changed repository method, also find who calls it. For a changed
DTO, find the query that fills it and the page that reads it. Collect candidates of these
types:

- **N+1 queries and a missing `Include`.** One query returns a list and then each item
  triggers another. A read repository that projects to a DTO with `Select` needs no
  `Include`. It matters where an aggregate is loaded through its `I<Aggregate>Repository`
  and its children are then used. Check `*Configuration.cs` first: `AutoInclude()` already
  loads the children, and owned types (`OwnsOne`, `OwnsMany`) come with their owner. Lazy
  loading is not configured, so children that are not loaded are silently missing and
  trigger no query; the performance problem is a query per item written to fetch them.
- **Filtering in memory instead of in the database.** `Where`, `OrderBy`, `Count`, `Skip`,
  `Take` or grouping after `ToListAsync()` or `AsEnumerable()`, or in a queries class over
  a list that the repository returned whole.
- **Lists without paging.** A list query that does not return `PageResult<T>`, or takes
  `page` and `pageSize` that the queries class does not clamp.
- **Columns without an index.** A column a query filters or joins by. A column it only
  sorts by counts when the query reads one page or the first few rows; when all matching
  rows are returned anyway, an index for the order hardly helps. Look for
  `HasIndex` in the aggregate's `*Configuration.cs`, and in the module's
  `*ModelSnapshot.cs`, which also shows the indexes EF Core adds for foreign keys. The
  primary key and unique indexes count. A composite index counts for its leading column,
  not for a later column alone, and one with `HasFilter` only for queries with its condition.
- **Queries in a loop.** An awaited repository call, or a call to another module's
  contract (`I<Name>Api`), inside `foreach`, `for` or a `Select` over a list. Follow the
  contract into its implementation, and check whether it already has a method that takes a
  list of IDs. On the client, a request per list item is the same problem.
- **Responses too large for the front end.** An `httpResource` that loads a whole list to
  show a few items or a count, or a list DTO with long texts or nested collections that
  the page does not show.
- **Waiting that is not asynchronous.** `.Result`, `.Wait()`, `.GetAwaiter().GetResult()`,
  synchronous `ToList()`, `First()`, `Count()` or `SaveChanges()` on the database, and
  synchronous network calls. The same names on a list in memory, or a property that is
  merely called `Result`, are not a problem.

Test projects, seeds and generated migrations are not candidates themselves.

## 4. Check and label

Put every candidate through these steps, in order, before the student sees it:

1. **Confirm the cause.** Reread the code at `<head>` from the changed line to the cause.
   If the code disproves the candidate, discard it.
2. **Does the pull request introduce it or make it worse?** Compare with `<base>`. A new
   call to an old slow method counts, and so does a new column in an old filter. An old
   problem the pull request does not affect is discarded without a mention.
3. **Do the rules allow it?** Look in the `AGENTS.md` files from phase 2; what they allow
   is not a finding. Always do this before labelling an unpaged list `obavezno`: a
   naturally small list, such as an author's own tours, may stay unpaged. Ask what makes
   the list grow, and whether one user can make it large.
4. **Label it**, with exactly one label:
   - `obavezno`: the number of queries or loaded rows grows with the data without a limit,
     a thread is blocked while it waits for the database or the network, or a performance
     rule from the `AGENTS.md` files is broken. Loaded rows are those that reach the
     application, not those the database only scans or counts.
   - `predlog`: the number of queries and rows is limited, but it could be faster or use
     less data. Examples are a missing index, however large the table gets, unused fields in
     a response, and a query per item of a page whose size is clamped or of a list that one
     user puts together by hand, such as a cart. Such a list counts as limited even without
     a limit in the code, so the finding is confirmed.
5. **Suspicion you cannot confirm** from the code, for example how large a list gets in
   use: always `predlog`, marked as not confirmed, with what to check. Without a concrete
   line and a clear check, discard it.

Tie each finding to the line in the pull request that causes it. When the cause is in a
method outside the diff, that is the line with the call, and the reason names the file and
method of the cause. Report one cause once, even if it fits several types. When the fix of
one finding also removes another, do not print the other separately; mention it in the fix
of the first.

## 5. Print

Write in Serbian (Latin script, ekavian, addressed as "ti"), with code identifiers in
English. Print the count, then the findings, `obavezno` first, numbered through:

```
PR <n>: <zbir, npr. 2 obavezne, 1 predlog>

### 1. <kratak naziv problema>
- **Oznaka:** <obavezno | predlog | predlog (nije potvrđeno)>
- **Mesto:** `<putanja>:<red u verziji iz PR-a>`
- **Razlog:** <šta se dešava i kako raste sa podacima; fajl i metoda uzroka ako je van diff-a>
- **Ispravka:** <šta promeniti i gde>
- **Proveri:** <samo za nepotvrđeno: šta tačno pogledati i šta bi potvrdilo problem>
```

Make the count agree in Serbian: 1 obavezna, 2 obavezne, 5 obaveznih; 1 predlog, 2 predloga.
Leave out the part that is zero.
Give the reason and the fix in two or three plain sentences each, about this code. A fix
stays within the `AGENTS.md` patterns; if it needs a change in another module's
`Contracts`, say that it has to be agreed with that team.

With no findings, print this and nothing more:

```
PR <n>: nema primedbi.

- **Provereni fajlovi:** <izmenjeni fajlovi i fajlovi van diff-a koje si pratio>
- **Provereni problemi:** <vrste problema iz faze 3 koje si proverio>
```

When the pull request changes no application code (only Docker, CI, configuration or
documentation), there was nothing to check, so replace the last line with
`- **Provereni problemi:** nijedan, PR ne menja kod aplikacije`.

Findings state facts about this code and carry no prefix. Explain a concept in general,
such as what an index is, only when the student asks, on its own line starting with
`Van baze znanja:`. Only asynchronous waiting and loading related objects have a lesson;
for those, find the lesson in `docs/knowledge-base/INDEX.md` and give its path instead.

Answer the student's questions about the findings from the code at `<head>`. Publish
nothing on GitHub and change no code. The student writes the comments and the review
themselves, as `docs/protocols/rad-sa-granama.md` requires. If asked to write or rephrase
one, explain the problem again and say in one line that the text is theirs to write.
