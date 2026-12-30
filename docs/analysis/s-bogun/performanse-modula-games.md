# Analiza performansi modula Games

Konverzacija sa Claude Code (model Opus 5.6) od 30. 12. 2026. Analiziran je kod na commitu `3157db8`, samo čitanjem: ništa nije menjano ni izmereno. Poruke su prenete doslovno, bez poziva alata i bez završnog zahteva za čuvanje ovog dokumenta.

**Ishod:** najvažniji nalaz je provera pozicije koja na svakih 10 sekundi učitava sve nagrađene igrače. Dogovoreno je da se spoje uslov (spisak se učitava tek kad ima dovoljno igrača) i filter po igračima, a da indeks na `PlayerId` sačeka merenje.

**Ispravka uz nalaz 1:** u odgovoru 2 piše da baza čita cele tabele pokušaja i učesnika. Preciznije objašnjenje je u odgovoru 3, odeljak „Šta radi indeks na `PlayerId`“.

## 1. Pitanje

Želim da sprovedemo analizu performansi serverske aplikacije, za modul Games. Zanima me da li će upiti i komande ostati brzi kada bude mnogo više klubova, prijava i igrača, ili rade dobro samo zato što sada imamo malo podataka.

Pre analize mi treba tvoja pomoć da razumem šta konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou, na primer „analiziraj performanse“, tvoja pažnja ode na sitnice koje kod nas nisu bitne.

Objasni šta sve konkretno ima smisla analizirati da se ostvari taj cilj. Za svaki kriterijum daj kratko objašnjenje i mali primer kako problem izgleda u kodu. Daj mi dovoljno informacija da razumem, bez da me preopteretiš tekstom. Još ne analiziraj kod i ništa ne menjaj.

### Odgovor

Pogledaću prvo šta baza znanja pokriva o performansama. Kod ne diram.

Za svaki upit i komandu pitanje je isto: **šta se dešava sa brojem upita ka bazi i brojem pročitanih redova kada podataka bude 100 puta više?** Ako ostaju približno isti, kod skalira. Ako rastu sa brojem klubova, prijava ili igrača, sada je brz samo zato što je baza mala.

Primeri su izmišljeni, nisu iz našeg koda. Poređani su otprilike po tome koliko često prave ozbiljan problem.

#### 1. Broj upita po zahtevu (N+1)

Jedan upit vrati spisak, a zatim se za svaki element šalje još jedan. Za 10 prijava to je 11 upita, a za 5.000 je 5.001.

```cs
var entries = await _entries.GetByChallengeAsync(challengeId);
foreach (var entry in entries)
  entry.ClubName = await _clubContract.GetNameAsync(entry.ClubId); // upit po prijavi
```

Kod nas posebno treba gledati **pozive kontrakata drugih modula u petlji**, jer se iza obične metode ne vidi upit. Lek je jedan poziv za sve identifikatore: `GetNamesAsync(clubIds)`.

#### 2. Koliko se podataka učitava za ono što se vrati

Filtriranje, brojanje i sortiranje treba da radi baza. Čim se `ToListAsync` pozove prerano, sve prelazi u memoriju servera.

```cs
var entries = await _db.Entries.ToListAsync();          // cela tabela
return entries.Count(e => e.ChallengeId == challengeId);

return await _db.Entries.CountAsync(e => e.ChallengeId == challengeId); // jedan broj
```

Blaža varijanta je učitavanje celih agregata, sa svim kolekcijama i praćenjem promena, kada ekranu trebaju samo naziv i broj. Tu pomaže projekcija u DTO.

#### 3. Spiskovi bez gornje granice

**Van baze znanja:** Upit može biti ispravno napisan, a da ipak vraća sve što postoji. Tada odgovor raste zajedno sa tabelom.

```cs
.OrderByDescending(e => e.SubmittedAt).ToListAsync();           // sve prijave ikada
.OrderByDescending(e => e.SubmittedAt).Take(20).ToListAsync();  // poslednjih 20
```

Nije svaki takav spisak problem: pitanja jednog kviza su prirodno ograničena, a istorija prijava nije.

