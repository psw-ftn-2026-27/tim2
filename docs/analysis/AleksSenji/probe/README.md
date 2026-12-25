# Skripte za proveru nalaza

Ovo nisu testovi projekta, već probe kojima su nalazi potvrđeni. Pokretane su u privremenoj kopiji projekta, sa posebnom test bazom.

| Fajl | Šta proverava | Dobijeni rezultat |
|---|---|---|
| [LoginPoc.cs](LoginPoc.cs) | Ograničava li prijava pogađanje lozinke | 50 pogrešnih pokušaja vraća 401, a tačna lozinka odmah zatim 200 |
| [RacePoc.cs](RacePoc.cs) | Troše li istovremene kupovine isti novac | Od 10 zahteva prošlo je 2, 2, 3, 1 i 5; stanje od 170 EC palo je i do −680 EC |
| [xss.cjs](xss.cjs) | Izvršava li se naziv ture kao HTML na mapi | String pravi `<img>` čiji kod čita probni token; element sa `textContent` ne pravi |

## Pokretanje

- `LoginPoc.cs` se privremeno kopira u `backend/Modules/Identity/Identity.Tests/Integration/`, a `RacePoc.cs` u `backend/Modules/Payment/Payment.Tests/Integration/`. Zatim, iz direktorijuma `backend`:
  `dotnet test Modules/Identity/Identity.Tests --filter LoginPoc --logger "console;verbosity=detailed"`
- `xss.cjs`, iz korena repozitorijuma: `node docs/analysis/AleksSenji/probe/xss.cjs "<puna putanja do direktorijuma frontend>"`

Događaj greške slike u `xss.cjs` skripta pokreće sama, jer se koristi simulirani pregledač (jsdom).
