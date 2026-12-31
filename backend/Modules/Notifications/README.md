# Modul Notifications

Modul Notifications je platformski modul koji čuva notifikacije korisnika. Ima punu strukturu od pet projekata, kao funkcionalni moduli, i projekat `Notifications.Tests` sa testovima. Modul u celosti pripada platformskom timu, pa ga timovi funkcionalnih modula ne menjaju.

Ovaj dokument je uputstvo za timove čiji moduli šalju notifikacije.

## Kontrakt

Projekat `Notifications.Contracts` sadrži interfejs `INotificationsApi` sa jednom komandom:

```csharp
Task SendAsync(Guid recipientId, NotificationType type, string title, string text, string? link);
```

Komanda pravi i čuva novu, nepročitanu notifikaciju za korisnika `recipientId`. Modul koji šalje ne zna kako se notifikacija isporučuje: ako je korisnik prijavljen, notifikacija mu odmah stiže uživo i broj na bedžu u zaglavlju se uvećava, a u svakom slučaju je vidi na stranici `/notifications` i kada sledeći put otvori ili osveži aplikaciju.

Enum `NotificationType` iz kontrakta je zatvoren spisak tipova platforme: `GiftCard` (poklon kartica), `WalletDeposit` (uplata u novčanik), `TourPurchase` (kupljena tura), `Challenge` (društveni izazov), `PriceDrop` (pad cene), `TourPublished` (objavljena tura koja odgovara turisti), `TourReview` (nova ili izmenjena recenzija ture), `SurveyRecommendation` (upitnik je dostigao dovoljno odgovora za preporuku) i `Budget` (plan budžeta je dostigao 80% ili prešao iznos).

Korisnik može da isključi pojedine tipove, i notifikacija isključenog tipa se tada ne pravi, što modul koji šalje ne mora da obrađuje: on uvek samo pozove `SendAsync`.

## Kako modul šalje notifikaciju

1. Platformski tim dodaje referencu sa `<Modul>.Application` na `Notifications.Contracts`. Projektne datoteke timovi ne menjaju sami, pa se ova referenca traži od platformskog tima.
2. Servis koji šalje doda `INotificationsApi` u konstruktor, kao svaki drugi kontrakt.
3. Servis pozove `SendAsync` posle čuvanja svoje izmene, jer notifikacija javlja nešto što se već desilo.

Primer iz modula Payment, iz servisa `GiftCardGiftingService`, posle kupovine poklon kartice:

```csharp
var giftCard = new GiftCard(senderId, recipient.UserId, dto.Amount, dto.Message, DateTime.UtcNow);
wallet.PayGiftCard(giftCard.Id, giftCard.Amount);
_giftCardRepository.Add(giftCard);
await _unitOfWork.SaveChangesAsync();

await _notificationsApi.SendAsync(
    recipient.UserId,
    NotificationType.GiftCard,
    "You received a gift card",
    $"You received a gift card worth {giftCard.Amount} EC.",
    "/payment/gift-cards");
```

Notifikacija se čuva u sopstvenoj transakciji modula Notifications, a ne u transakciji modula koji šalje. To je poznat i prihvaćen kompromis za sve komande između modula (videti odeljak Events u `backend/AGENTS.md`).

## Pravila za polja

- Naslov (`title`) i tekst (`text`) ne smeju biti prazni.
- Link (`link`) nije obavezan. Kada ga nema, prosledi se `null`, a klik na notifikaciju je samo označi kao pročitanu.
- Link je adresa stranice unutar aplikacije i mora da počinje sa `/`, na primer `/payment/gift-cards`. Puna adresa (`https://...`) ili adresa bez početne kose crte se odbija.
- Tip mora biti jedan od tipova iz enuma `NotificationType`.

Notifikacija koja ne poštuje ova pravila se odbija izuzetkom `DomainException`. Greška se zapisuje kao Error u izlaz servera, a akcija modula pošiljaoca i dalje uspeva, jer neuspela notifikacija nikada ne obara akciju koja ju je izazvala. Zato tokom razvoja pratite izlaz servera i napišite poziv tako da su naslov i tekst uvek popunjeni, a link uvek ispravan.

Ako objekat na koji link vodi kasnije više ne postoji, o tome brine stranica tog objekta, a ne notifikacija.

## Nov tip notifikacije

Modul ne dodaje tip sam. Kada za novu funkcionalnost zatreba tip koji ne postoji, tim to traži od platformskog tima. Platformski tim dodaje vrednost u enum kontrakta i u domenski enum `NotificationType`, kao izmenu zajedničkog interfejsa.

## Zašto modul šalje, a ne pita

Za saradnju modula u projektu važi pravilo da modul koji snosi posledicu pita drugi modul kroz njegov kontrakt, a modul koji je uzrok nikada ne gura. Slanje notifikacija je namerno suprotan smer: modul u kome se nešto desilo sam pozove `SendAsync`. Razlog je zahtev da svi moduli šalju notifikacije kroz jedan zajednički interfejs, a da modul Notifications ne zna ništa o tome šta se u drugim modulima dešava. Ovaj izuzetak važi samo za notifikacije i nije uzor za druge saradnje modula.

## Testovi

Integracioni test u `Notifications.Tests` proverava da kupovina poklon kartice ostavlja primaocu nepročitanu notifikaciju tipa `GiftCard`. Za to pre svakog testa poziva `IdentityReseed.Apply` i `PaymentReseed.Apply`, pa krajnja tačka modula Payment nalazi korisnike i novčanike iz semena.
