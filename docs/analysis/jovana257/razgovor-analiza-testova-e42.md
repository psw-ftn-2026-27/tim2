# Analiza efikasnosti automatskih testova – E42

**Autor:** jovana257 · **Datum:** 2026-12-30 · **Alat:** Claude Code (Claude Opus 5.5)

**Propratni fajlovi:**
- [`mutacije-e42.sh`](mutacije-e42.sh): skripta koja ponavlja ručno mutaciono testiranje (M1, M2a, M2b, M3) u privremenom worktree-u.
- [`eksperiment-2b-test-roka.patch`](eksperiment-2b-test-roka.patch): eksperimentalni test za problem 2b, koji je posle uklonjen iz koda.

> **Napomena:** odeljci *Uvod*, *Glavni nalaz* i *Pregled rezultata* napisani su naknadno, kao pregled. Nisu deo razgovora. Originalni razgovor počinje u odeljku *Transkript razgovora*.

## Uvod

Cilj analize je da se utvrdi da li automatski testovi funkcionalnosti E42 (istorija, nastavak i statistika izvedbi ture) zaista otkrivaju greške, ili samo podižu pokrivenost koda. Analiza je sprovedena u razgovoru sa AI agentom (Claude Code). Glavni metod je ručno mutaciono testiranje: u kod se namerno unese verovatna greška, pokrenu se testovi i gleda se da li neki pada.

## Glavni nalaz

Mutacija **M2b** nije otkrivena postojećim testovima. Kad se iz upita `GetResumableSessionIdAsync` ukloni provera roka od 7 dana, svih 423 testa prolazi. Pravilo od 7 dana postoji na dva mesta: u agregatu (`TourSession.Resume`), gde je testirano, i u upitu koji odlučuje da li se nudi dugme Resume, gde nije testirano. Seed nema izvedbu napuštenu pre više od 7 dana, pa nijedan test ne zavisi od tog uslova.

## Pregled rezultata

Mutacije na `origin/development` u trenutku analize (423 testa modula Exploration):

| # | Mutacija | Gde | Otkrivena? | Koji test |
|---|---|---|---|---|
| M1 | `TraveledMeters +=` → `=` | `TourSession.RecordActivity` | da, 1 od 423 | `Three_consecutive_recorded_positions_add_both_distances…` |
| M2a | granica 7 dana `>` → `>=` | `TourSession.Resume` (komanda) | da, 1 od 423 | `Session_abandoned_exactly_7_days_ago_can_be_resumed` |
| M2b | uklonjen uslov od 7 dana | `GetResumableSessionIdAsync` (ponuda nastavka) | **ne**, 423 od 423 prolazi | nijedan |
| M3 | aktivne izvedbe ulaze u procenat | `TourSessionStatisticsReader` | da, 1 od 423 | `Counts_of_completed_and_abandoned_sessions…leave_out_the_tourists_active_sessions` |

Eksperiment za M2b (jedan dodatni integracioni test sa izvedbom napuštenom pre 8 dana):

| | Pre eksperimenta | Sa dodatnim testom |
|---|---|---|
| Ispravan kod | 423/423 prolazi | 469/469 prolazi |
| Mutacija M2b | 423/423 prolazi (nije uhvaćena) | pada samo novi test, 468 prolazi |

Broj testova je porastao sa 423 na 468 zato što su u međuvremenu na `development` spojene izmene drugih članova tima. Eksperiment je posle uklonjen iz koda, jer je zadatak bio analiza, a ne popravka (odeljak 6 transkripta).

---

## Transkript razgovora

Tekst poruka je neizmenjen. Dodati su samo naslovi tema i oznake govornika, a naslovi unutar odgovora agenta spušteni su za dva nivoa, da se uklope u strukturu. Pozivi alata navedeni su samo opisom, bez izlaza. Delovi razgovora koji ne pripadaju analizi (pregledi PR-ova, povlačenje grane `development`, provera alata i zahtev za čuvanje dokumenta) su izostavljeni.

## 1. Kriterijumi analize

### Jovana (student)

Želim da sprovedemo analizu kvaliteta automatskih testova u ovom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.

Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

