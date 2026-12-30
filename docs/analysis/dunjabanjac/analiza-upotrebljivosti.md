# Analiza upotrebljivosti korisničkog interfejsa

Razgovor sa AI agentom o tome koliko je aplikacija laka za korišćenje. Prenete su sve poruke studenta i završni odgovori agenta. Izostavljene su kratke poruke o napretku, lokalne putanje i molba da se razgovor sačuva.

**Odabrani problem: autor ne zna šta je potrebno da objavi turu, a može i da ostane trajno blokiran**

- **Problem:** uslovi za objavu otkrivaju se tek na „Publish“, jedan po jedan. Prekratak opis ne može da se izmeni, pa takav nacrt nikad ne može da se objavi.
- **Predlog rešenja:** vođenje kroz 4 koraka, sa listom „šta još fali“ kao poslednjim korakom, i izmena opisa i vremena prevoza dok je tura nacrt.
- **Status:** problem je potvrđen u pokrenutoj aplikaciji. Rešenje je samo skicirano, nije ugrađeno ni isprobano.

**Kasnije ispravke:** neke tvrdnje iz odeljaka 3 do 7 ispravljene su u odeljku 8. Važe skice iz odeljka 9 sa dopunama iz odeljka 10.

**Ograničenja:** nije bilo pravih korisnika, a pristupačnost nije proverena čitačem ekrana.

Skice su i u obliku HTML stranica, u direktorijumu [skice](skice/). Slike ekrana su u direktorijumu [slike](slike/).

---

## 1. Šta treba analizirati

**Student:**

> zelim da uradimo analizu upotrebljivosti korisnickog intefjesa nase aplikacije. Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou , tvoja pažnja će povući u pravcu koji nije najbolji. Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom (da bude u kratkim i jasnim crtama).

**Agent:**

Van baze znanja: naše lekcije ne pokrivaju upotrebljivost, pa se oslanjam na opšte poznate kriterijume (ISO 9241, Nielsen). Ekrane sam samo prelistala kroz kod, pa su primeri ispod mesta za proveru, a ne nalazi.

**Viši cilj:** da određeni korisnik završi svoj zadatak tačno, brzo i bez frustracije. Zato se analiziraju **zadaci**, a ne ekrani jedan po jedan. U suprotnom dobiješ spisak sitnica o bojama i razmacima.

### Šta odrediti pre analize
- **Ko:** istraživač, onaj ko pravi sadržaj, administrator. Svako ima drugačije zadatke.
- **Koji zadaci:** 4–5 najvažnijih, na primer:
  - registracija → pronalazak ture → kupovina → pokretanje ture
  - pravljenje ture sa ključnim tačkama
  - pronalazak i rešavanje izazova u blizini
  - učlanjenje u klub
- **Gde:** telefon ili računar. Ture i izazovi se igraju napolju, pa je telefon tu presudan.

### Šta gledati u svakom zadatku
1. **Snalaženje:** da li korisnik zna gde da klikne? *Meni prati naše module (Exploration, Games, Social, Payment), a ne nužno ono što korisnik traži.*
2. **Tok:** ima li suvišnih koraka i slepih ulica, posebno na prelazu između modula (tura → korpa → kupljena tura)?
3. **Povratna informacija:** vidi li se da se nešto učitava, da je uspelo ili da je lista prazna, i šta dalje?
4. **Greške:** da li ih forma sprečava, da li je poruka razumljiva i da li uneti podaci ostaju?
5. **Nepovratne radnje:** ima li potvrde ili povratka kod brisanja i kupovine?
6. **Doslednost:** da li isto dugme, naziv i raspored znače isto u sva četiri modula? *Više podtimova znači veći rizik.*
7. **Jasnoća:** da li je glavna radnja uočljiva, a tekst bez tehničkih izraza?
8. **Pristupačnost:** kontrast, rad tastaturom, oznake polja, veličina dugmadi na telefonu.

### Šta izostaviti
- lični ukus („lepše bi bilo plavo“)
- nove funkcionalnosti
- kvalitet koda

### Kako zapisati nalaz
- **Zadatak i korak → šta se desilo → kome smeta → težina (1–4) → predlog**
- Težina zavisi od toga koliko ljudi pogađa, koliko često i da li blokira zadatak.
- Bez dokaza (slike ili koraka za ponavljanje) to je pretpostavka, a ne nalaz.

