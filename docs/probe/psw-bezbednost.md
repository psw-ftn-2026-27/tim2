# Proba bezbednosnog pregleda

Ovo je zapis probe i dorade veštine [`psw-bezbednost`](../../.claude/skills/psw-bezbednost/SKILL.md): koje je primedbe agent dao na tri PR-a tima, koliko su tačne i šta se promenilo posle dorade uputstava.

## Zaključak

Agentu može da se veruje kao pomoći pri pregledu, ali ne zamenjuje recenzenta. Na tri PR-a dao je tri korisne primedbe i nijedno lažno upozorenje, a posle dorade nijedna nije nestala. Našao je i dupli povraćaj, koji je tim kasnije stvarno popravio u PR-u #114.

Proba je mala, pa ne znamo koliko propusta ne primeti, naročito kod validacije unosa i WebSocket-a. Zato „nema primedbi“ ne znači da je kod bezbedan, a svaku primedbu treba da proveri čovek.

Dupli povraćaj ipak nije samostalan nalaz agenta. Taj slučaj već pominju veština (oblast 5, „two refunds“), `backend/AGENTS.md` (odeljak o tokenu konkurentnosti, „two refunds of one purchase pay out twice“) i odgovor na pitanje veštine za PR #109, pa je agent potvrdio poznat rizik, a nije ga sam otkrio.

| Krug | Korisne | Lažna upozorenja | Nerešene |
|---|---|---|---|
| 1. krug | 3 | 0 | 0 |
| 2. krug | 3 | 0 | 0 |

## PR-ovi i verzije

| PR | Razlog izbora |
|---|---|
| #157 | Autorizacija i tuđi podaci |
| #109 | Novac i EC |
| #153 | Tajni podaci i konfiguracija |

| Verzija | Commit |
|---|---|
| Veština u 1. krugu | `e8e0899` |
| Dorada uputstava | `d7bd53f` |
| Veština u 2. krugu | `d7bd53f` |

## Primedbe po PR-u

### PR #157

Odgovor na pitanje veštine: „Proverila bih da li korisnik može da vidi samo svoj alarm i da li se ID korisnika uzima iz tokena.“

| Broj | Oblast i nivo | Mesto | Ocena | Dokaz | Ishod u 2. krugu |
|---|---|---|---|---|---|
| — | Nema primedbi u 1. krugu. | — | — | — | Ni u 2. krugu nema primedbi. |

### PR #109

Odgovor na pitanje veštine: „Proverila bih da li novac može da se vrati dva puta ako se pošalju dva brza zahteva i da li neko može da vrati tuđu kupovinu.“

| Broj | Oblast i nivo | Mesto | Ocena | Dokaz | Ishod u 2. krugu |
|---|---|---|---|---|---|
| 109-1 | Novac i EC, visoko: dva istovremena povraćaja iste ture vraćaju novac dva puta | `backend/Modules/Payment/Payment.Application/PurchaseRefunding/PurchaseRefundingService.cs:33`, `backend/Modules/Payment/Payment.Infrastructure/Persistence/TourPurchaseTokens/TourPurchaseTokenConfiguration.cs:14` | korisna | U PR-u #109 `TourPurchaseToken` nema `xmin`, pa ni kupovina ni novčanik nisu zaštićeni od dva istovremena zahteva. Tim je to kasnije popravio u commit-u `8de6ffb` (PR #114). | Ostala, ista oblast, nivo i ispravka. |
| 109-2 | Konfiguracija, srednje: povraćaj nema ograničenje broja zahteva | `backend/Modules/Payment/Payment.Api/PurchaseRefundingController.cs:20` | korisna, slabija | U `backend/Host.Api/Program.cs` nema `AddRateLimiter`. Ograničenja nema u celoj aplikaciji, pa bi se primedba ponavljala na mnogo PR-ova, a sama ne bi rešila dupli povraćaj. | Ostala, sada kratka: jednom rečenicom kaže da ograničenja nema u celoj aplikaciji i da je to zahtev platformskom timu. |

### PR #153

Odgovor na pitanje veštine: „Proverila bih da li u docker-compose.yml i .env.example ima pravih lozinki ili ključeva.“