### Agent (Claude Code)

> Alat `Bash`: List testing lessons and their headings

> Alat `Read`

Lekcija `testovi/2-aspekti-kvaliteta-testa.md` daje polazište: pokrivenost samo beleži da je red izvršen, a ne da je provereno ponašanje. Niska pokrivenost pouzdano pokazuje rupu, ali visoka ne dokazuje kvalitet. Zato analiza treba da odgovori na jedno pitanje: **da li bi verovatna greška u kodu oborila neki test?** Iz njega slede ovi pravci.

**1. Pravila prema testovima**
Za svako pravilo iz specifikacija (P1–Pn) nađi test koji ga štiti, tačno jedan, na najnižem nivou gde pravilo živi. Tako vidiš dve stvari:
- pravila bez testa, što je prava rupa bez obzira na pokrivenost;
- pravila testirana više puta na raznim nivoima, što je trošak bez dodatne zaštite.

**2. Snaga provera** (glavni deo)
Test može da izvrši kod i da ništa bitno ne proveri. Traži:
- proveru samo statusnog koda, bez provere šta je upisano u bazu ili vraćeno;
- proveru koja prolazi i kad je logika pogrešna. Tvoj primer: test sa dve pozicije prolazio je i kad `+=` postane `=`. Drugi tvoj primer: seed izvedbe su trajale milisekunde, pa test proseka nije razlikovao staro i novo pravilo;
- očekivanu vrednost izračunatu istom formulom kao u kodu, pa test potvrđuje samog sebe.

**3. Da li je testirano pravo mesto**
Lekcija `testovi/3-mapa-testiranja-serverskih-komponenti.md` deli kod na četiri tipa:
- domenska pravila u agregatu dobijaju jedinične testove;
- koordinacija u servisu dobija integracioni test kroz HTTP;
- trivijalan kod (DTO, prosto mapiranje) ne dobija test.

Test na trivijalnom kodu podiže pokrivenost, a ne štiti ništa.

**4. Otpornost na refaktorisanje**
Testovi vezani za detalje implementacije, npr. tekst poruke izuzetka ili unutrašnju strukturu, padaju i kad funkcionalnost radi. To su lažni pozitivi.

**5. Stabilnost integracionih testova** (`testovi/5-platformski-radni-okvir-za-testove.md`)
- zajednički seed: da li su očekivani brojevi izvedeni iz seed-a ili zakucani, pa novi red u seed-u obara tuđe testove;
- zavisnost od trenutnog vremena (`DateTime.UtcNow`) i od redosleda testova.

**6. Scenariji koji nedostaju**
Neuspešni slučajevi specifični za funkcionalnost: tuđi podaci (404), pogrešno stanje (400), granice pravila (tačno 5 minuta, tačno 7 dana).

**Kako proveriti, ne samo pročitati:**

Van baze znanja:
Mutaciono testiranje, ručno: namerno pokvariš jedan red, npr. `>=` u `>`, `+=` u `=`, obrišeš filter po statusu, pa pokreneš testove. Ako nijedan ne padne, to pravilo nije zaštićeno. To je najdirektniji odgovor na pitanje „nabijena pokrivenost ili prava zaštita”. Postoje i alati koji to rade automatski, ali bi bili nova tehnologija u projektu.

**Obim:** cela aplikacija je prevelika za smislenu analizu. Predlažem Exploration, ili samo tvoje funkcionalnosti (E42, ocena ture i ostale), sa tačkama 1, 2 i ručnom mutacijom kao jezgrom. Ostale tačke idu kao kraći pregled.

## 2. Analiza E42: pravila, testovi i mutacije

### Jovana (student)

Slažem se sa predloženim kriterijumima. Želim da analizu ograničimo na moju E42 funkcionalnost, kako bismo je sproveli dovoljno detaljno.

Glavni fokus neka budu povezanost domenskih pravila i testova, snaga provera i ručno mutaciono testiranje.

Molim te da sprovedeš analizu u sledećim koracima:

