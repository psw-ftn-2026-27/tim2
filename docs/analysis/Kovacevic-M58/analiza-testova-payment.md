# Analiza kvaliteta automatskih testova: Payment, moja pravila

**Autor:** Kovacevic-M58
**Datum:** 31.12.2026.
**Vrsta analize:** kvalitet automatskih testova, odnosno da li testovi štite od regresije ili samo podižu pokrivenost koda. Rađena ručnim mutacionim testiranjem.
**Obim:** pravila budžeta, korpe, kupovine i povraćaja u modulu Payment (`backend/Modules/Payment`).
**Stanje koda:** grana `payment/budzet-preference-ispravke`. Sve mutacije se mogu primeniti i na `origin/development` od 31.12.2026.

Prateći fajlovi u istom direktorijumu:

- `mutacije.py`: spisak 50 namernih grešaka
- `pokreni.py`: skripta koja ih ubacuje jednu po jednu i pokreće testove
- `rezultati.jsonl`: rezultati ispravnog prolaza, jedan red po grešci, sa nazivima testova koji su pali

Dokument je zapis razgovora kroz koji je analiza vođena, po pitanjima redom.

---

## 1. Šta ima smisla proveriti i zašto

**Pitanje.** Želim da analiziramo kvalitet automatskih testova u Payment modulu: da li stvarno štite od regresije ili samo podižu pokrivenost koda. Pre analize kratko objasni šta konkretno ima smisla proveriti i zašto.

**Odgovor.** Payment ima 476 testova. Visoka pokrivenost znači samo da se linija izvršila, ne i da bi test pao kad bi se pravilo u njoj pokvarilo. Predloženi kriterijumi:

1. **Da li test pada kada se pravilo pokvari.** U ključno pravilo se namerno ubaci mala greška (`>=` u `>`, izbačen uslov, pogrešan izraz) i pokrenu se testovi. Ako nijedan test ne padne, linija je pokrivena, ali nije zaštićena. To je ručna verzija mutacionog testiranja. Alat za to (npr. Stryker) nije uveden, jer bi to bila nova zavisnost, a nove zavisnosti odobrava platformski tim.
2. **Granični slučajevi.** Da li testovi pogađaju tačno granicu: 80 od 100, poslednji dan roka, iznos koji tačno staje. Test koji proverava samo 50 i 150 ne vidi kada `>=` postane `>`.
3. **Snaga provera.** Test koji gleda samo statusni kod, `NotBeEmpty` ili `OnlyContain` nad praznim spiskom, prolazi i kada je rezultat pogrešan.
4. **Otpornost na refaktorisanje.** Da li test proverava ono što pozivalac vidi, a ne detalje implementacije.
5. **Pokrivenost slojeva iz `backend/AGENTS.md`.** Za svaku komandu: uspeh i jedno odbijanje po sloju. Svako pravilo testirano tačno jednom, na najnižem nivou.
6. **Seme i lažna sigurnost.** Da li seme stvarno pravi stanje koje test tvrdi da proverava.

Kriterijumi se oslanjaju na lekcije `testovi/2-aspekti-kvaliteta-testa.md` i `testovi/3-mapa-testiranja-serverskih-komponenti.md` iz baze znanja.

**Odluka.** Obim su samo moja pravila (budžet, korpa, kupovina, povraćaj). Kriterijumi su prihvaćeni, a fokus je na 1, 2 i 3. Za svaki problem treba predložiti rešenje, sve namerne greške vratiti, a na kraju proveriti da je `git status` čist.

---

## 2. Metoda

- Pre analize svih 476 testova Payment modula prolazi.
- U domenu, aplikacionom sloju i read repozitorijumu izabrano je 50 mesta (`mutacije.py`):
  - plan budžeta i period (15)
  - analitika plana (7)
  - preporuke i kombinacija (9)
  - korpa (3)
  - kupovina i cena u budžetu (8)
  - povraćaj (8)
- Za svaku grešku `pokreni.py` uradi sledeće:
  1. napravi rezervnu kopiju fajla
  2. ubaci grešku
  3. pokrene sve testove Payment modula
  4. zabeleži koji su testovi pali
  5. vrati fajl
