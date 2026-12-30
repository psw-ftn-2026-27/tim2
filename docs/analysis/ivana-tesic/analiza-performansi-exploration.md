# Analiza performansi serverske aplikacije: modul Exploration

**Autor:** Ivana Tešić, uz pomoć agenta Claude Code
**Datum:** 30. 12. 2026.
**Grana koda na kojoj je rađena analiza:** `development` (posle spajanja PR-ova #191–#193)

Dokument beleži razgovor o analizi performansi u četiri koraka: kriterijumi, analiza, detaljna razrada
problema A1 i zaključak. Skripte i SQL upiti korišćeni za merenje nalaze se u folderu
[`skripte/`](skripte/README.md).

Delovi označeni sa „Van baze znanja:" objašnjavaju pojmove koje lekcije iz `docs/knowledge-base/` ne obrađuju.

---

## 1. Kriterijumi za analizu

> **Zahtev:** Želim da sprovedemo analizu performansi serverske aplikacije, sa fokusom na modul
> Exploration. Pre nego što pokrenemo analizu, pomozi mi da razumem koje konkretne kriterijume treba
> posmatrati da bismo identifikovali nepotrebno učitavanje podataka, neefikasne upite nad bazom,
> složene proračune i potencijalne probleme kada broj korisnika i podataka poraste. Objasni mi
> kriterijume uz jednostavne primere, bez previše teorije. Nemoj još pokretati analizu niti menjati kod.

Kriterijumi su grupisani u četiri oblasti. Uz svaki je pitanje koje postavljamo kodu i jednostavan primer.

### 1.1 Nepotrebno učitavanje podataka

**a) Agregat se učitava samo da bi se prikazao.** Upit koji samo prikazuje podatke ne treba ceo agregat sa
svim unutrašnjim entitetima. Dovoljno mu je nekoliko polja koja repozitorijum za čitanje projektuje pravo u DTO.
- Loše: učitati 500 tura sa svim ključnim tačkama, pa od njih uzeti samo naziv i cenu.
- Dobro: `Select(tour => new TourSummaryDto(tour.Id, tour.Name, tour.Price))`. Baza tada vraća samo te kolone.
- Primer iz našeg koda: prva verzija pokrivenosti zona je učitavala sve ture nastale iz zone kao agregate.
  To je ispravljeno posle recenzije.

**b) `AutoInclude` vuče više nego što treba.** U projektu svaka kolekcija unutrašnjih entiteta ima
`AutoInclude`, pa svako učitavanje `Tour` povlači i sve ključne tačke. Za komandu nad jednom turom to je
ispravno. Za upit koji učitava mnogo tura to postaje skupo.

**c) Praćenje promena gde nije potrebno.** Kontekst za svaki učitani agregat čuva kopiju stanja. Upit koji
kroz repozitorijum agregata učita stotine objekata obavlja posao koji nikome ne treba.

Lekcija: `docs/knowledge-base/server/2-arhitektura-modula/3-infrastrukturni-sloj/4-repozitorijumi.md`

### 1.2 Neefikasni upiti nad bazom

Van baze znanja:

**a) Filtriranje u memoriji umesto u bazi.** Ako se `ToListAsync()` pozove pre `Where`, baza vrati sve redove,
a filtriranje radi server.
- Loše: `(await _db.Tours.ToListAsync()).Where(t => t.Status == Published)`.
- Dobro: `await _db.Tours.Where(t => t.Status == Published).ToListAsync()`.
- Na šta paziti: uslov koji EF ne ume da prevede u SQL, na primer poziv sopstvene C# metode, tera
  filtriranje u memoriju.

**b) N+1 upit.** Jedan upit vrati spisak, pa se u petlji za svaki element šalje još jedan upit. Za 100 tura
to je 101 obraćanje bazi umesto jednog.
- Kako se prepoznaje: `await` repozitorijuma unutar `foreach`.

**c) Spisak bez granice.** Upit koji vraća sve redove radi dok ih je malo, a sa 10.000 redova postaje spor. Po
pravilu projekta iz `backend/AGENTS.md`, spisak koji može neograničeno da raste vraća `PageResult<T>`, odnosno stranicu.

**d) Indeksi.** Uslov po koloni bez indeksa, na primer `SearchedAt` u periodu ili `AuthorId`, tera bazu da
pročita celu tabelu. Pri malo podataka se to ne vidi, a pri mnogo je to najčešći uzrok sporog upita.

