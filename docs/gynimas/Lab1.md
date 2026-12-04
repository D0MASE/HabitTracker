# Lab 1 gynimas: REST API

Konspektas mokymuisi. Nuorodos veda į tikrus projekto failus.

---

## 0. Ką vertina (12 b.)

| Kriterijus | Balai | Kur mano projekte |
|---|---|---|
| ≥3 objektai su CRUD + LIST, puslapiavimas, filtravimas, hypermedia, dashboard iš ≥2 esybių | 3 | Goal, Habit, HabitCompletion; `?page`, `?search`, `links`, `GET /api/dashboard` |
| Hierarchinis ryšys (1:N grandinėlė, be User, be 1:1) | 1 | Goal → Habit → HabitCompletion |
| Testavimo aplinka (Postman rinkinys visiems endpoint'ams) | 1 | `postman/HabitTracker.postman_collection.json` |
| DB užpildyta prasmingais duomenimis (≥5 įrašai kiekvienoje lentelėje) | 1 | `DatabaseSeeder`: 5 tikslai, 10 įpročių, ~200 atlikimų |
| Teisingi status kodai, jokio 500 | 2 | `GlobalExceptionHandler`, `[ApiController]`, `NotFound()`, `CreatedAtAction()` |
| REST semantika, hierarchinis URL per 3 objektus | 2 | `GET /api/goals/1/habits/2/completions` |

Gynime bus klausimai apie: REST principus, status kodus (su demonstracija), architektūrą (kur keliai, kur logika, **pridėti naują objektą su CRUD**), DB pasirinkimą ir LLM naudojimą.

---

## 1. Projektas per 30 sekundžių (taip ir pasakyk)

> „Self Improvement Tracker - įpročių sekimo sistema. Naudotojas susikuria **tikslą** (Goal), tikslui priskiria **įpročius** (Habit) su dienos atlygiu ir savaitės premija, ir kasdien žymi **atlikimus** (HabitCompletion). Sistema skaičiuoja serijas (streak) ir uždirbtą atlygį savaitės suvestinėje (dashboard).
> Backend - .NET 10 ASP.NET Core Web API, Clean Architecture, EF Core + PostgreSQL. Testuoju su Postman."

---

## 2. Architektūra (Clean Architecture)

```
HabitTracker.Domain          ← niekuo nepriklauso. Esybės + verslo taisyklės
HabitTracker.Application     ← priklauso nuo Domain. Servisai, DTO, interfeisai (repozitorijų "sutartys")
HabitTracker.Persistence     ← priklauso nuo Application. EF Core, DbContext, repozitorijos, migracijos, seed
HabitTracker.Infrastructure  ← (Lab 2) JWT, slaptažodžių hash
HabitTracker.Host            ← paleidžiamas projektas. Controller'iai, Program.cs (DI sujungimas)
```

**Pagrindinė taisyklė:** priklausomybės rodo **į vidų**. Domain nežino apie EF Core, Application nežino apie PostgreSQL. Application turi tik interfeisą `IGoalRepository`, o realizacija `GoalRepository` yra Persistence. Tai **Dependency Inversion** (SOLID „D“).

**Kodėl taip?** Logiką galima testuoti be DB, o DB technologiją galima pakeisti (pvz. į MySQL), keičiant tik Persistence sluoksnį.

### Kur kas yra (labai dažnas klausimas: „parodyk, kur...“)

| Klausimas | Atsakymas | Failas |
|---|---|---|
| Kur aprašyti keliai (routes)? | Controller'iuose, atributuose `[Route]`, `[HttpGet("{goalId:int}")]` | [GoalsController.cs](../../src/HabitTracker.Host/Controllers/GoalsController.cs) |
| Kur verslo logika? | Application servisuose | [GoalService.cs](../../src/HabitTracker.Application/Services/GoalService.cs) |
| Kur validacija? | 1) DTO atributai `[Required]`, `[MaxLength]`, `[Range]`; 2) Domain klasės konstruktoriuje / `Change*` metoduose | [CreateGoalRequest.cs](../../src/HabitTracker.Application/Models/Goals/CreateGoalRequest.cs), [Goal.cs](../../src/HabitTracker.Domain/Goal.cs) |
| Kur SQL užklausos? | Repozitorijose (LINQ → EF Core verčia į SQL) | [GoalRepository.cs](../../src/HabitTracker.Persistence/Repositories/GoalRepository.cs) |
| Kur DB lentelių aprašas? | `Configurations/*Configuration.cs` (Fluent API) | [HabitConfiguration.cs](../../src/HabitTracker.Persistence/Configurations/HabitConfiguration.cs) |
| Kur sujungiama viskas (DI)? | `Program.cs` + `DependencyInjection.cs` kiekviename sluoksnyje | [Program.cs](../../src/HabitTracker.Host/Program.cs) |
| Kur klaidos paverčiamos status kodais? | `GlobalExceptionHandler` | [GlobalExceptionHandler.cs](../../src/HabitTracker.Host/Infrastructure/GlobalExceptionHandler.cs) |
| Kur DB pradiniai duomenys? | `DatabaseSeeder` | [DatabaseSeeder.cs](../../src/HabitTracker.Persistence/Seeding/DatabaseSeeder.cs) |
| Kur migracijos? | `Persistence/Migrations` | `20261124160517_InitialCreate.cs` |

