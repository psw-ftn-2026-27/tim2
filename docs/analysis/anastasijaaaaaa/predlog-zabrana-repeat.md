# Predlog: zabraniti Repeat dok pokušaj traje

**Status:** prihvaćen predlog, nije implementiran. Radi se kao zasebna izmena, posle rešenja C.

## Problem

Pokušaj (`SocialChallengeRun`) nastavlja da traje i kada se izazov povuče. `SocialChallengeSolver.Check` pritom čita lokaciju, domet, potreban broj igrača i XP iz trenutnog izazova. Ako administrator pozove `Repeat` i promeni nacrt, pravila se menjaju igračima usred pokušaja. Kada se lokacija pomeri, sledeća provera izbacuje igrača koji stoji na staroj.

Potvrđeno testom `Moved_draft_removes_the_player_who_stands_at_the_old_location` u [probe/RepeatedDraftAuditTests.cs](probe/RepeatedDraftAuditTests.cs).

## Pravilo

`Repeat` društvenog izazova se odbija (400) dok izazov ima pokušaj koji:

- je u stanju `Active`,
- nije prošao svoj kraj (`EndsAt`) i
- ima bar jednog učesnika.

Vreme mora da se proveri posebno: pokušaj čiji je kraj prošao ostaje `Active` u bazi dok ga neka provera ili aktivacija ne označi kao istekao. `SocialChallengeRun.IsExpiredAt` to već uzima u obzir.

## Skica

Pravilo zavisi od dva agregata, pa ide u domenski servis, kao postojeći `SocialChallengeSolver`:

```csharp
public sealed class SocialChallengeRepeater
{
    // A run keeps using the content of its challenge, so the challenge cannot become a draft while someone is in the run.
    public void Repeat(SocialChallenge challenge, SocialChallengeRun? activeRun, DateTime now)
    {
        if (activeRun is not null && !activeRun.IsExpiredAt(now) && activeRun.Participants.Count > 0)
        {
            throw new DomainException("Players are still solving this social challenge. Repeat it after their run ends.");
        }

        challenge.Repeat();
    }
}
```

`SocialChallengeLifecycleService.RepeatAsync` učitava pokušaj postojećom metodom `ISocialChallengeRunRepository.GetActiveByChallengeAsync` i poziva ovaj servis. Migracija nije potrebna. Skica nije prevedena ni testirana.

## Testovi

- Jedinični: odbija se dok je učesnik u pokušaju; dozvoljava se kada pokušaj ne postoji, kada mu je kraj prošao i kada nema učesnika.
- Integracioni: administrator dobija 400, a izazov u bazi zadržava status.

## Mane i ograničenja

- Administrator čeka kraj pokušaja. Igrač koji zatvori stranicu ostaje upisan dok ga ne ukloni provera drugog igrača, pa čekanje može da traje do kraja vremenskog prozora.
- Ostaje mali razmak ako aktivacija i povlačenje izazova stignu istovremeno.
- Istorija XP-a i dalje prikazuje novi naziv nacrta. To je odvojen problem.

## Razmotrena alternativa

Pokušaj bi mogao da čuva pravila sa kojima je počeo. To bi rešilo problem bez čekanja, ali traži migraciju i veću izmenu.