#### 4. Indeksi za kolone po kojima se traži

**Van baze znanja:** Bez odgovarajućeg indeksa baza čita celu tabelu da bi našla nekoliko redova. Na 100 redova se to ne primeti, na milion da.

```cs
.Where(e => e.PlayerId == playerId)       // postoji li indeks koji počinje sa PlayerId?

builder.HasIndex(e => e.PlayerId);
```

Dve zamke:
- EF Core sam pravi indeks za konfigurisane veze (strane ključeve), ali **ne i za običan `Guid` ka drugom agregatu ili modulu**.
- Indeks nad `(ChallengeId, PlayerId)` uglavnom ne pomaže pretrazi samo po `PlayerId`, jer je redosled kolona bitan.

#### 5. Računanje iz cele istorije pri svakom čitanju

**Van baze znanja:** Rang-lista ili ukupan XP mogu biti jedan upit sa dobrim indeksom, a da baza ipak svaki put sabira sve redove.

```cs
_db.XpEntries.GroupBy(x => x.PlayerId)
  .Select(g => new { g.Key, Total = g.Sum(x => x.Amount) })
  .OrderByDescending(x => x.Total).Take(10);   // vraća 10, čita sve
```

`Take(10)` ovde zavarava. Mogući lek je čuvanje gotovog zbira, ali on usložnjava komande, pa ga treba uvesti samo ako je zaista potreban.

#### 6. Koliko posla radi komanda

Komanda učitava ceo agregat, pa je važno da li njegova kolekcija raste bez granice.

```cs
var challenge = await _challenges.GetByIdAsync(id); // učitava i 10.000 prijava
challenge.AddEntry(playerId);                       // da bi dodala jednu
```

Isto važi za komande koje menjaju mnogo agregata odjednom, na primer kada se zatvaranjem izazova ažurira svaka prijava. Ovakav nalaz često traži promenu granice agregata, pa je bolje otkriti ga rano.

#### 7. Istovremene komande nad istim redom

**Van baze znanja:** Kada mnogo igrača menja isti red, baza ih propušta jednog po jednog. Svaka komanda je brza sama, ali zajedno čekaju.

```cs
club.AddPoints(10);                  // svi članovi menjaju isti red
await _unitOfWork.SaveChangesAsync();
```

Ovde treba gledati koji su redovi „vrući“ i da li se unutar otvorene transakcije radi nešto sporo.

#### Šta svesno preskočiti

- mikrooptimizacije u C#-u (`for` ili `foreach`, `List` ili niz)
- tabele koje ostaju male, kao što su kategorije ili tipovi
- retke administratorske operacije, osim ako čitaju cele velike tabele
- uvođenje keša, redova poruka ili novih biblioteka

#### Kako da analiza ostane fokusirana

Svaki nalaz treba da odgovori na četiri pitanja:

1. **Šta raste?** Na primer, broj prijava po izazovu.
2. **Kako raste trošak?** Navesti broj upita i redova sada i pri velikom obimu.
3. **Koliko često se poziva?** Početna stranica je važnija od godišnjeg izveštaja.
4. **Koja je najmanja ispravka?**

Nalaz bez odgovora na prva dva pitanja je verovatno sitnica.

**Van baze znanja:** Čitanje koda pouzdano otkriva kriterijume 1, 2, 3 i 6. Za 4, 5 i 7 daje samo sumnju. Za 4 i 5 je potvrda `EXPLAIN ANALYZE` nad bazom sa mnogo test podataka, a za 7 test sa istovremenim zahtevima.

#### Šta mi treba od tebe

Pre analize treba da se dogovorimo šta znači „mnogo više“. Predlažem kao polaznu pretpostavku 100.000 igrača, 5.000 klubova, 1.000 izazova i milion prijava, sa najviše 10.000 prijava po jednom izazovu.

Da li ti ovi brojevi odgovaraju, i ima li ekrana za koje već znaš da će se najčešće koristiti?

## 2. Pitanje

Brojevi mi odgovaraju kao polazna pretpostavka. Dodaj da klub može da ima do 200 članova.