- Greška je **uhvaćena** ako bar jedan test padne. Ako svi prođu, greška je **preživela**, a pravilo nije zaštićeno.

**Greška u prvom prolazu.** Prva verzija skripte vraćala je fajl sa starim vremenom izmene. .NET zato nije ponovo prevodio projekat u kome je fajl vraćen, pa je greška ostajala u prevedenom kodu i kvarila rezultate sledećih grešaka. Na primer, greška K08 iz `CartPurchasingService` „pojavila se" i kod svih grešaka povraćaja. Skripta sada vraćenom fajlu postavlja novo vreme izmene. Pre ponovljenog prolaza potvrđeno je da svih 476 testova prolazi. Rezultati ispod su iz ispravnog prolaza.

---

## 3. Rezultati: da li testovi padaju kada se pravilo pokvari

**46 od 50 grešaka je uhvaćeno, 4 su preživele.** Po oblasti:

| Oblast | Grešaka | Uhvaćeno | Preživelo |
|---|---|---|---|
| Budžet (plan, period, pragovi, upozorenja) | 15 | 14 | B03 |
| Analitika plana | 7 | 7 | — |
| Preporuke i kombinacija | 9 | 8 | R03 |
| Korpa | 3 | 3 | — |
| Kupovina i cena u budžetu | 8 | 7 | K04 |
| Povraćaj | 8 | 7 | P02 |

Sve greške (broj testova koji su pali i prvi od njih; puni spisak je u `rezultati.jsonl`):

