# Analiza bezbednosti aplikacije

Razgovor sa agentom (Claude Code) o bezbednosti kompletne aplikacije: preciziranje analize, nalazi i detaljna razrada. Poruke su prenete u celosti; izostavljene su samo kratke poruke o napretku i deo razgovora koji se ne odnosi na bezbednost.

**Odabrani problem: neograničeno pogađanje lozinke**

- **Problem:** prijava proverava lozinku, ali ne broji neuspele pokušaje. U probi je posle 50 pogrešnih lozinki tačna odmah prošla.
- **Predlog rešenja:** u `IdentityController` uključiti zaključavanje naloga koje ASP.NET Core Identity već ima (podrazumevano 5 minuta posle 5 grešaka).
- **Status:** problem je potvrđen probom, a rešenje nije ugrađeno ni isprobano.

Razrada je u odeljcima 10–12, a skripte kojima su nalazi provereni u direktorijumu [probe](probe/README.md).

> **Ispravka:** u odeljcima 1–3 piše da token važi 6 sati. To je vrednost za produkciju; u režimu `Development`, koji se koristi lokalno i u Dockeru, važi 60 minuta. Ispravka je objašnjena u odeljku 10.

---

## 1. Preciziranje analize

**Student:**

> Želim da sprovedemo analizu bezbednosti kompletne aplikacije u ovom repozitorijumu - zanima me gde su najrealniji bezbednosni rizici u načinu na koji su napisani autentifikacija, autorizacija, rukovanje podacima, konfiguracija i slično.
>
> Pre same analize mi treba tvoja pomoć da preciziramo šta konkretno ima smisla proveriti u ovom projektu da bismo dobili konkretne i relevantne nalaze, a ne opštu teoriju. Predloži fokus oblasti i kriterijume. Daj mi dovoljno jasno i sažeto objašnjenje da razumem, bez preopterećivanja tekstom.

**Agent:**

Pregledao sam ključna mesta u kodu i na osnovu toga suzio fokus. **Tragovi u tabeli su sumnje koje analiza tek treba da potvrdi ili odbaci.**

### Fokus oblasti, po prioritetu