### Ograničenje
Ja mogu da prođem zadatke i nađem prekršaje ovih kriterijuma. Ne mogu da pokažem gde se pravi ljudi zbune. Za to neka 3–5 osoba van tima uradi iste zadatke dok ih vi ćutke posmatrate.

**Moj predlog:** počnimo od jednog zadatka, da proverimo da li ti ovakvi nalazi koriste, pa tek onda ostali.

Da li da prvi bude put istraživača od registracije do pokretanja kupljene ture, na širini telefona?

---

## 2. Dogovor o postupku

**Student:**

> da se razumemo ja necu sada ispitivati nikakve korisnike nego samo mi da prodjemo kroz program odraidimo analizu i vidimo kriticne tacke . treba da pronadjemo zajedno koji je problem meni najinteresantniji i onda za njega da smisljao resenje. sa tim na umu sad predlozi sta bi

**Agent:**

Važi, bez ispitivanja korisnika: prolazimo same kroz program, ti biraš problem, pa za njega smišljamo rešenje.

**1. Prolazak kroz 4 zadatka**, na računaru i na širini telefona:
- **Kupovina ture:** registracija → izbor ture → korpa → pokretanje. Ide kroz više modula, pa se tu tok najlakše prekine.
- **Pravljenje ture** sa ključnim tačkama: verovatno najduži unos, uz rad na mapi.
- **Izazov u blizini:** pronalazak i rešavanje. Zavisi od mape i položaja.
- **Klubovi i blogovi:** pronalazak kluba i učlanjenje. Stranica Social otvara blogove, pa proveravamo da li se klubovi lako nalaze.

**2. Kratka lista kritičnih tačaka**
- Najviše 8, bez sitnica.
- Za svaku: slika, šta smeta, kome i koliko je ozbiljno.

**3. Ti biraš problem.** Uz svaku tačku pišem i koliko je zanimljiva za rešavanje:
- ima li više mogućih rešenja, ili je popravka očigledna
- da li se poboljšanje jasno vidi (pre i posle)
- da li je izvodljivo bez novih biblioteka i velikih izmena u tuđim modulima

**4. Rešenje**
- 2–3 različite ideje sa skicom, ti biraš, pa tek onda kod.

**Gde očekujem najzanimljivije probleme** (pretpostavka iz koda, još nije provereno):
- **Glavni meni:** podeljen je po našim modulima, a ne po onome što korisnik želi da uradi.
- **Prelaz od kupovine do pokretanja ture:** da li je posle kupovine jasno šta je sledeće?

Pokrenula bih aplikaciju na tvojoj bazi `explorer`, pa bi u njoj ostali probni nalog, kupovina, tura i članstvo u klubu.

Da li da pokrenem aplikaciju na bazi `explorer` i prođem ova 4 zadatka, uz probne podatke koji ostaju u njoj?

---

## 3. Prolazak kroz aplikaciju i kritične tačke

**Student:**

> Prođi sva 4 zadatka
> Prolazim sva četiri na računaru i telefonu; probni podaci ostaju u bazi

**Agent:**

Prošla sam sva četiri zadatka i izdvojila 6 kritičnih tačaka. Najslabiji su pravljenje ture i korišćenje na telefonu, a klubovi i blogovi su najbolji deo.

| # | Problem | Šta se desi | Težina (4 = najteže) | Koliko je zanimljiv za rešavanje |
|---|---|---|---|---|
| 1 | **Tura koja ne može da se objavi** | Objavljivanje traži opis od bar 100 karaktera, a forma to ne kaže. Opis se posle ne može menjati, pa tura zauvek ostaje nacrt. Ostali uslovi se otkrivaju jedan po jedan, tek na klik. | 4 | **Visoko:** lista uslova, vođeni koraci ili izmena nacrta |
| 2 | **Izazovi na telefonu** | Dugme „Activate“ je van ekrana, u tabeli duplo široj od telefona. Ništa ne kaže da treba prevući udesno. | 4 | **Visoko:** kartice, ili izbor izazova na mapi |
| 3 | **Aktivna tura ćuti** | Piše samo „Next key point“. Nema udaljenosti, napretka ni uputstva da se položaj bira klikom na mapu. Dolazak se beleži i do 10 s kasnije, bez najave. | 3 | **Visoko:** ovo je srž aplikacije |
| 4 | **Kupovina se ne nastavlja u turu** | Posle kupovine vidiš praznu korpu i „Purchase successful“, bez linka ka turi. U spisku i dalje piše „Add to cart“. | 3 | Srednje: delom očigledna popravka |
| 5 | **Prazan novčanik** | Novi korisnik ima 0 EC, a nigde ne piše da novac dodaje samo administrator. | 3 | Srednje: više je pitanje pravila |
| 6 | **Dodavanje ključne tačke** | Forma se otvori ispod mape, van ekrana, pa klik izgleda kao da nije uspeo. Pri izboru lokacije se ne vide prethodne tačke. | 2 | Srednje: može uz broj 1 |