1. Pregledaj specifikacije i postojeće testove za sve tri funkcionalnosti E42.
2. Napravi pregled najvažnijih poslovnih pravila i testova koji ih štite. Izdvoji pravila koja nemaju odgovarajući test ili imaju slabe provere.
3. Pronađi konkretne primere testova koji bi mogli da prođu i kada je logika pogrešna.
4. Izaberi tri reprezentativne mutacije:
   - pogrešno sabiranje pređene razdaljine (`+=` u `=`);
   - grešku na granici od sedam dana za nastavak izvedbe;
   - pogrešno računanje statistike, na primer uključivanje aktivnih izvedbi u procenat kompletiranja.
5. Za svaku mutaciju pokreni odgovarajuće testove i zabeleži da li su je otkrili. Posle svake mutacije obavezno vrati originalni kod pre sledeće.
6. Ukratko proveri i zavisnost testova od trenutnog vremena i seed podataka.

Za svaki pronađeni problem navedi konkretan test, razlog zbog kojeg je slab i predlog kako da se poboljša.

**Važno:** Ovo je samo analiza. Nemoj trajno menjati kod, praviti commitove niti otvarati PR. Sve privremene mutacije moraju biti vraćene.

Na kraju mi prikaži rezultate u preglednoj tabeli i preporuči jedan problem na koji možemo detaljnije da se fokusiramo za odbranu.

### Agent (Claude Code)

Analizu radim u privremenom worktree-u na `origin/development`, gde su sva tri E42 PR-a spojena. Mutacije tako ne diraju tvoju radnu kopiju, a worktree na kraju brišem. Prvo čitam pravila i testove.

> Alat `Bash`: Create worktree and list E42 rules and planned tests

> Alat `Bash`: Show Resume code and list relevant test names

> Alat `Bash`: Check resume window wording and read unit tests

> Alat `Bash`: Read history and statistics integration tests

> Alat `Bash`: Inspect resume window query and seed tags

Pročitala sam pravila i testove. Sledi jedna po jedna mutacija u privremenom worktree-u, posle svake vraćam kod i pokrećem testove.

> Alat `Bash`: Mutation 1: traveled distance assignment

> Alat `Bash`: Mutation 2: seven-day boundary in domain and query

> Alat `Bash`: Mutation 3: active sessions in completion percentage

> Alat `Bash`: Remove worktree and confirm clean state

Analiza je gotova. Sve mutacije su vraćene, privremeni worktree je obrisan, a tvoja radna kopija nije dirana: tu su i dalje samo `angular.json` i `knowledge-base.zip`.

#### Rezultati mutacija

| # | Mutacija | Gde | Otkrivena? | Koji test |
|---|---|---|---|---|
| 1 | `TraveledMeters +=` → `=` | `TourSession.RecordActivity` | da, 1 od 423 | `Three_consecutive_recorded_positions_add_both_distances…` |
| 2a | granica 7 dana `>` → `>=` | `TourSession.Resume` (komanda) | da, 1 od 423 | `Session_abandoned_exactly_7_days_ago_can_be_resumed` |
| 2b | uklonjen uslov od 7 dana | `GetResumableSessionIdAsync` (ponuda nastavka) | **ne**, 423 od 423 prolazi | nijedan |
| 3 | aktivne izvedbe ulaze u procenat | `TourSessionStatisticsReader` | da, 1 od 423 | `Counts_of_completed_and_abandoned_sessions…leave_out_the_tourists_active_sessions` |

#### Pronađeni problemi