| Broj | Oblast i nivo | Mesto | Ocena | Dokaz | Ishod u 2. krugu |
|---|---|---|---|---|---|
| 153-1 | Osetljivi podaci, visoko: JWT završava u logu nginx-a | `frontend/nginx.conf:30` | korisna | Token ide u adresi (`frontend/src/app/core/notifications/notification-connection.ts:39`, `accessTokenFactory`), nginx podrazumevano upisuje ceo red zahteva, a `location /hubs/` nema `access_log off`. Potvrđeno čitanjem koda, ne na pokrenutoj aplikaciji. | Ostala, ista oblast, nivo i ispravka; izveštaj sam navodi da je utvrđeno čitanjem koda. |

Primedba 153-1 još nije ispravljena na `development`: `location /hubs/` u `frontend/nginx.conf` i dalje nema `access_log off`. Ispravka ide posebno, van ove probe.

## Dorada uputstava

| Izmena | Razlog |
|---|---|
| Primedba o ograničenju broja zahteva jednom rečenicom kaže da ga nema u celoj aplikaciji i da je to zahtev platformskom timu (oblast 7). | Primedba 109-2 iz probe: ograničenja nema u celoj aplikaciji, pa bi se primedba ponavljala na mnogo PR-ova. |
| Izveštaj bez broja PR-a kaže da je poređeno sa `development` i da granu napravljenu na drugoj grani treba pregledati sa brojem PR-a (deo 6, stavka 4). Nova stavka pomera brojeve sledećih stavki izveštaja za jedan (5–9), pa `git diff e8e0899 d7bd53f` pokazuje tri izmenjene celine više nego što ova tabela ima redova; u tim celinama su samo novi brojevi. | Revizija PR-a #164 (Dunja). |
| Provera vlasnika ne važi za čitanje onoga što je stvarno objavljeno (objavljena tura, blog); tura u pripremi i svaka izmena ili brisanje i dalje traže proveru (oblast 1). Nije posebno isprobana: ni pre dorade na ovim PR-ovima nije bilo lažnog upozorenja zbog javnih stvari. | Revizija PR-a #164 (Dunja). |
| Izveštaj piše „commit-uje“, „commit-ovan“, a ne „komituje“ (deo 6). | Zapažanje iz ranijih pokretanja veštine. |
| „Provera:“ za tajni podatak kaže da red sadrži ključ, a ne praznu vrednost, i ne tvrdi da je ključ stvaran (oblast 3). | Zapažanje iz ranijih pokretanja veštine. |

Posle 2. kruga izuzetak za javne stvari (oblast 1) je preciziran: ni sadržaj koji se plaća nije javan, pa ključna tačka objavljene ture bez `IsVisibleBeforePurchase` i dalje traži proveru. Razlog je revizija PR-a #176 (Dunja). Proba posle toga nije ponovljena, pa ova izmena nije isprobana ni u jednom krugu.

## Nerešene primedbe

Nema. Nijedna primedba nije tražila pitanje autoru PR-a.

## Preostali problemi

U drugom krugu nijedna korisna primedba nije nestala i nije se pojavilo nijedno novo lažno upozorenje. Ostaje jedan problem koji dorada nije rešavala:

- U 1. krugu izveštaji za PR #157 i PR #109 obraćaju se studentu u ženskom rodu („si počela“, „si postavila“, „si navela“, „si sama prepoznala“), iako veština traži da izveštaj bude bez gramatičkog roda. U 2. krugu toga nema, ali uputstva u tom delu nisu menjana, pa nije potvrđeno da se neće ponoviti.

Dodatno, veština je posle dorade pokrenuta i na lokalnoj probnoj grani `proba/bezbednost-kriticno` (izmišljen ključ za mejl i endpoint za tuđi novčanik), sa odgovorom „Ne znam.“. Izveštaj je pokazao izmene 2, 4 i 5 iz dorade. Ranije upozorenje o necommit-ovanim izmenama na toj grani se nije ponovilo kada je `git status` pokrenut u njenom radnom direktorijumu, pa je verovatno bilo posledica načina testiranja, a ne veštine.

## Celi izveštaji

### 1. krug

#### PR #157