**Moj predlog je broj 1.** Najteži je, ima više pravih rešenja i razlika pre i posle se lako pokazuje. Ceo je u modulu Exploration, pa ga treba dogovoriti sa tim timom. Ako ti je važniji vizuelni rezultat, uzmi broj 2 (modul Games).

**Šta nisam prošla:** kviz, društveni izazov i turu do samog kraja. Registraciju sam gledala samo na računaru.

**Šta je ostalo kod tebe**
- **Verzija:** tvoj lokalni `development` kasni 187 commitova, pa sam koristila najnoviju verziju u privremenoj kopiji. Tvoj kod nisam menjala, a aplikaciju sam ugasila.
- **Baza `explorer`:** primenjeno je 5 novih migracija. Dodati su 2 probna naloga, 2 ture i 1 izazov (nazivi počinju sa „Proba:“), 50 EC, kupovine i članstvo u klubu Danubius. Slike probnih tačaka se kod tebe neće videti.
- **Rezervna kopija baze** od pre toga je sačuvana lokalno (putanja je izostavljena).
- **Slike** su u direktorijumu [slike](slike/).

Koji problem biraš da za njega smislimo 2–3 rešenja?

![Objavljivanje ture: prikazan je samo prvi neispunjen uslov](slike/1-objavljivanje-ture.jpg)

![Izazovi na telefonu: dugme za aktiviranje je van ekrana](slike/2-izazovi-telefon.jpg)

![Aktivna tura na telefonu](slike/3-aktivna-tura.jpg)

![Ekran posle kupovine](slike/4-posle-kupovine.jpg)

---

## 4. Obrazloženje problema 1 i 2

**Student:**

> ajde mi u kratkim crtama bolje obrazlozi 1 i 2 i sto bi sta bilo dobro ispitiati

**Agent:**

### 1. Tura koja ne može da se objavi

**U čemu je problem**
- Za objavu treba 5 stvari: opis od bar 100 karaktera, vreme prevoza, veličina grupe, bar 2 ključne tačke i izračunata dužina.
- Forma unapred pominje samo veličinu grupe.
- Ostalo saznaješ klikom na „Publish“, i to jednu po jednu grešku.
- Uslovi se popunjavaju na tri mesta: u formi, u tabeli „My tours“ i na stranici ključnih tačaka.
- Kratak opis je ćorsokak: ne može da se izmeni, a nacrt ne može ni da se obriše. Autor mora sve ispočetka.

**Šta ispitati**
- Kada reći uslove: pri pravljenju, stalno uz nacrt ili tek pri objavi?
- Da li je izostavljena izmena opisa namerna odluka ili propust? To zna Exploration tim.
- Da li autor treba da završi sve odjednom ili da se vraća nacrtu?
- Da li je dovoljna lista „šta još fali“ sa linkovima, ili treba vođenje kroz korake?

### 2. Izazovi na telefonu

**U čemu je problem**
- Tabela ima 9 kolona i široka je 709 px, a na telefonu se vide 343 px.
- „Activate“, glavna radnja, u poslednjoj je koloni, van ekrana.
- Tu je i poruka „Get 12 m closer“, pa igrač ne vidi ni zašto ne može da počne.
- Deo kolona je često prazan, a ipak zauzima mesto.
- Tekst ume da zbuni: „Distance 10“ uz „Get 1 m closer“, ili „Starts at 12:08“ bez dana.