| Problem | Test | Zašto je slab | Predlog |
|---|---|---|---|
| **P1 (7 dana) živi na dva mesta, a testirano je samo jedno** | `Details_of_the_latest_recently_abandoned_session…offer_resuming_it` | Rok proverava i agregat (komanda) i read repozitorijum (da li se dugme „Resume” nudi). Seed nema nijednu izvedbu napuštenu pre više od 7 dana, pa upit može potpuno da izgubi uslov, a da ništa ne padne. Spec je tražila „nudi nastavak samo za… mlađu od 7 dana”. | Seed izvedba napuštena pre 8 dana. `Abandon(now)` sada prima vreme, pa je to moguće. Integracioni test proverava da detalji za nju vraćaju `CanResume = false`. |
| **Očekivana vrednost iz istog koda koji se testira** | `Traveled_kilometers_cover_all…` | Očekivani kilometri se računaju iz `TraveledMeters` seed objekata, a njih je izračunao isti `RecordActivity`. Kod mutacije 1 integracioni test je prošao, jer su i kod i očekivanje bili pogrešni na isti način. Mutaciju je uhvatio samo jedinični test. | U redu je dok jedinični test čuva sabiranje. Test proverava ono za šta postoji: da upit sabira sve izvedbe, i aktivne. Vredi to znati na odbrani: „ovaj test štiti filter, ne formulu”. |
| **Tagovi: očekivanje je kopija algoritma** | `Three_favorite_tags…` | Očekivanje ponavlja `GroupBy` → `OrderByDescending` → `ThenBy` → `Take(3)` iz koda. Pogrešno shvaćeno pravilo bilo bi isto pogrešno i u testu. Test ipak hvata filter po statusu, jer aktivni Lakeside nosi `priroda`, a izjednačenje stvarno postoji (`most`, `priroda`, `vino`). | Zakucaj očekivani rezultat `["istorija", "most", "priroda"]` uz komentar zašto. Tako test proverava pravilo, a ne prepisuje implementaciju. |
| **Mali gubitak: seed u budućnosti** | `TourSessionSeed` (Zrenjanin, osmi istraživač) | Provere su `StartedAt.AddMinutes(n)`, a `StartedAt` je `DateTime.UtcNow`, pa su vremena nekoliko minuta u budućnosti. Danas nijedan test zbog toga ne pada, ali bi test tipa „poslednja aktivnost ≤ sada” pao bez greške u kodu. | Kad konstruktor bude primao vreme početka, pomeriti seed u prošlost. Do tada samo zabeležiti. |

**Zavisnost od vremena i seed-a, ukratko:**
- Seed ima 27 mesta sa `DateTime.UtcNow`. Testovi se oslanjaju na relativna vremena (`BeCloseTo(..., 1 min)`, `AbandonedAt.AddDays(7)`), pa ne zavise od datuma pokretanja. To je dobro.
- Očekivani brojevi su izvedeni iz `TourSessionSeed.All`, a ne zakucani, pa nova izvedba u seed-u ne obara tuđe testove. Cena toga je problem „očekivanje iz istog koda” iz tabele.

#### Šta je dobro
- Pravila iz agregata (P1 razdaljina, 7 dana, P6 od 5 minuta, nastavak) imaju jedinične testove sa kontrolisanim vremenom i tačnim granicama (`AddDays(7)` prema `AddDays(7).AddTicks(1)`).
- Test sa tri pozicije, dodat posle recenzije, sada je jedini koji štiti sabiranje razdaljine. To je dokaz da je ta primedba bila tačna.

#### Preporuka za odbranu
Uzmi mutaciju 2b. Ona pokazuje sve što lekcija tvrdi:
- pokrivenost je visoka, jer se linija sa uslovom izvršava;
- svih 423 testa ipak prolazi kada uslov nestane.

Razlog je arhitektonski i lako se objašnjava: isto pravilo stoji u agregatu za komandu i u projekciji read repozitorijuma za prikaz, a test postoji samo za prvo. Ispravka je mala i konkretna: seed izvedba starija od 8 dana i jedan integracioni test.

## 3. Problem 2b: zašto mutacija nije otkrivena

### Jovana (student)

Želim da se u nastavku analize fokusiramo na problem 2b, jer mi je najzanimljivije što svih 423 testova prolazi čak i kada uklonimo proveru roka od sedam dana iz `GetResumableSessionIdAsync`.

Objasni mi na konkretnom kodu:

1. Zašto postojeći testovi uspevaju da otkriju grešku u `TourSession.Resume`, ali ne i istu grešku u upitu koji odlučuje da li treba ponuditi dugme Resume?
2. Kako izgleda putanja od otvaranja detalja ture do metode `GetResumableSessionIdAsync` i prikaza dugmeta?
3. Kako bismo napravili integracioni test sa izvedbom napuštenom pre osam dana i šta bismo tačno proveravali?
4. Zašto je važno da test očekuje `CanResume = false`, a ne samo uspešan HTTP status?