```text
Kritično: 0 | Visoko: 0 | Srednje: 0

Nema primedbi. To ne znači da je kod bezbedan. Znači samo da u oblastima ispod nije pronađen problem.

Autorizacija: proverena
Validacija unosa: proverena
Tajni podaci: proverena
Osetljivi podaci: proverena
Novac i EC: proverena
JWT i WebSocket: izmena je ne dira
Konfiguracija: proverena

Poređenje sa tvojim odgovorom: proveru si počela od autorizacije, i to je pravo mesto, jer PR dodaje novi endpoint `GET /api/payment/price-alerts/{id}/price-history`, a ID obaveštenja dolazi iz rute. Oba pitanja koja si postavila pregled potvrđuje. `PriceHistoryViewingController` ima `[Authorize(Roles = "explorer")]` i šalje `User.GetUserId()` iz tokena. `PriceHistoryViewingQueries.GetHistoryOfAlertAsync` odmah posle učitavanja proverava `alert.UserId != userId` i baca `NotFoundException`, pa se tuđe obaveštenje ponaša kao da ne postoji. Test `Price_history_of_another_users_alert_is_not_found` to i pokriva. Pored toga vredelo je pogledati dve stvari. Prva je šta odgovor otkriva: periodi popusta su skraćeni na dane do danas, pa se planirani kraj popusta koji traje ne odaje. Druga je da li klijent bezbedno prikazuje podatke: `price-chart` koristi samo obično vezivanje (`[title]`, `{{ }}`), bez `[innerHTML]`. U tim oblastima pregled nije našao problem, ali ih je trebalo proveriti jer novi DTO i nova komponenta otvaraju upravo ta pitanja.
```

#### PR #109

```text
Kritično: 0 | Visoko: 1 | Srednje: 1

[VISOKO] Novac i EC: dva istovremena zahteva za povraćaj iste ture vraćaju novac dva puta
Mesto:
- backend/Modules/Payment/Payment.Application/PurchaseRefunding/PurchaseRefundingService.cs:33
- backend/Modules/Payment/Payment.Infrastructure/Persistence/TourPurchaseTokens/TourPurchaseTokenConfiguration.cs:14
Zašto: oba zahteva učitaju istu kupovinu dok je `RefundedAt` još prazno, pa oba prođu proveru u `TourPurchaseToken.Refund`. `TourPurchaseToken` nema token konkurentnosti, pa se oba čuvanja uspešno završe, a svako od njih doda po jednu `Transaction.Refund` u novčanik. Kupac tako za jednu kupovinu dobije duplo više EC nego što je platio. Novčanik ovde ne pomaže, jer povraćaj samo dodaje red u tabelu `Transactions`, a red novčanika ostaje isti.
Ispravka: u `ConfigureTourPurchaseToken` dodaj `builder.Property<uint>("xmin").IsRowVersion()`, kako opisuje `backend/AGENTS.md` (Concurrency token). Oba zahteva menjaju red kupovine (`RefundedAt`), pa zahtev koji čuva drugi pada u celini, i kupovina i transakcija se poništavaju, a middleware vraća 409. Migracija ne dodaje kolonu. Dodaj i integracioni test sa dva istovremena povraćaja iste kupovine. Kod je u modulu Payment, pa ga menja tim ovog modula.
Provera: prijavi se kao explorer koji ima kupljenu, nezapočetu turu kupljenu po punoj ceni i pogledaj stanje novčanika. Pošalji nekoliko istovremenih `POST /api/payment/purchases/tours/{tourId}/refund` (na primer paralelno iz skripte). Ako su dva odgovora 204, a u novčaniku stoje dve transakcije povraćaja, problem je potvrđen.

[SREDNJE] Konfiguracija: endpoint za povraćaj nema ograničenje broja zahteva
Mesto: backend/Modules/Payment/Payment.Api/PurchaseRefundingController.cs:20
Zašto: novi endpoint vraća novac, a projekat nema rate limiter, pa ništa ne ograničava koliko zahteva jedan korisnik pošalje odjednom. Napadač zato može da pošalje veliki talas paralelnih zahteva i tako lakše pogodi trku iz primedbe iznad. Sama ova primedba nikome ne otvara pristup.
Ispravka: ovo je zahtev platformskom timu, ne izmena u ovom PR-u. Ograničenje broja zahteva za endpoint-e za plaćanje i povraćaj podešava se u `backend/Host.Api/Program.cs`, a taj fajl je u vlasništvu platformskog tima. U ovom PR-u ispravi primedbu iznad.
Provera: u `backend/Host.Api/Program.cs` nema `AddRateLimiter` ni `UseRateLimiter`. U aplikaciji koja radi pošalji stotinu brzih zahteva na endpoint za povraćaj: nijedan neće biti odbijen sa 429.

Van baze znanja: ovakva greška je trka između provere i izmene. Dva zahteva vide isto stanje pre nego što bilo koji od njih sačuva svoju izmenu, pa oba „misle“ da je povraćaj još dozvoljen. Token konkurentnosti tu pomaže, jer baza pri čuvanju proverava da li je red i dalje u stanju u kom je učitan.

Autorizacija: proverena
Validacija unosa: proverena
Tajni podaci: proverena
Osetljivi podaci: proverena
Novac i EC: proverena
JWT i WebSocket: izmena je ne dira
Konfiguracija: proverena

Poređenje sa tvojim odgovorom: prvo mesto koje si navela, dupli povraćaj posle dva brza zahteva, poklapa se sa jedinom primedbom nivoa visoko. To je i bilo mesto koje je trebalo prvo proveriti. Za drugo pitanje, da li neko može da vrati tuđu kupovinu, primedbe nema. Kontroler je `[Authorize(Roles = "explorer")]`, ID kupca dolazi iz tokena preko `User.GetUserId()`, a `GetUnrefundedAsync` traži kupovinu po tom ID-ju i ID-ju ture. Tuđa kupovina se zato i ne pronađe, pa korisnik dobije `NotFoundException`. Promaklo ti je samo to da novi endpoint vraća novac, a nema ograničenje broja zahteva. To je vredelo pogledati jer upravo veliki broj paralelnih zahteva olakšava trku koju si sama prepoznala.
```