**Šta ispitati**
- Šta igraču treba na prvi pogled? Moja pretpostavka: naziv, udaljenost, XP i dugme.
- Šta je polazna tačka: mapa ili spisak? Nisam proverila šta se desi na klik na oznaku na mapi.
- Da li kartice koristiti samo na telefonu ili svuda? Ture i klubovi ih već imaju.
- Gde se još ovo javlja? Isti stil tabele koristi 37 fajlova, a videla sam ga i na „My tours“ i na ključnim tačkama.

### Razlika
| | 1. Objavljivanje | 2. Telefon |
|---|---|---|
| **Vrsta problema** | tok i pravila | raspored i prioriteti |
| **Šta se menja** | verovatno i server i klijent | verovatno samo klijent |
| **Kome smeta** | autorima | svim igračima na telefonu |

I dalje predlažem **broj 1**: tu se zaista smišlja kako voditi korisnika, dok je kod broja 2 pravac (kartice) prilično jasan. Broj 2 je bolji ako hoćeš manji zahvat i brz, vidljiv rezultat.

Da krenemo od broja 1 i da ti skiciram 2–3 različita rešenja?

---

## 5. Tri rešenja za objavljivanje ture

**Student:**

> Skiciraj za objavljivanje
> Crtam 2–3 različita rešenja za objavljivanje ture, bez pisanja koda

**Agent:**

![Skica: objavljivanje ture tri resenja](skice/1-objavljivanje-ture-tri-resenja.png)

Razlika je u tome koliko aplikacija vodi autora: **A** samo pokazuje šta fali, **B** ga vodi redom, a **C** sve skuplja na jedno mesto.

| | A. Lista „šta još fali“ | B. Vođeni koraci | C. Jedna stranica nacrta |
|---|---|---|---|
| **Kako radi** | Uz svaki nacrt stoji 5 uslova i link do mesta gde se rešavaju | Četiri koraka, uz mogućnost da se sačuva i nastavi kasnije | Sve se uređuje na jednom mestu, a lista uslova je stalno vidljiva |
| **Najbolje za** | autora koji se vraća nacrtu | autora koji prvi put pravi turu | autora koji često menja ture |
| **Slabost** | i dalje se ide na više stranica | iskusnom autoru je sporo, a izmena jedne stvari traži traženje koraka | duga stranica, posebno na telefonu |
| **Obim posla** | mali | srednji do veliki | veliki |

**Bez obzira na izbor, treba dodati:**
- izmenu opisa dok je tura nacrt, jer bez nje ćorsokak ostaje; to traži i malu izmenu na serveru
- napomenu o 100 karaktera već u formi za pravljenje ture

**Predlažem A:**
- rešava oba glavna problema: ćorsokak i otkrivanje uslova jedan po jedan
- postojeće stranice ostaju, pa je izmena mala
- lista uslova kasnije može da se prenese u C, pa posao ne propada

**Otvoreno pitanje za A:** ko proverava uslove. Predlažem da server vrati sve što fali odjednom. Ako ih klijent proverava sam, isto pravilo stoji na dva mesta i može da se raziđe.

Sve ovo je u modulu Exploration, pa pre koda treba dogovor sa tim timom.

Da razradim rešenje A do detalja: izgled na računaru i telefonu, tekstove i ponašanje svakog linka?

---

## 6. Poređenje liste i koraka

**Student:**

> meni su interesantni a i b . mislim da je a dobro da se kratko vidi pregled sta fali i da moze da imeni a b da je dobro jer jednostavno vodi kroz ceo proces prav;jenja tura. nisi me dovoljno ubedio za a . ajde razmisli jos jednom izmedju ova dva i u kratkim crtama ih uporedi i obrazlozi

**Agent:**

U pravu si, i menjam predlog: **B kao glavni tok, a A kao njegov poslednji korak.** A sam branila uglavnom time što je manji posao, a to nije razlog koji pomaže autoru.

### Poređenje

| | A. Lista | B. Koraci |
|---|---|---|
| **Pitanje na koje odgovara** | „Šta mi još fali?“ | „Šta sad da radim?“ |
| **Prva tura** | slabije: vidiš 5 stavki, ali sama biraš redosled i ideš po stranicama | **bolje:** jedna stvar odjednom |
| **Povratak nacrtu** | **bolje:** odmah vidiš šta fali | slabije: tražiš pravi korak |
| **Izmena jedne stvari** | **bolje:** jedan klik | sporije |
| **Kad saznaš uslov** | posle pravljenja nacrta | **dok popunjavaš to polje** |
| **Uzrok problema** | ublažava ga: uslovi su vidljivi, ali je posao i dalje na tri mesta | **rešava ga:** posao je u jednom toku |