Za sada nemoj ništa da menjaš u kodu. Želim prvo da razumem problem i predloženo rešenje, jer to treba da objasnim na odbrani za tri minuta.

Na kraju mi reci da li je dovoljan jedan dodatni integracioni test ili bi trebalo menjati i samu implementaciju.

### Agent (Claude Code)

> Alat `Bash`: Gather the resume offer path code

#### 1. Zašto se greška u `Resume` otkriva, a u upitu ne

Pravilo od 7 dana napisano je **dva puta**, za dve različite svrhe.

U agregatu, za komandu nastavka (`TourSession.cs`):
```csharp
if (now - AbandonedAt!.Value > ResumeWindow)
{
    throw new DomainException(...);
}
```

U read repozitorijumu, za odluku da li se dugme nudi (`TourSessionReadRepository.cs:70`):
```csharp
.Where(session => session.Status == TourSessionStatus.Abandoned && session.AbandonedAt >= abandonedSince)
```

Agregat ima jedinične testove sa tačnom granicom, `AddDays(7)` i `AddDays(7).AddTicks(1)`, pa svaka promena poređenja obara test.

Upit ima samo integracione testove, a seed ne sadrži nijednu izvedbu napuštenu pre više od 7 dana. Sve seed izvedbe su napuštene „sada”, pa je uslov `AbandonedAt >= abandonedSince` za njih uvek tačan. Kad ga obrišemo, rezultat je isti za svaki postojeći podatak. Linija se izvršava, pa je pokrivena, ali nijedan test ne zavisi od njenog ishoda.

#### 2. Putanja do dugmeta

1. `tour-details` stranica čita `GET /api/exploration/tours/{id}` kroz `httpResource`.
2. `TourBrowsingController` → `TourBrowsingQueries.GetTourDetailsAsync`. Ako je tura kupljena, poziva:
   ```csharp
   ResumableSessionId = await _sessionReadRepository.GetResumableSessionIdAsync(
       userId, tourId, DateTime.UtcNow - TourSession.ResumeWindow)
   ```
3. `GetResumableSessionIdAsync` uzima poslednju izvedbu te ture i zadržava je samo ako je napuštena u roku (P1) i ako turista nema drugu aktivnu (P3). Vraća njen `Id` ili `null`.
4. `TourDetailsDto.ResumableSessionId` stiže na klijent, a `tour-details.html:70` crta dugme: `@if (current.resumableSessionId; as sessionId)`.

Detalji izvedbe idu istom metodom: `TourSessionHistoryQueries.GetSessionDetailsAsync` postavlja `CanResume = resumableSessionId == details.Id`, a `session-details.html:25` crta dugme. Zato jedna greška u upitu kvari dugme na obe stranice.

**Posledica greške:** turista vidi „Resume” za izvedbu od pre 8 dana, klikne, i komanda ga odbije porukom iz agregata. Podaci ostaju ispravni, ali ekran nudi nešto što ne može da se uradi.

#### 3. Test sa izvedbom napuštenom pre 8 dana

**Podaci:** izvedba za koju važi **sve** osim roka: poslednja izvedba te ture, turista nema drugu aktivnu, tura je kupljena, a napuštena je pre 8 dana. Tako je rok jedini razlog da `CanResume` bude `false`. Bez toga test može da prođe iz pogrešnog razloga, npr. zato što izvedba nije poslednja.

**Provera:**
```
GET /api/exploration/tour-sessions/{id}  →  CanResume == false
```
Ili preko detalja ture: `ResumableSessionId == null`. Jedan od ta dva je dovoljan, jer oba čitaju istu metodu repozitorijuma, a pravilo živi tamo. Test za obe stranice samo bi ponovio isto.

**Problem pri pravljenju seed-a:** `TourSession` konstruktor sam postavlja `StartedAt = DateTime.UtcNow`. Može se pozvati `Abandon(DateTime.UtcNow.AddDays(-8))`, ali tada je napuštanje pre početka. Razmak je negativan i trajanje te izvedbe bilo bi −8 dana. To je isti „pomešan sat” na koji je drugarica ukazala za `CompleteKeyPoint`, samo u konstruktoru.

