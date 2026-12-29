# Explorer

Explorer je nastavni projekat: platforma za istraživanje turističkih sadržaja koju jedan tim studenata razvija kao modularni monolit (ASP.NET Core, Angular, PostgreSQL). Pre prvog rada pratite protokol [Podešavanje radne stanice](docs/protocols/podesavanje-radne-stanice.md). Gradivo koje pokriva predmet i koje razvijamo kroz rad na projektu je u [bazi znanja](docs/knowledge-base).

## Pokretanje u Docker-u

Docker je dodatni način da podignete celu aplikaciju (bazu, backend i frontend) sa demo podacima, na primer za pregled ili demonstraciju. Razvoj se i dalje radi nativno, po protokolu za podešavanje radne stanice, i to se ne menja.

**Jednom, pre prvog pokretanja:** u korenu repozitorijuma kopirajte `.env.example` u `.env` i popunite `DB_PASSWORD` i `JWT_KEY` (najmanje 32 karaktera). Fajl `.env` se ne dodaje u git.

**Pokretanje:** iz korena repozitorijuma

```
docker compose up --build
```

Prvi put build traje nekoliko minuta. Aplikacija je spremna kada se u logu backenda pojavi poruka da sluša (`Now listening on: http://[::]:8080`). Tada otvorite `http://localhost:<APP_PORT>`, podrazumevano `http://localhost:8080`.

Demo nalozi, svi sa lozinkom `Password1!`: `admin1@explorer.dev` i `admin2@explorer.dev` (administrator), `explorer1@explorer.dev`, `explorer2@explorer.dev` i `explorer3@explorer.dev` (explorer).

| Naziv | Šta je |
|---|---|
| `APP_PORT` | port na računaru na kom je dostupna aplikacija (podrazumevano 8080) |
| `DB_PORT` | port na računaru na kom je dostupna baza (podrazumevano 5433, jer 5432 zauzima nativni PostgreSQL) |
| `DB_PASSWORD` | lozinka baze, iz koje se sastavlja konekcioni string backenda |
| `JWT_KEY` | tajni ključ kojim backend potpisuje prijavu |
| `db`, `backend`, `frontend` | kontejneri: baza, server i klijent (nginx koji prosleđuje `/api`, `/uploads` i `/hubs` backendu) |
| `db-data`, `uploads` | volumeni: podaci baze i otpremljene slike |

**Kasnija pokretanja:** `docker compose up -d` podiže aplikaciju u pozadini, a `docker compose logs -f backend` prikazuje log backenda. `docker compose down` zaustavlja aplikaciju i čuva podatke; `docker compose down -v` briše i volumene, pa sledeće pokretanje kreće od prazne baze.

**Očekivane poruke:** pri prvom pokretanju EF jednom po šemi ispiše `fail: Failed executing DbCommand` jer tabela istorije migracija još ne postoji, a Npgsql ispiše red o `libgssapi_krb5`. Obe poruke su bezopasne.

**Problemi:**
- Promena `DB_PASSWORD` posle prvog pokretanja ne menja lozinku baze, jer je Postgres postavlja samo pri prvoj inicijalizaciji, pa backend ne može da se poveže. Pokrenite `docker compose down -v` (briše podatke) i ponovo podignite aplikaciju.
- Port je zauzet: promenite `APP_PORT` ili `DB_PORT` u `.env`.
- Neka funkcionalnost radi nativno, a u kontejnerima ne: proverite da li je u `frontend/proxy.conf.json` dodata putanja koje nema u `frontend/nginx.conf`. Ta dva fajla moraju da prosleđuju iste putanje.
- Slike ključnih tačaka demo tura ne prikazuju se ni pri nativnom radu, jer fajlova nema u repozitorijumu. To je poznat nedostatak demo podataka modula Exploration.

## Moduli

Platforma ima četiri funkcionalna modula. `Exploration` i `Games` su osnovni moduli, jer nude iskustva zbog kojih korisnici dolaze na platformu. `Social` i `Payment` su pomoćni moduli, koji ta iskustva šire i naplaćuju. Svaki zahtev treba da služi cilju svog modula, pa ciljeve opisane u nastavku koristite kao oslonac kada razmatrate zahteve.

### Exploration

Exploration pretvara kretanje kroz prostor u otkrivanje. Korisnik ne obilazi samo lokacije, već ih otkriva, a svako mesto do kog stigne otvara deo priče koji tom mestu daje smisao. Prvi oblik takvog iskustva je tura: niz ključnih tačaka koji je osmislio autor, gde svaka tačka spaja lokaciju sa delom priče. Modul ipak nije određen turom, već spojem mesta i priče, pa mu se vremenom mogu pridružiti i drugi oblici istraživanja. Iskustvo koje modul nudi počiva na prisutnosti, divljenju i doživljaju uzvišenog, odnosno na pažnji nekoga ko želi da razume gde se nalazi. Korisnik dobija bogatiji doživljaj grada, staze ili predela nego što mu pružaju mapa ili turistički vodič. Autor dobija sredstvo da takva iskustva osmisli i objavi. Platforma dobija svoj glavni proizvod, sadržaj zbog kog korisnici dolaze i za koji plaćaju.

### Games