### Užklausos kelias nuo pradžios iki galo: `POST /api/goals`

Išmok papasakoti šitą seką. Tai atsakymas į „kur vykdomos su užklausa susijusios operacijos“.

1. **Kestrel** (web serveris) gauna HTTP užklausą.
2. **Middleware grandinė** (`Program.cs`): exception handler → autentifikacija → autorizacija → routing.
3. **Routing** pagal `[Route("api/goals")]` + `[HttpPost]` randa `GoalsController.Create`.
4. **Model binding**: JSON body → `CreateGoalRequest` objektas.
5. **Validacija**: `[ApiController]` atributas automatiškai patikrina `[Required]`, `[MaxLength]`. Jei blogai, iškart grąžina **400** ir controller'is net nepaleidžiamas.
6. **Controller** kviečia `GoalService.CreateAsync(request)`.
7. **Servisas** sukuria `new Goal(userId, name, description)`. Domain konstruktorius dar kartą tikrina (pvz. vardas tik iš tarpų → `DomainException` → 400).
8. `_goalRepository.AddAsync(goal)`: EF Core pradeda sekti objektą (Added būsena).
9. `_unitOfWork.SaveChangesAsync()`: EF sugeneruoja `INSERT INTO "Goals" ...` ir įvykdo PostgreSQL.
10. Servisas paverčia `Goal` į `GoalResponse` (DTO).
11. Controller'is prideda hypermedia nuorodas ir grąžina `CreatedAtAction(...)`: **201 Created** + `Location: /api/goals/15` antraštė + JSON body.

### Kodėl DTO, o ne esybė tiesiai?

- Nerodom vidinių laukų (pvz. `User.PasswordHash`, navigacijos).
- Klientas negali „įkišti“ laukų, kurių neturi keisti (pvz. `UserId`, `Id`): **over-posting** apsauga.
- API forma nepriklauso nuo DB struktūros.
- Kiekvienai operacijai atskiras DTO (`CreateGoalRequest`, `UpdateGoalRequest`, `GoalResponse`), nes skiriasi laukai ir validacija.

### Repository + Unit of Work

- **Repository**: slepia, kaip duomenys gaunami (EF, SQL). Servisas kviečia `GetByIdAsync(userId, goalId)`.
- **Unit of Work** (`IUnitOfWork.SaveChangesAsync`): visi pakeitimai išsaugomi **vienu kartu, vienoje transakcijoje**. Be to, [UnitOfWork.cs](../../src/HabitTracker.Persistence/Data/UnitOfWork.cs) PostgreSQL klaidas (unique violation, foreign key) paverčia `ConflictException` → **409**, ne 500.

### DI lifetimes (gali paklausti)

- `DbContext`, repozitorijos, servisai: **Scoped**, t.y. vienas egzempliorius vienai HTTP užklausai. DbContext nėra thread-safe, todėl negali būti Singleton.
- `TimeProvider`, `ITokenService`, `IPasswordHasher`: **Singleton**, nes neturi būsenos.

---

## 3. Duomenų modelis ir hierarchija

```
User 1 ──< N Goal 1 ──< N Habit 1 ──< N HabitCompletion
```

| Lentelė | Laukai | Ypatumai |
|---|---|---|
| `Goals` | Id, Name (≤100), Description (≤500), UserId | FK į Users, cascade delete |
| `Habits` | Id, GoalId, Name, Description, DailyReward `numeric(6,2)`, WeeklyReward (nullable) | `HasPrecision(6,2)`: pinigams decimal, ne double |
| `HabitCompletions` | Id, HabitId, Date (`date`), Note | **Unikalus indeksas (HabitId, Date)**: tą pačią dieną negalima pažymėti du kartus |
| `Users` | Email (unikalus), PasswordHash, NickName, Role, CreatedAt | User **nėra** taikomosios srities objektas (taip reikalauja kriterijai) |

