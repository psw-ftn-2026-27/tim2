# Analiza bezbednosti aplikacije

Razgovor sa agentom (Claude Code) o tome da li su podaci i nalozi korisnika stvarno zaštićeni. Poruke su prenete u celosti; izostavljene su samo kratke poruke o napretku i molba da se razgovor sačuva. Analiziran je kod na commitu `a0ceec1`, pa se brojevi linija odnose na njega.

**Odabrani problem: pogađanje lozinke bez ograničenja (problem A)**

- **Problem:** prijava ne broji pogrešne pokušaje. U probi je posle 100 pogrešnih lozinki tačna odmah prošla.
- **Predlog rešenja:** zaključavanje naloga posle 5 grešaka na 5 minuta, zatim ograničenje po adresi na prijavi.
- **Status:** problem je potvrđen probom. Rešenje nije ugrađeno ni isprobano.

Skripte kojima su nalazi provereni su u direktorijumu [probe](probe/README.md).

> **Ispravka problema D:** u odeljku 2 piše da ukradena prijava važi do 6 sati. To važi van razvojnog režima (`appsettings.json`). U razvojnom režimu, koji koristi i naš Docker, važi 60 minuta (`appsettings.Development.json`). Greška je uočena tek pri čuvanju razgovora.

**Nije provereno:** da li server šalje previše podataka, da li opasan sadržaj može da uđe, kao ni tajne, podešavanja i biblioteke (pitanja 4, 5 i 6).

Lozinka `Beograd1!` u odeljku 3 je izmišljen primer.

---

## 1. Šta treba analizirati

**Student:**

> Želim da sprovedemo analizu bezbednosti kompletne aplikacije u ovom rešenju, gde me zanima da li su podaci i nalozi korisnika stvarno zaštićeni.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj bezbednost), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

**Agent:**

Van baze znanja: „Analiziraj bezbednost" je preširoko, pa je bolje da analizu podelimo na konkretna pitanja. Samo sam na brzinu pogledao kod da spisak prilagodim aplikaciji. Ovo su mesta za proveru, **ne pronađene greške**.

| # | Pitanje | Primer kod nas |
|---|---|---|
| 1 | **Mogu li da diram tuđe?** | Promenim broj u adresi i otvorim tuđu kupovinu ili izmenim tuđu turu. |
| 2 | **Može li neko da uđe u tuđ nalog?** | Pogađa lozinku bez ograničenja, ili sam sebi dodeli ulogu administratora. |
| 3 | **Može li novac da se prevari?** | Isti kupon, gift kartica ili povraćaj novca iskoriste se dvaput, ili korisnik sam pošalje cenu. |
| 4 | **Da li server šalje previše?** | Vidi se tuđ email ili lokacija, sadržaj nekupljene ture ili tačan odgovor kviza. |
| 5 | **Može li opasan sadržaj da uđe?** | U opis bloga neko ubaci kod koji se pokrene kod čitaoca i ukrade mu prijavu, ili otpremi lažnu sliku. |
| 6 | **Jesu li tajne i podešavanja bezbedni?** | Lozinka baze ili ključ za prijavu stoje u kodu, ili biblioteka ima poznatu rupu. |

**Najvažnije je prvo pitanje.** Skoro svi korisnici imaju istu ulogu, `explorer`. Zato provera uloge ne razdvaja Anu od Marka: kod mora svaki put da proveri i da li je stvar baš njena. Takva greška se lako previdi, jer sve radi normalno dok neko namerno ne proba tuđe.

Da mi pažnja ne odluta, predlažem tri pravila:
- **Proveravam sve redom**, svaku adresu na serveru, a ne nekoliko primera.
- **Svaki nalaz ima dokaz**: mesto u kodu, šta bi napadač uradio i kolika je šteta.
- **Na kraju piše i šta nije provereno**, da „nema nalaza" ne zvuči kao „sve je bezbedno".

Išao bih redom 1, 2, 3, pa ostalo, jer prva tri najdirektnije štite naloge, podatke i novac. U analizi samo čitam kod i ništa ne menjam.

Da li da počnem od prvog pitanja, „mogu li da diram tuđe", kroz sve module?

---

## 2. Analiza pitanja 1, 2 i 3

**Student:**

> Da, pokreni analizu za pitanja 1, 2 i 3, kroz sve module, po pravilima koja si predložio. Za svaki problem napiši koliko je ozbiljan, dokaz iz koda i predlog rešenja. Na kraju mi daj kratak spisak problema, od najozbiljnijeg, jednostavnim rečima. Pitanja 4, 5 i 6 navedi kao neprovereno.

**Agent:**

Analiza pitanja 1, 2 i 3 je gotova. **Tuđe podatke nisam uspeo da otvorim ni izmenim ni u jednom modulu, ali nalozi i novac imaju ozbiljne rupe.** Najteže sam isprobao na privremenoj kopiji, koju sam obrisao. Tvoj projekat nije menjan.