| Oznaka | Oblast | Greška | Ishod | Palo testova | Prvi test koji je pao |
|---|---|---|---|---|---|
| B01 | Budžet | iznos 0 je dozvoljen | uhvaćena | 3 | `Changing_a_plan_to_a_non_positive_amount_is_rejected_and_the_plan_stays_as_it_was` |
| B02 | Budžet | najveći iznos je odbijen | uhvaćena | 1 | `Plan_of_the_largest_amount_spending_nothing_is_within_its_budget` |
| B03 | Budžet | naziv od tačno 100 znakova odbijen | **preživela** | 0 | — |
| B04 | Budžet | tačno 100% je "preko budžeta" | uhvaćena | 2 | `Plan_is_near_its_limit_from_eighty_percent_and_exceeded_only_above_the_whole_amount` |
| B05 | Budžet | tačno 80% nije "blizu granice" | uhvaćena | 4 | `Analysis_finds_the_days_the_plan_reached_eighty_percent_and_went_over_its_budget` |
| B06 | Budžet | prag 79% umesto 80% | uhvaćena | 3 | `Plan_within_its_budget_has_reached_neither_point` |
| B07 | Budžet | notifikacija i kad se status ne promeni | uhvaćena | 3 | `Purchasing_the_cart_tells_the_buyer_nothing_of_a_plan_it_leaves_within_its_budget` |
| B08 | Budžet | upozorenje i za plan van perioda | uhvaćena | 1 | `Purchase_on_a_day_outside_the_period_never_exceeds_the_plan` |
| B09 | Budžet | upozorenje kad kupovina tačno potroši plan | uhvaćena | 2 | `Purchase_that_fits_in_every_plan_warns_about_none` |
| B10 | Budžet | upozorenje za već probijen plan | uhvaćena | 1 | `Purchase_does_not_exceed_a_plan_already_over_its_budget` |
| B11 | Budžet | plan se završava dan ranije | uhvaćena | 1 | `Plan_has_ended_only_once_its_last_day_is_over` |
| B12 | Budžet | plan broji kupovine van perioda | uhvaćena | 4 | `Plan_that_starts_later_already_recommends_tours_that_fit_in_its_whole_amount` |
| B13 | Budžet | poslednji dan perioda se ne računa | uhvaćena | 2 | `Period_includes_both_its_first_and_its_last_day` |
| B14 | Budžet | trajanje bez poslednjeg dana | uhvaćena | 4 | `Making_a_plan_with_a_period_longer_than_a_year_is_rejected_and_nothing_is_saved` |
| B15 | Budžet | jednodnevni plan odbijen | uhvaćena | 1 | `Period_can_last_from_one_day_up_to_the_longest_duration` |
| B16 | Analitika | pogrešan prosek po danu | uhvaćena | 1 | `Spending_is_projected_to_the_end_of_the_period_at_the_pace_so_far` |
| B17 | Analitika | pogrešna projekcija | uhvaćena | 2 | `Plan_that_has_ended_has_no_daily_limit_and_is_projected_at_what_it_spent` |
| B18 | Analitika | negativan dnevni limit | uhvaćena | 1 | `Exceeded_plan_has_no_room_left_for_any_day` |
| B19 | Analitika | najveća kupovina je najmanja | uhvaćena | 2 | `Plan_shows_the_analysis_of_its_purchases_up_to_today` |
| B20 | Analitika | dan 80% = dan probijanja | uhvaćena | 1 | `Analysis_finds_the_days_the_plan_reached_eighty_percent_and_went_over_its_budget` |
| B21 | Analitika | današnji dan nije protekao | uhvaćena | 3 | `Plan_shows_the_analysis_of_its_purchases_up_to_today` |
| B22 | Analitika | status projekcije = trenutni status | uhvaćena | 1 | `Spending_is_projected_to_the_end_of_the_period_at_the_pace_so_far` |
| R01 | Preporuke | tura koja tačno staje se ne preporučuje | uhvaćena | 1 | `Only_tours_that_each_fit_in_what_is_left_are_recommended` |
| R02 | Preporuke | 11 preporuka | uhvaćena | 1 | `At_most_ten_tours_are_recommended` |
| R03 | Preporuke | kombinacija ne uzima turu koja tačno staje | **preživela** | 0 | — |
| R04 | Preporuke | kombinacija od najskuplje | uhvaćena | 2 | `Combination_holds_as_many_tours_as_fit_together_cheapest_first` |
| R05 | Preporuke | završen plan i dalje preporučuje | uhvaćena | 1 | `Plan_that_has_ended_gets_no_recommendations_and_no_combination` |
| R06 | Preporuke | kombinacija od 6 tura | uhvaćena | 1 | `Combination_has_at_most_five_tours` |
| R07 | Preporuke | preporučuju se sopstvene ture | uhvaćena | 1 | `Tours_the_tourist_made_are_not_recommended` |
| R08 | Preporuke | preporuke ignorišu popust | uhvaćena | 2 | `Tour_matching_the_tourists_preferences_comes_first_then_the_most_bought` |
| R09 | Preporuke | preporučuju se ture iz korpe | uhvaćena | 3 | `Tour_matching_the_tourists_preferences_comes_first_then_the_most_bought` |
| C01 | Korpa | kupljena tura može u korpu | uhvaćena | 2 | `Adding_a_tour_the_buyer_has_already_purchased_is_rejected_and_the_cart_stays_the_same` |
| C02 | Korpa | sopstvena tura može u korpu | uhvaćena | 2 | `Adding_an_own_tour_is_rejected_and_the_cart_stays_the_same` |
| C03 | Korpa | ista tura dvaput u korpi | uhvaćena | 3 | `Adding_a_tour_that_is_already_in_the_cart_is_rejected_and_the_cart_stays_the_same` |
| K01 | Kupovina | tura sa kuponom nije "snižena" | uhvaćena | 1 | `Tour_bought_with_a_coupon_is_recorded_as_a_reduced_price_purchase_which_cannot_be_refunded` |
| K02 | Kupovina | poklon kartica cela na prvu turu | uhvaćena | 1 | `Gift_card_pays_the_tours_in_cart_order_until_it_is_used_up` |
| K03 | Kupovina | kupovina ignoriše popust | uhvaćena | 7 | `Coupon_discounts_the_tour_at_its_price_after_the_discount_of_the_day` |
| K04 | Kupovina | kartica ne vidi kupon | **preživela** | 0 | — |
| K05 | Budžet-kupovina | budžet ne oduzima kupon (pri kupovini) | uhvaćena | 3 | `Purchasing_the_cart_tells_the_buyer_of_a_plan_it_takes_over_eighty_percent` |
| K06 | Budžet-kupovina | budžet ne oduzima kupon (prikaz) | uhvaćena | 3 | `Every_purchase_of_the_period_that_is_not_refunded_is_spent_at_its_price_after_the_coupon` |
| K07 | Budžet-kupovina | nova kupovina se računa dvaput | uhvaćena | 3 | `Purchasing_the_cart_tells_the_buyer_nothing_of_a_plan_it_leaves_within_its_budget` |
| K08 | Budžet-kupovina | ranije kupovine se ne računaju | uhvaćena | 2 | `Purchasing_the_cart_tells_the_buyer_of_a_plan_it_takes_over_eighty_percent` |
| P01 | Povraćaj | poslednji trenutak roka odbijen | uhvaćena | 1 | `Tour_that_is_not_started_is_refunded_within_the_refund_days_and_the_refund_time_is_kept` |
| P02 | Povraćaj | rok 15 dana | **preživela** | 0 | — |
| P03 | Povraćaj | započeta tura se vraća | uhvaćena | 3 | `Refunding_a_tour_the_explorer_has_started_is_rejected_and_the_purchase_and_the_wallet_stay_the_same` |
| P04 | Povraćaj | snižena tura se vraća | uhvaćena | 3 | `Tour_bought_at_a_discount_is_recorded_as_a_reduced_price_purchase_which_cannot_be_refunded` |
| P05 | Povraćaj | povraćaj vraća i deo poklon kartice | uhvaćena | 2 | `Explorer_sees_for_each_purchase_what_they_paid_its_coupon_its_refund_deadline_whether_it_is_refunded_or_at_a_reduced_price_and_whether_the_tour_is_started` |
| P06 | Povraćaj | povraćaj vraća punu cenu | uhvaćena | 1 | `Refund_of_a_purchase_paid_partly_with_a_gift_card_returns_only_what_the_wallet_paid` |
| P07 | Povraćaj | dupli povraćaj | uhvaćena | 1 | `Refund_of_an_already_refunded_purchase_is_rejected` |
| P08 | Povraćaj | vraćena tura se i dalje računa kao kupljena | uhvaćena | 16 | `Combination_starts_with_the_preferred_tour_and_fits_in_what_is_left_together` |