**e) Više upita tamo gde je dovoljan jedan.** Na primer, posebni `CountAsync`, `SumAsync` i `AverageAsync` nad
istim skupom redova, svaki kao zaseban odlazak u bazu.

### 1.3 Složeni proračuni

Van baze znanja:

**a) Ugnježdene petlje.** Za svaki element jedne liste prolazi se kroz celu drugu listu:
`foreach zona → foreach pretraga`. Sa 100 zona i 10.000 pretraga to je milion poređenja. Grupisanje
(`GroupBy`) ili rečnik (`ToDictionary`) obično svode posao na jedan prolaz.

**b) Ponovljen isti proračun.** Ista vrednost se računa više puta u petlji, na primer `new SearchZone(...)` ili
rastojanje za istu tačku, umesto da se izračuna jednom.

**c) Proračun u memoriji nad podacima koje je mogla da obradi baza.** Brojanje, sabiranje i grupisanje baza
radi brže i šalje manje podataka. Ipak, deo logike se namerno radi u memoriji, kada SQL ne ume da ga izrazi
ili kada pravilo živi u vrednosnom objektu. Primer je pripadnost tačke zoni kroz `SearchZone`. Tada je važno
da je skup redova unapred sužen u bazi.

### 1.4 Problemi pri rastu broja korisnika i podataka

Van baze znanja:

**a) Šta raste sa vremenom.** Za svaki upit pitamo od čega zavisi količina podataka koju čita:
- od jednog korisnika, na primer moje ture;
- od izabranog perioda i oblasti, na primer analitika pretraga;
- od svih podataka u sistemu, na primer sve ture nastale iz zone.

Treći slučaj je rizičan, jer posao raste i kada se ništa ne promeni na strani korisnika.

**b) Tabele koje stalno rastu.** Zapisi pretraga, zabeležene pozicije izvedbi i završene izvedbe se samo dodaju i
nikad ne brišu. Upiti nad njima moraju uvek biti suženi, na primer periodom, oblašću ili korisnikom.

**c) Čest poziv skupog upita.** Upit koji traje 200 ms nije problem kada ga zove jedan autor. Postaje problem
kada ga stotine istraživača zove svakih 10 sekundi, na primer provera stizanja na ključnu tačku tokom izvedbe.

**d) Sinhrono čekanje.** Blokirajući poziv, kao `.Result` ili `.Wait()`, drži nit servera zauzetu, pa server pri
većem opterećenju ostaje bez niti.

Lekcija: `docs/knowledge-base/server/1-aspnet/4-asinhrono-programiranje.md`

### 1.5 Kako proveravamo

Van baze znanja:

- **Čitanjem koda:** za svaki upit pitamo:
  - šta se učitava, agregat ili projekcija;
  - gde se filtrira, u bazi ili u memoriji;
  - da li je spisak ograničen;
  - da li postoji upit ili petlja unutar petlje.
- **Merenjem:** EF Core ispisuje SQL koji šalje bazi i koliko je trajao, pa se vidi koliko upita ide po jednom
  zahtevu. Merenje ima smisla tek nad većim skupom podataka, jer na 10 redova sve izgleda brzo.

---

## 2. Analiza modula Exploration

> **Zahtev:** Pokreni analizu performansi serverske aplikacije u modulu Exploration prema sva četiri
> predložena kriterijuma. Za svaki identifikovani problem navedi: konkretan fajl i metodu; šta uzrokuje
> problem; kakve posledice može imati pri većem broju korisnika i podataka; koliko je problem ozbiljan;
> predlog rešenja i očekivano poboljšanje. Gde je moguće, potkrepi nalaze merenjima. Jasno razdvoji
> izmerene probleme od potencijalnih problema uočenih čitanjem koda. Na kraju izdvoji tri najznačajnija
> problema. Nemoj još menjati postojeći kod.

### 2.1 Postupak merenja

Napravljena je posebna baza `explorer_perf`, kopija šeme bez lokalnih podataka. Backend je pokrenut nad njom na
portu 5079 i sam je primenio migracije. Baza je zatim napunjena skriptom [`skripte/seed.cs`](skripte/seed.cs):
- 20.000 objavljenih tura sa 100.000 ključnih tačaka (300 tura pripada autoru `explorer1`);
- 1.000.000 lokacijskih pretraga u poslednjih godinu dana (40% oko Novog Sada);
- 306.000 izvedbi (1.000 od njih pripada turisti `explorer2`);
- 20.000 recenzija na jednoj turi.