Najčešće se koriste:
- periodična provera pozicije tokom izazova, jer je svaki uključen igrač šalje na 10 sekundi
- spisak objavljenih osvajanja i spisak prijava klubova
- stranica jedne prijave
- istorija XP-a i lični ciljevi

Pokreni analizu modula Games po kriterijumima 1, 2, 3, 4 i 6. Kriterijume 5 i 7 preskoči, jer ih ne možemo potvrditi samo čitanjem koda.

Za svaki nalaz navedi:
- datoteku i liniju
- šta raste i kako raste trošak: broj upita i redova sada i pri velikom obimu
- koliko često se to poziva
- najmanju ispravku

Poređaj nalaze po važnosti, najviše 7. Jasno odvoji ono što si potvrdio u kodu od onoga što samo sumnjaš. Ako je nešto dobro rešeno, navedi i to ukratko. Ne menjaj kod.

### Odgovor

Tri ispisa su skraćena, pa ih čitam u celini, zajedno sa kodom koji se poziva na svakih 10 sekundi.

Ostalo je da proverim nekoliko detalja od kojih zavise zaključci: verziju PostgreSQL-a, uslov za učitavanje ponude i granice Traitor igre.

Nema upita u petlji koji raste sa brojem klubova ili igrača, i najvažniji spiskovi su straničeni. **Glavni problem su indeksi koji nedostaju i učitavanje celih prijava**, a najviše pogađa proveru na 10 sekundi. Kod nisam menjao.

**Osnova za brojeve**
- Pored dogovorenih brojeva pretpostavio sam 5 izazova po osvajanju i 20 učesnika po rešenom izazovu. Jedna prijava je tada oko 100 spojenih redova.
- Za pokušaje kvizova i društvenih izazova računam do milion redova po tabeli.
- **Potvrđeno** znači da se vidi u kodu ili u snimku modela baze. **Sumnja** znači da treba `EXPLAIN ANALYZE`. Vremena nisam merio.

#### Nalazi po važnosti

##### 1. Provera pozicije učitava sve nagrađene igrače
`PeakConquestSolvingService.cs:71`, `PeakConquestRegistrationRepository.cs:48`

- **Učestalost:** svaki uključen igrač na 10 s, dakle oko 100 puta u sekundi na 1.000 igrača.
- **Trošak:** 5 čitanja po proveri, sada i kasnije. Jedno vraća sve koji su ikad dobili XP za taj izazov: sada nekoliko, a kasnije do 100.000 identifikatora.
- **Potvrđeno:** lista se koristi samo pri rešavanju, i to za učesnike tog pokušaja (`PeakChallengeAttempt.cs:82`). Nema indeksa ni na `ChallengeId` ni na `PlayerId`.
- **Sumnja:** baza zato svaki put čita cele tabele pokušaja i učesnika.
- **Ispravka:** proslediti i identifikatore učesnika tekućeg pokušaja (najviše 200) i dodati indeks na `PeakChallengeParticipants.PlayerId`. Osvajanje i dalje mora da se učita pre ove liste, kako traži komentar u kodu.

##### 2. Stranica prijave se ponovo učitava posle svake provere
`PeakConquestRegistrationReadRepository.cs:41`, `PeakConquestRegistrationRepository.cs:16`

- **Učestalost:** pri otvaranju, a uključenim igračima i na 10 s (`registration-details.ts`).
- **Trošak:** 8 ili 9 upita, sada i kasnije. Prijava je oko 100 redova, a svaki ponavlja listu do 200 učesnika, pa je to oko 320 KB po učitavanju.
- **Potvrđeno:** `GetAwardedChallengeIdsAsync` filtrira samo po `ConquestId`. Postojeći indeks važi samo za aktivne i završene prijave, pa ovom upitu ne pomaže.
- **Sumnja:** zbog toga se čita do milion prijava. Veličinu od 320 KB sam izračunao, nisam je izmerio.
- **Ispravka:** isti indeks na `PlayerId` iz nalaza 1. Ponavljanje liste rešava `AsSplitQuery()`, ali to nije obrazac iz naših uputstava, pa prvo treba izmeriti i pitati platformski tim.

