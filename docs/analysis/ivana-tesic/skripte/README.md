# Skripte za analizu performansi

Propratni materijal uz [analizu performansi modula Exploration](../analiza-performansi-exploration.md).
Skripte rade nad posebnom mernom bazom `explorer_perf`. Lokalna baza `explorer` se ne dira.
C# skripte su .NET aplikacije u jednoj datoteci (`dotnet run <skripta>.cs`) i koriste paket Npgsql.
Bash skripte se pokreću iz Git Bash-a.

## Redosled

1. `pokretanje-merne-baze.sh`, iz foldera `backend/`. Pokreće backend na portu 5079 nad bazom `explorer_perf`.
   Backend sam pravi bazu i primenjuje migracije. EF upisuje svaki SQL upit u `perf-host.log`.
2. `dotnet run seed.cs` puni mernu bazu. Traje oko 20 s i ubacuje:
   - 20.000 objavljenih tura, od kojih 300 pripada autoru `explorer1`, a 2.000 je napravljeno iz zone;
   - 100.000 ključnih tačaka;
   - 1.000.000 lokacijskih pretraga u poslednjih godinu dana (40% oko Novog Sada);
   - 306.000 izvedbi, od kojih 5.000 na prvoj turi autora `explorer1` i 1.000 turiste `explorer2`;
   - 20.000 recenzija prve ture.
3. `merenje-zahteva.sh` meri čitanja (odeljak A analize). Koristi `merenje.sh`: zagrevanje, zatim medijana od
   5 poziva, veličina odgovora i broj upita ka bazi po zahtevu, prebrojan iz loga.
4. `provera-dolaska.sh` meri proveru dolaska dok aktivna izvedba ima 0, 1.000, 5.000 i 20.000
   zabeleženih pozicija (problem A3).
5. Planovi izvršavanja: `dotnet run sql.cs planovi-pre.sql` i `dotnet run sql.cs planovi-a1.sql`
   (`EXPLAIN ANALYZE`, problem A1). Pokreni ih pre i posle `privremeni-indeksi.sql`.
6. `dotnet run sql.cs upis-izvedbi.sql` meri cenu upisa 20.000 izvedbi, bez indeksa i sa njim.
7. `poredjenje-mojih-tura.sh` proverava da indeks ne menja odgovor stranice „Moje ture".
8. `dotnet run sql.cs analitika-redovi.sql` broji i čita redove koje analitika pretraga prenosi u memoriju (A5).
9. `dotnet run brisanje-baze.cs` briše mernu bazu. Backend sa porta 5079 se gasi ručno.

Indeksi iz `privremeni-indeksi.sql` služe samo merenju u mernoj bazi. Nisu deo aplikacije.
