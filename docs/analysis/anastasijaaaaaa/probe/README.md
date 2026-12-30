# Privremeni testovi i kod rešenja C

Ovi fajlovi nisu deo rešenja: nalaze se van `backend/` i `frontend/`, pa ne ulaze u build. Služe da se nalazi iz [analize](../analiza-bezbednosti.md) ponove.

| Fajl | Šta pokazuje | Gde se kopira |
|---|---|---|
| `HiddenStartAuditTests.cs` | nalaz 1 | `backend/Modules/Exploration/Exploration.Tests/Integration/Audit/` |
| `GamesAuditTests.cs` | nalaze 2 i 4 | `backend/Modules/Games/Games.Tests/Integration/Audit/` |
| `RepeatedDraftAuditTests.cs` | probleme koje rešenje C ne rešava; traži primenjen patch | `backend/Modules/Games/Games.Tests/Integration/Audit/` |
| `resenje-c.patch` | rešenje C: backend, frontend, seed podaci i četiri testa | primenjuje se iz korena repozitorijuma |

**Testovi iz tri `.cs` fajla prolaze dok problem postoji.** Kada se problem ispravi, odgovarajući test treba da padne. Zato posle primene patcha pada `Explorer_reads_a_draft_social_challenge_and_a_draft_treasure_hunt`.

Četiri testa u patchu su obrnuta: prolaze kada rešenje C radi.

## Pokretanje

Radi u zasebnoj kopiji ili worktree-u, uz pokrenut PostgreSQL:

```bash
git apply --ignore-whitespace docs/analysis/anastasijaaaaaa/probe/resenje-c.patch
dotnet test backend/Modules/Games/Games.Tests --filter "FullyQualifiedName~SocialChallengeSolvingQueryTests"
```

Testovi brišu i ponovo prave svoju test bazu. Druga baza se zadaje promenljivom `EXPLORER_TEST_DATABASE`.

## Rezultat pri analizi

Sa rešenjem C prošlo je svih 1175 pokrenutih testova modula Games; pomenuti test nacrta bio je izostavljen. Frontend se prevodi i prolazi lint, ali stranica nije isprobana u pregledaču. Taj ceo skup je pokrenut na commitu `91700a62`.

Patch i probe su zatim provereni i na grani `development` (`fdf766d0`), ali samo ciljanim testovima: četiri nova testa i preostale probe prolaze, a test nacrta pada, kako je i očekivano. Od fajlova koje patch menja, između ta dva commita razlikuje se samo `games-api-types.ts`.

Patch pokriva samo društvene izazove. Potraga za blagom iz nalaza 4 nije ispravljena.