### Četiri preživele greške i predlog rešenja

**B03: naziv plana od tačno 100 znakova bio bi odbijen.**
- Uzrok: test proverava samo 101 znak (`MaxNameLength + 1`), pa ne razlikuje `>` od `>=`.
- Rešenje: u `BudgetPlanTests` test da se plan sa nazivom od tačno `MaxNameLength` znakova pravi i da je naziv sačuvan.

**R03: kombinacija ne bi uzela turu koja tačno popunjava ostatak budžeta.**
- Uzrok: ni u jednom testu kombinacije ture ne popune ostatak do kraja.
- Rešenje: u `BudgetRecommendationTests` test sa 900 EC ostatka i turama od 500 i 400 EC, koji proverava da su obe u kombinaciji.

**K04: poklon kartica se raspodeljuje po turama kao da kupona nema.**
- Uzrok: test kupona sa poklon karticom ima jednu turu i proverava samo novčanik, a ne tokene kupovine.
- Rešenje: test sa dve ture u `CartCheckoutTests` (detaljno u poglavljima 5 i 6).

**P02: rok za povraćaj od 15 umesto 14 dana.**
- Uzrok: test odbijanja računa granicu iz same metode koju proverava (`token.RefundDeadline().AddSeconds(1)`), pa se očekivanje pomeri zajedno sa greškom.
- Rešenje: granicu računati od trenutka kupovine, `token.PurchasedAt.AddDays(TourPurchaseToken.RefundDays).AddSeconds(1)`, i očekivati `DomainException`.

---

## 4. Granični slučajevi i snaga provera