### Zašto zajedno
- A i B pokrivaju različite trenutke: B pravljenje, A proveru i povratak.
- B ionako mora da ima završnu proveru pre objave, a to je upravo lista A.

### Kako bi radilo
1. **Osnovno:** naziv, opis sa brojačem do 100 karaktera, težina, oznake i cena. Na kraju koraka nastaje nacrt.
2. **Ključne tačke:** bar 2, na mapi koja prikazuje i prethodne.
3. **Detalji:** vreme prevoza i veličina grupe.
4. **Pregled i objava:** lista A. Klik na stavku vodi pravo na njen korak.

Nacrt iz „My tours“ otvara se **odmah na koraku 4**, pa autor koji se vraća ne prolazi sve ispočetka.

### Na šta paziti
- Koraci ne smeju da zaključavaju: autor može da preskoči korak i vrati se kasnije. Uslovi važe samo za objavu.
- Na serveru već postoje ključne tačke, vreme prevoza, veličina grupe i cena. Nedostaje izmena osnovnih podataka, bez koje povratak na korak 1 nema smisla.
- Posao je veći nego za samo A, najviše na klijentu. Ako ponestane vremena, prvo se uradi korak 4 sa izmenom opisa, jer i sam uklanja ćorsokak.

Da skiciram sva 4 koraka ovog spojenog rešenja, za računar i telefon?

---

## 7. Spojeno rešenje i povratak na nacrt

**Student:**

> da skiciraj i nije mi jasno da li bi onda osoba isla kroz korake i ako napusti na pola da li bi imala a ili b . takodje kako tu onda a uopste daje svoj znacaj

**Agent:**

![Skica: pravljenje ture koraci racunar](skice/2-pravljenje-ture-koraci-racunar.png)

![Skica: pravljenje ture koraci telefon](skice/3-pravljenje-ture-koraci-telefon.png)

**Ako autor ode na pola, kad se vrati vidi A.** Iz A se jednim klikom vraća u B, tačno na korak koji nije završio.

### Šta se tačno desi
1. Autor završi korak 1 i tura se sačuva kao nacrt.
2. U koraku 2 doda jednu tačku i ode. Ta tačka ostaje sačuvana.
3. Kasnije u „My tours“ otvori nacrt i dolazi na **korak 4, listu A**: „1 of 5 ready“.
4. Klikne „Continue with key points“ i nastavlja u **koraku 2**.

Ako ode **pre kraja koraka 1**, ništa nije sačuvano. Isto važi za polja koja je započeo, a nije sačuvao. Zato aplikacija treba da ga upozori pre izlaska.

### Čemu onda služi A
B vodi **kroz posao**, a A pokazuje **gde si stao**. Lista A ima tri uloge:

- **Povratak:** posle nedelju dana autor ne pamti šta je uradio. Bez A bi morao da prelistava korake.
- **Provera pred objavu:** vidi svih 5 uslova odjednom, umesto grešku po grešku.
- **Brza izmena:** ako hoće da promeni samo opis, klikne „Edit“ i ne prolazi ostale korake.

Ko sve uradi iz prve, A vidi samo na kraju, kao potvrdu da je sve spremno.

### Kako se ponaša glavno dugme na listi A
| Stanje | Dugme |
|---|---|
| Nešto fali | „Continue with…“ i prvi nedovršen korak |
| Sve je spremno | „Publish“ |

Tako nema klika na „Publish“ koji se završi greškom zbog uslova koji fali.

### Šta bih još proverila pre koda
- Koliko dugo traje korak 2 na telefonu, jer su tu mapa, slika i tekst zajedno.
- Da li Exploration tim prihvata izmenu osnovnih podataka dok je tura nacrt.

Da ovo pretočim u kratak predlog za Exploration tim: problem, rešenje, skice i šta se menja na serveru i klijentu?

---

## 8. Provera tvrdnji

**Student:**

> ajde proveri jos to sto si rekao

**Agent:**

Predlog i dalje stoji, ali sam našla **tri stvari koje moraju da se isprave u skici**. Aplikacija je opet ugašena.