##### 3. Provera društvenog izazova nema potrebne indekse
`SocialChallengeRunRepository.cs:24`, `SocialChallengeRunReadRepository.cs:65` i `:77`, `TraitorGameReadRepository.cs:18`

- **Učestalost:** svaki igrač na 10 s. Posle provere stranica ponovo učitava i napredak i Traitor ponudu.
- **Trošak:** 4 pretrage bez odgovarajućeg indeksa po ciklusu, sada i kasnije. Svaka može da raste do cele tabele.
- **Potvrđeno:** jedini indeks na `ChallengeId` važi za aktivna pokretanja, a ovi upiti traže rešena ili poslednje. `TraitorGames` nema indeks na `ChallengeId`.
- **Sumnja:** baza zato čita cele tabele.
- **Ispravka:** indeksi `SocialChallengeRuns (ChallengeId, StartedAt)`, `SocialChallengeParticipants (PlayerId)` i `TraitorGames (ChallengeId)`.

##### 4. XP istorija i ciljevi traže po igraču, a indeksa nema
`XpHistoryReadRepository.cs:25-32`, `PersonalGoalsQueries.cs:112-116`, `PersonalGoalRepository.cs:21`

- **Učestalost:** svako otvaranje ovih stranica.
- **Trošak:** istorija šalje 3 upita, svaki nad 5 izvora, dakle 15 pretraga. Ciljevi šalju 6 upita. Broj upita ostaje isti, a pročitani redovi mogu da rastu do miliona po izvoru.
- **Potvrđeno:** nijedan indeks ne počinje sa `PlayerId`.
- **Sumnja:** razlika zavisi od verzije baze. PostgreSQL 18 (Docker) ponekad ume da preskoči prvu kolonu indeksa, a 17 (CI) ne ume.
- **Ispravka:** indeks na `PlayerId` u `QuizAttempts`, `LocationChallengeAttempts`, `TreasureHuntAttempts` i `PersonalGoals`. Preostala dva izvora pokrivaju indeksi iz nalaza 1 i 3.

##### 5. Spisak prijava učitava cele prijave zbog jednog statusa
`RegistrationViewingQueries.cs:53`, `PeakConquestRegistrationReadRepository.cs:21`

- **Učestalost:** svako otvaranje spiska.
- **Trošak:** 4 upita, sada i kasnije. Za 20 stavki stiže oko 2.000 redova, odnosno oko 6 MB.
- **Potvrđeno:** `StateFor` koristi samo status prijave i status osvajanja. Nema ni indeksa na `ClubId`.
- **Sumnja:** brojanje i stranica zato čitaju do milion prijava, svaki posebno.
- **Ispravka:** dodati `Status` u `StoredRegistrationDto`, a pravilo iz `StateFor` izdvojiti u statičku domensku metodu, da ostane na jednom mestu. Dodati indeks na `ClubId`.

##### 6. Ciljevi učitavaju cele prijave da bi izvukli XP
`PeakConquestRegistrationRepository.cs:39`, koriste ga `PersonalGoalsQueries.cs:115` i `PersonalGoalsService.cs:102`

- **Učestalost:** svako otvaranje ciljeva i svaka izmena cilja.
- **Trošak:** 1 upit, a redovi rastu sa istorijom igrača. Za 50 nagrađenih prijava to je oko 5.000 redova i 16 MB, a treba najviše 250 vrednosti.
- **Potvrđeno:** `XpGainCollector` koristi samo XP i vreme za tog igrača. Istorija ciljeva čita sve od najstarijeg cilja.
- **Ispravka:** za ovaj izvor projektovati samo XP i vreme, kao što već radi `XpHistoryReadRepository.cs:106`.

##### 7. Izazovi u blizini vraćaju sve objavljene izazove
`NearbyChallengeReadRepository.cs:29`

- **Učestalost:** otvaranje stranice sa izazovima u blizini. Nije na tvojoj listi najčešćih.
- **Trošak:** 7 upita, sada i kasnije. Odgovor raste do svih 1.000 izazova.
- **Potvrđeno:** nema ni granice udaljenosti ni `Take`.
- **Ispravka:** vratiti samo najbližih N posle sortiranja. To smanjuje odgovor, ali ne i čitanje iz baze, i menja ponašanje, pa je odluka na timu.