Za svaki zahtev uzeta je medijana od 5 poziva posle jednog zagrevanja. Broj upita ka bazi prebrojan je iz EF
loga. Da bi se izmerilo očekivano poboljšanje, indeksi su dodavani privremeno, samo u mernoj bazi. Na kraju je
merna baza obrisana.

Merilo je jedan korisnik na lokalnom računaru, pa su apsolutni brojevi grubi. Merodavan je odnos pre/posle i
to kako vreme raste sa količinom podataka.

**Rezultati merenja čitanja**, bez dodatnih indeksa ([`skripte/merenje-zahteva.sh`](skripte/merenje-zahteva.sh)):

| Zahtev | Medijana | Odgovor | Upita po zahtevu |
|---|---|---|---|
| spisak objavljenih tura, str. 1 | 15 ms | 4,5 KB | 3 |
| spisak, filter po nazivu | 22 ms | 4,5 KB | 3 |
| ture po lokaciji, 10 km | 105 ms | 0,9 KB | 3 |
| ture po lokaciji, 300 km | 123 ms | 2,9 KB | 3 |
| istaknute ture | 8 ms | 0,3 KB | 1 |
| **moje ture (300 tura)** | **39.941 ms** | 141 KB | 1 |
| statistika ture (5.000 izvedbi) | 103 ms | 1,4 KB | 3 |
| recenzije, str. 1 (20.000) | 30 ms | 2,1 KB | 3 |
| recenzije, str. 50 | 996 ms | 2,1 KB | 3 |
| **recenzije, str. 500** | **9.814 ms** | 2,1 KB | 3 |
| statistika recenzija | 6 ms | 0,2 KB | 2 |
| istorija izvedbi, str. 1 | 220 ms | 1,8 KB | 2 |
| statistika turiste | 463 ms | 0,2 KB | 5 |
| analitika, 5 km, godina | 493 ms | 21 KB | 2 |
| analitika, 20 km, godina | 1.165 ms | 143 KB | 2 |
| **analitika, 300 km, godina** | **2.993 ms** | 451 KB | 2 |
| analitika, 5 km, mesec | 164 ms | 20 KB | 2 |
| detalji zone, godina | 137 ms | 2,6 KB | 2 |

### 2.2 Izmereni problemi

#### A1. „Moje ture" za autora · kritično

- **Gde:** `Exploration.Infrastructure/Persistence/Tours/AuthoredTourReader.cs`, metoda `ReadAsync`
- **Uzrok:** za svaku turu postoje četiri podupita: broj svih izvedbi, završenih, napuštenih i prosečna ocena.
  Tabela `TourSessions` nema indeks po koloni `TourId`, pa svaki podupit čita celu tabelu. Plan izvršavanja je to
  potvrdio: `Seq Scan on "TourSessions" (loops=303)`, oko 306.000 preskočenih redova po turi.
- **Izmereno:** 300 tura i 306.000 izvedbi: **39.941 ms**. U logu piše da je upit trajao samo 4 s, jer EF beleži
  vreme do prvog reda, a ostatak se troši na čitanje redova.
- **Posledica:** vreme raste kao (broj tura autora) × (broj svih izvedbi u sistemu). Svaka nova izvedba bilo koje
  ture usporava stranicu svakom autoru, a već pri ovoj količini zahtev nije upotrebljiv.
- **Predlog:** indeks na `TourSessions(TourId)`, kroz `HasIndex` u `TourSessionConfiguration` i migraciju.
- **Očekivano poboljšanje (izmereno sa privremenim indeksom):** **384 ms**, oko 100 puta brže. Isti indeks ubrzava i
  statistiku ture, sa 103 na 91 ms.

Detaljna razrada je u odeljku 3.

#### A2. Spisak recenzija ture · visoko

- **Gde:** `Exploration.Infrastructure/Persistence/TourReviews/TourReviewReadRepository.cs`, metode `ProjectToDtos`
  i `GetByTourAsync`
- **Uzrok:** redni broj recenzije računa se podupitom koji broji starije recenzije iste ture. Stranicu pravi
  `Skip`/`Take` posle projekcije, a baza tada računa podupit i za sve preskočene redove (`OFFSET`), ne samo za 10
  prikazanih.