#### 1. Mogu li da diram tuđe?
**Nema nalaza.** Prošao sam sve adrese na serveru. Kod uzima korisnika iz prijave i proverava da li je stvar njegova (npr. `DiscountManagementService.cs:76`, `Club.cs:80`).

#### 2. Može li neko da uđe u tuđ nalog?

**A. Lozinka može da se pogađa bez ograničenja: visoko**
- **Dokaz:** `IdentityController.cs:43` samo proverava lozinku i ne broji greške. Posle 100 pogrešnih pokušaja za oko 5 sekundi, tačna lozinka je odmah prošla.
- **Rešenje:** privremeno zaključati nalog posle, na primer, 5 grešaka.

**B. Administrator sa javno poznatom lozinkom: visoko ako je aplikacija dostupna drugima, inače nisko**
- **Dokaz:** Docker radi u razvojnom režimu (`docker-compose.yml:25`), pa u praznoj bazi pravi `admin1@explorer.dev`. Lozinka piše u README-u i u `IdentityModuleInitializer.cs:13`. Admin može da dodaje novac.
- **Rešenje:** demo naloge praviti samo kad se to izričito uključi.

**C. Može da se registruje tuđ email: srednje**
- **Dokaz:** `IdentityController.cs:23-34` odmah prijavljuje korisnika, bez potvrde adrese. Gift kartica poslata na taj email stiže lažnom vlasniku.
- **Rešenje:** potvrda emaila pre korišćenja naloga.

**D. Ukradena prijava važi do 6 sati: nisko**
- **Dokaz:** `Host.Api/appsettings.json:16`; odjava je briše samo u pregledaču (`auth.ts`).
- **Rešenje:** skratiti trajanje.

#### 3. Može li novac da se prevari?

**E. Isti novac može da se potroši više puta: visoko**
- **Dokaz:** `GiftCardGiftingService.cs:41-51` proveri stanje pa sačuva, a `WalletConfiguration.cs` nema zaštitu od istovremenih zahteva. Slao sam po 5 kupovina odjednom. U 1 od 8 proba prošlo je svih 5, pa je stanje sa 170 palo na **-680 EC**.
- **Rešenje:** dodati `xmin` i vreme poslednje promene novčanika. Sam `xmin` ovde nije dovoljan (objašnjeno u `backend/AGENTS.md`).

**F. Ista gift kartica može da se iskoristi dvaput: srednje**
- **Dokaz:** `GiftCardConfiguration.cs` nema istu zaštitu. U probi nad bazom oba korišćenja su sačuvana. Kroz celu kupovinu nisam probao; tu je teže, jer traži dve različite korpe u istom trenutku.
- **Rešenje:** dodati `xmin` na gift karticu.

**G. Kupi, pogledaj, vrati novac: nisko**
- **Dokaz:** kupac odmah vidi sve tačke ture (`TourReadRepository.cs:159`), a povraćaj brani samo započeta tura (`TourPurchaseToken.cs:100`). U probi je video skrivenu tačku i povraćaj je prošao.
- **Rešenje:** odlučiti da li je to prihvatljivo ili tačke prikazati tek posle početka ture.

Cenu ne može da pošalje korisnik, a dvostruki povraćaj je već sprečen. Kupon može da se koristi neograničeno puta; iz koda ne vidim da li je to namera.

#### Kratak spisak, od najozbiljnijeg
1. Isti novac može da se potroši više puta (E).
2. Lozinka može da se pogađa bez kraja (A).
3. Admin lozinka je javna, ako aplikaciju otvorite drugima (B).
4. Neko može da otvori nalog na tuđ email (C).
5. Ista gift kartica možda može da prođe dvaput (F).
6. Ukradena prijava dugo važi (D).
7. Tura može da se pogleda pa vrati (G).

#### Nije provereno
- **Pitanje 4:** da li server šalje previše podataka.
- **Pitanje 5:** da li opasan sadržaj može da uđe.
- **Pitanje 6:** tajne, podešavanja i biblioteke.

A, B, C i D pripadaju platformskom timu, E i F timu za Payment, a G traži dogovor sa timom za Exploration.

Da li da prvo popravim novčanik (E), uz izmenu baze koju ta popravka traži?

---

## 3. Problem A: pogađanje lozinke

**Student:**

> Ne popravljaj ništa, ovo je samo analiza.
>
> Najviše me zanima problem A, pogađanje lozinke bez ograničenja. Objasni mi detaljnije, jednostavnim rečima i na primeru, šta je problem i kako bi rešenje izgledalo kod nas. Pokaži mi i kratak primer koda, ali ga ne upisuj u projekat.

**Agent:**

Van baze znanja: Zamisli bravu sa šifrom na kojoj lopov može da proba koliko god puta hoće, a niko ga ne zaustavlja. Tako sada radi naša prijava.

**Primer:** Ana ima lozinku `Beograd1!`. Napadač zna njen email i pusti program koji redom proba česte lozinke. U mojoj probi je 100 pokušaja trajalo oko 5 sekundi, što je oko **1,7 miliona dnevno**. Kad program pogodi, napadač ulazi kao Ana i može da potroši njen novac.