#### Šta je dobro rešeno

- **Objavljena osvajanja:** straničenje, projekcija i samo 2 upita.
- **Imejlovi učesnika:** traže se u grupama do 100, a ne jedan po jedan.
- **Granice agregata:** prijava je odvojena od osvajanja, a neuspeli pokušaji se zamenjuju, pa prijava ne raste vremenom.
- **Provera lokacijskog izazova i čitanje pozicije:** oba imaju odgovarajući indeks.

#### Van ovih 7

- **Social:** `ClubMembers` nema indeks koji počinje sa `UserId`, a spisak prijava preko njega traži klubove igrača. To je pitanje za njihov tim.
- **Traitor statistika:** učitava sve završene igre, ali je koristi samo administrator.

#### Predlog redosleda

Počeo bih od nalaza 1, jer njegov indeks pomaže i nalazima 2, 4 i 6. Zatim bih dodao ostale indekse iz 3, 4 i 5 u jednoj migraciji, pa sredio učitavanje u 5 i 6. Pre toga bih napunio probnu bazu i pokrenuo `EXPLAIN ANALYZE` za nalaze 1, 3 i 4, da sumnje potvrdimo ili odbacimo.

## 3. Pitanje

Najviše me interesuje nalaz 1, provera pozicije koja učitava sve nagrađene igrače, jer se izvršava najčešće i to je moj kod.

Objasni mi ga detaljnije:
1. Šta se tačno dešava kada jedan igrač pošalje proveru, korak po korak, i u kom trenutku se koristi spisak nagrađenih igrača?
2. Pokaži metodu pre i posle ispravke, u repozitorijumu i u servisu.
3. Šta radi indeks na PlayerId i kako baza traži sa njim, a kako bez njega?

Imam i jednu ideju: pošto spisak treba samo kada se izazov rešava, zar ne bi bilo još bolje da ga ne učitavamo uopšte dok nema dovoljno uključenih igrača? Uporedi to sa tvojim predlogom. Vodi računa da učitavanje osvajanja mora da ostane pre ovog spiska, da igrač ne bi dobio XP dva puta.

Ne menjaj kod, samo objasni.

### Odgovor

**Tvoja ideja je bolja od mog predloga za ono što je ovde najvažnije, a to je učestalost.** Moj predlog smanjuje spisak pri svakoj proveri, a tvoj ga u većini provera ne učitava uopšte. Najbolje je spojiti ih.

#### 1. Šta se dešava pri jednoj proveri

`PeakConquestSolvingService.CheckAsync` radi redom:

1. Učitava poziciju igrača.
2. Učitava prijavu sa pokušajima i učesnicima.
3. Učitava osvajanje.
4. Učitava klub i proverava da li igrač sme da vidi prijavu.
5. **Učitava sve igrače koji su ikad dobili XP za ovaj izazov** (linija 71).
6. Poziva `PeakChallengeSolver.Check`, koji radi samo u memoriji:
   - ako je izazov već rešen uz ovog igrača, ili on nije u tekućem pokušaju, odmah završava
   - beleži proveru, ili uklanja igrača koji je van opsega
   - uklanja odsutne
   - poziva `Solve`
7. Čuva izmene, pa šalje obaveštenja ako je izazov rešen.

Spisak se koristi samo na kraju koraka 6, u `PeakChallengeAttempt.Solve`:

```cs
if (_participants.Count < requiredParticipants)
    return false;                       // skoro svaka provera završi ovde
...
foreach (var participant in _participants.Where(p => !awardedPlayerIds.Contains(p.PlayerId)))
    participant.EarnXp(xp);             // jedino mesto gde spisak treba
```

Ako izazov traži 20 igrača, a uključeno je 12, svaka provera učita spisak i ne iskoristi ga.

#### 2. Moj predlog: pre i posle

**Repozitorijum** (menja se i potpis u interfejsu):