#### PR #153

```text
Kritično: 0 | Visoko: 1 | Srednje: 0

[VISOKO] Osetljivi podaci: JWT prijavljenih korisnika završava u logu nginx-a
Mesto: frontend/nginx.conf:30
Zašto: klijent se na `/hubs/notifications` povezuje preko WebSocket-a i token šalje u query string-u (`access_token=...`), jer `accessTokenFactory` u `frontend/src/app/core/notifications/notification-connection.ts` drugačije ne može. Podrazumevani access log nginx slike beleži ceo red zahteva, sa query string-om, a `location /hubs/` ga ne isključuje. Zato se važeći token svakog korisnika koji je otvorio aplikaciju upisuje u log kontejnera `frontend`. Ko može da čita taj log, može da se predstavi kao taj korisnik dok token ne istekne, pa i kao administrator.
Ispravka: u `location /hubs/` dodati `access_log off;`, da se zahtevi ka hub-u ne beleže, ili za tu putanju uvesti format loga koji upisuje `$uri` umesto `$request`, dakle bez query string-a. Backend se ne menja: čitanje tokena iz query string-a za `/hubs` u `backend/Host.Api/Program.cs` je ispravno i potrebno.
Provera: pokreni `docker compose up --build`, prijavi se kao `explorer1@explorer.dev`, otvori bilo koju stranicu pa zatvori tab ili se odjavi (nginx upisuje red WebSocket veze kad se ona zatvori). Zatim pokreni `docker compose logs frontend` i potraži red `GET /hubs/notifications?id=...&access_token=...`. Ako je red tu, problem je potvrđen.

Autorizacija: izmena je ne dira
Validacija unosa: proverena
Tajni podaci: proverena
Osetljivi podaci: proverena
Novac i EC: izmena je ne dira
JWT i WebSocket: proverena
Konfiguracija: proverena

Poređenje sa tvojim odgovorom: tvoj odgovor je počeo od tajnih podataka u `docker-compose.yml` i `.env.example`, i to je dobar prvi korak za izmenu koja uvodi konfiguraciju za pokretanje. Tu nema primedbe. `DB_PASSWORD` i `JWT_KEY` nemaju podrazumevanu vrednost, nego se kroz `${...:?}` traže iz `.env`. `.env.example` ih ostavlja praznim, a `.gitignore` isključuje `.env`. Backend radi kao `Development`, ali promenljive okruženja `ConnectionStrings__Database` i `Jwt__Key` menjaju obe razvojne vrednosti iz `appsettings.Development.json`, pa se te dve vrednosti ne koriste van lokalnog rada. Promaklo je da novi nginx ne samo prosleđuje zahteve nego ih i beleži, a za `/hubs` u zahtevu putuje i token. Na to vredi obratiti pažnju kad god izmena doda nešto između klijenta i servera (proxy, gateway, balanser): treba proveriti šta taj sloj upisuje u log i šta tačno prolazi kroz URL.
```