**Granice koje su dobro postavljene:**
- prag 80% proveren na 799 i 800
- probijanje budžeta na 1000 i 1001
- iznos 101 na 80 i 81
- gornja granica iznosa na `MaxAmount + 1`
- period na jednom danu i na tačno 366 dana, uz prvi i poslednji dan
- upozorenje u korpi na 100 i 101 EC
- rok povraćaja tačno na `RefundDays`

**Granice koje fale:** naziv od tačno 100 znakova (B03), tura koja tačno staje u kombinaciju (R03) i rok povraćaja računat od trenutka kupovine (P02).

**Snaga provera:**
- **Očekivanje izvedeno iz koda koji se testira.** Primer je P02. Isti obrazac imaju `DiscountSeed...Apply(...)` u testu popusta u preporukama i `BudgetPlanSeed.ThirdExplorerSpentToday` u testovima notifikacija. Predlog: gde je moguće, upisati očekivani broj direktno (npr. 2250), uz komentar kako je dobijen.
- **Integracioni test kombinacije.** `CombinationTotal == Combination.Sum(...)` i `BeSubsetOf(Tours)` važe za skoro svaki rezultat, pa test stvarno štiti samo prvu turu kombinacije. Predlog: `Equal` nad celom kombinacijom. Redosled kombinacije već dobro štite unit testovi.
- **`OnlyContain` nad mogućim praznim spiskom.** Ispravljeno u PR #215, a drugih takvih u ovom obimu nema.
- **Testovi kupovine bez provere baze.** Automatska pretraga je prijavila 4 testa, ali to je lažna prijava: ti testovi notifikacije čitaju iz baze preko pomoćne metode.

**Na kraju analize:** sve greške su vraćene, svih 476 testova prolazi, nijedna rezervna kopija nije ostala, a `git status` je čist (osim lokalne izmene `frontend/angular.json`, koja ne pripada analizi).

---

## 5. Greška K04 na primeru

**Pitanje.** Fokusirajmo se na K04. Primer: dve ture po 100 EC, kupon 50 EC na prvu i poklon kartica 80 EC. Koliki su `GiftCardAmount` i `PaidPrice` za svaku turu u ispravnom kodu, a koliki sa ubačenom greškom? Šta bi korisnik video kod povraćaja i zašto postojeći test to ne hvata?

**Odgovor.** Greška je u `CartCheckout.Tokens`:

```csharp
var priceAfterCoupon = isCouponTour ? item.Price - couponDiscount!.Amount : item.Price;
// sa greškom:
var priceAfterCoupon = item.Price;
```

Zajedničko za obe verzije:
- ukupno posle kupona: 200 − 50 = 150 EC
- kartica pokriva `Math.Min(80, 150)` = 80 EC
- iz novčanika ide 70 EC

Novčanik (`Wallet.Purchase`) knjiži po jednu transakciju za svaku turu po ceni posle kupona (−50 i −100) i jednu transakciju kartice (+80). Ovaj deo greška ne dira.

Kartica pokriva ture redom: za svaku uzima `Math.Min(cena koju kartica vidi, preostalo na kartici)`. Plaćena cena je `PaidPrice = Price − GiftCardAmount − CouponDiscount`.

| | Tura | Cena koju kartica vidi | GiftCardAmount | Ostaje na kartici | PaidPrice |
|---|---|---|---|---|---|
| **Ispravno** | T1 | 50 | min(50, 80) = **50** | 30 | 100 − 50 − 50 = **0** |
| | T2 | 100 | min(100, 30) = **30** | 0 | 100 − 30 − 0 = **70** |
| **Sa greškom** | T1 | 100 | min(100, 80) = **80** | 0 | 100 − 80 − 50 = **−30** |
| | T2 | 100 | min(100, 0) = **0** | 0 | 100 − 0 − 0 = **100** |

Zbir `PaidPrice` je 70 EC u obe verzije. Greška samo pomera 30 EC kartice sa T2 na T1, pa je provera zbira ne može uhvatiti.