| # | Oblast | Šta proveravamo | Trag iz koda |
|---|---|---|---|
| 1 | **Pristup tuđim podacima** | Može li korisnik da promeni ID u zahtevu i vidi ili izmeni tuđu turu, blog, korpu ili anketu? | Autor i kupac imaju istu ulogu `explorer`, pa uloga ne štiti vlasništvo. Ono mora da se proveri u svakoj operaciji. |
| 2 | **Novac i pravila igre** | Mogu li dva istovremena zahteva dvaput da potroše isti novac, kupon ili poklon karticu? Može li se varati u igrama? | Zaštita od istovremenih izmena (`xmin`) u modulu Payment postoji samo na tokenu kupovine, ne i na novčaniku, kuponu i poklon kartici. |
| 3 | **Ubacivanje skripte (XSS)** | Može li tekst jednog korisnika da se izvrši kao kod kod drugog? | [map.ts:112](../../../frontend/src/app/shared/map/map.ts#L112) prosleđuje naziv ture ili ključne tačke Leaflet-u, koji ga prikazuje kao HTML. Token za prijavu je u `localStorage`, pa bi skripta mogla da ga ukrade. |
| 4 | **Prijava i token** | Pogađanje lozinke, trajanje i opoziv tokena | Prijava ne broji neuspele pokušaje niti zaključava nalog. Token inače traje 6 sati, a odjava ga briše samo u pregledaču. |
| 5 | **Konfiguracija** | Tajne, podrazumevani nalozi, izloženi portovi | [docker-compose.yml](../../../docker-compose.yml) koristi režim `Development`, koji u praznoj bazi pravi administratore sa lozinkom upisanom u kod. Port baze je otvoren i van kontejnera. |
| 6 | **CI i zavisnosti** | Može li PR da dođe do tajni? Ima li paketa sa poznatim ranjivostima? | GitHub workflow-i koriste `ANTHROPIC_API_KEY` i rade nad kodom iz PR-a. |

Otpremanje slika i SQL upite proverio bih samo kratko. Tip slike se određuje iz sadržaja, ime fajla pravi server, a ručno pisan SQL nisam našao.

### Kada nešto ulazi u izveštaj

Nalaz mora da ima:
1. **Mesto:** tačan fajl i liniju.
2. **Scenario:** ko napada, šta šalje i šta dobija.
3. **Proveru:** da zaštita ne postoji negde drugde, npr. u domenu ili bazi.
4. **Predlog:** najmanju ispravku i tim čiji je kod.

**Ozbiljnost:**
- **Visoka:** običan korisnik dolazi do tuđih podataka, novca ili naloga.
- **Srednja:** potrebni su posebni uslovi ili je šteta ograničena.
- **Niska:** dodatno ojačavanje, bez direktnog napada.

Opšte savete bez scenarija izostavljamo. Ono što je prihvatljivo samo u lokalnom razvoju, kao demo lozinka, posebno označavamo.

### Pretpostavka

Rizik bih ocenjivao kao da je aplikacija, ovakva kakva je u Docker Compose-u, **dostupna drugima na mreži**, a napadač ima običan registrovan nalog. Ako će raditi samo lokalno, javi mi: oblast 5 tada gubi na težini, a oblasti 1–3 ostaju najvažnije.

Predlažem svih 6 oblasti ovim redom, bez izmena koda.

---

## 2. Sprovođenje analize i nalazi

**Student:**

> Aplikacija je projekat i stoga će raditi samo lokalno, ali hipotetički bi bilo dobro pokriti i šta bi bilo za širi razvoj. Mislim da je dobro da prođemo kroz analizu svih 6 stvari da malo jasnije i ja shvatim o čemu se radi. Uz analizu dobro bi bilo i da pored identifikovanih problema daš neke predloge rešenja. Nakon što pokrijemo sve, možda ću te pitati za još detaljniju diskusiju o nečemu što mi deluje kao zanimljiv aspekt.

**Agent:**

Arhitektura je ovde dobar temelj: tuđi podaci su dobro zaštićeni. Najozbiljnija su dva nalaza: **novčanik može da ode u minus** i **naziv ture može da izvrši kod kod drugog korisnika**. Oba važe i lokalno, jer su greške u kodu, a ne u okruženju.

| Nalaz | Lokalno | Na internetu | Potvrda |
|---|---|---|---|
| Novčanik u minusu | Srednje | **Visoko** | probano |
| XSS preko mape | Srednje | **Visoko** | probano |
| Neograničeno pogađanje lozinke | Nisko | **Visoko** | probano |
| Docker sa demo administratorima | Prihvatljivo | **Visoko** | iz koda |
| Token se ne može opozvati | Nisko | Srednje | iz koda |
| Neograničeni unosi i otpremanje | Nisko | Srednje | iz koda |
| CI tajne | Nisko | Nisko/srednje | iz koda |

### 1. Pristup tuđim podacima: dobro
Pregledao sam akcije koje primaju ID u modulima Exploration, Social, Notifications i Payment i nisam našao pristup tuđim podacima. ID korisnika se čita iz tokena, a vlasništvo se proverava u servisu, domenu ili upitu. Za tuđi resurs se vraća 404, pa se ne otkriva ni da postoji.

**Sitnica:** napredak potrage za blagom vraća naziv i opis i dok je potraga nacrt. Za to treba znati njen nasumični ID, pa je rizik mali. **Rešenje:** vratiti 404 za nacrt, kao što rang lista već radi.

### 2. Novac: novčanik može u minus
Van baze znanja: *trka* (race condition) nastaje kad dva zahteva istovremeno pročitaju isto stanje, oba zaključe da ima dovoljno novca i oba potroše.

**Proba:** sa stanjem od 170 EC poslao sam 10 istovremenih kupovina poklon kartice od 170 EC. U 4 od 5 pokušaja prošlo je više kupovina, a stanje je palo **i do −680 EC**. Tako dva naloga mogu da „naprave“ novac, jer kartice ostaju kod primaoca.

**Rešenje:** upisivati stanje u sam `Wallet` i dodati mu `xmin`, koji projekat već koristi za povraćaj. Sam `xmin` nije dovoljan: kupovina sada samo dodaje transakciju, a red novčanika se ne menja, pa nema šta da se uporedi. Isti token treba dodati i na `GiftCard`.

**Ispravka ranijeg traga:** kupon nije problem, jer po dizajnu može da se koristi više puta. U igrama nisam našao ozbiljnu rupu: tačni odgovori i neotkrivene lokacije se ne šalju igraču.

### 3. XSS: naziv ture kao kod
Van baze znanja: *XSS* znači da se tekst jednog korisnika izvrši kao kod u pregledaču drugog.

**Problem:** [map.ts:112](../../../frontend/src/app/shared/map/map.ts#L112) predaje naziv Leaflet-u, koji ga ubacuje kao HTML. Angular tu ne štiti, jer Leaflet crta mimo njega.

**Napad:** autor objavi turu čiji naziv sadrži HTML sa skriptom. Kad drugi korisnik pređe mišem preko pina, skripta može da pročita njegov token. U simuliranom pregledaču, sa istim Leaflet-om, skripta je pročitala probni token.

**Rešenje:** proslediti element sa `textContent`, kao što `labeledPin` u istom fajlu već radi. To je izmena od par linija, a u probi je sprečila napad. Prikaz opisa bloga je dobro zaštićen.

### 4. Prijava i token
- **Pogađanje lozinke:** posle 50 pogrešnih pokušaja nalog nije zaključan. **Rešenje:** u `IdentityController` uključiti brojanje i zaključavanje koje ASP.NET Identity već ima.
- **Opoziv tokena:** ukraden token važi do 6 sati, i posle odjave. **Rešenje za širu upotrebu:** kraće trajanje uz token za obnavljanje.
- **Token u logovima:** veza za obaveštenja nosi token u adresi, pa on može da završi u nginx logu. **Rešenje:** isključiti log za `/hubs/`.

### 5. Konfiguracija
Tajne su dobro rešene: `.env` nije u gitu, a Docker neće da krene bez lozinke i ključa.

Za javno postavljanje treba:
- režim `Production`, jer `Development` u praznoj bazi pravi administratore sa javno poznatom lozinkom
- HTTPS
- port baze zatvoren, ili vezan za `127.0.0.1` (korisno i lokalno)
- poseban korisnik baze umesto `postgres`
- CSP zaglavlje, kao druga linija odbrane od XSS-a
- ograničenje dužine teksta (npr. komentara) i broja otpremljenih slika

### 6. CI i zavisnosti
- **CI:** član tima sa pravom upisa može u svojoj grani da izmeni workflow i pročita `ANTHROPIC_API_KEY`, ili da oslabi provere sopstvenog PR-a. **Rešenje:** obavezan pregled izmena u `.github/` i limit potrošnje na ključu. Pošto se workflow iz PR-a izvršava pre pregleda, ključ stvarno štiti tek GitHub Environment sa odobrenjem.
- **NuGet:** nema poznatih ranjivosti u `Host.Api` i njegovim zavisnostima.
- **npm:** dva upozorenja visokog nivoa. Ono za `@angular/router` se odnosi na renderovanje na serveru, koje ne koristite. `zod` dolazi preko Angular paketa i nisam našao put napada. Dovoljno je redovno ažuriranje.

### Redosled ispravki
1. XSS na mapi: najmanja izmena, velika korist.
2. Novčanik: traži migraciju i dogovor sa timom za Payment.
3. Zaključavanje naloga: platformski tim.
4. Ostalo tek ako aplikacija ide van lokalnog računara.

Probe sam radio u privremenoj kopiji sa posebnim bazama i sve sam obrisao; kod projekta nije menjan. Za detaljniju priču najzanimljiviji su mi novčanik i XSS, jer pokazuju kako ispravan kod postane ranjiv zbog istovremenosti ili tuđe biblioteke.

---

## 3. XSS preko mape

**Student:**

> Objasni XSS
> Detaljno, od naziva ture do ukradenog tokena, i kako se to sprečava

**Agent:**

Van baze znanja: XSS (cross-site scripting) nastaje kad aplikacija **tekst korisnika** ubaci u stranicu kao **HTML**. Pregledač ne zna ko je napisao taj HTML, pa ga izvršava kao da ga je napisao vaš tim.

### Put napada, korak po korak

**1. Napadač pravi turu.** Umesto običnog naziva unosi:
```html
Kalemegdan <img src=x onerror="alert('XSS')">
```
Slika `x` ne postoji, pa pregledač pokreće kod iz `onerror`. Ovde je to bezazlen `alert`.

**2. Backend čuva naziv.** [Tour.cs:41](../../../backend/Modules/Exploration/Exploration.Domain/Tours/Tour.cs#L41) proverava samo da naziv nije prazan, a baza da nema više od 200 karaktera. To nije greška: za backend je ovo običan tekst.

**3. Žrtva otvara pretragu tura na mapi.** [map-search.ts:139](../../../frontend/src/app/modules/exploration/tour-browsing/map-search/map-search.ts#L139) prosleđuje `tour.name` komponenti mape. I dalje je to samo tekst.

**4. Tekst postaje kod.** [map.ts:112](../../../frontend/src/app/shared/map/map.ts#L112) poziva:
```ts
pin.bindTooltip(location.name);
```
Kad žrtva pređe mišem preko pina, Leaflet interno radi:
```js
if (typeof content === 'string') {
  node.innerHTML = content;   // tekst se čita kao HTML
} else {
  node.appendChild(content);  // gotov element se samo doda
}
```

**5. Kod čita token.** Skripta radi unutar vaše stranice, pa ima pristup svemu što i Angular. Token je u `localStorage` pod ključem `explorer.token` ([auth.ts:113](../../../frontend/src/app/core/auth/auth.ts#L113)), pa ga čita jednom linijom i može da ga pošalje napadaču.

**6. Napadač postaje žrtva.** Sa tim tokenom šalje zahteve u njeno ime do 6 sati. Ako je žrtva administrator, može, na primer, da uplaćuje novac u novčanike.

Isti put postoji za nazive ključnih tačaka na [detaljima ture](../../../frontend/src/app/modules/exploration/tour-browsing/tour-details/tour-details.ts#L86) i u [aktivnoj turi](../../../frontend/src/app/modules/exploration/tour-execution/active-tour/active-tour.ts#L60).

### Zašto Angular nije pomogao

Kad napišeš `{{ tour.name }}`, Angular uvek prikazuje tekst, pa bi se `<img ...>` samo ispisao. Leaflet crta mapu **mimo Angular šablona**, pa ta zaštita tu ne važi.

Zato na listi tura isti naziv izgleda čudno, ali je bezopasan, a na mapi se izvršava.

### Kako se sprečava

**Glavna ispravka** je da Leaflet dobije element umesto stringa:
```ts
// textContent, not HTML, so a name is always shown as plain text.
function plainText(text: string): HTMLElement {
  const element = document.createElement('span');
  element.textContent = text;
  return element;
}

pin.bindTooltip(plainText(location.name));
```
`textContent` nikad ne tumači HTML, pa korisnik vidi naziv tačno kako je napisan. Funkcija `labeledPin` u istom fajlu [već to radi](../../../frontend/src/app/shared/map/map.ts#L45) za oznake na pinovima.

Istu izmenu treba uraditi i na [map.ts:201](../../../frontend/src/app/shared/map/map.ts#L201), gde se prikazuje izabrana lokacija. Pošto sve stranice koriste ovu komponentu, dve izmene pokrivaju celu aplikaciju. Fajl je u `shared`, pa je u nadležnosti platformskog tima.

**Dodatni slojevi**, ako aplikacija ide na internet:
- **CSP zaglavlje** kaže pregledaču koje skripte sme da pokrene. Stroga politika bi blokirala `onerror`, čak i da ispravka negde nedostaje.
- **Token u `HttpOnly` kolačiću** skripta ne može da pročita. I dalje bi mogla da šalje zahteve dok je stranica otvorena, a kolačići traže i zaštitu od CSRF napada, pa je to veća promena.

**Šta nije dobro rešenje:** zabrana znakova `<` i `>` u nazivu na backendu. Odbila bi ispravne nazive kao „Ture < 5 km“, a stari podaci bi ostali opasni. Isti tekst je bezbedan na jednom mestu, a opasan na drugom, pa se zaštita stavlja **tamo gde se prikazuje**.

### Pravilo za pamćenje

> Kad god biblioteci van Angular šablona daješ tekst korisnika, proveri da li ga tretira kao tekst ili kao HTML.

U code review-u traži `innerHTML`, `bypassSecurityTrust...`, `bindTooltip` i `bindPopup`.

**Koliko je ovo provereno:** u simuliranom pregledaču, sa Leaflet-om iz projekta, string je napravio pravu `<img>` oznaku i njen kod je pročitao probni token. Događaj greške slike sam tu pokrenuo ručno. Sa `textContent` oznaka nije nastala. Ceo put kroz pokrenutu aplikaciju nisam probao.

---

## 4. Trka na novčaniku

**Student:**

> Objasni trku

**Agent:**

Van baze znanja: *trka* (race condition) je greška kod koje svaki zahtev sam za sebe radi ispravno, ali je rezultat pogrešan kad se dva zahteva **preklope u vremenu**.

### Gde je problem

Kupovina poklon kartice u [GiftCardGiftingService.cs](../../../backend/Modules/Payment/Payment.Application/GiftCardGifting/GiftCardGiftingService.cs#L41) ima tri koraka:

1. **Pročitaj** novčanik iz baze.
2. **Proveri** da li ima dovoljno novca ([Wallet.cs:118](../../../backend/Modules/Payment/Payment.Domain/Wallets/Wallet.cs#L118)).
3. **Upiši** novu transakciju.

Provera je ispravna, ali važi samo za stanje iz koraka 1. Do koraka 3 neko drugi može da potroši isti novac.

### Šta se dešava sa dva zahteva

Na računu je 170 EC, a stižu dve kupovine od po 170 EC:

| Vreme | Zahtev A | Zahtev B | Stanje u bazi |
|---|---|---|---|
| 1 | čita: 170 | | 170 |
| 2 | | čita: 170 | 170 |
| 3 | 170 ≥ 170, može | | 170 |
| 4 | | 170 ≥ 170, može | 170 |
| 5 | upisuje −170 | | 0 |
| 6 | | upisuje −170 | **−170** |

Zahtev B odlučuje na osnovu **zastarelog podatka**. Svaki zahtev ima svoj `DbContext` i svoju kopiju novčanika u memoriji, pa ne vidi šta radi onaj drugi.

U probi sam poslao 10 istovremenih zahteva. Broj prihvaćenih po pokušaju bio je 2, 2, 3, 1 i 5, jer ishod zavisi od tajminga. Zato se ovakva greška teško primeti ručnim testiranjem.

**Kako se zloupotrebljava:** napadač skriptom pošalje više zahteva odjednom i kupi kartice za svoj drugi nalog. Prvi nalog ode u minus, a drugi ima kartice koje može da potroši.

### Zašto postojeće zaštite ne pomažu

- **Pravilo u domenu** vidi samo novčanik učitan u memoriju.
- **Transakcija u bazi** (`SaveChangesAsync`) garantuje da se upiše sve ili ništa. Ne garantuje da je pročitano stanje i dalje tačno.
- **Jedinstveni indeks** sprečava dve kupovine iste ture, ali dve različite poklon kartice su za bazu sasvim ispravne.

### Rešenje: optimistička konkurentnost

Ideja je: „Sačuvaj samo ako se red nije promenio otkad sam ga pročitao.“

PostgreSQL svakom redu vodi skrivenu oznaku `xmin`, koja se menja pri svakoj izmeni. EF je zapamti pri čitanju i proveri pri upisu:

```sql
UPDATE "Wallets" SET "Balance" = 0
WHERE "Id" = ... AND xmin = <pročitana vrednost>
```

Ako je zahtev A već promenio red, B ne nalazi nijedan red sa starom oznakom. EF tada prijavljuje grešku, a [middleware](../../../backend/Host.Api/ExceptionHandlingMiddleware.cs#L34) je već pretvara u odgovor 409. Pošto se sve čuva zajedno, ne upisuje se ni kartica.

Projekat ovaj obrazac već koristi za [povraćaj novca](../../../backend/Modules/Payment/Payment.Infrastructure/Persistence/TourPurchaseTokens/TourPurchaseTokenConfiguration.cs#L25).

#### Zamka: sam `xmin` nije dovoljan

Stanje se sada računa kao zbir transakcija. Kupovina zato **dodaje red u `Transactions`**, a red u `Wallets` ostaje isti. Nema `UPDATE` naredbe, pa nema ni provere.

Zato novčanik treba da čuva i svoje stanje:

```csharp
public int Balance { get; private set; }

public void PayGiftCard(Guid giftCardId, int amount)
{
    if (Balance < amount)
    {
        throw new DomainException("There is not enough EC in the wallet for this gift card.");
    }
    AddTransaction(new Transaction(giftCardId, "Gift card", -amount));
}

private void AddTransaction(Transaction transaction)
{
    _transactions.Add(transaction);
    Balance += transaction.Amount;
}
```

A u `WalletConfiguration`:
```csharp
builder.Property<uint>("xmin").IsRowVersion();
```

Uz to treba:
- **uplate, kupovine i povraćaji** da idu kroz `AddTransaction`, a otkazivanje uplate da smanji `Balance`
- **migracija** da za postojeće novčanike izračuna stanje iz neotkazanih transakcija
- **test** da pošalje više kupovina istovremeno i proveri da stanje nikad nije ispod nule

**Cena rešenja:** stanje postoji na dva mesta, pa mora uvek da se menja zajedno sa transakcijom. Ponekad će i ispravan zahtev dobiti 409, na primer kad uplata stigne tokom kupovine; tada se samo ponovi.

### Druge mogućnosti

- **Zaključavanje reda** (`SELECT ... FOR UPDATE`): B čeka dok A ne završi. Dobro je kad su sudari česti, ali traži ručni SQL i transakciju.
- **`CHECK (Balance >= 0)` u bazi:** dobra dodatna zaštita, ali tek kad se stanje čuva u koloni.
- **`lock` u C#:** ne preporučujem, jer ne važi između više pokrenutih kopija aplikacije.

Za vaš projekat biram `xmin`, jer ga tim već poznaje, a 409 je već podržan.

### Pravilo za pamćenje

> Kad kod radi „pročitaj → proveri → upiši“, pitaj se: šta ako između provere i upisa neko drugi uradi isto?

**Šta je provereno:** trka je potvrđena probom nad pravim PostgreSQL-om. Rešenje nisam pokretao; zasniva se na tome kako EF radi i na obrascu koji projekat već koristi.

---

## 5. Zaključavanje kao drugo rešenje

**Student:**

> kako bi radilo ako je u pitanju zaključavanje? to je prvo što je meni palo na pamet

**Agent:**

Radilo bi, i tvoja prva ideja je sasvim legitimna. To je **pesimističko zaključavanje**: umesto da sudar otkriješ na kraju, sprečiš ga na početku.

Van baze znanja: transakcija zaključa red novčanika pre čitanja stanja. Svaka druga transakcija koja traži isti katanac **čeka** dok se prva ne završi.

| Vreme | Zahtev A | Zahtev B | Stanje |
|---|---|---|---|
| 1 | zaključava novčanik | | 170 |
| 2 | čita: 170, može | traži katanac, **čeka** | 170 |
| 3 | upisuje −170, završava | čeka | 0 |
| 4 | | dobija katanac, čita: **0** | 0 |
| 5 | | nema dovoljno, odbijen | **0** |

B sada odlučuje na osnovu svežeg stanja i dobija običnu poruku „nema dovoljno novca“, a ne 409.

### Kako bi izgledalo u kodu

Skica, nije isprobana:

```csharp
await using var transaction = await dbContext.Database.BeginTransactionAsync();

// 1. Zaključaj red; drugi zahtev ovde čeka.
await dbContext.Database.ExecuteSqlAsync(
    $"""SELECT 1 FROM payment."Wallets" WHERE "UserId" = {userId} FOR UPDATE""");

// 2. Tek sada pročitaj novčanik i njegove transakcije.
var wallet = await dbContext.Wallets.SingleAsync(w => w.UserId == userId);

// 3. Proveri i upiši.
wallet.PayGiftCard(giftCardId, amount);
await dbContext.SaveChangesAsync();

// 4. Potvrda transakcije otpušta katanac.
await transaction.CommitAsync();
```

### Na šta treba paziti

- **Redosled:** prvo katanac, pa čitanje, kao **dve odvojene naredbe**. Ako jedna naredba i zaključava novčanik i čita njegove transakcije, posle čekanja može da vidi staru listu transakcija, pa se trka vraća.
- **Svi moraju da zaključavaju:** kupovina ture, poklon kartica i otkazivanje uplate. `FOR UPDATE` ne zaustavlja kod koji samo pročita stanje bez katanca i doda transakciju.
- **Kratko držanje:** dok je red zaključan, drugi čekaju i zauzimaju konekcije. Zato se obaveštenja šalju tek posle `CommitAsync`.
- **Deadlock:** ako A drži novčanik 1 i čeka 2, a B obrnuto, nijedan ne može dalje. PostgreSQL tada prekida jednog. Ovde je rizik mali, jer ove operacije menjaju po jedan novčanik.

### Poređenje

| | Zaključavanje | `xmin` |
|---|---|---|
| Kod sudara | drugi čeka | drugi dobija 409 |
| Čuvanje stanja u novčaniku | **nije potrebno** | potrebno, uz migraciju |
| Ručni SQL i eksplicitna transakcija | potrebni | nisu |
| Ako zaboraviš zaštitu na jednom mestu | trka se tiho vraća | EF sam proverava kad se red menja |
| Najbolje kad su sudari | česti | retki |

### Šta bih izabrao

Zaključavanje ovde ima jednu stvarnu prednost: **radi sa postojećim zbirom transakcija**, bez nove kolone i migracije.

Ipak bih za ovaj projekat ostao pri `xmin`. Sudari na ličnom novčaniku su retki, obrazac već postoji u kodu, a `IUnitOfWork` ima samo `SaveChangesAsync`. Zaključavanje bi uvelo ručni SQL i novi način rada sa transakcijama, što bi po pravilima projekta prvo trebalo dogovoriti.

Da je u pitanju nešto što mnogi menjaju istovremeno, kao poslednjih nekoliko mesta na popularnoj turi, zaključavanje bi bilo jači kandidat: korisnici bi kratko sačekali umesto da stalno dobijaju 409.

---

## 6. `CHECK` u bazi

**Student:**

> a šta radi onaj check u bazi?

**Agent:**

Van baze znanja: `CHECK` je pravilo koje baza proverava pri **svakom upisu ili izmeni reda**. Ako red krši pravilo, baza odbija naredbu, a transakcija ne može da se potvrdi.

```sql
ALTER TABLE payment."Wallets"
ADD CONSTRAINT "CK_Wallets_Balance" CHECK ("Balance" >= 0);
```

To je poslednja linija odbrane: važi i ako aplikacija ima grešku ili neko menja podatke ručno.

### Zašto sada ne može da se doda

`CHECK` vidi samo **red koji se upisuje**, a ne i druge redove ili tabele. Kod vas je stanje zbir redova u `Transactions`, pa nema jedne vrednosti koju bi proverio. Zato prvo treba kolona `Balance` u novčaniku.

### Zamka: sam ne zaustavlja trku

Na računu je 170, a stižu dve kupovine od po 170. EF upisuje **već izračunatu vrednost**:

| Zahtev | Računa u memoriji | Šalje bazi | `CHECK` |
|---|---|---|---|
| A | 170 − 170 = 0 | `SET "Balance" = 0` | prolazi |
| B | 170 − 170 = 0 | `SET "Balance" = 0` | **prolazi** |

Obe kupovine uspevaju. U koloni piše 0, a transakcije kažu −170. Baza vidi ispravnu nulu i ne zna da je B računao sa starim stanjem.

`CHECK` bi zaustavio trku kad bi oduzimanje radila **sama baza**:

```sql
UPDATE payment."Wallets" SET "Balance" = "Balance" - 170 WHERE "UserId" = ...
```

Tada B čeka da A završi, baza računa 0 − 170 = −170 i `CHECK` ga odbija. Ali tako pravilo o novcu izlazi iz domena i prelazi u SQL, što se ne uklapa u vašu arhitekturu.

### Kako se uklapa sa ostalim

| Zaštita | Na koje pitanje odgovara |
|---|---|
| Provera u domenu | Ima li dovoljno novca, prema učitanom stanju? |
| `xmin` ili zaključavanje | Da li je učitano stanje još uvek tačno? |
| `CHECK` | Da li je vrednost koja se upisuje uopšte dozvoljena? |

Dakle, **`xmin` rešava trku, a `CHECK` je dodatno osiguranje** za greške koje promaknu, na primer ako neko napiše novu metodu i zaboravi proveru stanja.

Dve praktične stvari:
- **Postojeći podaci:** ako je neki novčanik već u minusu, dodavanje pravila neće uspeti dok se on ne ispravi.
- **Poruka korisniku:** vaš middleware ne obrađuje posebno ovu grešku, pa bi korisnik dobio opšti odgovor 500. To je prihvatljivo, jer do nje ne bi trebalo da dođe u normalnom radu.

Za ovaj projekat bih uradio `xmin` kao glavno rešenje, a `CHECK` dodao u istoj migraciji, jer je to samo jedna linija konfiguracije.

---

## 7. Kako radi `xmin`

**Student:**

> šta tačno uradi to xmin?

**Agent:**

Sam `xmin` ne radi ništa aktivno: on je samo **oznaka verzije reda**. Zaštita nastaje kad EF uporedi oznaku koju je pročitao sa onom koja je sada u bazi.

Van baze znanja: PostgreSQL pri izmeni ne prepisuje red, već pravi njegovu **novu verziju**. U skrivenu kolonu `xmin` upisuje broj transakcije koja je tu verziju napravila. Zato svaka sačuvana izmena reda donosi novi `xmin`.

Možeš i da ga vidiš, ali moraš izričito da ga tražiš, jer ga `SELECT *` ne prikazuje:

```sql
SELECT xmin, * FROM payment."TourPurchaseTokens";
```

### Šta radi EF

Linija `builder.Property<uint>("xmin").IsRowVersion()` kaže EF-u da ovu kolonu koristi kao oznaku verzije. Primer sa novčanikom, kad bi imao kolonu `Balance`:

**1. Pri čitanju** EF uz podatke zapamti i oznaku:
```
Balance = 170, xmin = 500
```

**2. Pri čuvanju** dodaje je u uslov:
```sql
UPDATE ... SET "Balance" = 0
WHERE "Id" = ... AND xmin = 500
```

**3. Zatim gleda koliko je redova izmenjeno:**
- **1 red:** niko ga nije menjao u međuvremenu, sve je u redu.
- **0 redova:** oznaka više nije 500, pa EF baca `DbUpdateConcurrencyException`, a middleware vraća 409.

### Dva zahteva istovremeno

| Korak | Zahtev A | Zahtev B | Red u bazi |
|---|---|---|---|
| 1 | čita 170, `xmin` 500 | čita 170, `xmin` 500 | 170, `xmin` 500 |
| 2 | `UPDATE ... xmin = 500` → 1 red | | 0, `xmin` **501** |
| 3 | | `UPDATE ... xmin = 500` → **0 redova** | 0, `xmin` 501 |
| 4 | uspeh | 409, ništa nije sačuvano | 0 |

Ako oba `UPDATE`-a stignu baš u istom trenutku, baza ih ipak izvršava jedan po jedan: B kratko čeka A, pa ponovo proverava uslov nad novom verzijom i ne nalazi red.

Razlika u odnosu na `FOR UPDATE` je **kada** se čeka. Ovde se red zaključava tek pri upisu, a kod `FOR UPDATE` još pre čitanja.

### Šta `xmin` ne radi

- **Ne prati druge tabele.** Nova transakcija u `Transactions` ne menja `xmin` novčanika. Zato vam je potrebna kolona `Balance`: ona izaziva izmenu samog reda u `Wallets`.
- **Ne zna šta se promenilo.** I bezazlena izmena istog reda daje novu oznaku, pa ponekad i ispravan zahtev dobije 409.
- **Ne pokušava ponovo.** Korisnik ili aplikacija mora ponovo da pošalje zahtev.

Slično je kao kad dvoje uređuju isti dokument: pri čuvanju se proveri da li je to još uvek verzija koju si otvorio. Ako nije, moraš prvo da učitaš novu.

---

## 8. Da li `xmin` sprečava duplu transakciju

**Student:**

> u suštini, osigurava na nivou same baze da se transakcija neće izvršiti duplo?

**Agent:**

Skoro, uz dve ispravke.

**1. Ne sprečava duplu transakciju, već upis na osnovu zastarelog stanja.** `xmin` ne zna da li su dva zahteva ista. Zna samo da li se red promenio otkad je pročitan:

- **Dve različite kupovine istovremeno:** druga dobija 409, iako nije duplikat.
- **Ista kupovina dvaput, jedna posle druge** (na primer dupli klik, a na računu ima 340): obe prolaze. Druga je pročitala novo stanje, pa je za `xmin` sve u redu.

Van baze znanja: zaštita od duplih zahteva je poseban problem i zove se *idempotentnost*. Tipično rešenje je da klijent uz zahtev pošalje jedinstveni ključ, a server odbije ključ koji je već video. Za kupovinu iste ture to kod vas već rešava jedinstveni indeks, dok dve iste poklon kartice mogu da budu i namerne.

**2. Ne radi to baza sama, već EF i baza zajedno.** Baza menja oznaku i izvršava `UPDATE`, ali uslov `AND xmin = ...` dodaje EF. Ako neko ručno napiše `UPDATE` bez tog uslova, baza će ga normalno izvršiti. Za razliku od toga, `CHECK` i jedinstveni indeks baza sprovodi sama, ko god da upisuje.

Preciznija rečenica bi bila:

> `xmin` omogućava EF-u da odbije izmenu ako je neko u međuvremenu promenio isti red.

Kod novčanika to znači da se isti novac ne može potrošiti dvaput, jer druga kupovina ne može da se sačuva na osnovu starog stanja. Uslov je da se stanje čuva u samom redu novčanika.

---

## 9. Zaštita kada nema dovoljno sredstava

**Student:**

> ali svakako za naš slučaj ne bi omogućio da se dvaput uradi transakcija ako nema sredstava za obe?

**Agent:**

Da, tako je. Uz kolonu `Balance` i `xmin` na novčaniku, dve kupovine ne mogu obe da prođu ako nema novca za obe:

- **Stignu istovremeno:** obe pročitaju 170, prva se sačuva, a druga dobija **409** jer se red promenio.
- **Stignu jedna posle druge:** druga pročita 0, pa je odbija **provera u domenu** porukom da nema dovoljno novca.

Ako korisnik posle 409 pokuša ponovo, zahtev čita novo stanje i završava kao drugi slučaj.

Dakle, posao rade zajedno: **domen proverava da li ima dovoljno novca, a `xmin` garantuje da je ta provera rađena nad aktuelnim stanjem.**

To važi pod uslovom da svaka promena novca menja i `Balance`. Ako bi neka metoda samo dodala transakciju, zaobišla bi zaštitu. Zato sam predložio da sve ide kroz jednu metodu, `AddTransaction`, a da otkazivanje uplate takođe ažurira `Balance`.

---

## 10. Prijava i token (odabrani problem)

**Student:**

> pricaj mi malo i o onim logovanjima i slicno sto si spomenuo

**Agent:**

U prijavi postoje tri odvojene stvari: pogađanje lozinke, ukraden token i token u logovima.

**Prvo ispravka:** ranije sam rekao da token važi do 6 sati. To je vrednost iz osnovne konfiguracije. Lokalno i u Dockeru radite u režimu `Development`, gde važi **60 minuta**. Šest sati bi važilo u produkciji, ako se ne promeni.

### 1. Pogađanje lozinke

Prijava proverava lozinku i vraća 401 ako je pogrešna, ali **ne broji pokušaje**. U probi je posle 50 pogrešnih lozinki tačna odmah prošla. Skripta može da isproba hiljade čestih lozinki ili lozinke procurele sa drugih sajtova.

ASP.NET Identity već ima zaključavanje, a tabela korisnika već ima potrebne kolone (`AccessFailedCount`, `LockoutEnd`). `CheckPasswordAsync` ih ne koristi sam, pa treba dodati pozive u prijavu:

```csharp
var user = await _userManager.FindByEmailAsync(dto.Email);
if (user is null || await _userManager.IsLockedOutAsync(user))
{
    return InvalidCredentials();
}
if (!await _userManager.CheckPasswordAsync(user, dto.Password))
{
    await _userManager.AccessFailedAsync(user);   // broji neuspeh
    return InvalidCredentials();
}
await _userManager.ResetAccessFailedCountAsync(user);   // uspeh briše brojač
```

`InvalidCredentials()` je mala pomoćna metoda koja vraća postojeći 401. Podrazumevano se nalog zaključava na 5 minuta posle 5 grešaka. Kod nije isproban, a menja ga platformski tim.

**Mana:** neko može namerno da zaključava tuđ nalog. Zato je zaključavanje kratko, a na internetu se dodaje i ograničenje broja zahteva po IP adresi.

### 2. Ukraden token

Van baze znanja: JWT je kao **propusnica sa pečatom i rokom**. Server proverava potpis i rok, ali ne vodi spisak izdatih propusnica.

Zato odjava samo briše token iz pregledača. Ako ga je neko ukrao, na primer preko XSS-a, kopija radi dok ne istekne. Isto važi za uloge: kome oduzmeš administratora, ostaje administrator do isteka tokena.

Uobičajeno rešenje su dva tokena:
- **pristupni**, koji traje kratko, npr. 15 minuta
- **token za obnavljanje**, koji se čuva u bazi i može da se opozove

To je za ovaj projekat previše. Sat vremena je razuman kompromis, a za produkciju bih samo spustio 360 na 60.

### 3. Token u logovima

Obaveštenja uživo koriste WebSocket. Pregledač tu ne može da pošalje zaglavlje `Authorization`, pa token ide u adresi:

```
/hubs/notifications?access_token=eyJhbGci...
```

To je uobičajen način za SignalR i nije greška. Problem je što nginx podrazumevano beleži cele adrese, pa ko čita logove može da nađe važeći token. Rešenje je jedna linija u [nginx.conf](../../../frontend/nginx.conf):

```nginx
location /hubs/ {
    access_log off;
    ...
}
```

### Još jedna sitnica

Registracija javlja da je email zauzet, pa neko može da proveri **ko ima nalog**. Prijava to dobro krije istom porukom za pogrešan email i lozinku. Potpuno rešenje traži potvrdu preko emaila, pa bih ovo ostavio.

### Šta se isplati

| Izmena | Vredi sada? |
|---|---|
| Zaključavanje naloga | **Da**, malo koda, a koristi ono što već postoji |
| `access_log off` za `/hubs/` | **Da**, jedna linija |
| Kraće trajanje tokena u produkciji | Pre javnog postavljanja |
| Token za obnavljanje | Tek za pravu produkciju |

---

## 11. Krađa i falsifikovanje naloga

**Student:**

> ima li jos nesto zanimljivo vezano za ovo? cini mi se da se najviše svodi na krađu naloga testiranjem mnogo lozinki ili na to da je nalog dugo ulogovan

**Agent:**

Dobro si sažeo, uz jednu nijansu: nije problem samo što prijava dugo traje, nego što **ne možeš da je prekineš** ako token procuri. Ima još jedan put, meni najzanimljiviji, za koji ne treba ni lozinka ni tuđ token.

### Falsifikovanje tokena

Van baze znanja: server veruje tokenu zato što je **potpisan tajnim ključem**. Ko ima ključ, može sam da napravi token u kome piše da je bilo koji korisnik, sa ulogom `administrator`. Server ne može da ga razlikuje od pravog, a zaključavanje naloga tu ne pomaže.

Kod vas razvojni ključ stoji u [appsettings.Development.json](../../../backend/Host.Api/appsettings.Development.json), dakle u gitu. Za lokalni rad je to u redu, a i sam ključ u nazivu kaže da nije za produkciju. Docker ga zamenjuje vrednošću `JWT_KEY` iz `.env` fajla.

Opasno bi postalo kad bi neko aplikaciju postavio na internet **sa tim ključem**. Tada bi svako ko vidi repozitorijum mogao da postane administrator. Zato:
- `JWT_KEY` treba da bude dug i nasumičan, a ne smišljena rečenica, jer kratak ključ može da se pogađa
- ako ključ procuri, menja se, čime odmah prestaju da važe **svi** izdati tokeni

To je ujedno i jedini način da danas prekinete sve prijave odjednom.

### Šta ako korisnik sam izmeni svoj token?

Može u `localStorage` da promeni ulogu u `administrator`. Frontend samo čita sadržaj tokena i ne proverava potpis, pa bi mogao da mu prikaže administratorske stranice. Ali svaki zahtev sa tim tokenom backend odbija, jer potpis više ne odgovara.

> Frontend odlučuje šta se **prikazuje**, a backend šta je **dozvoljeno**.

Zato je važno što kod vas uloge i vlasništvo proverava backend.

### Nema promene lozinke

`IdentityController` ima samo registraciju i prijavu. Ako neko sazna tvoju lozinku, ne možeš da je promeniš i tako ga izbaciš. Za projekat je to prihvatljivo, a za pravu aplikaciju bi bilo među prvim stvarima za dodavanje, uz potvrdu emaila.

### Cela slika

| Kako neko dođe do naloga | Glavna zaštita |
|---|---|
| Pogodi lozinku | zaključavanje, ograničenje broja zahteva |
| Ukrade token | sprečavanje XSS-a, kratko trajanje, čisti logovi |
| Napravi lažan token | jak i tajan ključ |
| Iskoristi poznat demo nalog | bez režima `Development` na internetu |

Prva dva puta obično ugrožavaju **jedan nalog**, dok lažan token otvara **sve naloge odjednom**. Zato je ključ najvrednija tajna u celoj prijavi.

---

## 12. Identitet pri objavljivanju aplikacije

**Student:**

> za lokalni rad okej. kako bi sve ovo vezano za identitet (osim tog za javni kljuc) bilo problem u distribuciji aplikacije

**Agent:**

Lokalno si jedini korisnik, a aplikaciji pristupaš samo sa svog računara. Kad je objaviš, menjaju se tri stvari: **prijavi može da pristupi bilo ko, saobraćaj ide kroz tuđe mreže, a nalozi pripadaju stvarnim ljudima.**

| Šta | Zašto postaje problem | Šta uraditi |
|---|---|---|
| **Demo administratori** | Email i lozinka su u kodu, pa se svako prijavi kao administrator i uplaćuje novac | Režim `Production` i nova, prazna baza |
| **Nema HTTPS-a** | Na javnom Wi-Fi-ju neko može da presretne lozinku ili token | HTTPS, uz preusmeravanje sa HTTP-a |
| **Neograničena prijava** | Botovi automatski isprobavaju lozinke procurele sa drugih sajtova | Zaključavanje i ograničenje po IP adresi |
| **Email se ne potvrđuje** | Neko može da se registruje **tuđim** emailom | Link za potvrdu |
| **Nema promene ni obnove lozinke** | Ko zaboravi lozinku, gubi nalog; ko je ukrade, zadržava pristup | Promena lozinke i obnova preko emaila |
| **Token se ne opozivaju** | Ukraden token važi do isteka, u produkciji trenutno 6 sati | Kraće trajanje, zatim token za obnavljanje |

### Dve stvari koje se lako previde

**Demo nalozi ostaju u bazi.** Ako je baza jednom pokrenuta u režimu `Development`, prelazak na `Production` ih **ne briše**. Samo ih ne pravi u novoj bazi. Zato za objavljivanje treba krenuti od prazne baze ili te naloge ukloniti.

Ali `Production` ne pravi nijednog administratora, a registracija daje samo ulogu `explorer`. Treba smisliti bezbedan način da nastane prvi, na primer lozinkom iz podešavanja servera.

**Nepotvrđen email ovde ima veze sa novcem.** Poklon kartica se šalje na email adresu. Ako se napadač registruje tvojim emailom pre tebe, kartica namenjena tebi stiže **njemu**. Ti pritom ne možeš ni da se registruješ, jer je adresa zauzeta.

### Ako aplikacija radi u više kopija

Ako pod „distribucijom“ misliš i na više servera, prijava je tu dobro postavljena. Pošto server ne pamti prijave, token radi na svakoj kopiji koja ima isti ključ. Brojač pogrešnih lozinki bi bio u zajedničkoj bazi, pa bi i on radio svuda. Ograničenje po IP adresi obično se broji u memoriji svake kopije, pa ga je bolje staviti ispred njih, npr. u nginx.

### Redosled

1. **Pre objavljivanja, obavezno:** `Production` sa čistom bazom, HTTPS i zaključavanje naloga.
2. **Pre pravih korisnika:** potvrda emaila, promena i obnova lozinke, kraći token.
3. **Kasnije:** token za obnavljanje i prijava u dva koraka, prvo za administratore.

Za veću aplikaciju razmotrio bih i gotov servis za identitet, kao što su Keycloak ili Auth0. Oni već nude većinu ovoga, pa tim ne mora sam da piše i održava najosetljiviji deo sistema.