```cs
// Pre
public Task<List<Guid>> GetAwardedPlayerIdsAsync(Guid challengeId)
    ...
    .Where(participant => participant.EarnedXp != null)

// Posle
public Task<List<Guid>> GetAwardedPlayerIdsAsync(Guid challengeId, List<Guid> playerIds)
    ...
    .Where(participant => playerIds.Contains(participant.PlayerId) && participant.EarnedXp != null)
```

**Servis:**

```cs
// Pre
var awardedPlayerIds = await _registrationRepository.GetAwardedPlayerIdsAsync(challengeId);

// Posle
var now = DateTime.UtcNow;
var playerIds = registration.AttemptInProgress(now)?.Participants
    .Select(participant => participant.PlayerId).ToList() ?? [];
var awardedPlayerIds = await _registrationRepository.GetAwardedPlayerIdsAsync(challengeId, playerIds);
```

Isti `now` se zatim prosleđuje i u `Check`. Rezultat je isti, jer `Solve` proverava samo učesnike tog pokušaja. Umesto do 100.000 identifikatora stiže najviše 200.

#### 3. Šta radi indeks na `PlayerId`

**Van baze znanja:** Indeks je posebna, sortirana struktura, slična registru pojmova na kraju knjige. Za svakog igrača čuva gde su njegovi redovi.

- **Bez indeksa:** `ChallengeId` nema indeks, pa baza verovatno čita celu tabelu pokušaja (do 5 miliona redova). Zatim uzima učesnike pronađenih pokušaja, do oko 200.000 redova.
- **Sa indeksom i filterom po igračima:** za svakog od 20 učesnika baza skoči pravo na njegove redove. Svaki red vodi do pokušaja preko primarnog ključa, gde se proveri `ChallengeId`. To je najviše nekoliko hiljada redova.

Dve napomene:
- **Indeks ne pomaže sadašnjem upitu**, jer on ne filtrira po `PlayerId`. Koristan je tek uz filter.
- Ranije sam napisao da se čitaju cele obe tabele. Preciznije je da učesnici već imaju indeks na `PeakChallengeAttemptId`, pa baza njih ne mora da čita cele. Stvarni plan pokazuje tek `EXPLAIN ANALYZE`.

Cena indeksa je nešto više prostora i malo sporiji upis učesnika.

#### 4. Tvoja ideja

| | Sada | Moj predlog | Tvoja ideja | Zajedno |
|---|---|---|---|---|
| Kada se spisak učitava | svaka provera | svaka provera | kad ima dovoljno igrača | kad ima dovoljno igrača |
| Koliko identifikatora | do 100.000 | do 200 | do 100.000 | do 200 |
| Čitanja u običnoj proveri | 5 | 5 | 4 | 4 |

**Da li je ispravna?** Jeste. Servis broji učesnike pre nego što solver ukloni odsutne, ali solver tada može samo da smanji broj, nikad da ga poveća. Ako ih ni pre toga nema dovoljno, ova provera ne može da reši izazov. Ponekad će se spisak učitati uzalud, kada solver ukloni nekoga, ali to je bezopasno.

**Gde staviti uslov?** U domen, pored postojećeg pravila, a ne u servis:

```cs
// PeakConquestRegistration
// Uklanjanje odsutnih samo smanjuje broj, pa false znači da ova provera ne može da reši izazov.
public bool HasEnoughParticipants(PeakConquest conquest, DateTime now)
{
    var attempt = AttemptInProgress(now);
    var challenge = CurrentChallenge(conquest);
    return attempt is not null && challenge is not null
        && attempt.Participants.Count >= challenge.Content.RequiredParticipants;
}
```

Servis bi u spojenoj verziji izgledao ovako:

```cs
var conquest = await GetConquestAsync(registration.ConquestId);   // ostaje pre spiska
var roster = await GetRosterAsync(registration.ClubId);
registration.EnsureVisibleTo(roster, playerId);

var now = DateTime.UtcNow;
List<Guid> awardedPlayerIds = [];
if (registration.HasEnoughParticipants(conquest, now))
{
    var playerIds = registration.AttemptInProgress(now)!.Participants
        .Select(participant => participant.PlayerId).ToList();
    awardedPlayerIds = await _registrationRepository.GetAwardedPlayerIdsAsync(challengeId, playerIds);
}
```