**Šta korisnik vidi:**
- Na stranici „My purchases" kolona **Paid** prikazuje 0 i 70 EC u ispravnom kodu, a **−30** i **100** EC sa greškom.
- T1 je kupljena sa kuponom, pa je snižena kupovina i ne može da se vrati. Njen pogrešan iznos nikad ne ulazi u novčanik.
- T2 može da se vrati. Potvrda glasi „Refund for 70 EC?" u ispravnom kodu, a „Refund for **100 EC**?" sa greškom.

Sa greškom korisnik je platio 70 EC, a povraćajem T2 dobija 100 EC. Tako 30 EC poklon kartice postaje novac u novčaniku, a korisnik i dalje ima T1. Budžet to ne vidi, jer računa `PriceAfterCoupon`, na koji kartica ne utiče.

**Zašto postojeći testovi to ne hvataju:**
1. `Gift_card_discounts_the_price_already_lowered_by_the_coupon` ima jednu turu (100 EC, kupon 50 EC, kartica 80 EC). Kartica pokriva `min(80, 50)` = 50 EC, pa je u obe verzije `min(…, 50)` = 50. Sa jednom turom kartica nikad ne pokriva više od cene te ture posle kupona, pa greška ne menja ništa.
2. Taj test proverava novčanik (transakciju kartice i stanje), a to računa `Wallet`, koji greška ne dira. `GiftCardAmount` i `PaidPrice` tokena se ne proveravaju.
3. `Gift_card_pays_the_tours_in_cart_order_until_it_is_used_up` ima više tura, ali nema kupon, a bez kupona su obe grane iste. Ni integracioni testovi ne kombinuju kupon, karticu i više tura.

Test koji hvata ovu grešku treba:
- bar dve ture,
- kupon na turi pre poslednje,
- karticu veću od cene te ture posle kupona, a manju od ukupne cene,
- proveru `GiftCardAmount` ili `PaidPrice` na tokenima.

---

## 6. Test i pravilo u domenu

**Pitanje.** Provera zbira ne pomaže, jer je zbir isti. Sa greškom `PaidPrice` za T1 postaje −30, a plaćena cena nikad ne sme da bude negativna. (1) Pokaži unit test sa dve ture koji proverava `GiftCardAmount` (50 i 30) i `PaidPrice` (0 i 70) i objasni zašto pripada `CartCheckoutTests`. (2) Da li bi imalo smisla da i `TourPurchaseToken` odbije negativan `PaidPrice` kao domensko pravilo? Šta bi to štitilo, a test ne, i koja je mana?

### 6.1 Predlog testa

Kupon je u ovom projektu procenat. Kupon koji nije vezan za proizvod uzima najskuplju turu autora, a obe ture koštaju 100 EC. Zato je kupon od 50% vezan za prvu turu, pa na njoj daje tačno 50 EC.

```csharp
// Two tours of 100 EC, a coupon of 50 EC on the first and a gift card of 80 EC. The gift card pays
// the first tour's 50 EC after the coupon and 30 EC of the second, so the wallet paid nothing of the
// first and 70 EC of the second, which is what a refund of each returns.
[Fact]
public void Gift_card_pays_each_tour_at_its_price_after_the_coupon()
{
    var now = DateTime.UtcNow;
    var first = new Product(Guid.NewGuid(), "Kalemegdan", WellKnownUsers.SecondExplorer, 100);
    var second = new Product(Guid.NewGuid(), "Skadarlija", WellKnownUsers.SecondExplorer, 100);
    var cart = new ShoppingCart(WellKnownUsers.Explorer);
    cart.AddItem(first, false);
    cart.AddItem(second, false);
    var wallet = new Wallet(WellKnownUsers.Explorer);
    wallet.Deposit(WellKnownUsers.Administrator, 100);
    var coupon = new Coupon(WellKnownUsers.SecondExplorer, first.EntityId, WellKnownUsers.SecondExplorer, 50, DateOnly.FromDateTime(now).AddDays(1), now);
    var giftCard = new GiftCard(WellKnownUsers.SecondExplorer, WellKnownUsers.Explorer, 80, "Poklon", now);

    var tokens = new CartCheckout().Checkout(cart, wallet, [first.EntityId, second.EntityId], [], giftCard, coupon, [first, second], now);

    var firstToken = tokens.Single(token => token.TourId == first.EntityId);
    var secondToken = tokens.Single(token => token.TourId == second.EntityId);
    firstToken.GiftCardAmount.Should().Be(50);
    firstToken.PaidPrice().Should().Be(0);
    secondToken.GiftCardAmount.Should().Be(30);
    secondToken.PaidPrice().Should().Be(70);
}
```

