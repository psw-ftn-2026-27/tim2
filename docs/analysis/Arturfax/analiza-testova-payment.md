# Analiza testova u Payment modulu

Razgovor sa agentom o tome da li testovi Payment modula zaista hvataju greške. Izostavljene su kratke poruke o napretku i delovi razgovora koji se ne odnose na analizu; mesto izostavljenog dela označeno je sa […].

**Odabrani problem: nijedan test ne čuva pravilo da popust važi i poslednjeg dana**

- **Problem:** isto pravilo je napisano u domenu i ponovo u upitu ka bazi. Poslednji dan se testira samo u domenu, a cene u korpi i pri kupovini zavise od upita.
- **Predlog rešenja:** jedan test koji na granicama popusta poredi oba mesta.
- **Status:** rešenje je isprobano u privremenoj kopiji. Prolazi na ispravnom kodu, a pada kad se pravilo pokvari. Nije dodato u projekat.

Svi nalazi su u [nalazi.md](nalazi.md), a skripte u direktorijumu [probe](probe/README.md). Analiziran je `development` na commitu `ebb535f`.

---

## 1. Preciziranje analize

Analiza je započeta u okviru zadatka S3. Agent je predložio vrstu analize i kriterijume, a student je izabrao testove u Payment modulu.

**Agent:**

> […] **Analiza: predlažem testove u Payment modulu**
>
> Pitanje je da li testovi zaista hvataju greške ili samo podižu pokrivenost. Dunja je u #160 uklonila jedan uslov, a sva 372 testa su i dalje prolazila. Proverili bismo:
> - **Uslove i granice:** namerno pokvarim pravilo u privremenoj kopiji i gledam da li neki test padne.
> - **Šta test tvrdi:** da li proverava rezultat ili samo da nema greške.
> - **Novac:** popust, kupon, poklon kartica i povraćaj zajedno.
> - **Nestabilne testove:** one koji zavise od vremena ili redosleda.
>
> […] Za analizu možeš da izabereš testove u Payment-u ili drugu: izgled i upotrebljivost, performanse, lakoću održavanja ili bezbednost (nju je Aleks već radio).
>
> Koju analizu radimo za S3?

---

## 2. Sprovođenje analize i nalazi

**Student:**

> Testovi u Payment-u

**Agent:**

> […] **Šta radim:**
> 1. U privremenu kopiju `development`-a sam ubacio 54 namerne greške u pravila Payment modula. Na primer: iskorišćena poklon kartica važi ponovo, istekao kupon prolazi, povraćaj ne oduzima kupon.
> 2. Svaku uključujem posebno i puštam testove. Ako nijedan ne padne, to pravilo nije zaštićeno.
> 3. Brzi jedinični testovi idu prvi, a za greške koje oni ne uhvate puštam i integracione.
>
> Bez ubačenih grešaka prolazi svih 377 testova, pa svaki pad znači da je test uhvatio grešku.
>
> **Šta sam do sada proverio čitanjem testova:**
> - Nisam našao nijedan test bez provere rezultata.
> - Testovi koji proveravaju samo statusni kod uglavnom služe za prijavu i uloge, gde je to dovoljno.
> - Samo povraćaj ture ima test za dva istovremena zahteva. Novčanik i kupovina ga nemaju. Aleks je u svojoj analizi već pokazao da zbog toga stanje može da ode u minus, pa to neću predstavljati kao naš nalaz. […]

[…] Kad su se testovi završili, agent je izneo rezultate.

**Agent:**

> […] **Rezultat analize**
>
> Ubacio sam 54 namerne greške u privremenu kopiju Payment modula. **Testovi su uhvatili 45, a 9 nije primetio nijedan test.** Kod je danas ispravan, ali bi neko mogao da pokvari ta pravila, a CI bi ostao zelen.
>
> | Nezaštićeno pravilo | Šta bi se desilo kad se pokvari |
> |---|---|
> | **Potrošena uplata ne može da se stornira** | novčanik ode u minus |
> | **Popust važi i poslednjeg dana** | kupac tog dana plaća punu cenu |
> | Kupon i poklon kartica zajedno, dve ture u korpi | u kupovinama piše da je tura plaćena −50 EC |
> | Tura plaćena samo poklon karticom može da se vrati | povraćaj se odbija |
> | Pregled korpe odbija istekao kupon | kupac vidi nižu cenu, pa ga kupovina odbije |
>
> Ostala četiri su sitnije granice, na primer poruka od tačno 200 znakova. Za svih devet sam napisao test koji prolazi na ispravnom kodu, a pada kad se to pravilo pokvari. Testovi nisu dodati u projekat. […]
>
> **Moj predlog: storno uplate.** Lako se objašnjava za tri minuta: administrator uplati 100 EC, korisnik potroši 60, a storno bi ostavio −60 EC. Pravilo postoji u kodu, ali ga ne čuva nijedan test. Popust je takođe dobar izbor, jer si tu funkcionalnost sam radio. […]
>
> Koji problem želiš da razradimo?

---

## 3. Razrada odabranog problema

**Student:**

> Popust, poslednji dan

**Agent:**

### Pravilo

Popust od 10. do 13. januara važi četiri dana, uključujući i 13. januar.

### Isto pravilo je napisano više puta

1. **U domenu**, u metodi `Discount.Status(today)`. Test `Discount_is_scheduled_before_its_start_active_during_its_period_and_ended_after` proverava dan pre početka, prvi, poslednji i prvi sledeći dan.
2. **U upitu ka bazi**, u `DiscountFilters.ActiveOn(today)`. Baza ne može da izvrši C# metodu, pa je uslov ponovo napisan da bi se filtrirali redovi:

```csharp
discount.Period.StartsOn <= today && today <= discount.Period.EndsOn
```

Komentar iznad upita kaže da je to isti uslov kao `Status(today) == Active`, ali nijedan test to ne proverava za poslednji dan.

Postoji i treća kopija: upit za autorov spisak popusta (`DiscountReadRepository.GetByOwnerAsync`) sam računa status. Nju nisam kvario, ali ni za nju u podacima nema popusta kome je danas poslednji dan.

Upit `ActiveOn` nije sporedan. Preko njega idu cena u korpi, naplata pri kupovini, stranica sa popustima, pregled cene sa kuponom i notifikacije.

### Zašto testovi to nisu videli

U podacima za testove (`DiscountSeed`) svaki aktivan popust počinje danas i traje još bar tri dana. Zato nijedan integracioni test ne radi sa popustom kome je danas poslednji dan. Pokrivenost to ne otkriva: linija se izvršava u mnogo testova, pa se broji kao pokrivena.

### Proba

Promenio sam upit tako da popust ne važi poslednjeg dana. **Svih 377 testova je i dalje prolazilo.** Zatim sam napravio popust od 20 % kome je danas poslednji dan i pogledao korpu:

| | Ispravan kod | Pokvaren upit |
|---|---|---|
| „Podzemlje tvrđave“ (1200 EC) | 960 EC | 1200 EC |
| Ukupno u korpi | 1460 EC | 1700 EC |

Autorov spisak koristi drugu kopiju pravila, pa bi autoru i dalje pisalo da je popust aktivan, dok bi kupac plaćao punu cenu.

### Rešenje

Test koji za isti popust i isti dan pita oba mesta i traži isti odgovor:

| Dan | Očekivano |
|---|---|
| dan pre početka | ne važi |
| prvi dan | važi |
| **poslednji dan** | **važi** |
| dan posle kraja | ne važi |

Test je u [DiscountLastDayTests.cs](probe/DiscountLastDayTests.cs). Na ispravnom kodu prolaze sva četiri dana. Kad pokvarim poslednji dan, pada samo taj red. Kad pokvarim prvi dan, pada samo red za prvi dan.

### Druge mogućnosti

- **Promeniti seed tako da se neki popust završava danas.** To je manja izmena, ali se iz podataka ne vidi zašto je datum baš takav, pa neko lako može da ga promeni.
- **Ukloniti upit i filtrirati u memoriji preko `Status`.** Pravilo bi bilo na jednom mestu, ali bi se pri svakom otvaranju korpe učitavali svi popusti.

Zato predlažem da upit ostane, a da test čuva da se domen i upit ne raziđu. Isti test bi vredelo dodati i za status u autorovom spisku.

### Šira pouka

Kad isto pravilo mora da postoji na više mesta, treba testirati da se ona slažu, a ne samo svako posebno. Pokrivenost govori koja je linija izvršena, a ne da li bi neko primetio da je pogrešna.

---

## 4. Vremenske zone

**Student:**

> […] NIje mi jasno sa popustom prvog posledjeg dana sta se desi ako je neko u drugoj vremenskoj zoni i njemu nije prosla ponoc a autoru ture jeste npr

**Agent:**

### Šta se dešava danas

Popust se svima završava u istom trenutku, bez obzira na to gde su. Dan se računa po UTC-u, na serveru (`DiscountCalendar.Today`), pa ni ponoć kupca ni ponoć autora nisu bitne.

Primer: poslednji dan popusta je 30. decembar. Popust prestaje u ponoć po UTC-u, a to je:

| Gde je korisnik | Njegovo vreme kad popust prestane |
|---|---|
| Njujork | 30. decembar u 19:00 |
| Beograd | 31. decembar u 01:00 |
| Tokio | 31. decembar u 09:00 |

U slučaju iz pitanja, autoru u Beogradu je prošla ponoć, a kupcu u Njujorku je tek 18 časova. Popust tada još važi za oboje, do 01:00 po beogradskom vremenu. Posle toga ne važi ni za koga, iako je u Njujorku i dalje 30. decembar.

To je svesna odluka: komentar u `DiscountCalendar` kaže da tim prihvata razliku dok se ne odluči o vremenskim zonama za celu platformu.

### Šta je tu problem

1. **Kupac ne vidi kada popust ističe.** Stranice za kupca prikazuju procenat i cenu, ali ne i kraj popusta. Autoru uz datume ne piše da su po UTC-u.
2. **Cena može da se promeni između korpe i kupovine.** Kupac otvori korpu pre isteka i vidi 1460 EC. Ako klikne „Buy“ posle isteka, server računa cenu ponovo i skida 1700 EC, bez upozorenja. Zahtev za kupovinu šalje samo kupon i poklon karticu, a ne i cenu koju je kupac video.

Drugi problem ne zavisi od vremenske zone, ali ga je pitanje o zonama otkrilo. Oba su zaključena iz koda i nisu isprobana u aplikaciji.

### Predlog

- **Zadržati UTC kao zajedničko pravilo.** Kad bi se dan računao po zoni kupca, isti popust bi se različitim kupcima završavao u različito vreme, a promenom zone na računaru mogao bi da se produži.
- **Prikazati kupcu kraj popusta u njegovom vremenu**, na primer „važi do 31. 12. u 01:00“.
- **Pri kupovini poslati cenu koju je kupac video.** Ako se razlikuje od nove, kupovina se odbija uz poruku da se cena promenila.

### Veza sa predloženim testom

Test iz trećeg odeljka i dalje važi. On ne pita koliko je sati, nego domenu i upitu daje isti dan i traži isti odgovor. Test za promenu cene između korpe i kupovine bio bi poseban, uz tu izmenu.