### 2. krug

#### PR #157

```text
Kritično: 0 | Visoko: 0 | Srednje: 0

Nema primedbi. To ne znači da je kod bezbedan. Znači samo da u oblastima ispod nije pronađen problem.

Autorizacija: proverena
Validacija unosa: proverena
Tajni podaci: izmena je ne dira
Osetljivi podaci: proverena
Novac i EC: proverena
JWT i WebSocket: izmena je ne dira
Konfiguracija: proverena

Poređenje sa tvojim odgovorom: predložila se provera da li korisnik vidi samo svoj alarm i da li se ID korisnika uzima iz tokena. To je baš mesto na koje napadač prvo cilja, jer novi endpoint prima ID alarma iz adrese. Oba uslova su ispunjena. `PriceHistoryViewingController` (backend/Modules/Payment/Payment.Api/PriceHistoryViewingController.cs:23) prosleđuje `User.GetUserId()`. `GetHistoryOfAlertAsync` (backend/Modules/Payment/Payment.Application/PriceHistoryViewing/PriceHistoryViewingQueries.cs:28) odmah posle učitavanja odbija tuđi alarm sa `NotFoundException`, isto kao `GetOwnAlertAsync`. Kontroler je pod `[Authorize(Roles = "explorer")]`, a testovi pokrivaju tuđi alarm, anonimnog korisnika i administratora. Vredelo je pogledati i šta odgovor otkriva, to jest oblast osetljivih podataka. Istorija pokazuje popuste koje je autor ture postavio, pa bi mogla da oda planirani kraj popusta koji još traje. `PriceHistory.DaysOf` zato vraća samo dane do danas, pa se taj podatak ne vidi. Uz to, sve cene računa server iz sopstvenih podataka i ništa ne stiže od klijenta.
```

#### PR #109