#### Zašto igrač i dalje ne može da dobije XP dva puta

Svako rešenje menja i red osvajanja, a `xmin` pri čuvanju otkriva da ga je neko promenio posle našeg učitavanja. Ako drugi klub reši izazov:

- **pre nego što učitamo osvajanje:** njegovi igrači su već na spisku
- **posle toga:** naše čuvanje ne uspeva, a sledeća provera kreće od svežih podataka

Tvoja ideja čak učvršćuje taj redosled, jer `HasEnoughParticipants` traži već učitano osvajanje. Postojeći komentar u kodu ipak treba zadržati.

#### Preporuka

Uradi obe izmene i dodaj indeks. Ako biraš samo jednu, počni od svoje. Indeks svakako vredi dodati, jer pomaže i stranici prijave, XP istoriji i ciljevima.

Uz izmenu bih proverio tri slučaja testom:
- nema dovoljno igrača, pa se izazov ne rešava
- poslednji potreban igrač je tu, pa svi dobijaju XP
- igrač iz dva kluba dobija XP samo jednom

## 4. Pitanje

Slažem se da spojimo obe izmene. Još samo jedno pitanje: da li ovo vredi uraditi odmah, dok imamo malo podataka, ili sačekati merenje? Reci mi ukratko koja od tri izmene (uslov, filter po igračima, indeks) vredi odmah, a koja tek posle merenja, i kako bismo najjednostavnije izmerili razliku. Ništa ne menjaj.

### Odgovor

**Uslov i filter vredi uraditi odmah, a indeks tek posle kratkog merenja.**

| Izmena | Kada | Zašto |
|---|---|---|
| Uslov | odmah | Iz koda se vidi da se spisak u većini provera učita i ne iskoristi. Merenje to ne može da promeni. |
| Filter po igračima | odmah | Mala izmena u istoj metodi. Bez nje spisak raste sa brojem igrača. |
| Indeks na `PlayerId` | posle merenja | Traži migraciju i usporava upis, a da li ga baza koristi vidi se samo iz plana. Uz uslov se ovaj upit izvršava retko, pa indeks više opravdavaju stranica prijave, XP istorija i ciljevi. |

Sa malo podataka nijedna izmena neće biti primetno brža. Prve dve radimo zato što uklanjaju nepotreban posao uz mali rizik, a ne zbog trenutne brzine.

#### Kako najjednostavnije izmeriti

**Van baze znanja:** `EXPLAIN ANALYZE` izvrši upit i pokaže kako je baza tražila podatke i koliko je trajalo.

**Za uslov** ne treba mnogo podataka. Uključi ispis SQL upita u razvoju i pošalji jednu proveru dok nema dovoljno igrača. Pre izmene ima 5 čitanja, a posle 4, bez upita za nagrađene igrače.

**Za filter i indeks:**
1. Napravi posebnu probnu bazu, da ne diraš razvojnu.
2. SQL skriptom sa `generate_series` ubaci, na primer, 100.000 prijava, 500.000 pokušaja i nekoliko miliona učesnika, pa pokreni `ANALYZE`.
3. Iz ispisa uzmi SQL starog i novog upita i pokreni svaki sa `EXPLAIN (ANALYZE, BUFFERS)`.
4. Dodaj indeks samo u probnoj bazi, ponovo pokreni `ANALYZE`, pa ponovi novi upit.
5. Isto uradi za jedan upit sa stranice prijave i jedan iz XP istorije.

Svaki upit pokreni nekoliko puta i zanemari prvo izvršavanje, jer podaci tada možda još nisu u memoriji. Poredi tri stvari: vreme, broj pročitanih blokova (`Buffers`) i da li se `Seq Scan` nad učesnicima promenio u `Index Scan` ili `Bitmap Index Scan`.

**Pravilo za odluku:** dodaj indeks ako ga baza koristi i ako se broj pročitanih blokova višestruko smanji bar na stranici prijave ili u XP istoriji. Ako ne, izostavi ga.
