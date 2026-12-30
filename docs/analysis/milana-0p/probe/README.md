# Skripte za proveru nalaza

Ovo nisu testovi projekta, već probe koje ispisuju šta se desilo. Prolaze i kada problem postoji, pa treba čitati redove koji počinju sa `PROBA`. Pokretane su u privremenoj kopiji projekta, sa posebnom bazom.

| Fajl | Proba | Problem | Dobijeni rezultat |
|---|---|---|---|
| [IdentityProbaTests.cs](IdentityProbaTests.cs) | `Unlimited_guessing` | A | 100 pogrešnih lozinki za 5176 ms vraća 401, a tačna odmah zatim 200 |
| [PaymentProbaTests.cs](PaymentProbaTests.cs) | `Wallet_race` | E | Po 5 istovremenih kupovina: u 1 od 8 proba prošlo je svih 5, a stanje je sa 170 palo na -680 EC. U ostalih 7 prošla je po jedna. |
| [PaymentProbaTests.cs](PaymentProbaTests.cs) | `Gift_card_used_twice` | F | Oba korišćenja iste gift kartice su sačuvana. Provereno samo nad bazom, ne kroz celu kupovinu. |
| [PaymentProbaTests.cs](PaymentProbaTests.cs) | `View_then_refund` | G | Kupac vidi 2 tačke ture, povraćaj prolazi (204), a posle vidi 1 |

`Wallet_race` zavisi od trenutka u kom zahtevi stignu, pa rezultat nije isti pri svakom pokretanju.

## Pokretanje

1. Napravi privremenu kopiju projekta. Probe ne treba dodavati u pravi projekat.
2. Kopiraj `IdentityProbaTests.cs` u `backend/Modules/Identity/Identity.Tests/Integration/`, a `PaymentProbaTests.cs` u `backend/Modules/Payment/Payment.Tests/Integration/`.
3. Podesi posebnu bazu i svoju lozinku, pa pokreni iz direktorijuma `backend` (Git Bash):

```bash
export EXPLORER_TEST_DATABASE="Host=localhost;Port=5432;Database=proba-bezbednost;Username=postgres;Password=<lozinka>"
dotnet test Modules/Identity/Identity.Tests --filter "FullyQualifiedName~ProbaTests" --logger "console;verbosity=detailed"
dotnet test Modules/Payment/Payment.Tests --filter "FullyQualifiedName~ProbaTests" --logger "console;verbosity=detailed"
```

Na ime baze dodaje se ime modula, pa nastaju `proba-bezbednost-identity` i `proba-bezbednost-payment`. Posle probe obriši te dve baze i kopiju projekta.
