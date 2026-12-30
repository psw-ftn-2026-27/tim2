# Skripte za analizu testova

- `mutate.py` ubacuje 54 greške u privremenu kopiju; svaka se uključuje promenljivom okruženja `MUT=<broj>`.
- `run.py` pušta testove za svaku grešku: prvo jedinične, pa integracione za one koje su prošle neprimećeno.
- `UncoveredRulesTests.cs` i `UncoveredRulesIntegrationTests.cs` su testovi za devet nezaštićenih pravila. Broj u nazivu (npr. `M04`) je broj greške iz `mutate.py`.

Skripte se puštaju samo nad privremenom kopijom repozitorijuma, jer menjaju kod.

`DiscountLastDayTests.cs` je predloženo rešenje za odabrani problem: test upoređuje pravilo iz domena i filter iz baze na granicama popusta. Drugi test u istoj datoteci samo ispisuje korpu poslednjeg dana popusta.

Za `run.py` je potrebna lokalna PostgreSQL baza i lozinka u promenljivoj `PGPASSWORD`. Repozitorijum se klonira u direktorijum `repo` pored skripti, a Payment testovi se izgrade posle `mutate.py`.
