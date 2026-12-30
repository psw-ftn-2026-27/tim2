# Modul Chat

Modul Chat je platformski modul za razgovore na platformi. Ima punu strukturu od pet projekata i projekat `Chat.Tests` sa testovima. Modul u celosti pripada platformskom timu, pa ga timovi funkcionalnih modula ne menjaju.

## Šta podržava

Trenutno postoje dve vrste četa:

| Vrsta | Stranica | Ko učestvuje | Ko je privilegovan |
|---|---|---|---|
| `Club` | `/chat/club/:clubId` | vlasnik i članovi kluba | vlasnik |
| `Direct` | `/chat/direct/:userId` | dva turista | niko |

Privilegovan učesnik briše tuđe poruke i mutira druge učesnike. Svaki učesnik briše svoje poruke. Mutiran učesnik čita, ali ne piše. Čet koriste samo turisti.

Sve svoje četove korisnik vidi na stranici `/chat` (ikonica za poruke u zaglavlju): četove svih klubova koje poseduje ili u kojima je član, i direktne četove u kojima postoji bar jedna poruka, najnovije prvo. Na istoj stranici traži turistu po imenu (deo emaila pre `@`) da mu piše, a otvoreni čet se vidi pored spiska.

## Nepročitano

Soba pamti do kada je koji učesnik pročitao čet (`ReadMarker`). Nepročitane su tuđe poruke poslate posle toga. Stranica javi serveru da je čet pročitan (`POST .../read`) čim ga prikaže. Broj u zaglavlju je na ustaljenoj adresi `GET /api/chat/conversations/unread-count`, koju čita `core/chat`.

Drugi modul čet uključuje tako što na svojoj stranici stavi `routerLink` na jednu od gornjih adresa. Ne uvozi ništa iz modula Chat.

## Zašto je čet generički

Domen ne zna za klubove ni za korisnike kao pojmove. Uz svaku radnju dobija `ChatAccess`: ko učestvuje i ko je privilegovan. Soba (`ChatRoom`) pamti samo ključ i spisak mutiranih, a poruke su poseban agregat jer ih ima neograničeno.

Ko učestvuje odlučuje modul koji poseduje temu četa. Chat ga o tome pita kroz njegov kontrakt, u klasi `ChatSubjects`. Modul koji poseduje temu ništa ne javlja Chatu, pa izlazak iz kluba odmah oduzima pristup.

## Nova vrsta četa

Na primer čet oko ture ili izazova:

1. Modul koji poseduje temu u svom `Contracts` projektu ponudi ko učestvuje i ko je privilegovan.
2. `Chat.Application` dobije referencu na taj `Contracts` projekat.
3. `ChatKind` dobije novu vrednost, `ChatRoom` metodu za ključ, a `ChatSubjects` novu granu koja pravi `ChatAccess`.
4. Frontend modula Chat dobije link za povratak na stranicu teme.
5. Da bi se čet video u spisku na `/chat` i brojao u nepročitanim, `ConversationBrowsingQueries` dobije i tu vrstu.

Čet sada koriste samo turisti. Vrsta u kojoj učestvuje administrator (čet oko izazova) traži da se adrese četa i ikonica u zaglavlju otvore i za njega.

## Uživo

Stranica četa drži SignalR konekciju na `/hubs/chat` dok je otvorena. Server ne šalje sadržaj, već samo javlja da se čet promenio (`ChatChanged` sa ključem sobe), a stranica ponovo čita poruke. Poruke se šalju običnim HTTP zahtevom.

## Šta modul ne radi

Ne šalje notifikacije u zvonce; novu poruku pokazuje samo brojem na ikonici za poruke. Kada se klub obriše, njegove poruke ostaju u bazi, ali im niko ne može pristupiti. Ako se prve dve radnje u istom četu dese istovremeno, druga ne uspe i treba je ponoviti.