- **Izmereno** na 20.000 recenzija:

  | Stranica | Vreme |
  |---|---|
  | 1 | 30 ms |
  | 50 | 996 ms |
  | 500 | **9.814 ms** |

  Indeks `(TourId, CreatedAt, Id)` nije pomogao (10.264 ms).
- **Posledica:** vreme raste linearno sa brojem stranice. Adresu može da otvori svaki prijavljeni korisnik, pa jedan
  zahtev sa `page=2000` zauzme bazu na desetine sekundi. To je lak način da se server optereti.
- **Predlog:** prvo izdvojiti identifikatore recenzija na stranici (`Skip`/`Take`), pa redni broj računati samo za
  njih. Druga mogućnost je da se redni broj čuva u recenziji pri kreiranju.
- **Očekivano poboljšanje:** redni broj se računa 10 puta umesto do 5.000, pa bi vreme bilo blizu vremena prve
  stranice za svaku stranicu. To nije izmereno.

#### A3. Provera dolaska na ključnu tačku · visoko

- **Gde:**
  - `Exploration.Application/TourExecution/TourExecutionService.cs`, `CheckArrivalAsync`
  - `Exploration.Domain/TourSessions/TourSession.cs`, `RecordActivity`
  - `TourSessionConfiguration`: `RecordedPositions` je `ToJson()`
- **Uzrok:** stranica izvedbe šalje proveru na svakih 10 sekundi, a svaka provera dodaje jednu poziciju. Sve pozicije
  su jedna JSON kolona agregata, pa svaka provera učita ceo niz i upiše ga ceo ponovo
  (`UPDATE ... SET "RecordedPositions" = @p0`).
- **Izmereno** ([`skripte/provera-dolaska.sh`](skripte/provera-dolaska.sh)):

  | Pozicija u izvedbi | Trajanje provere |
  |---|---|
  | 0 | 7 ms |
  | 1.000 (oko 2,8 h ture) | 46 ms |
  | 5.000 | 127 ms |
  | 20.000 | **745 ms** |

- **Posledica:** ovo je najčešća komanda u sistemu, jer je šalje svaki aktivni turista na svakih 10 s. Jedna provera
  sporo raste, ali je ukupan posao jedne izvedbe kvadratni. Sa stotinama istovremenih turista baza stalno prepisuje
  sve veće JSON vrednosti.
- **Predlog:** to je izmena domenskog modela, pa traži dizajn i tim koji je vlasnik izvedbe ture. Dve mogućnosti:
  - (a) pozicije u zasebnoj tabeli u koju se samo dodaje, a sesija čuva samo poslednju poziciju, jer joj samo ona
    treba za pređeni put;
  - (b) jeftinije: beležiti poziciju samo kada se turista pomerio više od nekoliko metara.
- **Očekivano poboljšanje:** sa (a) provera ostaje oko 7 ms bez obzira na dužinu ture. Sa (b) rast se usporava, ali
  ne nestaje.

#### A4. Istorija izvedbi i statistika turiste · srednje

- **Gde:** `TourSessionHistoryReader.ReadSessionsAsync` i `TourSessionStatisticsReader.ReadAsync`
- **Uzrok:** jedini indeks po koloni `TouristId` je delimičan i važi samo za aktivne sesije
  (`WHERE "Status" = 'Active'`), pa upiti nad svim sesijama turiste čitaju celu tabelu. Statistika uz to šalje
  5 odvojenih upita, a svaki čita celu tabelu.
- **Izmereno:** istorija **220 ms**, statistika **463 ms** (5 upita).
- **Posledica:** vreme zavisi od broja svih izvedbi u sistemu, ne od broja izvedbi tog turiste.
- **Predlog:** indeks `TourSessions(TouristId, StartedAt)`.
- **Očekivano poboljšanje (izmereno):** istorija **4 ms**, statistika **12 ms**. Spajanje 5 upita u manje posle toga
  nije vredno truda.

#### A5. Analitika lokacijskih pretraga · srednje

- **Gde:** `TourLocationSearchRecordReadRepository.GetLocationSearchAnalyticsAsync` i
  `LocationSearchAnalyticsCalculator`
- **Uzrok:** svi redovi oblasti i perioda prenose se u memoriju, a tamo se grupišu po zonama. Uslov po oblasti je
  haversine formula, koju baza ne može da ubrza indeksom. `SearchArea` traži samo da poluprečnik bude pozitivan, a
  gornje granice nema.