### 1. Korak 2 na telefonu: jeste predugačak
- Za jednu tačku treba bar 7 radnji: otvori formu, naziv, opis, izaberi sliku, otpremi je, klikni na mapu i sačuvaj. Za obavezne dve tačke to je bar 14.
- Dugme „Save“ je skoro tri ekrana niže od vrha stranice.
- Koliko to traje stvarnoj osobi nisam merila.

**Izmena skice:** dodavanje tačke je poseban ekran, samo sa formom. Slika se otprema čim se izabere, pa otpada jedan klik.

### 2. Izmena nacrta: nisam našla prepreku
- Pravilo „menja se samo dok je nacrt“ već važi za cenu, veličinu grupe i ključne tačke. Opis bi pratio isti obrazac.
- Modul Payment dobija samo objavljene ture, pa mu izmena nacrta ne smeta.
- Nisam našla PR koji ovo već rešava. Pretraga nije bila potpuna, jer se GitHub jednom nije odazvao.
- Da li je izostavljeno namerno, i dalje zna samo Exploration tim.

### 3. Šta sam ranije pogrešno rekla ili propustila
| Ranije | Zapravo |
|---|---|
| Fali samo izmena osnovnih podataka | Ni **vreme prevoza** ne može da se ispravi. Uneto 30 min nisam mogla da promenim u 45. |
| Dužina je peti uslov na listi | Autor je ne unosi, računa se sama. Lista treba da ima **4 stavke**, a dužina da se pojavi samo ako računanje ne uspe. |
| Autor može slobodno da ode iz koraka 2 | Ako ode odmah posle čuvanja tačke, dužina ostaje neizračunata i **blokira objavu**. Izračuna se tek kad ponovo otvori ključne tačke. |
| Aplikacija treba da upozori pre izlaska | Takvo upozorenje još ne postoji nigde u aplikaciji. Po pravilima projekta to je nov obrazac i prvo se dogovara. |

**Za server sada treba:** izmena osnovnih podataka i izmena vremena prevoza, obe samo dok je tura nacrt.

U bazi `explorer` probna tura „Proba: šetnja kroz centar“ sada ima i drugu tačku i vreme prevoza.

Da ispravim skice prema ovome i napišem kratak predlog za Exploration tim?

---

## 9. Ispravljene skice i odgovori na tri pitanja

**Student:**

> zelim da ispravi skicu prema predlozima i zelim da mi kazes da prodjemo kako bi na ove 3 stvari odgovorili spram naseg prolaska i ako treba da jos doradimo nesto u analizi:
>
> 1. Kakvu si analizu sproveo.
> 2. Šta je bio problem na koji si se fokusirao u koraku 3.
> 3. Šta je rešenje tog problema.

**Agent:**

![Skica: pravljenje ture racunar ispravljeno](skice/4-pravljenje-ture-racunar-ispravljeno.png)

![Skica: pravljenje ture telefon ispravljeno](skice/5-pravljenje-ture-telefon-ispravljeno.png)

Skice su ispravljene:
- **Korak 2:** na telefonu je nova tačka poseban ekran, a na mapi se vide i prethodne.
- **Korak 3:** vreme prevoza može da se izmeni ili ukloni.
- **Korak 4:** lista ima 4 uslova, a dužina se samo prikazuje.

### Odgovori na tri pitanja

**1. Kakva je analiza sprovedena?**
- Stručni pregled kroz zadatke, bez ispitivanja korisnika, uz pomoć AI alata.
- Četiri zadatka u pokrenutoj aplikaciji: kupovina ture, pravljenje ture, izazov u blizini, klubovi i blogovi. Glavni ekrani su gledani na računaru i na širini telefona.
- U svakom zadatku: snalaženje, tok, povratna informacija, greške i jasnoća.
- Rezultat je 6 kritičnih tačaka sa ocenom težine od 1 do 4. Nalazi za izabrani problem su dodatno provereni u kodu.

**2. Koji problem je u fokusu?**
- **Autor ne zna šta je potrebno da objavi turu, a može i da ostane trajno blokiran.**
- Uslovi se otkrivaju tek na „Publish“, jedan po jedan, a popunjavaju se na tri mesta.
- Prekratak opis ne može da se izmeni, pa nacrt nikad ne može da se objavi.
- Izabran je jer je najteži (4 od 4) i ima više mogućih rešenja.