Ako Exploration istraživanje pretvara u priču, Games ga pretvara u igru. I ovaj modul se odvija u prostoru, ali dok Exploration traži pažnju, Games poziva na akciju kroz izazove, susrete i ciljeve. Primeri su kviz na koji se odgovara kod znamenitosti ili skrivena lokacija koja se pronalazi na osnovu tragova. Iskustvo počiva na zabavi, interakciji, nadmetanju i zadovoljstvu rešenog izazova. Dva osnovna modula se namerno preklapaju, jer oba opisuju boravak u prostoru. Razlika među njima je u naglasku: Exploration teži smislu i pripovedanju, a Games igri i izazovu. Korisnik dobija razlog da izađe napolje i da se vraća. Autori dobijaju još jednu vrstu sadržaja koju mogu da osmisle. Platforma dobija drugu liniju proizvoda i sadržaj koji se igra iznova, pa korisnici ostaju aktivni i između tura.

### Social

Social postoji zbog mrežnog efekta: što više ljudi učestvuje, platforma vredi više svakom od njih. Modul gradi angažovanost kroz odnose među ljudima, kao što su blogovi, klubovi, gilde i rang-liste. Podržava dve vrste odnosa. Prvi je odnos autora i ljudi koji kupuju i prate njegov rad. Drugi je odnos među korisnicima koji prolaze iste avanture, pa razmenjuju utiske, nadmeću se ili se udružuju. Social sam ne stvara iskustva, već ih pojačava. Korisnik dobija zajednicu, priznanje i društvo. Autor dobija publiku i povratnu informaciju. Platforma dobija korisnike koji ostaju, preporuke od usta do usta i lakše otkrivanje sadržaja.

### Payment

Payment pretvara sadržaj platforme u prihod, pre svega sadržaj osnovnih modula. Nudi uobičajene funkcionalnosti kupovine: katalog, korpu i plaćanje, istoriju kupovina, pakete, akcije i popuste, a kasnije možda i pretplate. Prodavcu pruža analitiku o tome šta se prodaje i koliko donosi, a kupcu pregled onoga što poseduje i koliko je potrošio. Modul prodaje proizvode kao apstrakciju, pa može da proda turu, igru ili paket koji sadrži oba, a da ne poznaje njihovu unutrašnju strukturu. Modul kome proizvod pripada pita Payment da li je proizvod kupljen. Kupovina je dobro poznat problem, pa je ovde cilj uobičajen i pouzdan dizajn, a ne novina. Platforma ostvaruje prihod, a autori zarađuju, čime se finansira nov sadržaj. Korisnik dobija poznat način kupovine kome može da veruje.

## Veštine za rad sa agentom

Projekat razvijate uz agenta Claude Code i uz pomoć veština koje smo definisali. Veštine u isto vreme razvijaju funkcionalnosti i vas podučavaju, gde je naš glavni cilj da razvijemo vaše sposobnosti.

Jedan student vodi jednu funkcionalnost od zahteva do pull request-a, ovim redom:

| Veština | Šta joj dajete | Šta je rezultat |
|---|---|---|
| `/psw-zahtevi` | Tekst zahteva | Po jednu specifikaciju za svaku funkcionalnost, sa namerom, ponašanjem i pravilima |
| `/psw-dizajn` | Jednu specifikaciju | Istu specifikaciju dopunjenu dizajnom: korisničko iskustvo, domenski model, tok poruka i dizajn testova |
| `/psw-implementacija` | Specifikaciju sa odobrenim dizajnom | Kod na novoj grani, lokalni commit i siže koji će vam pomoći da formirate opis pull request-a |

Tokom implementacije agent piše kod u pozadini, a vi predviđate kako će taj kod izgledati i zatim predviđanje poredite sa napisanim kodom. Slanje grane i otvaranje pull request-a ostaju vaš posao, po protokolu [Rad sa granama i pull request-ovima](docs/protocols/rad-sa-granama.md).

Ostale veštine pozivate po potrebi:

| Veština | Kada je pozivate |
|---|---|
| `/psw-pitaj` | Kada vam deo koda nije jasan. Agent objašnjava šta kod radi i zašto je tako napisan, pojmovima iz baze znanja. |
| `/psw-performanse` | Kada pregledate pull request. Uz poziv navodite njegov broj, na primer `/psw-performanse 139`. Agent ispisuje probleme sa performansama koje izmena uvodi, sa razlogom i ispravkom, i označava ih kao obavezne ili kao predlog. Komentare na GitHub-u pišete sami. |
| `/psw-ucenje` | Kada se spremate za proveru znanja na vežbama i usmeni ispit na kraju. Agent postavlja pitanja o kodu koji ste sami napisali. Uz poziv možete navesti deo gradiva, na primer `/psw-ucenje klijent` koje želite posebno da obradite. |
| `/psw-bezbednost` | Pre spajanja pull request-a: kao autor na svojoj grani, bez dodatka, ili kao recenzent sa brojem PR-a, na primer `/psw-bezbednost 42`. Agent vas prvo pita gde biste tražili bezbednosni propust, pa ispisuje primedbe po ozbiljnosti, sa mestom u kodu i ispravkom. Ništa ne objavljuje na GitHub-u; komentar na PR pišete sami. |
| `/psw-izvoz-razgovora` | Ako učestvujete u istraživanju (pratite obaveštenje na Canvasu). Veština pakuje vaše razgovore sa agentom u jednu arhivu. |

Objašnjenje agenta koje izlazi iz okvira baze znanja počinje oznakom `Van baze znanja:`.