- **Izmereno** (period od godinu dana, osim gde piše drugačije):

  | Zahtev | Vreme | Odgovor |
  |---|---|---|
  | 5 km, mesec dana | 164 ms | 20 KB |
  | 5 km | 493 ms | 21 KB |
  | 20 km | 1.165 ms | 143 KB |
  | 300 km | **2.993 ms** | 451 KB, oko 997.000 redova u memoriji |

  Indeks na `SearchedAt` nije pomogao (480 ms i 3.029 ms), jer je glavni trošak haversine nad svim redovima i prenos
  redova.
- **Posledica:** pretraga se beleži pri svakoj lokacijskoj pretrazi i ništa se ne briše, pa tabela stalno raste. Autor
  koji izabere veliku oblast prenosi u memoriju servera skoro celu tabelu.
- **Predlog:**
  - (a) ograničiti poluprečnik, na primer na 50 km. Ovo je odluka o zahtevu, pa treba pitati;
  - (b) pre haversine formule suziti redove pravougaonikom po širini i dužini, kako već radi `WithKeyPointNearArea`,
    i dodati indeks na koordinate.
- **Očekivano poboljšanje:** (a) ograničava najgori slučaj na oko 1 s. Sa (b) baza ne čita celu tabelu za malu oblast.
  To nije izmereno.

#### A6. Pretraga tura po lokaciji · nisko

- **Gde:** `TourSearchFilters.ByArea` i `ByFirstKeyPoint`, koje koriste `GetPublishedByLocationAsync` i ture u
  omiljenim regionima
- **Uzrok:** haversine formula se računa nad svakom ključnom tačkom svake objavljene ture, i to dva puta: za
  `CountAsync` i za stranicu.
- **Izmereno:** **105–123 ms** pri 100.000 ključnih tačaka.
- **Posledica:** vreme raste linearno sa brojem ključnih tačaka u sistemu, a ovu stranicu otvaraju svi turisti.
- **Predlog:** isti pravougaonik pre haversine formule i indeks na koordinate ključnih tačaka.

### 2.3 Mogući problemi uočeni čitanjem koda (nisu izmereni)

| # | Gde | Uzrok i posledica | Ozbiljnost | Predlog |
|---|---|---|---|---|
| B1 | `PreferredRegionManagementQueries.GetToursInRegionAsync` | N+1: u petlji se za svaku turu sa skrivenom prvom tačkom poziva `HasPurchasedAsync`, do 100 poziva modula Payment po stranici | srednje | jedan poziv za celu stranicu, kao kod `GetActiveDiscountsAsync`. Traži novi član `IPaymentApi`, pa je to dogovor sa timom Payment |
| B2 | `TourStatisticsCalculator.KeyPointStatistics` i `SecondsFromPreviousKeyPoint` | sve izvedbe ture idu u memoriju, a za svaku tačku i svaku izvedbu ponovo se traži poslednja dostignuta tačka (ugnježdene petlje). Pri 5.000 izvedbi to je 91 ms, ali popularna tura sa 100.000 izvedbi ide ka sekundama | nisko-srednje | jednom napraviti rečnik završenih tačaka po izvedbi, ili brojanja prepustiti bazi |
| B3 | `Tours`: nema indeksa po `AuthorId`, niti po `Status`/`PublishedAt` | sada 2 ms na 20.000 tura, ali tabelu čita svaki spisak | nisko | indeksi kada tura bude više stotina hiljada |
| B4 | `TourSearchFilters.ByNameAndDifficulty` | `ToLower().Contains` ne može da koristi indeks, pa svaka pretraga po nazivu čita celu tabelu. Sada 22 ms | nisko | prihvatljivo za sada |
| B5 | `TourSessionRepository.GetLatestByTouristAndTourAsync` (recenzija, nastavak ture) | komanda učitava ceo agregat sesije sa svim pozicijama, iako joj trebaju samo status i procenat | nisko | rešava se zajedno sa A3 |

Sinhrono čekanje (`.Result`, `.Wait()`) nije nađeno nigde u modulu.

### 2.4 Tri najznačajnija problema

1. **A1, „Moje ture":** 40 s i neupotrebljivo, a raste sa svim izvedbama u sistemu. Rešava se jednim indeksom i
   ubrzava oko 100 puta, što je izmereno.
2. **A3, provera dolaska:** najčešća komanda u sistemu, a svaka provera prepisuje sve dužu JSON kolonu
   (7 → 745 ms). Problem je u modelu podataka, pa ga indeks ne rešava.