**3. Šta je rešenje?**
- **Vođenje kroz 4 koraka:** osnovno, ključne tačke, detalji, pregled. Svaki uslov se vidi tamo gde se popunjava.
- **Lista „šta još fali“** kao poslednji korak i mesto na koje se autor vraća nedovršenom nacrtu.
- **Izmena opisa i vremena prevoza** dok je tura nacrt, čime nestaje ćorsokak.
- Razmatrane su tri ideje. Spojene su lista i koraci, jer koraci vode kroz posao, a lista pokazuje dokle se stiglo.

### Šta još doraditi u analizi

**Vredi uraditi, jer se tiče izabranog problema:**
1. **Objavljivanje do kraja kroz ekran.** Probnu turu sam objavila direktno preko servera, pa uspešnu objavu nisam videla očima autora.
2. **Pravljenje ture iz upitnika i iz zone na mapi.** Koriste istu formu, pa korak 1 mora da zadrži njihov predlog. To u skici još ne postoji.
3. **Pristupačnost tih ekrana:** tastatura, kontrast i oznake polja. Najavila sam je na početku, ali je nisam sistematski proverila.

**Može da ostane kao navedeno ograničenje:** kviz, društveni izazov, tura do kraja i odsustvo pravih korisnika.

Da uradim ove tri dorade i dopunim odgovore i skicu?

---

## 10. Tri dorade analize

**Student:**

> odradi i ta tri

**Agent:**

![Skica: pravljenje ture dopune skice](skice/6-pravljenje-ture-dopune-skice.png)

Sve tri dorade su gotove i **rešenje ostaje isto**, uz tri dopune skice. Izmenjeni su samo ekrani na crtežu iznad, a ostali koraci važe kao ranije.

### Šta se pokazalo

**1. Objavljivanje do kraja**
- Tura je uspešno objavljena kroz ekran. I sa dovoljno dugim opisom objava je odbijena **3 puta**: zbog vremena prevoza, veličine grupe, pa ključnih tačaka.
- Posle uspeha nema poruke, samo se oznaka „Draft“ promeni u „Published“.
- **Dopuna:** potvrda sa dugmetom „View tour“.

**2. Tura iz upitnika i iz zone**
- Predlog popuni težinu i oznake tek na klik „Use suggestion“, a ta polja su niže, van ekrana.
- Tražena oblast iz upitnika vidi se samo pri pravljenju. Kod biranja tačaka, gde je najpotrebnija, više je nema.
- Kod zone je obrnuto: pri pravljenju nema mape. Po kodu se zona vidi kod tačaka, ali to nisam isprobala.
- **Dopuna:** predlog je odmah upisan u polja, a oblast ostaje na mapi u koraku 2.

**3. Pristupačnost**
- **Dobro:** kontrast teksta je bar 6,5:1 (preporuka je 4,5:1), a polja u formi tačke imaju oznake.
- **Loše:** lokacija ne može da se izabere tastaturom, pa bez miša ili dodira nema ni ključne tačke, ni objave.
- **Loše:** kad se forma otvori, fokus se izgubi, a poruke o greškama nisu povezane sa poljima za čitače ekrana.
- **Dopuna:** koordinate mogu i da se ukucaju. Fokus ide na početak forme, a greške se vezuju za polja.

### Dopuna odgovora
- **Na 1. pitanje dodaj:** „Izabrani tok je prođen do uspešne objave, uključujući turu iz upitnika, i proverena je osnovna pristupačnost.“
- **Na 2. dodaj:** „I autor sa ispravnim opisom biva odbijen tri puta pre objave.“
- **Na 3. dodaj:** „Predlog iz upitnika ili zone prati autora kroz korake, lokacija može i da se ukuca, a objava se jasno potvrđuje.“

Analiza je sada dovoljna za sva tri pitanja. Kao ograničenje navedi da nije bilo pravih korisnika i da pristupačnost nije proverena čitačem ekrana.

**U bazi `explorer` su novi:** 4 probna naloga, 1 upitnik sa 5 odgovora, 3 pretrage na mapi i objavljena tura „Proba: reka i istorija“. Aplikacija je ugašena.

Da sve ovo spojim u jedan dokument za predaju, sa odgovorima, slikama i skicama?