- **Kodėl tai hierarchija pagal kriterijus:** visi ryšiai 1:N, jie eina grandinėle (ne žvaigžde), User nėra hierarchijos dalis, nėra 1:1.
- **Cascade delete:** ištrynus Goal, DB pati ištrina jo Habits ir jų Completions (`OnDelete(DeleteBehavior.Cascade)`).
- **Streak nesaugomas DB.** Jis apskaičiuojamas iš datų ([StreakCalculator.cs](../../src/HabitTracker.Domain/StreakCalculator.cs)). Tai išvestiniai duomenys, saugoti juos reikštų rizikuoti nesutapimu.

### Domain esybės (rich domain model)

[Goal.cs](../../src/HabitTracker.Domain/Goal.cs), [Habit.cs](../../src/HabitTracker.Domain/Habit.cs), [HabitCompletion.cs](../../src/HabitTracker.Domain/HabitCompletion.cs):

- Savybės `private set`, todėl keisti galima tik per metodus `ChangeName()`, `ChangeDescription()`, kurie patikrina taisykles.
- Konstruktorius neleidžia sukurti neteisingo objekto (tuščias vardas, per ilgas, neigiamas atlygis, data ateityje).
- Klaidos atveju metamas `DomainException`, kurį `GlobalExceptionHandler` paverčia į **400**.
- Privatūs konstruktoriai be parametrų reikalingi EF Core, kad galėtų sukurti objektą skaitydamas iš DB.

---

## 4. Endpoint'ai

| Metodas | URL | Sėkmė | Klaidos |
|---|---|---|---|
| GET | `/api/goals?page=1&pageSize=10&search=knyg` | 200 | 400 |
| GET | `/api/goals/{goalId}` | 200 | 404 |
| POST | `/api/goals` | **201** + Location | 400 |
| PUT | `/api/goals/{goalId}` | 200 | 400, 404 |
| DELETE | `/api/goals/{goalId}` | **204** | 404 |
| GET | `/api/goals/{goalId}/habits?search=&minDailyReward=&maxDailyReward=&page=` | 200 | 400, 404 |
| GET/PUT/DELETE | `/api/goals/{goalId}/habits/{habitId}` | 200/200/204 | 400, 404 |
| POST | `/api/goals/{goalId}/habits` | 201 | 400, 404 |
| GET | `/api/goals/{goalId}/habits/{habitId}/completions?from=&to=&page=` | 200 | 400, 404 |
| GET/PUT/DELETE | `.../completions/{completionId}` | 200/200/204 | 400, 404, 409 |
| POST | `.../completions` | 201 | 400, 404, **409** (diena jau pažymėta) |
| GET | `/api/dashboard?date=2026-12-04` | 200 | 400 |

**Hierarchinis metodas, apimantis visus 3 objektus** (kriterijus): `GET /api/goals/3/habits/7/completions`.

**`{goalId:int}`** yra route constraint. `/api/goals/abc` net nepasiekia controller'io, iškart grąžinamas 404.

### Kodėl PUT, o ne PATCH?

PUT pakeičia visą resursą (siunčiami visi laukai). PATCH nerealizuotas, todėl `PATCH /api/goals/1` grąžina **405 Method Not Allowed**. Tai yra Postman teste.

---

## 5. Puslapiavimas, filtravimas, hypermedia, dashboard

### Puslapiavimas

- Bendra klasė [PageQuery.cs](../../src/HabitTracker.Application/Models/PageQuery.cs): `Page` [1..10000], `PageSize` [1..100]. Neteisinga reikšmė grąžina 400.
- [QueryableExtensions.ToPageAsync](../../src/HabitTracker.Persistence/Repositories/QueryableExtensions.cs) vykdo 2 SQL užklausas: `COUNT(*)` ir `OFFSET (page-1)*pageSize LIMIT pageSize`.
- **Rikiavimas būtinas** (`OrderBy(goal => goal.Id)`), kitaip DB gali grąžinti įrašus skirtinga tvarka ir puslapiai „šokinėtų“.
- Atsakyme: `items`, `page`, `pageSize`, `totalCount`, `totalPages`, `links`.

### Filtravimas

- Goals: `search` (pavadinime arba aprašyme, be didžiųjų/mažųjų raidžių skirtumo).
- Habits: `search`, `minDailyReward`, `maxDailyReward` (+ validacija min ≤ max per `IValidatableObject`).
- Completions: `from`, `to` (datų intervalas).
- **Filtruoja DB, ne C#:** `IQueryable` + `Where` tampa SQL `WHERE` su parametrais. Vadinasi, SQL injekcija neįmanoma, nes reikšmės siunčiamos kaip parametrai, ne įklijuojamos į SQL tekstą.

