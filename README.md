# Self Improvement Tracker

Įpročių sekimo sistema. Inžinerinis projektas, modulis T120B165 „Saityno taikomųjų programų projektavimas“.

| | |
|---|---|
| Svetainė | https://habittracker-web-97ti.onrender.com |
| API | https://habittracker-api-3y3m.onrender.com |
| OpenAPI specifikacija | [docs/api-spec.yaml](docs/api-spec.yaml) |
| Metodų aprašymas su pavyzdžiais | [docs/API.md](docs/API.md) |
| Postman rinkinys | [postman/HabitTracker.postman_collection.json](postman/HabitTracker.postman_collection.json) |

> Render nemokamas planas API „užmigdo“ po ~15 min. neveiklumo, todėl pirmas atsakymas gali užtrukti iki minutės.

## Turinys

1. [Sprendžiamo uždavinio aprašymas](#1-sprendžiamo-uždavinio-aprašymas)
2. [Sistemos architektūra](#2-sistemos-architektūra)
3. [Naudotojo sąsajos projektas](#3-naudotojo-sąsajos-projektas)
4. [API specifikacija](#4-api-specifikacija)
5. [Išvados](#5-išvados)
6. [Paleidimas ir diegimas](#6-paleidimas-ir-diegimas)

---

## 1. Sprendžiamo uždavinio aprašymas

### 1.1. Sistemos paskirtis

Projekto tikslas – internetinė savęs tobulinimo ir kasdienių įpročių sekimo sistema, padedanti naudotojui formuoti teigiamus įpročius ir motyvuojanti juos atlikti reguliariai.

Naudotojas susikuria **tikslą** (pvz., „Perskaityti 24 knygas per metus“) ir suskaido jį į **įpročius** („Skaityti 30 minučių“). Kiekvienam įpročiui nustatomas dienos atlygis ir, jei nori, savaitės premija už visas 7 dienas. Kasdien naudotojas pažymi **atlikimą**. Sistema skaičiuoja uždirbtą atlygį, dabartinę ir ilgiausią seriją (streak) ir rodo savaitės suvestinę. Moderatorius gali šalinti netinkamus tikslus, administratorius valdo naudotojus.

Sistemą sudaro:

- REST API (ASP.NET Core, .NET 10);
- PostgreSQL duomenų bazė;
- React kliento programa.

Viskas talpinama Render debesų platformoje.

### 1.2. Funkciniai reikalavimai

Rolės: svečias (neprisijungęs), naudotojas (User), moderatorius (Moderator), administratorius (Admin). Kiekviena aukštesnė rolė turi ir žemesnių rolių teises.

**Svečias**

1. Peržiūrėti reprezentacinį puslapį su sistemos aprašymu.
2. Užsiregistruoti (el. paštas, slapyvardis, slaptažodis).
3. Prisijungti.

**Naudotojas**

1. Atsijungti. Atsijungus nustoja galioti ir tos sesijos žetonai.
2. Likti prisijungusiam perkrovus puslapį (automatinis žetonų atnaujinimas).
3. Peržiūrėti savo profilį.
4. Kurti, peržiūrėti, redaguoti ir šalinti tikslus; tikslų sąrašas su paieška ir puslapiavimu.
5. Kurti, peržiūrėti, redaguoti ir šalinti tikslo įpročius (dienos atlygis, savaitės premija); sąrašas su paieška ir atlygio filtru.
6. Pažymėti įprotį kaip atliktą šiandien arba kitą praeities dieną, su pastaba. Viena diena žymima tik kartą.
7. Peržiūrėti, redaguoti ir šalinti atlikimus; istorija su datų intervalo filtru.
8. Peržiūrėti savaitės suvestinę: atliktų dienų procentą, uždirbtą atlygį, kiekvieno įpročio dabartinę ir ilgiausią seriją.
9. Peržiūrėti ankstesnių savaičių suvestines.

**Moderatorius**

1. Peržiūrėti visų naudotojų tikslus su savininku, ieškoti jų.
2. Pašalinti netinkamą bet kurio naudotojo tikslą (kartu su jo įpročiais ir atlikimais).

**Administratorius**

1. Peržiūrėti naudotojų sąrašą su paieška ir filtru pagal rolę.
2. Peržiūrėti konkretų naudotoją.
3. Keisti naudotojo rolę. Pakeitus rolę, uždaromos visos to naudotojo sesijos.
4. Šalinti naudotojus.

Kai kurie projekto pradžioje numatyti reikalavimai pakeisti:

- **Pridėta moderatoriaus rolė**, nes reikėjo bent trijų rolių.
- **Nerealizuota:** profilio redagavimas ir administratoriaus bendra statistika.

### 1.3. Taikomosios srities objektai ir duomenų modelis

Trys objektai susieti hierarchiniu „vienas su daug“ ryšiu: **Goal → Habit → HabitCompletion**. Naudotojas nėra šios grandinės dalis: tikslas tik turi savininką (`UserId`).

| Lentelė | Laukai | Apribojimai |
|---|---|---|
| `Goals` | `Id`, `UserId`, `Name`, `Description` | `Name` ≤ 100, `Description` ≤ 500; ištrynus naudotoją, trinami ir jo tikslai |
| `Habits` | `Id`, `GoalId`, `Name`, `Description`, `DailyReward`, `WeeklyReward` | atlygiai `numeric(6,2)`, 0–9999,99, `WeeklyReward` neprivalomas; cascade nuo `Goals` |
| `HabitCompletions` | `Id`, `HabitId`, `Date` (`date`), `Note` | unikalus indeksas (`HabitId`, `Date`), `Note` ≤ 500; cascade nuo `Habits` |
| `Users` | `Id`, `Email`, `PasswordHash`, `NickName`, `Role`, `CreatedAt` | unikalus `Email`; rolė saugoma tekstu |
| `UserSessions` | `Id` (uuid), `UserId`, `RefreshTokenHash`, `PreviousRefreshTokenHash`, `CreatedAt`, `LastRefreshedAt`, `ExpiresAt`, `RevokedAt`, `RevokedReason` | saugomi tik refresh žetonų SHA-256 hash'ai |

Serija (streak) ir atlygis duomenų bazėje nesaugomi. Jie apskaičiuojami iš atlikimų datų, todėl negali išsiskirti su tikrais duomenimis.

Pradiniai duomenys (seed) sukuriami paleidus API:

- 4 testinės paskyros;
- 6 prasmingi tikslai;
- 11 įpročių;
- daugiau nei 200 atlikimų per paskutines 28 dienas.

---

## 2. Sistemos architektūra

### 2.1. Technologijos

| Sritis | Technologija | Kodėl |
|---|---|---|
| Serveris | ASP.NET Core Web API, .NET 10, C# | Brandus REST karkasas: maršrutizavimas atributais, automatinė modelio validacija, OpenAPI generavimas |
| Duomenys | Entity Framework Core 10 + Npgsql, migracijos | Užklausos rašomos LINQ ir yra parametrizuotos; DB schema versijuojama kartu su kodu |
| DBVS | PostgreSQL | Turi `date` ir tikslų `numeric` tipus, nemokama, prieinama kaip valdoma paslauga Render platformoje |
| Autentifikacija | JWT (HS256) + refresh žetonai HttpOnly slapuke | Žr. [2.4](#24-autentifikacija-ir-autorizacija) |
| Klientas | React 19, Vite, React Router, lucide-react, @fontsource/nunito | Komponentinis UI, SVG ikonėlės, šriftas pateikiamas kartu su programa |
| Talpinimas | Render: Docker Web Service, PostgreSQL, Static Site | Visa infrastruktūra aprašyta faile [render.yaml](render.yaml); diegiama automatiškai po `git push` |
| Testavimas | Postman (91 užklausa su testais) | Visi endpoint'ai, įskaitant klaidų atvejus |

Projekto pradžioje buvo numatyta MySQL ir Microsoft Azure:

- **PostgreSQL vietoj MySQL:** dėl `date` ir `numeric` tipų, gero palaikymo EF Core ir nemokamos valdomos DB Render platformoje.
- **Render vietoj Azure:** visas tris dalis galima aprašyti vienu `render.yaml` failu ir talpinti nemokamai, be kredito kortelės.

### 2.2. Diegimo diagrama

![UML diegimo diagrama](docs/images/diegimo-diagrama.svg)

- **Naudotojo įrenginys.** Naršyklėje veikia React SPA. Visas užklausas ji siunčia į tą patį domeną, iš kurio pati atsiųsta.
- **Render Static Site.** Pateikia sukompiliuotą klientą (`client/dist`) per CDN. Rewrite taisyklės:
  - `/api/*` persiunčia į API;
  - visus kitus kelius nukreipia į `index.html`, kad veiktų React Router.
  - Dėl to naršyklei klientas ir API yra vienas šaltinis (origin): refresh slapukas gali būti `SameSite=Strict`, o CORS nereikia.
- **Render Web Service.** Docker konteineris, sukurtas iš [Dockerfile](Dockerfile) (multi-stage: `sdk:10.0` kompiliuoja, `aspnet:10.0` vykdo, ne root naudotojas). API klauso 8080 prievado. HTTPS nutraukia Render proxy; API originalią schemą sužino iš `X-Forwarded-Proto` antraštės.
- **Render PostgreSQL.** Valdoma duomenų bazė. API jungiasi TCP/IP (PostgreSQL protokolas per TLS). Paleidžiama API pati pritaiko migracijas.
- **Slaptos reikšmės** (JWT raktas, DB prisijungimas, testinių paskyrų slaptažodis) perduodamos aplinkos kintamaisiais ir nesaugomos git'e.

### 2.3. Serverio sluoksniai

Serveris suskirstytas pagal Clean Architecture. Priklausomybės nukreiptos į vidų:

| Projektas | Atsakomybė |
|---|---|
| `HabitTracker.Domain` | Esybės ir jų taisyklės (validacija konstruktoriuose), serijų skaičiavimas (`StreakCalculator`) |
| `HabitTracker.Application` | Servisai (verslo logika), DTO, repozitorijų ir kitų priklausomybių sąsajos |
| `HabitTracker.Persistence` | EF Core `DbContext`, lentelių konfigūracijos, repozitorijos, migracijos, pradiniai duomenys |
| `HabitTracker.Infrastructure` | JWT kūrimas, slaptažodžių hash'avimas (PBKDF2) |
| `HabitTracker.Host` | Controller'iai ir maršrutai, autentifikacijos nustatymai, klaidų apdorojimas, `Program.cs` |

Užklausos kelias:

1. Controller'is gauna užklausą; `[ApiController]` atlieka validaciją.
2. Servisas vykdo logiką, o domeno objektas tikrina savo taisykles.
3. Repozitorija filtruoja duomenis per visą grandinę iki savininko.
4. `UnitOfWork` išsaugo pakeitimus vienoje transakcijoje.
5. Controller'is prideda hypermedia nuorodas ir grąžina atsakymą.

Visos klaidos tampa ProblemDetails atsakymais (`GlobalExceptionHandler`), todėl API negrąžina 500 su vidine informacija.

### 2.4. Autentifikacija ir autorizacija

- **Access žetonas.** JWT, pasirašytas HMAC-SHA256, galioja 15 min. Claims: `sub` (ID), `email`, `name`, `role`, `sid` (sesija), `jti`. Siunčiamas antraštėje `Authorization: Bearer`.
- **Refresh žetonas.** 64 atsitiktiniai baitai, galioja 7 d. (galiojimas pratęsiamas su kiekvienu atnaujinimu). Laikomas slapuke `HttpOnly; Secure; SameSite=Strict; Path=/api/auth`. Duomenų bazėje saugomas tik jo hash'as.
- **Rotacija.** Kiekvienas atnaujinimas išduoda naują refresh žetoną. Jei pakartotinai panaudojamas senas žetonas, uždaroma visa sesija.
- **Atsijungimas** atšaukia sesiją. Kiekvienos užklausos `sid` tikrinamas, todėl nustoja galioti ir dar nepasibaigę access žetonai.
- **Autorizacija:**
  - visi endpoint'ai pagal nutylėjimą reikalauja prisijungimo;
  - politikos `AdminOnly` ir `ModeratorOrAdmin` (403);
  - nuosavybė tikrinama pagal `UserId` iš žetono (svetimas įrašas → 404).
- **Kitos apsaugos:**
  - prisijungimo, registracijos ir atnaujinimo užklausoms taikomas limitas: 20 per minutę iš vieno IP (429);
  - registruojantis rolės pasirinkti negalima;
  - administratorius negali pakeisti savo rolės ar ištrinti savęs.

---

## 3. Naudotojo sąsajos projektas

Wireframe'ai nubraižyti kaip SVG schemos ([docs/images](docs/images), failai `wf-*.svg`). Jie rodo elementų išdėstymą be spalvų ir turinio. Šalia kiekvieno yra realizuoto lango ekranvaizdis.

### 3.1. Prisijungimas

| Wireframe | Realizacija |
|---|---|
| ![Prisijungimo wireframe](docs/images/wf-prisijungimas.png) | ![Prisijungimo langas](docs/images/ui-prisijungimas.png) |

### 3.2. Savaitės suvestinė

| Wireframe | Realizacija |
|---|---|
| ![Suvestinės wireframe](docs/images/wf-suvestine.png) | ![Suvestinė](docs/images/ui-suvestine.png) |

### 3.3. Tikslų sąrašas

| Wireframe | Realizacija |
|---|---|
| ![Tikslų sąrašo wireframe](docs/images/wf-tikslai.png) | ![Tikslų sąrašas](docs/images/ui-tikslai.png) |

### 3.4. Įpročio atlikimų istorija

| Wireframe | Realizacija |
|---|---|
| ![Atlikimų wireframe](docs/images/wf-iprocio-atlikimai.png) | ![Atlikimų istorija](docs/images/ui-iprocio-atlikimai.png) |

### 3.5. Modalinis langas: naujas įprotis

| Wireframe | Realizacija |
|---|---|
| ![Modalinio lango wireframe](docs/images/wf-iprotis-modalas.png) | ![Naujo įpročio modalinis langas](docs/images/ui-iprotis-modalas.png) |

### 3.6. Mobilus vaizdas

| Wireframe | Realizacija (meniu atidarytas) | Realizacija (meniu uždarytas) |
|---|---|---|
| ![Mobilaus vaizdo wireframe](docs/images/wf-mobilus.png) | ![Mobilus meniu](docs/images/ui-mobilus-meniu.png) | ![Mobilus tikslų sąrašas](docs/images/ui-mobilus.png) |

### 3.7. Kiti langai

| Reprezentacinis puslapis | Tikslo įpročiai |
|---|---|
| ![Reprezentacinis puslapis](docs/images/ui-pradzia.png) | ![Tikslo įpročiai](docs/images/ui-tikslo-iprociai.png) |

| Naujo tikslo modalinis langas | Atlikimo modalinis langas (date picker, textarea) |
|---|---|
| ![Naujas tikslas](docs/images/ui-tikslas-modalas.png) | ![Atlikimo žymėjimas](docs/images/ui-atlikimas-modalas.png) |

| Grįžtamasis ryšys: pranešimas (toast) | Moderavimas (Moderator, Admin) |
|---|---|
| ![Pranešimas](docs/images/ui-pranesimas.png) | ![Moderavimas](docs/images/ui-moderavimas.png) |

| Naudotojų valdymas (Admin) | |
|---|---|
| ![Naudotojai](docs/images/ui-naudotojai.png) | |

UI sprendimai:

- **Įvesties elementai:** text, textarea, number (spinner), checkbox, date picker, select, search, email, password.
- **Modaliniai langai** kūrimui, redagavimui ir trynimo patvirtinimui.
- **Animacijos:** krovimo skeleton blokai, modalų ir pranešimų atsiradimas, kortelių pakilimas užvedus pelę.
- **Šriftas** Nunito.
- **Vienoda spalvų paletė** aprašyta CSS kintamaisiais.
- **Prisitaikymas prie ekrano:** lūžio taškai 1024 px ir 768 px; ≤ 768 px rodomas hamburgerio meniu.

---

## 4. API specifikacija

Visa specifikacija OpenAPI 3.1 formatu pateikiama faile **[docs/api-spec.yaml](docs/api-spec.yaml)**. Ji sugeneruota iš ASP.NET Core (`/openapi/v1.json`) ir papildyta:

- lietuviškais aprašymais;
- visais galimais atsako kodais;
- užklausų ir atsakymų pavyzdžiais, gautais siunčiant tikras užklausas veikiančiam API.

Specifikacija patikrinta `openapi-spec-validator`. Ją galima atidaryti [Swagger Editor](https://editor.swagger.io) arba Postman (Import).

Kiekvieno metodo atsako kodai ir pavyzdžiai (užklausa ir atsakymas) pateikti **[docs/API.md](docs/API.md)**.

**Bendros taisyklės**

- **Bazinis adresas:** `https://habittracker-web-97ti.onrender.com` (per svetainę) arba `https://habittracker-api-3y3m.onrender.com`.
- **Formatas:** užklausos ir atsakymai JSON. Klaidos grąžinamos ProblemDetails formatu (`application/problem+json`); validacijos klaidų sąrašas yra lauke `errors`.
- **Autentifikacija:** antraštė `Authorization: Bearer <access žetonas>`, išskyrus viešus metodus.
- **Puslapiavimas:** `page` (nuo 1), `pageSize` (1–100). Atsakyme yra `items`, `page`, `pageSize`, `totalCount`, `totalPages` ir nuorodos `first`, `previous`, `next`, `last`.
- **Hypermedia:** kiekvienas resursas turi `links` masyvą (`href`, `rel`, `method`).

**Metodai**

| Metodas | Kelias | Paskirtis | Prieiga | Atsako kodai |
|---|---|---|---|---|
| POST | [`/api/auth/register`](docs/API.md#postapiauthregister) | Registracija | viešas | 201, 400, 409, 429 |
| POST | [`/api/auth/login`](docs/API.md#postapiauthlogin) | Prisijungimas | viešas | 200, 400, 401, 429 |
| POST | [`/api/auth/refresh`](docs/API.md#postapiauthrefresh) | Žetonų atnaujinimas | viešas | 200, 401, 429 |
| POST | [`/api/auth/logout`](docs/API.md#postapiauthlogout) | Atsijungimas | prisijungęs naudotojas | 204, 401 |
| GET | [`/api/auth/me`](docs/API.md#getapiauthme) | Prisijungusio naudotojo profilis | prisijungęs naudotojas | 200, 401 |
| GET | [`/api/goals`](docs/API.md#getapigoals) | Tikslų sąrašas | prisijungęs naudotojas | 200, 400, 401 |
| POST | [`/api/goals`](docs/API.md#postapigoals) | Sukurti tikslą | prisijungęs naudotojas | 201, 400, 401 |
| GET | [`/api/goals/{goalId}`](docs/API.md#getapigoalsgoalid) | Gauti tikslą | prisijungęs naudotojas | 200, 401, 404 |
| PUT | [`/api/goals/{goalId}`](docs/API.md#putapigoalsgoalid) | Atnaujinti tikslą | prisijungęs naudotojas | 200, 400, 401, 404 |
| DELETE | [`/api/goals/{goalId}`](docs/API.md#deleteapigoalsgoalid) | Ištrinti tikslą | prisijungęs naudotojas | 204, 401, 404 |
| GET | [`/api/goals/{goalId}/habits`](docs/API.md#getapigoalsgoalidhabits) | Tikslo įpročių sąrašas | prisijungęs naudotojas | 200, 400, 401, 404 |
| POST | [`/api/goals/{goalId}/habits`](docs/API.md#postapigoalsgoalidhabits) | Sukurti įprotį | prisijungęs naudotojas | 201, 400, 401, 404 |
| GET | [`/api/goals/{goalId}/habits/{habitId}`](docs/API.md#getapigoalsgoalidhabitshabitid) | Gauti įprotį | prisijungęs naudotojas | 200, 401, 404 |
| PUT | [`/api/goals/{goalId}/habits/{habitId}`](docs/API.md#putapigoalsgoalidhabitshabitid) | Atnaujinti įprotį | prisijungęs naudotojas | 200, 400, 401, 404 |
| DELETE | [`/api/goals/{goalId}/habits/{habitId}`](docs/API.md#deleteapigoalsgoalidhabitshabitid) | Ištrinti įprotį | prisijungęs naudotojas | 204, 401, 404 |
| GET | [`/api/goals/{goalId}/habits/{habitId}/completions`](docs/API.md#getapigoalsgoalidhabitshabitidcompletions) | Įpročio atlikimų sąrašas | prisijungęs naudotojas | 200, 400, 401, 404 |
| POST | [`/api/goals/{goalId}/habits/{habitId}/completions`](docs/API.md#postapigoalsgoalidhabitshabitidcompletions) | Pažymėti atlikimą | prisijungęs naudotojas | 201, 400, 401, 404, 409 |
| GET | [`/api/goals/{goalId}/habits/{habitId}/completions/{completionId}`](docs/API.md#getapigoalsgoalidhabitshabitidcompletionscompletionid) | Gauti atlikimą | prisijungęs naudotojas | 200, 401, 404 |
| PUT | [`/api/goals/{goalId}/habits/{habitId}/completions/{completionId}`](docs/API.md#putapigoalsgoalidhabitshabitidcompletionscompletionid) | Atnaujinti atlikimą | prisijungęs naudotojas | 200, 400, 401, 404, 409 |
| DELETE | [`/api/goals/{goalId}/habits/{habitId}/completions/{completionId}`](docs/API.md#deleteapigoalsgoalidhabitshabitidcompletionscompletionid) | Ištrinti atlikimą | prisijungęs naudotojas | 204, 401, 404 |
| GET | [`/api/dashboard`](docs/API.md#getapidashboard) | Savaitės suvestinė | prisijungęs naudotojas | 200, 400, 401 |
| GET | [`/api/moderation/goals`](docs/API.md#getapimoderationgoals) | Visų naudotojų tikslai | Moderator, Admin | 200, 400, 401, 403 |
| DELETE | [`/api/moderation/goals/{goalId}`](docs/API.md#deleteapimoderationgoalsgoalid) | Pašalinti netinkamą tikslą | Moderator, Admin | 204, 401, 403, 404 |
| GET | [`/api/admin/users`](docs/API.md#getapiadminusers) | Naudotojų sąrašas | Admin | 200, 400, 401, 403 |
| GET | [`/api/admin/users/{userId}`](docs/API.md#getapiadminusersuserid) | Gauti naudotoją | Admin | 200, 401, 403, 404 |
| PUT | [`/api/admin/users/{userId}/role`](docs/API.md#putapiadminusersuseridrole) | Pakeisti rolę | Admin | 200, 400, 401, 403, 404 |
| DELETE | [`/api/admin/users/{userId}`](docs/API.md#deleteapiadminusersuserid) | Ištrinti naudotoją | Admin | 204, 401, 403, 404 |
| GET | [`/health`](docs/API.md#gethealth) | Serverio būsena | viešas | 200 |

**Pavyzdys: tikslo sukūrimas**

```http
POST /api/goals HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Nubėgti pusmaratonį",
  "description": "Iki gegužės nubėgti 21 km be sustojimo."
}
```

```http
HTTP/1.1 201 Created
Location: /api/goals/31
Content-Type: application/json

{
  "id": 31,
  "name": "Nubėgti pusmaratonį",
  "description": "Iki gegužės nubėgti 21 km be sustojimo.",
  "links": [
    { "href": "/api/goals/31", "rel": "self", "method": "GET" },
    { "href": "/api/goals/31", "rel": "update", "method": "PUT" },
    { "href": "/api/goals/31", "rel": "delete", "method": "DELETE" },
    { "href": "/api/goals/31/habits", "rel": "habits", "method": "GET" },
    { "href": "/api/goals/31/habits", "rel": "create-habit", "method": "POST" }
  ]
}
```

Tikslas, kurio nėra arba kuris priklauso kitam naudotojui:

```http
GET /api/goals/999999 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 404 Not Found
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404
}
```

---

## 5. Išvados

1. **Hierarchinis URL leidžia valdyti duomenų apimtį vienoje vietoje.**
   - Kiekviena repozitorijos užklausa filtruoja per visą grandinę `HabitCompletion → Habit → Goal → UserId`, o `UserId` imamas iš žetono, ne iš užklausos.
   - Todėl svetimas ar kitam tikslui nepriklausantis įrašas tiesiog nerandamas (404). Naujas endpoint'as, naudojantis tas pačias repozitorijas, negali jo netyčia atskleisti.
   - Kaina: kiekviena užklausa turi JOIN'ą iki `Goals` lentelės.
2. **Sluoksnių atskyrimas atsipirko keičiant infrastruktūrą.**
   - Lab 2 laikiną naudotoją pakeitė JWT pagrindu veikianti `ICurrentUser` realizacija, servisų nekeičiant.
   - Diegiant Render pakeisti tik `Host` (forwarded headers) ir `Persistence` (`postgresql://` adreso konvertavimas).
   - Verslo taisyklės (atlygis, serijos) nepriklauso nuo HTTP ir DB, todėl jas galima tikrinti atskirai.
3. **Klaidas reikia apdoroti centralizuotai, tada 500 nebūna.**
   - Trys sluoksniai: automatinė DTO validacija, domeno patikros konstruktoriuose ir `GlobalExceptionHandler`, kuris domeno, teisių ir konflikto išimtis paverčia 400, 403 ar 409. DB unikalumo pažeidimus `UnitOfWork` paverčia konflikto išimtimi.
   - 91 Postman testas su klaidingais duomenimis, sugadintu JSON, svetimais ID ir pasikartojančiomis datomis negavo nė vieno 500.
   - Unikalus indeksas (`HabitId`, `Date`) lieka paskutine apsauga, kai dvi lygiagrečios užklausos praeina serviso patikrą.
4. **Grynai „stateless“ JWT neleidžia atsijungti iš karto.**
   - Kad atsijungimas ir rolės pakeitimas galiotų iš karto, žetone saugomas sesijos ID, o kiekviena užklausa tikrina sesiją DB.
   - Tai sąmoningas kompromisas: viena greita užklausa pagal pirminį raktą už galimybę atšaukti prieigą. Serverio procesas vis tiek nesaugo būsenos, todėl jį galima dauginti.
5. **Serverio ir kliento saugumo mechanizmus reikia derinti kartu.**
   - Refresh žetonų rotacija su pakartotinio panaudojimo aptikimu iš pradžių buvo rizikinga React klientui: kelios lygiagrečios 401 užklausos būtų siuntusios tą patį slapuką ir serveris būtų uždaręs sesiją kaip pavogtą.
   - Sprendimas – vienas bendras atnaujinimo pažadas (promise) kliente.
6. **Vienas šaltinis (origin) supaprastina saugumą.**
   - Render rewrite produkcijoje ir Vite proxy kūrimo aplinkoje leidžia naršyklei matyti klientą ir API kaip vieną svetainę.
   - Todėl refresh slapukas lieka `SameSite=Strict` (apsauga nuo CSRF), CORS nereikia, o kūrimo ir produkcijos aplinkos elgiasi vienodai.
7. **DBVS keitimas nebuvo brangus.** MySQL pakeitus PostgreSQL, keitėsi tik EF Core provider'is ir prisijungimo eilutė. Tai patvirtina ORM ir migracijų naudą, nors gauti `date` ir `numeric` tipai priklauso nuo konkrečios DBVS.
8. **Nemokamas Render planas tinka demonstracijai, bet ne realiam naudojimui.**
   - API užmiega po neveiklumo, o nemokama DB galioja ribotą laiką.
   - Realiam naudojimui reikėtų mokamo plano ar kito tiekėjo, atsarginių DB kopijų ir stebėsenos.
9. **Specifikacija, sugeneruota iš kodo, neatsilieka nuo realizacijos.** OpenAPI dokumentas kuriamas iš controller'ių atributų (`ProducesResponseType`), o pavyzdžiai gauti iš tikrų atsakymų, todėl jų nereikia sinchronizuoti rankiniu būdu.
10. **Tobulintina:**
    - profilio ir slaptažodžio keitimas;
    - administratoriaus statistika;
    - dviejų faktorių autentifikacija;
    - HTTP kešavimas (`ETag`, `Cache-Control`);
    - automatiniai vienetų ir integraciniai testai (dabar testuojama tik Postman rinkiniu).

---

## 6. Paleidimas ir diegimas

### Kūrimo aplinka

1. PostgreSQL prisijungimas: `ConnectionStrings:Default` faile `src/HabitTracker.Host/appsettings.Development.json` (failas neįtrauktas į git).
2. JWT pasirašymo raktas (bent 32 baitai) laikomas ne kode, o `appsettings.Development.json` (`Jwt:Key`) arba user-secrets:

   ```powershell
   dotnet user-secrets set "Jwt:Key" "<atsitiktinis ilgas raktas>" --project src/HabitTracker.Host
   ```

   Serveryje raktas nurodomas aplinkos kintamuoju `Jwt__Key`. Be rakto programa nepasileidžia.
3. Paleidus API automatiškai pritaikomos migracijos ir sukuriamos testinės paskyros. Development aplinkoje slaptažodis yra `Demo123!`, kitur jis nurodomas kintamuoju `Seed__Password`.

   | El. paštas | Rolė |
   |---|---|
   | demo@habittracker.lt | User (su demo duomenimis) |
   | jonas@habittracker.lt | User |
   | moderatorius@habittracker.lt | Moderator |
   | admin@habittracker.lt | Admin |

4. Visi endpoint'ai su testais: `postman/HabitTracker.postman_collection.json` (Collection Runner).

### Kliento (React) paleidimas

```powershell
cd client
npm install
npm run dev
```

Atidaryti http://localhost:3000. Vite proxy `/api` užklausas perduoda API (`http://localhost:5073`). Kitą API adresą galima nurodyti faile `client/.env.development.local`: `API_PROXY_TARGET=http://localhost:5080`.

### Talpinimas (Render)

Visa infrastruktūra aprašyta faile [render.yaml](render.yaml) (Blueprint):

- `habittracker-db`: PostgreSQL duomenų bazė;
- `habittracker-api`: API Docker konteineris. `Jwt__Key` sugeneruoja Render, `Seed__Password` įvedamas ranka;
- `habittracker-web`: React statinė svetainė. `/api/*` užklausos persiunčiamos į API.

Diegimas:

1. Render → **New → Blueprint**.
2. Pasirinkti šį GitHub repozitoriją.
3. Įvesti `Seed__Password`.
4. Spausti **Apply**.

Jei API gauna kitą adresą, jį reikia pakeisti `render.yaml` rewrite taisyklėje.