**Rešenje:** posle 5 grešaka nalog se zaključa na 5 minuta. Napadač tada ima najviše oko **1.440 pokušaja dnevno** po nalogu. Ana posle uspešne prijave opet kreće od nule.

Biblioteka koju već koristimo za naloge ovo ume, samo je naš kod za prijavu ne pita. Kolone za broj grešaka i zaključavanje već postoje, pa **baza ne mora da se menja**.

Prvo, pravilo u `IdentityModuleExtensions.cs`:

```csharp
services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
```

Zatim provera u metodi `Login`, u `IdentityController.cs`:

```csharp
var user = await _userManager.FindByEmailAsync(dto.Email);

// Nalog ne postoji ili je trenutno zaključan.
if (user is null || await _userManager.IsLockedOutAsync(user))
{
    return InvalidLogin();
}

if (!await _userManager.CheckPasswordAsync(user, dto.Password))
{
    await _userManager.AccessFailedAsync(user); // zabeleži grešku
    return InvalidLogin();
}

await _userManager.ResetAccessFailedCountAsync(user); // kreni od nule
```

`InvalidLogin()` bi bila mala metoda koja vraća istu poruku kao sada: „Invalid email or password." Poruka je ista i za zaključan nalog, da napadač ne sazna previše.

**Šta ovo ne rešava:**
- Neko može namerno da greši i tako zaključa Anu. Zato je zaključavanje kratko.
- Napadač može da proba jednu čestu lozinku na mnogo naloga. Za to bi trebalo ograničiti i broj pokušaja sa iste adrese na internetu.

Ovaj kod je samo primer: nisam ga pokretao niti upisao u projekat. Izmena pripada platformskom timu.

Da li je jasno zašto se posle uspešne prijave broj grešaka vraća na nulu?

---

## 4. Namerno zaključavanje naloga

**Student:**

> Jasno je: ako se greške ne vrate na nulu, Ana bi se vremenom zaključala zbog nekoliko običnih grešaka, iako se između uspešno prijavljivala.
>
> Zanima me još ono što si naveo kao manu. Ako neko namerno greši i stalno zaključava Anin nalog, kako to da ublažimo? Da li je bolje zaključavanje naloga, ograničenje po adresi ili oba, i šta predlažeš za našu aplikaciju?

**Agent:**

Van baze znanja: Predlažem **oba**, jer svako zaustavlja drugi napad:

| Napad | Zaključavanje naloga | Ograničenje po adresi |
|---|---|---|
| Mnogo lozinki na Anin nalog | zaustavlja | samo usporava, jer napadač može da menja adrese |
| Jedna česta lozinka na mnogo naloga | ne pomaže | pomaže |
| Namerno zaključavanje Ane | **ono ga i omogućava** | skoro ne pomaže |

Poslednji red je važan: za stalno zaključavanje Ane dovoljno je 5 grešaka na svakih 5 minuta. To je toliko malo da ga razumno ograničenje po adresi ne bi primetilo.

**Kako se to ublažava:** greške se broje za par „Anin nalog + adresa“. Kad napadač pogreši 5 puta, blokira se samo njegova adresa za Anin nalog, a Ana sa svoje i dalje ulazi. Ako napadač koristi mnogo adresa, i dalje treba zaključavanje celog naloga, ali tek posle npr. 50 grešaka. Mana nije potpuno rešena, ali je napad mnogo teži.

**Za našu aplikaciju predlažem ovaj redosled:**
1. **Zaključavanje naloga** posle 5 grešaka na 5 minuta. To je najmanja izmena i rešava najveći problem.
2. **Ograničenje po adresi** na prijavi, npr. 20 pokušaja u minuti. Ne sme biti prestrogo, jer ceo fakultet može da ima istu adresu.
3. **Brojanje po paru** samo ako namerno zaključavanje postane stvaran problem. Traži više našeg koda.

Do tada bih manu prihvatio: Ana ne može da se prijavi dok zaključavanje traje, ali ne gubi ni novac ni podatke. Ako je već prijavljena, ostaje prijavljena, jer se zaključavanje proverava samo pri prijavi.

**Zamka kod nas:** u Dockeru svi zahtevi do servera prolaze kroz nginx, pa server sada vidi njegovu adresu umesto korisnikove. Bez dodatnog podešavanja bi korak 2 sve korisnike brojao kao jednog, pa bi napadač mogao svima da blokira prijavu.

Ograničenje po adresi sada ne postoji nigde u aplikaciji. ASP.NET Core ga već ima ugrađeno, pa ne treba nova biblioteka, ali o koracima 1 i 2 odlučuje platformski tim. Ništa nisam menjao u projektu.

Da li ti je jasno zašto brojanje po paru štiti Anu, a obično ograničenje po adresi ne?

---

## 5. Zaključak

**Student:**

> Jasno je: kod brojanja po paru blokira se samo napadačeva adresa za Anin nalog, a Ana sa svoje i dalje može da uđe.