### Hypermedia (HATEOAS)

Kiekvienas atsakymas turi `links` masyvą, pvz.:
```json
"links": [
  { "href": "/api/goals/11", "rel": "self", "method": "GET" },
  { "href": "/api/goals/11", "rel": "update", "method": "PUT" },
  { "href": "/api/goals/11/habits", "rel": "habits", "method": "GET" }
]
```
- Sukuriama [ApiControllerBase.cs](../../src/HabitTracker.Host/Controllers/ApiControllerBase.cs) per `Url.Action(...)`. URL generuojamas iš route šablonų, todėl pakeitus kelią nuorodos lieka teisingos.
- Sąrašuose yra `self`, `first`, `previous`, `next`, `last` puslapiavimo nuorodos.
- **Kam to reikia:** klientas gali naršyti API sekdamas nuorodas, nežinodamas URL struktūros. Tai „uniform interface“ REST apribojimo dalis.

### Dashboard (resursas iš ≥2 esybių)

[DashboardService.cs](../../src/HabitTracker.Application/Services/DashboardService.cs), `GET /api/dashboard?date=...`:
- Paima **Goals** (skaičius), **Habits** su jų **HabitCompletions**.
- Apskaičiuoja savaitę (pirmadienis-sekmadienis): `((int)date.DayOfWeek + 6) % 7` = kiek dienų praėjo nuo pirmadienio.
- Kiekvienam įpročiui: atliktos dienos, dabartinė ir ilgiausia serija, uždirbta `DailyReward × dienos` + `WeeklyReward`, jei visos 7 dienos atliktos.
- Bendra: atlikimo procentas, viso uždirbta, geriausia serija.
- `AsSplitQuery()` repozitorijoje: kai `Include` kelias kolekcijas, EF daro kelias SQL užklausas vietoj vienos didelės su dubliuotomis eilutėmis.

---

## 6. Scoping per URL (kodėl reikalinga hierarchija)

Repozitorija tikrina **visą grandinę**:

```csharp
// HabitCompletionRepository.GetByIdAsync
completion.Id == completionId
&& completion.HabitId == habitId
&& completion.Habit.GoalId == goalId
&& completion.Habit.Goal.UserId == userId
```

- `GET /api/goals/999/habits/7` → **404**, net jei įprotis 7 egzistuoja: jis nepriklauso tikslui 999.
- Svetimo naudotojo tikslas → **404**: jo duomenys užklausoje net nerandami. 404, ne 403, kad nebūtų atskleista, jog toks įrašas apskritai egzistuoja.
- Postman teste: „Klaida: įprotis per svetimą tikslą (scoping)“.

---

## 7. Status kodai

| Kodas | Kada | Kas sugeneruoja |
|---|---|---|
| 200 OK | GET, PUT sėkmė | `Ok(...)` |
| 201 Created | POST sėkmė, su `Location` antrašte | `CreatedAtAction(...)` |
| 204 No Content | DELETE sėkmė (nėra ką grąžinti) | `NoContent()` |
| 400 Bad Request | Bloga validacija: trūksta lauko, per ilgas, neigiamas, data ateityje, `page=0`, `date=abc`, blogas JSON | `[ApiController]` automatiškai; `DomainException` per `GlobalExceptionHandler` |
| 401 Unauthorized | (Lab 2) nėra arba blogas tokenas | JwtBearer |
| 403 Forbidden | (Lab 2) per maža rolė | Authorization policy |
| 404 Not Found | Įrašo nėra arba jis ne tavo; neegzistuojantis kelias | `NotFound()`; routing |
| 405 Method Not Allowed | Metodas nepalaikomas (PATCH) | Routing |
| 409 Conflict | Ta pati diena pažymėta antrą kartą; unikalumo pažeidimas DB | `ConflictException` |
| 415 Unsupported Media Type | POST be `Content-Type: application/json` | `[ApiController]` |
| 500 | **Niekada** nerodo detalių: `GlobalExceptionHandler` grąžina bendrą žinutę, o tikrą klaidą įrašo į log'ą | |

**Visos klaidos grąžinamos ProblemDetails formatu (RFC 9457):**
```json
{ "type": "...", "title": "Validation error", "status": 400, "detail": "Name cannot be empty." }
```
- `AddProblemDetails()` + `UseStatusCodePages()` užtikrina, kad net tušti 404 ir 405 gauna JSON body.

### Kaip apsisaugota nuo 500 (dėstytojai bandys „sulaužyti“)