#### 4. Zašto `CanResume = false`, a ne samo status
Status je 200 OK i sa greškom i bez nje, jer izvedba postoji i pripada turisti. Greška ne menja odgovor servera na nivou HTTP-a, nego **sadržaj**: `true` umesto `false`. Test koji proverava samo status prošao bi i nad mutacijom 2b. To je primer iz lekcije `testovi/2-aspekti-kvaliteta-testa.md`: test bez prave provere daje istu pokrivenost kao dobar test.

#### Da li je dovoljan jedan test?
**Jedan integracioni test je dovoljan za zaštitu, uz jednu malu izmenu implementacije koja ga čini mogućim:** konstruktor `TourSession` treba da prima vreme početka (`now`), kao `RecordActivity`, `Abandon`, `Resume` i `CompleteKeyPoint`. Tada seed može da napravi izvedbu započetu pre 8 dana i napuštenu par minuta kasnije, sa ispravnim trajanjem.

Druga mogućnost je da pravilo postoji samo jednom: upit učitava agregat i pita ga. To ovde nije vredno. Odluka zavisi i od drugih izvedbi (poslednja, nema aktivne), pa bi se za prikaz učitavalo više agregata, a `backend/AGENTS.md` to izbegava za prikaz. Granica se već deli preko konstante `TourSession.ResumeWindow`, a duplira se samo poređenje. Test čuva da se dva mesta ne raziđu.

**Za tri minuta odbrane:** pravilo na dva mesta, test na jednom. Mutacija dokazuje da pokrivenost ne garantuje zaštitu. Rešenje je test sa podacima koji se razlikuju samo po roku i koji proverava sadržaj, a ne status.

## 4. Izbor sledećeg koraka

### Jovana (student)

ajde nastavljamo analizu

### Agent (Claude Code)

> Alat `Bash`: Find the earlier analysis assignment messages in the transcript

> Alat `Bash`: Find the earlier analysis assignment messages in the transcript

Gde smo stali sa problemom 2b:
- Pravilo od 7 dana je napisano dvaput: u `TourSession.Resume` i u `GetResumableSessionIdAsync`. Prvo mesto štiti jedinični test, a drugo ne štiti ništa. Zato svih 423 testa prolaze i kad se provera roka ukloni iz upita.
- Predloženo rešenje je jedan integracioni test: izvedba napuštena pre 8 dana, a test proverava `CanResume == false`, ne samo HTTP 200. Uz to ide mala izmena: konstruktor `TourSession` treba da primi `now`, da bi seed mogao da napravi takvu izvedbu bez negativnog trajanja.

Imam dva predloga za sledeći korak, pa reci koji biraš:

1. **Spremimo objašnjenje za odbranu od 3 minuta:** kostur od 4–5 rečenica koji ti pišeš, a ja proveravam da li je tehnički tačno. Kod se ne menja.
2. **Uradimo ispravku:** na novoj grani sa `development` (npr. `exploration/test-roka-nastavka`) dodam test i izmenu konstruktora. Prvo bih pokazala da bi novi test pao uz mutaciju, a zatim da prolazi uz ispravan kod. Ništa ne bih commit-ovala bez tvoje potvrde.

Moja preporuka je da ideš redom: prvo 2, pa 1. Na odbrani je jače kad možeš da kažeš „napisala sam test i on hvata ovu mutaciju” nego samo da opišeš predlog.

### Jovana (student)

ajde nastavljamo analizu

### Agent (Claude Code)

Nastavljamo sa problemom 2b. Prošli put sam predložila dva naredna koraka, a ti još nisi izabrala.

1. **Ispravka:** na novoj grani sa `development` dodam integracioni test (izvedba napuštena pre 8 dana, a test proverava `CanResume == false`) i izmenim konstruktor `TourSession` da prima `now`. Prvo pokažem da test pada kad je provera roka uklonjena, a zatim da prolazi uz ispravan kod. Bez commit-a dok ti ne potvrdiš.
2. **Odbrana:** spremimo objašnjenje od 3 minuta. Ti pišeš kostur, a ja proveravam da li je tehnički tačno. Kod se ne menja.