Sa greškom K04 test pada već na prvoj proveri (80 umesto 50). Provera `PaidPrice` je važnija, jer je to vrednost koju koristi povraćaj. Provera `GiftCardAmount` pokazuje gde je kartica pogrešno raspodeljena.

**Zašto test pripada `CartCheckoutTests`:**
- Pravilo raspodele kartice po turama živi u `CartCheckout.Tokens`. `TourPurchaseToken` samo čuva iznos koji dobije, a njegov `PaidPrice` je ispravan. Test u `TourPurchaseTokenTests` ne bi proverio ništa od K04.
- `Tokens` je privatna metoda, a tokene pravi domenski servis. Po `backend/AGENTS.md` test ide kroz javni ulaz koji poziva drugi sloj, ovde `Checkout`.
- `CartCheckout` je domenski servis sa malo saradnika i bez baze, pa je unit test najniži nivo na kome pravilo živi. Integracioni test bi proveravao isto, ali sporije i kroz seme.
- Test popunjava kombinaciju koja fali između postojeća dva testa: više tura bez kupona i kupon sa jednom turom.

### 6.2 Pravilo u `TourPurchaseToken`: delovi cene ne prelaze cenu

Pravilo bi glasilo `GiftCardAmount + (CouponDiscount ?? 0) <= Price`. Proverava se tamo gde token nastaje: u `FromCart`, posle postavljanja kupona, i u `PaidWithGiftCard`.

**Šta bi štitilo, a test ne:**
- K04 menja rezultat samo kada kartica turi sa kuponom da više od njene cene posle kupona. Tada je `PaidPrice` te ture uvek negativan, pa bi pravilo uhvatilo svaki stvarni slučaj ove greške u radu aplikacije, i onaj koji nijedan test ne pokriva.
- Kupovina bi pala pre `SaveChangesAsync`, pa se pogrešni token ne bi sačuvao, a kasnije ni pogrešno vratio.
- Štiti i od budućih mesta koja prave tokene (paket tura, nova vrsta popusta), ne samo od `CartCheckout`.

**Mane:**
1. Ne zamenjuje test. Bez testa sa kuponom, karticom i više tura, K04 i dalje prolazi kroz sve testove. Pravilo pretvara grešku u neuspelu kupovinu u radu aplikacije, ali je ne otkriva pre spajanja.
2. Hvata simptom, ne uzrok, i to samo kad je iznos negativan. Pogrešna raspodela koja ostane pozitivna, kao 100 EC kod T2, prolazi kroz pravilo.
3. `DomainException` se prevodi u 400, kao da je pogrešio korisnik, a u stvari je greška u kodu. Korisnik ne može da kupi korpu, a poruka mu ništa ne govori. To je bolje od tihog gubitka novca, ali nije dobro korisničko iskustvo.
4. Pravilo traži sopstveni test u `TourPurchaseTokenTests`, kao i proveru da nijedno seme ne pravi token čiji delovi prelaze cenu.

---

## 7. Zaključak i odluka

- Testovi u ovom obimu uglavnom stvarno štite od regresije: 46 od 50 namernih grešaka je uhvaćeno, a glavni pragovi su testirani na granicama.
- Četiri rupe su konkretne (B03, R03, K04, P02), i za svaku postoji predlog testa. Najozbiljnija je K04, jer menja iznos koji povraćaj vraća korisniku.
- **Odluka:** test iz 6.1 je obavezan. Pravilo iz 6.2 dodaje se kao druga linija odbrane, zajedno sa svojim testom, a ne umesto testa iz 6.1. Za sada nijedna izmena nije uneta u kod aplikacije.