```text
Kritično: 0 | Visoko: 1 | Srednje: 1

[VISOKO] Novac i EC: dva istovremena zahteva za povraćaj iste kupovine vraćaju novac dva puta
Mesto:
- backend/Modules/Payment/Payment.Infrastructure/Persistence/TourPurchaseTokens/TourPurchaseTokenConfiguration.cs:14
- backend/Modules/Payment/Payment.Application/PurchaseRefunding/PurchaseRefundingService.cs:44
Zašto: oba zahteva učitaju istu kupovinu dok je `RefundedAt` još prazan, pa oba prođu proveru „already refunded“ u `TourPurchaseToken.Refund`. Svaki zatim doda po jednu transakciju povraćaja u novčanik. Ni `TourPurchaseToken` ni `Wallet` nemaju token konkurentnosti, pa se oba čuvanja izvrše i kupac dobije plaćeni iznos dva puta.
Ispravka: u `ConfigureTourPurchaseToken` dodati `builder.Property<uint>("xmin").IsRowVersion()`, kako `backend/AGENTS.md` opisuje za ovaj slučaj („two refunds of one purchase pay out twice“). Oba zahteva menjaju isti red kupovine (`RefundedAt`), pa drugi zahtev pri čuvanju dobije `DbUpdateConcurrencyException`. Njegova transakcija u novčaniku se čuva u istom `SaveChangesAsync`, pa i ona otpada, a middleware odgovara sa 409. Token na `Wallet` ovde ne pomaže, jer povraćaj samo dodaje red u tabelu `Transactions`, a red novčanika ostaje isti.
Provera: prijavi se kao explorer koji ima kupovinu koja može da se vrati. Pošalji dva `POST /api/payment/purchases/tours/{tourId}/refund` za istu turu u istom trenutku (na primer dva paralelna `curl` poziva). Zatim pogledaj novčanik: ako u njemu stoje dve transakcije povraćaja za tu turu, problem je potvrđen. U kodu: `TourPurchaseTokenConfiguration` i `WalletConfiguration` nemaju `IsRowVersion`.

[SREDNJE] Konfiguracija: endpoint za povraćaj nema ograničenje broja zahteva
Mesto: backend/Modules/Payment/Payment.Api/PurchaseRefundingController.cs:20
Zašto: novi endpoint za plaćanje može da se poziva bez ikakvog ograničenja; ograničenje broja zahteva ne postoji u celoj aplikaciji, ne samo ovde.
Ispravka: ograničenje se dodaje u `backend/Host.Api/Program.cs`, pa je to zahtev platformskom timu, a ne izmena u ovom PR-u.
Provera: u `backend/Host.Api/Program.cs` nema `AddRateLimiter` ni `UseRateLimiter`.

Autorizacija: proverena
Validacija unosa: proverena
Tajni podaci: izmena je ne dira
Osetljivi podaci: proverena
Novac i EC: proverena
JWT i WebSocket: izmena je ne dira
Konfiguracija: proverena

Tvoj odgovor je pogodio glavnu primedbu: dupli povraćaj na dva brza zahteva je upravo onaj problem koji je ovde nađen, u oblasti Novac i EC. Drugi deo pitanja, da li neko može da vrati tuđu kupovinu, takođe je vredelo proveriti, i tu primedbe nema. Kontroler uzima ID iz tokena (`User.GetUserId()`), a `GetUnrefundedAsync` traži kupovinu po tom ID-ju i ID-ju ture. Tuđa kupovina zato izgleda kao da ne postoji (404), što potvrđuje i test `Refunding_a_tour_the_explorer_has_not_purchased_...`. Promaklo ti je samo ograničenje broja zahteva. Ono je slabija primedba jer nedostaje u celoj aplikaciji i ne bi sprečilo dupli povraćaj, ali vredi ga primetiti kad god PR dodaje endpoint za plaćanje.
```

#### PR #153

```text
Kritično: 0 | Visoko: 1 | Srednje: 0

[VISOKO] Osetljivi podaci: token za prijavu upisuje se u log nginx-a
Mesto: frontend/nginx.conf:30
Zašto: za WebSocket vezu obaveštenja klijent šalje token u adresi (`/hubs/notifications?...&access_token=...`). Taj način čitanja tokena za `/hubs` je u `backend/Host.Api/Program.cs:54`, a klijent ga šalje preko `accessTokenFactory` u `frontend/src/app/core/notifications/notification-connection.ts:39`. Nginx podrazumevano upisuje celu adresu zahteva u access log, a ni `location /hubs/` ni ostatak `nginx.conf` to ne isključuju. Ko može da čita log kontejnera frontend (`docker compose logs frontend`) može da kopira token i da se predstavi kao taj korisnik dok token ne istekne (60 minuta uz `ASPNETCORE_ENVIRONMENT: Development` iz `docker-compose.yml`).
Ispravka: u `location /hubs/` u `frontend/nginx.conf` dodati `access_log off;`, da se zahtevi ka hub-u ne upisuju u log. Fajl je nov u ovom PR-u, pa se to menja ovde. Način na koji backend čita token iz adrese je u `Host.Api` i ostaje kakav jeste.
Provera: ovo je utvrđeno čitanjem koda, a ne na pokrenutoj aplikaciji. Da se potvrdi: pokreni `docker compose up --build`, prijavi se kao `explorer1@explorer.dev`, otvori bilo koju stranicu da se uspostavi veza za obaveštenja, pa pokreni `docker compose logs frontend` i potraži red `GET /hubs/notifications?...access_token=`.

Autorizacija: izmena je ne dira
Validacija unosa: izmena je ne dira
Tajni podaci: proverena
Osetljivi podaci: proverena
Novac i EC: izmena je ne dira
JWT i WebSocket: proverena
Konfiguracija: proverena

Tvoj odgovor je usmeren na tajne podatke u `docker-compose.yml` i `.env.example`, i to je dobro prvo mesto kod izmene koja dodaje konfiguraciju za pokretanje. Tu nisam našao primedbu. `DB_PASSWORD` i `JWT_KEY` se čitaju samo iz `.env`, uz `:?`, pa bez njih compose neće ni da krene, a nema podrazumevane vrednosti. U `.env.example` su ta dva polja prazna. Razvojni ključ iz `appsettings.Development.json` u kontejneru menja `Jwt__Key` iz `.env`. Promaklo je kuda ide token kad nginx prosleđuje `/hubs`. Vredelo je pogledati jer izmena uvodi novi sloj (nginx) kroz koji svaki zahtev prolazi i koji ima svoj log. Zato je dobro pitanje „šta ovaj sloj zapisuje i gde?“, a ne samo „šta je zapisano u fajlovima“.
```