3. **A2, stranice recenzija:** 10 s za stranicu 500, a adresu može da zloupotrebi svaki prijavljeni korisnik. Rešava se
   premeštanjem `Skip`/`Take` pre računanja rednog broja.

Indeksi iz A1 i A4 traže migraciju u modulu Exploration, a predlozi B1 i A3 traže dogovor sa drugim timom, odnosno dizajn.

---

## 3. Detaljna razrada problema A1: stranica „Moje ture"

> **Zahtev:** Želim da se detaljnije fokusiramo na problem A1, odnosno sporo učitavanje stranice „Moje ture".
> Objasni mi: kako se trenutno izvršava upit i zašto je toliko spor; zašto nedostatak indeksa nad TourId utiče
> na performanse; kako indeks funkcioniše i zašto donosi toliko ubrzanje; kako bi konkretno izgledala izmena u
> našem kodu; da li dodavanje indeksa ima negativne posledice po druge funkcionalnosti; kako bismo proverili da
> optimizacija ne menja ispravnost rezultata. Prikaži mi primer izvršavanja upita pre i posle optimizacije, uz
> rezultate prethodnih merenja. Objasni jednostavno, tako da mogu samostalno da predstavim problem i rešenje na
> odbrani. Nemoj još menjati kod.

Merna baza je za ovaj korak ponovo napravljena sa istim podacima, da bi se dobili stvarni planovi izvršavanja pre
i posle indeksa i da bi se proverilo da su rezultati isti.

**Ukratko:** stranica „Moje ture" za svaku turu broji njene izvedbe tako što pročita celu tabelu izvedbi. Indeks nad
`TourId` omogućava da baza odmah nađe samo izvedbe te ture. Isti zahtev tada traje **0,39 s umesto 24–40 s**, a
rezultat je bajt po bajt isti.

### 3.1 Kako se upit izvršava i zašto je spor

Stranica poziva `GET /api/exploration/tours/mine`. Odgovor sastavlja `AuthoredTourReader.ReadAsync` kao jedan upit.
Za svaku turu autora EF uz red ture dodaje četiri podupita. Ovo je SQL iz loga, skraćeno:

```sql
SELECT t."Id", t."Name", ...,
  (SELECT count(*) FROM exploration."TourSessions" WHERE "TourId" = t."Id"),                          -- sve izvedbe
  (SELECT count(*) FROM exploration."TourSessions" WHERE "TourId" = t."Id" AND "Status" = 'Completed'),
  (SELECT count(*) FROM exploration."TourSessions" WHERE "TourId" = t."Id" AND "Status" = 'Abandoned'),
  (SELECT avg("Rating") FROM exploration."TourReviews" WHERE "TourId" = t."Id")
FROM exploration."Tours" AS t
WHERE t."AuthorId" = @authorId
```

Sam upit je dobro napisan: jedan odlazak u bazu, projekcija u DTO, bez učitavanja agregata. Problem je u tome kako
baza nalazi izvedbe jedne ture.

Kada tabela nema indeks po `TourId`, baza ne zna gde su redovi jedne ture. Zato za svaki podupit čita **celu**
tabelu `TourSessions` i proverava `TourId` u svakom redu.

| | Vrednost |
|---|---|
| Tura autora | 303 |
| Redova u `TourSessions` | oko 306.000 |
| Podupita nad izvedbama po turi | 3 |
| **Ukupno pročitanih redova** | 303 × 3 × 306.000 ≈ **278 miliona** |
| Od toga zaista potrebnih | oko 10.400 |

Baza dakle pročita oko 27.000 puta više redova nego što joj treba.

Četvrti podupit, prosečna ocena, nije spor. Tabela `TourReviews` već ima jedinstveni indeks `(TourId, TouristId)`,
koji čuva pravilo „jedna recenzija po turi". `TourId` je prva kolona tog indeksa, pa baza preko njega odmah nalazi
recenzije ture. Isti oblik podupita je dakle brz tamo gde indeks postoji.

U logu je za ovaj upit pisalo „4 s", iako je zahtev trajao 40 s. EF meri vreme do prvog reda rezultata. Podupiti se
računaju dok baza šalje redove, pa se ostatak vremena u logu ne vidi.

### 3.2 Šta je indeks i zašto toliko ubrzava