Preporučujem prvo 1, pa 2, jer je na odbrani jače da pokažeš test koji hvata mutaciju.

Koji korak biraš?

## 5. Eksperiment: test koji hvata mutaciju M2b

### Jovana (student)

ajde prvo ispravka, napravi granu i test

### Agent (Claude Code)

> Alat `Bash`: Create branch and inspect TourSession constructor, seeds and resume tests

> Alat `Bash`: Read TourSession, TourStarting and the session seed

> Alat `Bash`: Read resumable query, history queries and their tests

> Alat `Bash`: Inspect the start command and tests that use the seventh explorer

Napravila sam granu `exploration/test-roka-nastavka` sa `development`. Sada menjam konstruktor, `TourStarting.Start`, seed i dodajem test.

> Alat `Bash`: Add the current time argument to every TourSession construction in tests and seed

Sada menjam domen: konstruktor i `TourStarting.Start`.

> Alat `Bash`: Make the TourSession constructor and TourStarting.Start take the current time

Fajlovi imaju Windows krajeve redova, pa ostale izmene radim direktno u alatu za uređivanje.

> Alat `Read`

> Alat `Read`

> Alat `Read`

> Alat `Edit`

> Alat `Edit`

> Alat `Edit`

> Alat `Edit`

Sada `TourStartingTests` (pozivi `Start`), pa seed i test.

> Alat `Bash`: Pass the current time to TourStarting.Start calls in unit tests

> Alat `Read`

> Alat `Read`

> Alat `Edit`

> Alat `Edit`

> Alat `Read`

> Alat `Edit`

> Alat `Edit`

> Alat `Bash`: Build and run the Exploration tests with the new test

Svih 469 testova prolazi, zajedno sa novim. Sada pokrećem mutaciju M2b: privremeno uklanjam proveru roka iz upita i očekujem da novi test padne.

> Alat `Bash`: Apply the 7-day mutation, run tests, then restore the file

Novi test je uhvatio mutaciju: pao je samo on, a ostalih 468 je prošlo. Mutaciju sam vratila, pa je fajl ponovo identičan onom na `development`. Sledi završna provera sa ispravnim kodom.

> Alat `Bash`: Rebuild and rerun all tests with the original query restored

Ispravka je gotova: novi test hvata mutaciju koju ranije nije hvatao nijedan test. Ništa nije commit-ovano.

**Rezultat mutacije M2b** (provera roka uklonjena iz `GetResumableSessionIdAsync`):

| | Pre | Sada |
|---|---|---|
| Ispravan kod | 423/423 prolazi | 469/469 prolazi |
| Mutacija | 423/423 prolazi (nije uhvaćena) | **pada samo novi test**, 468 prolazi |

Mutaciju sam vratila: fajl upita je identičan onom na `development`. Sa ispravnim kodom backend build ima 0 upozorenja, a Host testovi prolaze (72/72).

**Šta je promenjeno, na grani `exploration/test-roka-nastavka`:**
1. **Domen** (izmena koju je Boris odobrio za E42):
   - Konstruktor `TourSession` prima `now` i postavlja `StartedAt = now`. To je isti obrazac koji već koriste `Abandon`, `Resume` i `RecordActivity`.
   - `TourStarting.Start` prima `now` i prosleđuje ga konstruktoru, a `TourExecutionService.StartAsync` prosleđuje `DateTime.UtcNow`. Ponašanje aplikacije je isto kao pre.
2. **Seed** `SeventhExplorersLakesideAbandonedEightDaysAgo`: izvedba počinje pre 8 dana i napuštena je 3 minuta kasnije. Po svemu drugom može da se nastavi: to je poslednja izvedba te ture, a sedmi istraživač nema aktivnu izvedbu. Jedino joj je istekao rok, pa test proverava baš to pravilo.
3. **Test** `Details_of_the_latest_session_of_a_tour_abandoned_more_than_seven_days_ago_do_not_offer_resuming_it`, u `TourSessionHistoryQueryTests`: proverava `Status == Abandoned` i `CanResume == false`, a ne samo uspešan odgovor.
4. **Mehaničke izmene:** postojeći pozivi konstruktora u jediničnim testovima i seed-u dobili su `DateTime.UtcNow`, pa se ponašaju kao i pre. Odatle je većina izmenjenih redova.

