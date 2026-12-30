# Analiza testova u Payment modulu: nalazi

**Pitanje:** da li testovi Payment modula zaista hvataju greške, ili samo podižu pokrivenost?

**Postupak:** u privremenu kopiju `development` grane (`ebb535f`) ubacio sam 54 namerne greške u pravila modula, puštao testove za svaku posebno i gledao da li neki test padne. Bez grešaka prolazi svih 377 testova. Kod projekta nije menjan.

**Rezultat:** testovi su uhvatili 45 od 54 greške (83 %): 25 jedinični, još 20 integracioni. Preostalih 9 nije primetio nijedan test. Pravila u kodu su danas ispravna; problem je što bi neko mogao da ih pokvari, a CI bi ostao zelen.

Broj 83 % važi za izabrane greške, a ne za ceo modul. Birane su u pravilima o novcu, rokovima i pristupu.

## Nezaštićena pravila

| # | Pravilo | Šta bi korisnik video kad se pokvari | Mesto | Važnost |
|---|---|---|---|---|
| 1 | Uplata koja je već potrošena ne može da se stornira | novčanik ode u minus | `Wallet.cs:48` | visoka |
| 2 | Popust važi i poslednjeg dana | poslednjeg dana kupac plaća punu cenu | `DiscountFilters.cs:11` | visoka |
| 3 | Deo poklon kartice na turi nije veći od cene posle kupona | u kupovinama piše da je tura plaćena −50 EC | `CartCheckout.cs:89` | srednja |
| 4 | Tura plaćena samo poklon karticom može da se vrati | povraćaj se odbija | `Wallet.cs:129` | srednja |
| 5 | Pregled korpe odbija istekao kupon | kupac vidi nižu cenu, a kupovina ga odbije | `CartPricingQueries.cs:96` | srednja |
| 6 | Storno koji ostavlja tačno 0 EC je dozvoljen | administrator ne može da ispravi uplatu | `Wallet.cs` (CancelDeposit) | niska |
| 7 | Poklon kartica može da se kupi za celo stanje | kupovina se odbija iako ima dovoljno EC | `Wallet.cs:118` | niska |
| 8 | Poruka od tačno 200 znakova je dozvoljena | kartica se odbija | `GiftCard.cs:39` | niska |
| 9 | Kartica važi do samog trenutka isteka | razlika je jedan trenutak | `GiftCard.cs:59` | zanemarljiva |

Za svaki red postoji test koji prolazi na ispravnom kodu, a pada kad se to pravilo pokvari (`probe/`).

## Zajednički uzrok

- **Granice:** šest od devet propusta je na granici pravila (tačno 0, celo stanje, poslednji dan). Testovi proveravaju dan pre i dan posle, ali ne i samu granicu.
- **Zaboravljena grana:** storno potrošene uplate nema nijedan test, iako je pravilo napisano u domenu.
- **Kombinacije:** kupon i poklon kartica zajedno se proveravaju samo sa jednom turom u korpi, a greška se vidi tek sa dve.

## Ostali kriterijumi

- **Šta testovi tvrde:** nisam našao nijedan test bez provere. Testovi koji gledaju samo statusni kod uglavnom proveravaju prijavu i uloge, gde je to dovoljno.
- **Nestabilnost:** podaci za testove se prave prema današnjem datumu (UTC). Testovi pušteni oko ponoći po UTC-u mogli bi zato da padnu bez greške u kodu. To je zaključeno iz koda, nije isprobano.
- **Istovremeni zahtevi:** samo povraćaj ture ima takav test. Novčanik nema; taj problem je Aleks već opisao u analizi bezbednosti.

## Predlog rešenja

Dodati devet kratkih testova iz `probe/` u postojeće klase testova. Kod pravila se ne menja.