| Bandymas | Rezultatas |
|---|---|
| Blogas JSON `{name:` | 400 (`BadHttpRequestException` → 400) |
| Tekstas vietoj skaičiaus `"dailyReward": "abc"` | 400 |
| Labai ilgas tekstas | 400 (`[MaxLength]` + domain patikra) |
| `pageSize=1000000` | 400 (`[Range]`) |
| Neegzistuojantis ID | 404 |
| `int` perpildymas `/api/goals/99999999999` | 404 (route constraint `:int` neatitinka) |
| Dviguba data | 409 (patikra servise + unikalus DB indeksas kaip atsarginė apsauga) |
| Ištrintas tarp užklausų (lenktynės) | 409 (`DbUpdateConcurrencyException`) |
| Klientas nutraukė užklausą | Ignoruojama, ne 500 |

---

## 8. REST principai (teorija, būtinai mokėti)

REST (Representational State Transfer, Roy Fielding, 2000) yra **6 apribojimai**:

1. **Client–Server.** Klientas (React) ir serveris (API) atskirti, bendrauja tik per HTTP. *Nauda:* galima keisti vieną nekeičiant kito; tas pats API tinka ir mobiliai programai.
2. **Stateless.** Kiekviena užklausa turi visą reikalingą informaciją, serveris neprisimena „sesijos būsenos“ tarp užklausų. *Pas mane:* naudotojas nustatomas iš JWT kiekvienoje užklausoje; nėra server-side session objektų atmintyje. *Nauda:* lengva paleisti kelis serverius (horizontalus skalavimas). *Niuansas (Lab 2):* DB yra `UserSessions` lentelė logout'ui. Tai duomenys DB, ne sesijos būsena serverio atmintyje.
3. **Cacheable.** Atsakymai turi nurodyti, ar juos galima kešuoti. *Pas mane atvirai:* specialių `Cache-Control`/`ETag` antraščių **nenustačiau**. GET užklausos yra saugios (*safe*) ir idempotentiškos, todėl jas būtų galima kešuoti, pvz. `[ResponseCache]` arba `ETag`. Bet duomenys priklauso nuo naudotojo ir dažnai keičiasi, todėl kešavimas čia mažai naudingas. *Nauda bendrai:* mažiau užklausų serveriui, greitesnis atsakas.
4. **Uniform Interface.** Vienoda sąsaja:
   - resursai identifikuojami URI (`/api/goals/5`);
   - veiksmai išreiškiami HTTP metodais (GET/POST/PUT/DELETE), ne URL'e (`/createGoal` - blogai);
   - savaime aprašančios žinutės (`Content-Type: application/json`, status kodai);
   - HATEOAS: `links` nuorodos.
5. **Layered System.** Klientas nežino, ar kalbasi tiesiai su serveriu, ar per tarpininkus. *Pas mane:* Render proxy/Cloudflare tarp naršyklės ir API; viduje Clean Architecture sluoksniai.
6. **Code on Demand** (neprivalomas). Serveris gali siųsti vykdomą kodą. *Pas mane:* nerealizuota (React kodas yra atskira statinė svetainė).

### HTTP metodų savybės

| Metodas | Safe (nekeičia duomenų) | Idempotentiškas (kartojant tas pats rezultatas DB) |
|---|---|---|
| GET | ✔ | ✔ |
| POST | ✘ | ✘ (kiekvienas kartas sukuria naują) |
| PUT | ✘ | ✔ (tie patys duomenys → ta pati būsena) |
| DELETE | ✘ | ✔ (antras kartas grąžina 404, bet DB būsena ta pati: įrašo nėra) |

### Gerų URI taisyklės (iš kriterijų)

- Daiktavardžiai daugiskaita: `/api/goals`, ne `/api/getGoals`.
- Hierarchija kelyje: `/api/goals/3/habits/7`, ne `?goalId=3&habitId=7`.
- Filtrai ir puslapiai query string'e: `?search=knyg&page=2` (jie ne resurso identitetas).

---

## 9. Duomenų bazė: kodėl PostgreSQL

- **Reliacinė DB tinka**, nes duomenys aiškiai struktūrizuoti ir susiję (FK, 1:N), reikia vientisumo (unikalūs indeksai, cascade, transakcijos).
- **PostgreSQL privalumai:**
  - nemokama, atviro kodo;
  - griežtai laikosi SQL standarto;
  - turi `date` tipą (pas mane `DateOnly`), tikslų `numeric` pinigams;
  - gerai palaikoma .NET (Npgsql);
  - nemokamai teikiama debesyse (Render, Azure, Supabase).