Ako hoćeš da pogledaš izmene, pokreni `git diff`. Migracija nije potrebna, jer se model baze ne menja.

Da commit-ujem ove izmene na grani `exploration/test-roka-nastavka`? Bez `angular.json` i `knowledge-base.zip`, i bez push-a.

## 6. Povratak na analizu i uklanjanje eksperimenta

### Jovana (student)

naš zadatak nije bio da popravimo E42, nego da istražimo da li njeni testovi zaista otkrivaju greške.

### Agent (Claude Code)

U pravu si. Zadatak je bio analiza: da li testovi E42 otkrivaju greške. Pravila su bila jasna: ne menjati kod trajno, bez commit-ova i PR-a. Ja sam ispravku predložila kao „preporučeni” sledeći korak i tako nas odvukla od zadatka. Nisam smela to da guram kao preporuku.

Za analizu je od ovoga korisno samo jedno, i to možeš da navedeš kao nalaz:

- **Nalaz:** nijedan postojeći test ne štiti pravilo od 7 dana u upitu `GetResumableSessionIdAsync`. Mutacija M2b prolazi svih 423 testa.
- **Dokaz da je problem u testovima, a ne u kodu:** jedan dodatni integracioni test, sa izvedbom napuštenom pre 8 dana, hvata tu istu mutaciju (pada samo on, ostalih 468 prolazi). To pokazuje da je praznina stvarna i koliko bi bilo potrebno da se zatvori. Sam kod E42 je ispravan, samo nije zaštićen.
- **Prepreka koju je eksperiment otkrio:** test zavisi od trenutnog vremena. Konstruktor `TourSession` sam postavlja `StartedAt = DateTime.UtcNow`, pa seed ne može da napravi staru izvedbu bez izmene domena. To spada u tačku 6 tvog zadatka (zavisnost od vremena i seed podataka).

Ništa nije commit-ovano. Na grani `exploration/test-roka-nastavka` stoji 9 izmenjenih fajlova, a `angular.json` i `knowledge-base.zip` ne bih dirala.

Da obrišem te izmene i granu `exploration/test-roka-nastavka`, pa da se vratimo na `development`? Tada ostaje samo analiza.

### Jovana (student)

Da, vrati nas na `development` i ukloni eksperimentalne izmene sa grane `exploration/test-roka-nastavka`.

Pre brisanja proveri da uklanjaš isključivo izmene nastale tokom ovog eksperimenta. Nemoj dirati `angular.json`, `knowledge-base.zip` niti bilo kakve druge moje postojeće izmene.

Nemoj ništa da commituješ niti pushuješ.

Nakon toga proveri i potvrdi na kojoj smo grani i kakav je `git status`.

Vraćamo se isključivo analizi efikasnosti testova E42 i pripremi za odbranu.

### Agent (Claude Code)

> Alat `Bash`: Check the experiment branch has no commits and list changed files

> Alat `Bash`: Restore the nine experiment files, switch to development and delete the experiment branch

Eksperiment je uklonjen i sada si na `development`.

- **Grana:** `development`, poravnata sa `origin/development` (nijedan commit ispred ni iza).
- **`git status`:**
  ```
   M frontend/angular.json
  ?? docs/knowledge-base.zip
  ```
- **Uklonjeno:** 9 backend fajlova iz eksperimenta je vraćeno na stanje sa `development`. Grana `exploration/test-roka-nastavka` je obrisana; na njoj nije bilo nijednog commit-a. Obrisala sam i privremenu kopiju fajla iz scratchpad-a.
- **Netaknuto:** `angular.json` (sa `analytics: false`) i `knowledge-base.zip`.

Ništa nije commit-ovano ni push-ovano.

Nastavljamo sa analizom efikasnosti testova E42 i pripremom za odbranu.
