# Razgovor: analiza upotrebljivosti korisničkog interfejsa

Zapis razgovora sa agentom Claude Code (model Opus 5.6) od 31. 12. 2026. Poruke korisnika i odgovori agenta preneti su u celini. Koraci između njih (čitanje koda, pokretanje aplikacije) sažeti su u odeljcima „Šta je agent radio".

**Status nalaza:** svi nalazi su preliminarni i potiču samo iz čitanja koda. Prolaz kroz aplikaciju u pregledaču je pripremljen, ali nije izvršen.

**Propratni sadržaj:** [`chrome-pomocna-skripta.js`](chrome-pomocna-skripta.js) je pomoćna skripta za vođenje aplikacije kroz Chrome (biblioteka `puppeteer-core`, frontend na portu 4300). Napisana je tokom razgovora, ali nikada nije pokrenuta. Nije deo aplikacije i ne uvodi zavisnost u projekat.

---

## 1. Šta analizirati

### Korisnik

> Želim da sprovedemo analizu upotrebljivosti korisnickog interfejsa u ovom rešenju.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

### Šta je agent radio

Pregledao je indeks baze znanja (nijedna lekcija ne pokriva upotrebljivost), `frontend/AGENTS.md`, spisak ruta i šablona i nekoliko ekrana.

### Agent

Van baze znanja: nijedna lekcija ne pokriva upotrebljivost, pa je ovo opšte znanje primenjeno na naš frontend.

Tvoja briga je opravdana. Na zahtev „analiziraj kvalitet UI-ja" verovatno bih išao ekran po ekran i komentarisao izgled i kod. Upotrebljivost je drugo pitanje: **može li određeni korisnik da završi određeni zadatak, bez zastoja i grešaka?** Zato je jedinica analize **zadatak**, a ne ekran.

#### Šta analizirati

| Dimenzija | Pitanje | Primer kod nas |
|---|---|---|
| **1. Pronalaženje** | Zna li korisnik gde da krene i kako da nastavi? | Imamo preko 80 ruta, a u glavnoj navigaciji samo nekoliko stavki. Kako turista stiže do svojih ranijih obilazaka? |
| **2. Tok zadatka** | Ima li suvišnih koraka, prekida ili ćorsokaka? | Tura → korpa → kupovina → pokretanje prolazi kroz dva modula. Vodi li svaki korak u sledeći? |
| **3. Razumljivost** | Jesu li nazivi i pravila jasni nekome ko ne zna naš domen? | Da li se razlikuju *challenge*, *treasure hunt* i *peak conquest*? |
| **4. Povratna informacija** | Vidi li korisnik šta se dešava i šta je uspelo? | Učitavanje, prazna lista, uspešno čuvanje, izgubljena veza |
| **5. Greške** | Da li ih UI sprečava i pomaže u oporavku? | Dugačka forma za *treasure hunt*: šta ostaje uneto posle greške? Traži li se potvrda pre nepovratne akcije? |
| **6. Doslednost** | Radi li ista stvar isto u svim modulima? | Module prave različiti podtimovi, pa je ovde rizik povećan |
| **7. Pristupačnost** | Može li se koristiti tastaturom, uz dobar kontrast i na telefonu? | Obilazak ture se izvodi na terenu, a mape se teško koriste bez miša |

Ako moraš da biraš, počni od **1, 2 i 6**. Takvi problemi se lako previde kada svaki podtim gleda samo svoj modul.

#### Šta mi treba da ne odlutam

- **Uloga i zadatak:** npr. „turista prvi put kupuje i pokreće turu".
- **Dokaz uz svaki nalaz:** gde se javlja, šta korisnik pokušava i šta ga sprečava. Bez toga je nalaz samo utisak.
- **Ozbiljnost:** *blokira zadatak*, *usporava ga* ili *sitna smetnja*.
- **Van opsega:** estetika, kvalitet koda, arhitektura i predlozi novih funkcionalnosti.

#### Ograničenje

Iz koda mogu dobro da procenim doslednost, stanja i poruke. Za tok i pronalaženje treba proći kroz pokrenutu aplikaciju. Ni to ne zamenjuje stvarne korisnike: ja nalazim *verovatne* probleme, a 3 do 5 ljudi koji prvi put rade isti zadatak pokazaće koji su stvarni.

#### Predlog za početak

Krenuo bih od tri zadatka:

1. **Turista** pronalazi turu, kupuje je i pokreće.
2. **Autor** pravi turu, dodaje ključne tačke i objavljuje je.
3. **Turista** pronalazi izazov u blizini i rešava ga.

Odgovaraju li ti ova tri zadatka, ili je za vaš tim važniji neki drugi?

---

## 2. Analiza

### Korisnik

> Odgovaraju mi ta tri zadatka, kreni sa analizom

### Šta je agent radio

- Pročitao je ekrane sva tri zadatka i pravila za objavu ture u domenskom sloju.
- Pokrenuo je aplikaciju nad privremenom PostgreSQL instancom, odvojenom od razvojne baze.
- Korisnik je odbio korak kojim bi se promenila cena jedne ture u privremenoj bazi i napravila pomoćna skripta za Chrome.

### Korisnik

> jel gotovo

### Agent

Ne, nije gotovo. Pročitao sam ekrane za sva tri zadatka, ali **nisam ih prošao u pregledaču**. Prekinut je korak koji menja cenu jedne ture u privremenoj bazi i pravi pomoćnu skriptu za Chrome.

Ovo su preliminarni nalazi, samo iz koda:

| Ozbiljnost | Zadatak | Nalaz |
|---|---|---|
| **Blokira** | Autor | Objava traži opis od bar 100 karaktera, a forma to ne kaže i prihvata kraći. Na stranicama za autora nisam našao izmenu opisa, pa bi autor morao da pravi turu iznova. |
| **Usporava** | Autor | Objava traži i vreme prevoza, veličinu grupe, dve ključne tačke i dužinu. Server javlja samo prvi neispunjen uslov, pa ih autor otkriva jedan po jedan. |
| **Usporava** | Autor | U „My tours" se forme za vreme, grupu i cenu otvaraju ispod tabele i nemaju „Cancel". Uz dugu listu klik može da izgleda kao da ništa nije uradio. |
| **Usporava** | Kupovina | Posle „Purchase successful." nema veze ka kupljenoj turi. Turista mora sam da nađe Payment → My purchases → Open. |
| **Usporava** | Obilazak | Ekran ne objašnjava da se položaj zadaje klikom na mapu, da treba prići na 50 m, ni da se dolazak proverava na 10 s. |
| **Usporava** | Izazov | Administrator unosi uputstvo za kviz, ali ga ni lista izazova ni ekran za rešavanje ne prikazuju. |
| **Sitno** | Kupovina | „Add to cart" na kartici ne dodaje turu, već otvara stranicu sa istoimenim dugmetom. Kartica ga nudi i za već kupljene i sopstvene ture. |

Prvo bih rešio opis ture, jer jedini potpuno zaustavlja zadatak.

**Trenutno stanje:** tvoja baza i kod nisu menjani. I dalje rade procesi koje sam pokrenuo: privremeni PostgreSQL (port 55432), backend (5000) i frontend (4300).

Provera u pregledaču bi potvrdila ove nalaze i pokazala ono što se iz koda ne vidi, npr. prikaz na telefonu.

Želiš li da promenim cenu jedne ture u privremenoj bazi, napravim skriptu u scratchpad direktorijumu i njome prođem sva tri zadatka u Chrome-u? Ako ne, ugasiću pokrenute procese i ostati na ovim nalazima.

---

## 3. Pokušaj prolaska kroz Chrome

### Korisnik

> da, prođi sva tri zadatka u Chrome-u

### Šta je agent radio

- Napisao je pomoćnu skriptu i promenio cenu jedne ture u privremenoj bazi.
- Iz koda je potvrdio da klijentski servis za izradu tura nema poziv za izmenu opisa.
- Korisnik je prekinuo korak kojim bi se scenariji napisali i pokrenuli, pa nijedan zadatak nije prošao kroz pregledač.

---

## 4. Rešenja

### Korisnik

> koja bi bila resenja za preliminarne rezultate koje si pronasao

### Agent

Ovo su rešenja koja predlažem, od najvažnijeg. Nalazi su i dalje samo iz koda, jer prolaz kroz Chrome nije urađen.

| # | Problem | Rešenje | Obim |
|---|---|---|---|
| 1 | Kratak opis zaustavlja objavu | Uz polje „Description" napisati da je za objavu potrebno bar 100 karaktera, kao što već piše za veličinu grupe. Dodati i **izmenu opisa dok je tura Draft**. | Klijent + verovatno server |
| 2 | Uslovi za objavu se otkrivaju jedan po jedan | `Tour.Publish()` skuplja sve neispunjene uslove i vraća ih u jednoj poruci. Pravila tako ostaju samo u domenu. | Server |
| 3 | Forme se otvaraju ispod tabele | Otvoriti formu u redu odmah ispod izabrane ture, sa nazivom ture u naslovu i dugmetom „Cancel". | Klijent |
| 4 | Kupovina se završava bez sledećeg koraka | Uz „Purchase successful." dodati vezu „Go to my purchases". | Klijent, jedan red |
| 5 | Obilazak nema uputstvo | Iznad mape dodati: „Click on the map to set your position. Get within 50 m of the next key point; arrival is checked every 10 seconds." | Klijent, jedan pasus |
| 6 | Uputstvo za kviz se ne prikazuje | Dodati uputstvo u odgovor servera za rešavanje kviza i prikazati ga iznad pitanja. | Server + klijent |
| 7 | „Add to cart" ne dodaje u korpu | Vezu na kartici preimenovati u „Buy tour" i sakriti je za kupljene i sopstvene ture, kao na stranici sa detaljima. | Klijent + možda server |

**Na šta treba paziti**

- **Opis (1):** kraći opis ne treba zabraniti pri pravljenju, jer nacrt sme da bude nedovršen. Klijent trenutno nema poziv za izmenu opisa, a da li ga server već podržava nisam proverio.
- **Kartica (7):** nisam proverio da li server uz karticu šalje podatak da je tura kupljena ili sopstvena. Ako ne šalje, treba proširiti DTO.
- **Vlasništvo:** 1, 2, 3, 5 i 7 pripadaju modulu Exploration, 4 modulu Payment, a 6 modulu Games. Ako tvoj podtim radi samo Exploration, 4 i 6 prijavi drugim timovima.

**Redosled:** počeo bih od 4, 5 i napomene uz opis, jer su to male izmene teksta i veza. Zatim izmena opisa i 2, koje zajedno rešavaju objavu ture, pa 3, 6 i 7.

Privremeni PostgreSQL, backend i frontend i dalje rade. U privremenoj bazi sam jednoj turi postavio cenu 50 EC, a kod projekta nisam menjao.

Želiš li da krenem sa izmenama za Exploration: napomena uz opis i uputstvo na ekranu obilaska?

---

## 5. Čuvanje razgovora

### Korisnik

> Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12

Rezultat su ovaj dokument i skripta pored njega.