- **Alternatyvos:**
  - *MySQL/MariaDB* (populiari, panaši; Lab0 ataskaitoje iš pradžių buvo MySQL);
  - *SQL Server* (Microsoft, gerai su .NET, bet licencijos/brangesnis hostingas);
  - *SQLite* (failinė, testams);
  - *MongoDB* (NoSQL dokumentai; netinka, nes duomenys reliaciniai ir reikia JOIN'ų bei vientisumo).
- **EF Core (ORM):** C# klases susieja su lentelėmis; LINQ paverčia SQL. **Code-first + migracijos:** lentelės generuojamos iš kodo, kiekvienas pakeitimas yra migracijos failas (versijuojamas git'e). Programa paleidžiant pati pritaiko migracijas (`MigrateAsync`).

Naudingos komandos:
```powershell
dotnet ef migrations add PavadinimasPakeitimo --project src/HabitTracker.Persistence --startup-project src/HabitTracker.Host
```
```powershell
dotnet ef database update --project src/HabitTracker.Persistence --startup-project src/HabitTracker.Host
```

---

## 10. Testavimo aplinka ir duomenys

- **Postman** kolekcija `postman/HabitTracker.postman_collection.json`: 91 užklausa su testais (`pm.test("Status 201", ...)`). Kolekcijos kintamieji `{{goalId}}` ir pan. užpildomi automatiškai iš atsakymų, todėl Collection Runner paleidžia visas iš eilės. Pabaigoje sukurti įrašai ištrinami.
- **Swagger UI** (`/swagger`): automatiškai sugeneruota OpenAPI dokumentacija iš controller'ių (`AddOpenApi` + `MapOpenApi`).
- **Seed** ([DatabaseSeeder.cs](../../src/HabitTracker.Persistence/Seeding/DatabaseSeeder.cs)): 5 tikslai su prasmingais pavadinimais, 2 įpročiai kiekvienam (10), atlikimai per 28 dienas (~200), kas trečias su pastaba. Seed'as vykdomas vienoje transakcijoje ir tik jei duomenų dar nėra.

---

## 11. Demonstracijos scenarijus gynime (~5 min.)

Iš anksto: paleistas API, atidarytas Postman, prisijungta (0 aplankas: „Prisijungti (demo)“).

1. **LIST + puslapiavimas + paieška:** `GET /api/goals?page=1&pageSize=2&search=knyg` → parodyk `items`, `totalCount`, `links` (next/last).
2. **Create:** `POST /api/goals` → **201**, parodyk `Location` antraštę ir `links`.
3. **Klaidos 400:** tuščias `name`; `name: "   "`; `page=0`.
4. **Hierarchija:** `POST /api/goals/{id}/habits` → 201; `POST .../habits/{id}/completions` su šiandienos data → 201.
5. **409:** tą pačią dieną dar kartą.
6. **400:** data ateityje.
7. **Hierarchinis GET per 3 objektus:** `GET /api/goals/{g}/habits/{h}/completions?from=...&to=...`.
8. **Scoping 404:** `GET /api/goals/999999/habits/{h}` (įprotis yra, bet ne tame tiksle).
9. **Dashboard:** `GET /api/dashboard` → paaiškink, kad sujungia 3 esybes.
10. **Update** → 200; **Delete** → 204; **Delete dar kartą** → 404; **PATCH** → 405.
11. Atidaryk pgAdmin ir parodyk, kad lentelėse yra ≥5 prasmingi įrašai.

---

## 12. „Pridėk naują objektą su CRUD“ (labai tikėtina užduotis!)

Pvz. dėstytojas sako: *„Pridėk `Category` (Id, Name, Color) ir CRUD.“* Žingsniai (paprasčiausia versija, kopijuojant Goal šabloną):

1. **Domain:** `src/HabitTracker.Domain/Category.cs`.
   ```csharp
   public class Category
   {
       public int Id { get; init; }
       public string Name { get; private set; }
       public string Color { get; private set; }
       public int UserId { get; private set; }

       public Category(int userId, string name, string color)
       {
           UserId = userId;
           Name = string.IsNullOrWhiteSpace(name) ? throw new DomainException("Name cannot be empty.") : name.Trim();
           Color = color;
       }

       public void Update(string name, string color) { /* tos pačios patikros */ }
   }
   ```
2. **Persistence:** `Configurations/CategoryConfiguration.cs`: `ToTable("Categories")`, `HasMaxLength`, FK į User. `HabitTrackerDbContext`: `public DbSet<Category> Categories => Set<Category>();`.
3. **Migracija:** `dotnet ef migrations add AddCategories ...` → `dotnet ef database update ...` (arba tiesiog paleisti API).
4. **Application:**
   - `Interfaces/ICategoryRepository.cs` (GetById, GetPage, Add, Remove);
   - `Models/Categories/` (`CreateCategoryRequest` su `[Required]`, `CategoryResponse`);
   - `Services/CategoryService.cs` (kaip `GoalService`, naudoja `_currentUser.UserId`).
5. **Persistence:** `Repositories/CategoryRepository.cs` (kopija `GoalRepository`), registracija `DependencyInjection.AddPersistence`: `services.AddScoped<ICategoryRepository, CategoryRepository>();`.
6. **Application DI:** `services.AddScoped<CategoryService>();`.
7. **Host:** `Controllers/CategoriesController.cs` su `[Route("api/categories")]` ir 5 metodais (GET list, GET {id}, POST → `CreatedAtAction`, PUT, DELETE → `NoContent`).
8. Paleisti → Swagger/Postman → patikrinti 201/200/204/404/400.

**Patarimas:** prieš gynimą **pačiam vieną kartą tai padaryti** (atskiroje git šakoje), kad žinotum, kiek trunka. Tada `git checkout main`, kad nesugadintum projekto.

---

## 13. Galimi klausimai ir atsakymai

**Q: Kas yra REST?**
A: Architektūrinis stilius, kurio esmė - 6 apribojimai (client-server, stateless, cacheable, uniform interface, layered, code-on-demand). Resursai pasiekiami per URI, veiksmai per HTTP metodus, duomenys perduodami reprezentacija (JSON).

**Q: Ar tavo API stateless?**
A: Taip. Kiekviena užklausa nešasi JWT su naudotojo ID ir rolėmis; serveris neturi sesijos atmintyje. Lab 2 sesijos lentelė DB naudojama tik tokenų atšaukimui, tai yra duomenys, ne sesijos būsena.

**Q: Ar tavo API cacheable?**
A: Atvirai: Cache-Control antraščių nenustatyta. GET metodai yra safe ir idempotentiški, todėl kešuoti būtų galima `[ResponseCache]` arba ETag. Bet duomenys asmeniniai ir dažnai keičiasi, todėl kešavimas čia mažai naudingas.

**Q: Kuo skiriasi 401 ir 403?**
A: 401: nežinau, kas tu (nėra arba blogas tokenas). 403: žinau, kas tu, bet neleidžiu (per maža rolė).

**Q: Kuo skiriasi 200, 201, 204?**
A: 200: sėkmė su turiniu. 201: sukurtas naujas resursas (+ `Location`). 204: sėkmė be turinio (DELETE).

**Q: Kodėl 409, o ne 400 dublikatui?**
A: Užklausa pati teisinga (gera data, geras formatas), bet konfliktuoja su esama serverio būsena (diena jau pažymėta).

**Q: Kodėl svetimam tikslui 404, o ne 403?**
A: Kad neatskleisti, jog toks ID egzistuoja (informacijos nutekėjimas). Užklausa filtruojama pagal `UserId`, todėl svetimas įrašas tiesiog „nerandamas“.

**Q: Kas nutinka, jei ištrinu tikslą?**
A: DB `ON DELETE CASCADE` ištrina visus jo įpročius ir atlikimus. Grąžinu 204.

**Q: Kaip veikia puslapiavimas? Kodėl OrderBy?**
A: `Skip((page-1)*pageSize).Take(pageSize)` → SQL `OFFSET/LIMIT`; atskirai `COUNT` bendram skaičiui. Be rikiavimo DB negarantuoja tvarkos, puslapiai galėtų kartotis.

**Q: Ar galima SQL injekcija per `search`?**
A: Ne. EF Core LINQ `Where(... Contains(term))` generuoja parametrizuotą SQL; reikšmė niekada neįklijuojama į SQL tekstą.

**Q: Kas yra `IQueryable` ir kada vykdoma užklausa?**
A: Užklausos aprašas (expression tree), dar ne duomenys. SQL vykdomas tik iškvietus `ToListAsync`, `CountAsync`, `FirstOrDefaultAsync` (deferred execution). Todėl `Where` sąlygas galima pridėti po vieną.

**Q: Kam `AsNoTracking()`?**
A: Tik skaitymui: EF nesaugo objektų kopijų pakeitimų sekimui, todėl greičiau ir mažiau atminties.

**Q: Kur vyksta validacija? Kodėl dviejose vietose?**
A: DTO atributai: greita patikra prieš logiką, automatinis 400. Domain: verslo taisyklės, kurios galioja visada, nesvarbu, iš kur kuriamas objektas (net seed'e). Dvigubas saugiklis.

**Q: Kas yra `[ApiController]`?**
A: Atributas, kuris įjungia automatinę modelio validaciją (400), body binding iš JSON, ProblemDetails klaidas.

**Q: Kas yra middleware? Kokia tvarka?**
A: Grandinė komponentų, per kuriuos eina kiekviena užklausa: exception handler → status code pages → (https) → CORS → authentication → authorization → rate limiter → controllers. Tvarka svarbi, pvz. autentifikacija turi būti prieš autorizaciją.

**Q: Kas yra Dependency Injection?**
A: Objektai negamina savo priklausomybių patys (`new`), jas gauna per konstruktorių iš DI konteinerio. Taip lengva pakeisti realizaciją ir testuoti. Registracija `Program.cs` / `DependencyInjection.cs`.

**Q: Kodėl `decimal`, o ne `double` atlygiui?**
A: `double` yra dvejetainis ir netiksliai saugo dešimtaines trupmenas (0.1 + 0.2 ≠ 0.3). Pinigams naudojamas `decimal` / DB `numeric(6,2)`.

**Q: Kodėl `DateOnly`?**
A: Atlikimas yra kalendorinė diena be laiko ir laiko juostos, todėl nėra problemų dėl UTC poslinkio.

**Q: Kodėl Clean Architecture? Ar ne per sudėtinga?**
A: Atskiria verslo logiką nuo technologijų; galima keisti DB ar UI nekeičiant logikos; aiškiai žinoma, kur kas yra. Mažam projektui tai šiek tiek perteklinė, bet palengvina testavimą ir plėtimą.

**Q: Kas yra HATEOAS ir kam jis?**
A: Hypermedia as the Engine of Application State: atsakymuose yra nuorodos į galimus kitus veiksmus. Klientas nebeprivalo „užkoduoti“ URL; API gali keisti kelius.

**Q: Kas yra migracija?**
A: C# failas su `Up()` (pritaikyti pakeitimą) ir `Down()` (atšaukti). Leidžia versijuoti DB schemą kartu su kodu.

**Q: Kuo skiriasi PUT ir PATCH?**
A: PUT pakeičia visą resursą (siunčiami visi laukai, idempotentiškas). PATCH dalinis pakeitimas. Pas mane PATCH nėra, todėl 405.

**Q: Kodėl `async/await`?**
A: Laukiant DB atsakymo gija atlaisvinama kitoms užklausoms, todėl serveris aptarnauja daugiau užklausų vienu metu. `CancellationToken` leidžia nutraukti DB užklausą, jei klientas atsijungė.

**Q: Kaip DB gauna demo duomenis?**
A: `DatabaseSeeder` paleidžiamas startuojant programai po migracijų. Jei demo naudotojas jau yra, nieko nedaro.

---

## 14. LLM naudojimas (kaip sąžiningai papasakoti)

Kriterijai reikalauja papasakoti. Pasiūlymas (pakoreguok pagal tiesą):

> „Projekto pradžioje rašiau pats: domeno esybės, DbContext, konfigūracijos, pirmi Goal endpoint'ai. LLM (Claude Code) naudojau kaip mokytoją: aiškino klaidas (pvz. migracijų, FK pažeidimo), tikrino mano kodą. Laiko trūkstant, LLM sugeneravo didžiąją dalį likusio kodo: Habit ir Completion endpoint'us, dashboard, seed, Postman kolekciją, vėliau Lab 2 autentifikaciją ir Lab 3 React klientą. Valdžiau jį duodamas laboratorinio kriterijus, tikrindamas rezultatą Postman testais ir prašydamas paaiškinti kiekvieną dalį. Kodą perskaičiau ir galiu paaiškinti, kur kas yra.“

**Svarbu:** gynime LLM negalėsi naudoti, todėl **pats perskaityk** bent šiuos failus: `GoalsController`, `GoalService`, `GoalRepository`, `Goal`, `GoalConfiguration`, `GlobalExceptionHandler`, `Program.cs`, `DashboardService`. Ir pats padaryk 12 skyriaus užduotį (naujas objektas).

---

## 15. Paskutinės dienos checklist

- [ ] Lokaliai pasileidžia API (VS F5), Postman Runner: visi žali.
- [ ] Moku papasakoti užklausos kelią (2 skyrius) ir 6 REST apribojimus.
- [ ] Moku parodyti: route, servisą, repozitoriją, validaciją, exception handler.
- [ ] Bent kartą pats pridėjau naują objektą su CRUD.
- [ ] pgAdmin: rodau lenteles ir duomenis.
- [ ] Render API pažadintas prieš gynimą (atidaryti svetainę prieš ~2 min.).