Van baze znanja: **indeks** je posebna struktura koju baza čuva uz tabelu. To je sortiran spisak vrednosti jedne
kolone, a uz svaku vrednost stoji gde su redovi sa njom. PostgreSQL ga podrazumevano čuva kao B-stablo.

Najlakše se objašnjava poređenjem sa knjigom:
- **Bez indeksa:** da bi našla sve strane na kojima se pominje „agregat", čitaš celu knjigu od prve do poslednje
  strane. Baza tako radi *Seq Scan*.
- **Sa indeksom:** otvoriš indeks pojmova na kraju knjige, nađeš „agregat" po abecedi i odmah vidiš strane 34, 51 i
  88. Baza tako radi *Index Scan*.

Zašto je razlika ogromna:
- Pretraga kroz B-stablo traje proporcionalno logaritmu broja redova. Za 306.000 redova to je nekoliko koraka, a za
  30 miliona tek koji korak više.
- Posle toga baza čita samo redove te ture, ovde u proseku 34.
- Ceo trošak po turi pada sa „pročitaj 306.000 redova" na „nekoliko koraka kroz stablo + 34 reda".

Kod nas je bilo i više od toga: *Index Only Scan*. Za `count(*)` baza ne mora ni da otvara redove tabele, jer je sve
što joj treba već u indeksu.

### 3.3 Primer izvršavanja pre i posle

Planove je pokazao `EXPLAIN ANALYZE` ([`skripte/planovi-a1.sql`](skripte/planovi-a1.sql)). Upit je pojednostavljen na
jedan podupit po turi, da se plan lakše čita.

**Pre** (bez indeksa):
```
Seq Scan on "Tours" t                           (actual rows=303)
  SubPlan 1
    -> Aggregate                                (loops=303)
       -> Seq Scan on "TourSessions" s          (actual rows=32 loops=303)
            Filter: ("TourId" = t."Id")
            Rows Removed by Filter: 305968
Execution Time: 7916 ms
```
Kako se čita: `loops=303` znači da je baza tabelu izvedbi pročitala celu 303 puta. Svaki put je odbacila 305.968
redova, a zadržala oko 32.

**Posle** (sa indeksom):
```
Seq Scan on "Tours" t                           (actual rows=303)
  SubPlan 1
    -> Aggregate                                (loops=303)
       -> Index Only Scan using ..._TourId on "TourSessions" s   (actual rows=34 loops=303)
            Index Cond: ("TourId" = t."Id")
Execution Time: 4.9 ms
```
Kako se čita: nema više `Rows Removed by Filter`. Baza preko indeksa odmah stiže do izvedbi svake ture.

**Merenja celog zahteva** `GET /tours/mine` (303 ture, oko 306.000 izvedbi):

| | Bez indeksa | Sa indeksom |
|---|---|---|
| Prvo merenje (medijana 5 poziva) | 39.941 ms | 384 ms |
| Ponovljeno merenje (1 poziv) | 23.894 ms | 394 ms |
| Jedan podupit, svih 303 ture (`EXPLAIN`) | 7.917 ms | 4,9 ms |
| Brojanje izvedbi jedne ture | 60 ms | 0,6 ms |

Razlika između 40 s i 24 s bez indeksa potiče od toga koliko je tabele bilo u memoriji. To ne menja zaključak: oko
100 puta brže za ceo zahtev i oko 1.600 puta brže za sam deo sa podupitima.

Ostatak od oko 390 ms otpada na čitanje 303 ture, pretvaranje u JSON i prenos 141 KB.

### 3.4 Kako bi izgledala izmena u kodu

Izmena ima dva dela i obe su unutar modula Exploration.

**1)** U datoteci `backend/Modules/Exploration/Exploration.Infrastructure/Persistence/TourSessions/TourSessionConfiguration.cs`
dodaje se jedna naredba, pored indeksa koji već postoji:

```cs
// The author's tours count their sessions by tour, so the sessions of one tour are found
// without reading the whole table.
builder.HasIndex(session => session.TourId);
```

**2)** Migracija se generiše alatom, ne piše se ručno. Iz foldera `backend/`:

```
dotnet tool run dotnet-ef migrations add AddTourSessionTourIdIndex --project Modules/Exploration/Exploration.Infrastructure --startup-project Host.Api --context ExplorationDbContext --output-dir Persistence/Migrations
```

Alat će napraviti migraciju čiji je glavni deo:

```cs
migrationBuilder.CreateIndex(
    name: "IX_TourSessions_TourId",
    schema: "exploration",
    table: "TourSessions",
    column: "TourId");
```

`Down` briše taj indeks. Backend migraciju primenjuje sam pri pokretanju. `AuthoredTourReader` se ne menja: isti upit,
a baza sama izabere novi put do podataka.

Lekcija: `docs/knowledge-base/server/2-arhitektura-modula/3-infrastrukturni-sloj/3-migracije.md`

### 3.5 Da li indeks ima negativne posledice

Postoji cena, ali je ovde mala.

| Posledica | Izmereno | Ocena |
|---|---|---|
| Svaki novi red izvedbe ažurira i indeks | upis 20.000 izvedbi: 231 ms bez indeksa, 370 ms sa njim, oko 7 µs više po izvedbi | zanemarljivo, jer se izvedba započne jednom po turi |
| Zauzeće diska | indeks 2,8 MB, tabela 53 MB (oko 5%) | malo |
| Pravljenje indeksa pri migraciji kratko blokira upise u tabelu | 264 ms na 306.000 redova | prihvatljivo |
| Provera dolaska svakih 10 s menja izvedbu | menja pozicije i trajanje, ne `TourId`, pa se indeks ne dira | bez uticaja |

Opšte pravilo, van baze znanja: indeks se plaća pri svakom upisu, a isplati se pri čitanju. Isplati se kada se po
koloni često traži, a tabela je velika. Zato se ne stavlja „na svaku kolonu za svaki slučaj". Ovde se po `TourId`
čita na tri mesta: moje ture, statistika ture i napredak izvedbe. Tabela izvedbi uvek raste.

Indeks ne rešava sve. Upiti koji traže po turisti (istorija izvedbi, problem A4) i dalje su spori, jer im treba
indeks po `TouristId`, a to je posebna izmena.

### 3.6 Kako proveravamo da se rezultat nije promenio

Indeks menja samo **put** do podataka, ne i **šta** upit vraća. Isti SQL vraća iste redove. To potvrđujemo na tri načina.

1. **Poređenjem odgovora na istim podacima** ([`skripte/poredjenje-mojih-tura.sh`](skripte/poredjenje-mojih-tura.sh)):
   odgovor `/tours/mine` sa indeksom i bez njega, sortiran po identifikatoru ture. Oba fajla imaju 303 ture i
   7.880 linija, a `cmp` kaže da su **identični**. Proverene su sve vrednosti: broj izvedbi (zbir 10.399), procenat
   završavanja i prosečna ocena.
2. **Postojećim testovima.** Integracioni testovi grupe TourAuthoring proveravaju pokazatelje na stranici
   „Moje ture": broj izvedbi, procenat, ocenu i `null` za nacrt. Posle izmene se pušta ceo `dotnet test`, i moraju
   da prođu bez ijedne izmene testova. Ako bi neki test trebalo menjati, to bi značilo da smo promenili ponašanje,
   a ne samo brzinu.
3. **Provera da su model i migracija usklađeni:** `dotnet ef migrations has-pending-model-changes`. Pored toga, CI
   proverava redosled migracija.

### 3.7 Kratko, za odbranu

> Stranica „Moje ture" za svaku turu broji njene izvedbe. Tabela izvedbi nije imala indeks po turi, pa je baza za
> svaku turu čitala celu tabelu: kod 300 tura i 300.000 izvedbi to je oko 278 miliona pročitanih redova, a zahtev je
> trajao 24–40 sekundi. Dodali smo indeks nad `TourSessions.TourId`, jednu liniju u konfiguraciji i migraciju. Baza
> sada preko indeksa odmah nalazi izvedbe jedne ture, a plan izvršavanja pokazuje *Index Only Scan* umesto
> *Seq Scan*. Zahtev traje 0,39 s. Rezultat je identičan, što smo proverili poređenjem odgovora i postojećim
> testovima. Cena je oko 7 µs više po upisu izvedbe i 2,8 MB prostora.

---

## 4. Napomene

- Analiza nije menjala kod aplikacije. Predložene izmene (indeksi iz A1 i A4, prepravka A2) čekaju posebnu odluku i
  PR. A3 i B1 traže dizajn, odnosno dogovor sa drugim timom.
- Sva merenja rađena su nad privremenom bazom `explorer_perf`, koja je posle merenja obrisana. Kako se merenje
  ponavlja, opisano je u [`skripte/README.md`](skripte/README.md).