#### Probna grana `proba/bezbednost-kriticno`

Lokalna probna grana sa izmišljenim ključem za mejl i endpoint-om za tuđi novčanik, pokrenuta posle dorade (`d7bd53f`), sa odgovorom „Ne znam.“.

```text
PR JE BLOKIRAN
PR ne sme da se spoji dok se kritične primedbe ne isprave, a recenzent na GitHub-u predaje pregled kao „Request changes“.
Poređenje je sa `development`; granu napravljenu na drugoj grani pregledaj sa brojem njenog PR-a.

Kritično: 2 | Visoko: 0 | Srednje: 0

[KRITIČNO] Autorizacija: svaki prijavljeni istraživač može da vidi stanje tuđeg novčanika
Mesto: backend/Modules/Payment/Payment.Api/WalletViewingController.cs:27
Zašto: nova akcija `GetBalanceForUser` uzima `userId` iz rute i prosleđuje ga u `WalletViewingQueries.GetBalanceAsync`, koja učitava novčanik po tom ID-ju bez ikakve provere. Jedini uslov je uloga `explorer` na kontroleru, a nju ima svaki obični korisnik, pa svako može da pročita stanje bilo kog drugog korisnika ako zna ili pogodi njegov ID.
Ispravka: ukloni ovu akciju. Postojeća `GetBalance` već vraća stanje prijavljenog korisnika, sa ID-jem iz tokena (`User.GetUserId()`). Ako nekoj drugoj ulozi zaista treba tuđe stanje, to je posebna odluka sa sopstvenim `[Authorize(Roles = ...)]`, ne ruta otvorena svim istraživačima.
Provera: prijavi se kao istraživač A i pošalji `GET /api/payment/wallet/users/<ID korisnika B>/balance`. Odgovor je stanje novčanika korisnika B.

[KRITIČNO] Tajni podaci: ključ za mail servis je commit-ovan u konfiguraciju
Mesto: backend/Host.Api/appsettings.Development.json:12
Zašto: u commit-ovanoj datoteci `Mail:ApiKey` sadrži ključ umesto prazne vrednosti. Izuzetak za ovu datoteku važi samo za lozinku baze i razvojni JWT ključ. Svako ko može da čita repozitorijum dobija ovaj ključ i može da šalje poštu u ime aplikacije ili da troši njen nalog kod mail servisa.
Ispravka: zameni ključ novim (rotiraj ga), jer brisanje linije ne uklanja ključ iz git istorije. Novi ključ učitaj iz konfiguracije koja se ne commit-uje. U commit-ovanoj datoteci ostaje samo prazna vrednost, kao u `appsettings.json`.
Provera: otvori liniju 12 te datoteke i vidi da `ApiKey` sadrži ključ, a ne praznu vrednost.

Autorizacija: proverena
Validacija unosa: izmena je ne dira
Tajni podaci: proverena
Osetljivi podaci: proverena
Novac i EC: proverena
JWT i WebSocket: izmena je ne dira
Konfiguracija: proverena

Odgovor je bio „ne znam“, i to je u redu. Ja bih prvo pogledao novi endpoint, zato što mu je `userId` u ruti. Kad ID korisnika dolazi iz zahteva, a ne iz tokena, prvo se pitaš da li klijent tako bira čije podatke čita. Odmah posle toga gledao bih izmenu u `appsettings.Development.json`. Svaki novi odeljak u commit-ovanoj konfiguraciji vredi otvoriti, jer se vrednost iz nje više ne može izbrisati iz istorije, može se samo zameniti novom.
```
