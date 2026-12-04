# Lab 2 gynimas: autentifikacija ir autorizacija (JWT)

Konspektas mokymuisi. Nuorodos veda į tikrus projekto failus.

---

## 0. Ką vertina (10 b.)

| Kriterijus | Balai | Kur mano projekte |
|---|---|---|
| Autorizacija su JWT: endpoint'ai tik prisijungusiems, tokene rolė ir ID | 3 | `FallbackPolicy` (visi endpoint'ai reikalauja tokeno), claims `sub`, `role` ([JwtTokenService.cs](../../src/HabitTracker.Infrastructure/Authentication/JwtTokenService.cs)) |
| Tokenų atnaujinimo strategija: access trumpas, refresh ilgas, nereikia nuolat jungtis, logout panaikina tokenus | 2 | Access 15 min, refresh 7 d. (slankus), rotacija, `UserSessions` lentelė, logout atšaukia sesiją |
| Register, login, logout; tokenai valdomi serveryje | 2 | [AuthController.cs](../../src/HabitTracker.Host/Controllers/AuthController.cs), [AuthService.cs](../../src/HabitTracker.Application/Services/AuthService.cs) |
| Autorizacija pagal rolę ir ID, ≥3 rolės; apsauga, kai rolės neužtenka (svetimas įrašas) | 3 | User / Moderator / Admin; politikos `AdminOnly`, `ModeratorOrAdmin`; savininko filtras `UserId` repozitorijose |

2FA (+1) **nedaryta**. Jei paklaus, sakyk atvirai.

**Gynime klaus:**
- tokeno struktūra ir claims, kur jis sukuriamas, kodėl rolė tokene, ar galima jį nulaužti;
- ar tokenas pasirašytas, kur, kokiu algoritmu, kur raktas;
- kaip perduodamas tokenas (header ar cookie), cookie flagai;
- apsauga nuo grėsmių;
- 401 ir 403 demonstracija.

---

## 1. Bendras vaizdas per 30 sekundžių

> „Naudoju vietinę autentifikaciją: el. paštas + slaptažodis. Slaptažodis saugomas tik kaip PBKDF2 hash'as.
> Prisijungus serveris sukuria **sesiją DB** ir grąžina du tokenus:
> **access token**: JWT, galioja 15 min., pasirašytas HS256, siunčiamas `Authorization: Bearer` antraštėje;
> **refresh token**: atsitiktinė 64 baitų eilutė, galioja 7 dienas, laikomas **HttpOnly, Secure, SameSite=Strict cookie**. DB saugomas tik jo SHA-256 hash'as.
> Kai access baigiasi, klientas kviečia `/api/auth/refresh` ir gauna naujus abu tokenus (**rotacija**). Logout atšaukia sesiją, todėl iškart nustoja veikti ir refresh, ir dar galiojantys access tokenai.
> Rolės: User, Moderator, Admin."

---

## 2. Endpoint'ai

| Metodas | URL | Kas gali | Sėkmė | Klaidos |
|---|---|---|---|---|
| POST | `/api/auth/register` | visi (`[AllowAnonymous]`) | 201 | 400, 409 (el. paštas užimtas), 429 |
| POST | `/api/auth/login` | visi | 200 + cookie | 400, 401, 429 |
| POST | `/api/auth/refresh` | visi (bet reikia cookie) | 200 + naujas cookie | 401, 429 |
| POST | `/api/auth/logout` | prisijungęs | 204 | 401 |
| GET | `/api/auth/me` | prisijungęs | 200 | 401 |
| visi Lab 1 | `/api/goals/...`, `/api/dashboard` | prisijungęs, tik **savo** duomenys | | 401, 404 (svetimas) |
| GET | `/api/moderation/goals` | Moderator, Admin | 200 | 401, 403 |
| DELETE | `/api/moderation/goals/{goalId}` | Moderator, Admin | 204 | 401, 403, 404 |
| GET | `/api/admin/users`, `/api/admin/users/{userId}` | Admin | 200 | 401, 403, 404 |
| PUT | `/api/admin/users/{userId}/role` | Admin | 200 | 400, 401, 403 (savo rolės keisti negalima), 404 |
| DELETE | `/api/admin/users/{userId}` | Admin | 204 | 401, 403 (savęs trinti negalima), 404 |

**Testinės paskyros** (seed, [DatabaseSeeder.cs](../../src/HabitTracker.Persistence/Seeding/DatabaseSeeder.cs)): `demo@habittracker.lt` ir `jonas@habittracker.lt` (User), `moderatorius@habittracker.lt` (Moderator), `admin@habittracker.lt` (Admin). Slaptažodis lokaliai yra `Demo123!`, Render'yje tavo nustatytas `Seed__Password`.

---

## 3. JWT struktūra (labai tikėtinas klausimas)

JWT = trys Base64URL dalys, atskirtos taškais: `header.payload.signature`

**Header:**
```json
{ "alg": "HS256", "typ": "JWT" }
```
**Payload (claims)**, sukuriamas [JwtTokenService.CreateAccessToken](../../src/HabitTracker.Infrastructure/Authentication/JwtTokenService.cs):

| Claim | Reikšmė | Kam |
|---|---|---|
| `sub` | naudotojo ID | kas tu esi; pagal jį filtruojami duomenys (`ICurrentUser.UserId`) |
| `email` | el. paštas | informacija klientui |
| `name` | slapyvardis | rodyti UI |
| `role` | `User` / `Moderator` / `Admin` | autorizacija pagal rolę be DB užklausos |
| `sid` | sesijos ID (Guid) | patikrinti, ar sesija neatšaukta (logout) |
| `jti` | unikalus tokeno ID | kiekvienas tokenas unikalus |
| `iss` | `HabitTracker.Api` | kas išdavė |
| `aud` | `HabitTracker.Client` | kam skirtas |
| `iat`, `nbf`, `exp` | sukūrimo, galiojimo pradžios ir pabaigos laikas | galiojimas 15 min. |

**Signature** = `HMACSHA256(base64url(header) + "." + base64url(payload), slaptas_raktas)`

**Parodyk gynime:** Postman'e prisijunk, nukopijuok `accessToken` į **jwt.io** ir parodyk claims.

> ⚠️ Payload **nėra užšifruotas**, tik užkoduotas (Base64). Bet kas gali jį perskaityti, todėl ten nededami slapti duomenys (slaptažodis ir pan.).

### Kodėl naudinga rolę dėti į tokeną?
- Serveriui nereikia kiekvienoje užklausoje eiti į DB sužinoti rolės: `[Authorize(Policy = ...)]` tikrina claim'ą.
- Klientas (React) iš atsakymo žino rolę ir rodo atitinkamą meniu.
- **Trūkumas:** jei rolė pakeičiama, sename tokene ji lieka sena. **Mano sprendimas:** keičiant rolę [UserAdminService.ChangeRoleAsync](../../src/HabitTracker.Application/Services/UserAdminService.cs) atšaukia visas to naudotojo sesijas, todėl seni tokenai iškart nebegalioja (patikrinama `OnTokenValidated`).

### Ar tokeną galima nulaužti / suklastoti?
- **Pakeisti payload** (pvz. `role: Admin`) **negalima**: pasikeistų parašas, o be slapto rakto teisingo parašo neapskaičiuosi. Serveris grąžina **401**. Postman testas „suklastotas tokenas role=Admin (401)“.
- **`alg: none` ataka** neveikia: `ValidAlgorithms = [HmacSha256]` priima tik HS256.
- **Rakto spėjimas (brute force)**: raktas ≥ 32 baitų (`[MinLength(32)]` [JwtOptions.cs](../../src/HabitTracker.Infrastructure/Authentication/JwtOptions.cs)); Render'yje jį sugeneruoja atsitiktinai (`generateValue: true`). Praktiškai neįmanoma.
- **Pavogtas tokenas** (pvz. XSS): tai realus pavojus. Jį mažina trumpas galiojimas (15 min.), laikymas tik atmintyje (ne localStorage) ir logout, kuris atšaukia sesiją.
- **Pasibaigęs tokenas**: `ValidateLifetime = true`, `ClockSkew = 30 s`.

---

## 4. Pasirašymas: kur, kaip, kur raktas

| Klausimas | Atsakymas |
|---|---|
| Ar pasirašomas? | Taip |
| Kur pasirašomas? | `JwtTokenService` konstruktoriuje sukuriamas `SigningCredentials(key, HmacSha256)`; `CreateAccessToken` → `_tokenHandler.CreateToken(descriptor)` |
| Kur tikrinamas? | [AuthenticationSetup.cs](../../src/HabitTracker.Host/Authorization/AuthenticationSetup.cs): `TokenValidationParameters` (issuer, audience, raktas, algoritmas, galiojimas) |
| Algoritmas? | **HS256 = HMAC-SHA256**, simetrinis: tas pats raktas pasirašo ir tikrina |
| Kur raktas? | **Ne git'e.** Lokaliai: `appsettings.Development.json` (gitignored) arba user-secrets. Render'yje: aplinkos kintamasis `Jwt__Key`, Render sugeneruotas atsitiktinai. `appsettings.json` turi tik Issuer, Audience, laikus |
| Ką daro `Jwt__Key`? | Dvigubas pabraukimas `__` = konfigūracijos sekcijos skirtukas (`Jwt:Key`) |

**HS256 ar RS256?**
- HS256: vienas slaptas raktas. Paprasta; tinka, kai tokeną kuria ir tikrina ta pati programa (mano atvejis).
- RS256: asimetrinis. Privatus raktas pasirašo, viešas tikrina. Reikalingas, kai tokeną tikrina kiti servisai, kurie neturi turėti galios kurti tokenus (mikroservisai, Google/Auth0).

---

## 5. Kaip perduodami tokenai: header vs cookie

| | Access token | Refresh token |
|---|---|---|
| Kur | `Authorization: Bearer eyJ...` antraštė | Cookie `refreshToken` |
| Kur laiko klientas | JS atmintyje (React; po perkrovimo dingsta) | Naršyklė; JS **negali** perskaityti |
| Flagai | | `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/api/auth`, `Expires` = 7 d. |

Kodas: [AuthController.CreateCookieOptions](../../src/HabitTracker.Host/Controllers/AuthController.cs).

**Flagų reikšmė:**
- `HttpOnly`: `document.cookie` jo nemato, todėl XSS nepavogs.
- `Secure`: siunčiamas tik per HTTPS. Lokaliai Development + http leidžiama be jo (Postman, localhost).
- `SameSite=Strict`: naršyklė nesiunčia cookie užklausose, inicijuotose iš kitų svetainių, todėl apsaugo nuo **CSRF**.
- `Path=/api/auth`: cookie siunčiamas tik į auth endpoint'us, ne su kiekviena užklausa.

**Kaip parodyti flagus:** Render svetainėje F12 → Application → Cookies (arba Network → login atsakymo `Set-Cookie`). Postman'e: Cookies skirtukas.

**Privalumai ir trūkumai:**
| Būdas | + | − |
|---|---|---|
| Header (Bearer) | Nėra CSRF problemos (naršyklė neprideda automatiškai); veikia bet kuriam klientui (mobilioms programėlėms); lengva su skirtingais domenais | JS turi laikyti tokeną, todėl XSS gali jį pavogti |
| Cookie (HttpOnly) | JS negali pavogti (XSS); naršyklė siunčia pati | CSRF rizika (sprendžiama `SameSite`); sudėtingiau su skirtingais domenais (CORS, `SameSite=None`) |

**Mano kompromisas:** trumpalaikis access tokenas atmintyje, ilgalaikis refresh HttpOnly cookie. Pavogus access, žala ribota iki 15 min.

---

## 6. Tokenų atnaujinimo strategija (rotacija + pakartotinio panaudojimo aptikimas)

Viskas [AuthService.cs](../../src/HabitTracker.Application/Services/AuthService.cs) ir [UserSession.cs](../../src/HabitTracker.Domain/UserSession.cs).

**Login:**
1. Patikrina el. paštą ir slaptažodį.
2. Sugeneruoja refresh tokeną: `RandomNumberGenerator.GetBytes(64)` (kriptografiškai saugus).
3. Sukuria `UserSession` eilutę: `Id` (Guid v7), `UserId`, `RefreshTokenHash` (SHA-256), `ExpiresAt = now + 7 d.`
4. Sukuria JWT su `sid = session.Id`.

**Refresh** (`POST /api/auth/refresh`, cookie siunčiamas automatiškai):
1. Hash'uoja gautą tokeną ir ieško sesijos, kurios `RefreshTokenHash` **arba** `PreviousRefreshTokenHash` sutampa.
2. Sesijos nėra, ji atšaukta arba pasibaigusi → **401**.
3. Sutampa su **ankstesniu** (jau panaudotu) tokenu → **vagystė!** Visa sesija atšaukiama, abu (tikras naudotojas ir vagis) turi prisijungti iš naujo → 401.
4. Kitaip vyksta **rotacija**: naujas refresh tokenas, senas tampa `Previous`, `ExpiresAt` pasislenka +7 d. (**sliding expiration**: aktyvus naudotojas niekada neturi jungtis iš naujo).
5. Naudotojas perskaitomas iš DB, todėl pasikeitęs slapyvardis ar rolė patenka į naują JWT.

**Logout:** `session.Revoke(now, "Logout")` ir cookie ištrinamas → 204.

**Kodėl logout iškart sustabdo ir access tokeną?**
JWT pats savaime galioja iki `exp`. Todėl [AuthenticationSetup.cs](../../src/HabitTracker.Host/Authorization/AuthenticationSetup.cs) `OnTokenValidated` įvykyje **kiekvienai užklausai** tikrinama, ar sesija `sid` dar aktyvi (`AuthService.IsSessionActiveAsync`). Jei atšaukta, `context.Fail(...)` → **401**.
*Kaina:* viena maža DB užklausa kiekvienai užklausai (pagal pirminį raktą, greita). *Alternatyva:* tokenų „juodasis sąrašas“ arba tiesiog laukti, kol baigsis 15 min.

**Kodėl DB saugomas hash, ne pats tokenas?** Nutekėjus DB, vagis turėtų tik hash'us, o iš jų tokeno neatkursi. SHA-256 (greitas) tinka, nes tokenas ilgas ir atsitiktinis; slaptažodžiams reikia lėto hash'o.

**Kodėl access 15 min., refresh 7 d.?** Trumpas access riboja vagystės žalą; ilgas refresh leidžia nesijungti kasdien. Reikšmės konfigūruojamos `appsettings.json` → `Jwt:AccessTokenMinutes`, `Jwt:RefreshTokenDays`.

**Kliente (Lab 3)** [client.js](../../client/src/api/client.js): gavęs 401, klientas vieną kartą kviečia refresh ir pakartoja užklausą. Lygiagrečios užklausos laukia **vieno bendro** refresh (`refreshPromise`). Kitaip antras refresh su jau pasukto tokeno cookie būtų palaikytas vagyste.

---

## 7. Slaptažodžiai

[PasswordHasher.cs](../../src/HabitTracker.Infrastructure/Authentication/PasswordHasher.cs): ASP.NET Core Identity `PasswordHasher<T>` = **PBKDF2 su HMAC-SHA512, 100 000 iteracijų, atsitiktinė 128 bitų druska** kiekvienam slaptažodžiui.
- **Druska (salt):** tas pats slaptažodis kiekvienam naudotojui duoda skirtingą hash'ą, todėl rainbow lentelės nepadeda.
- **Daug iteracijų:** lėta skaičiuoti, todėl brute force brangus.
- **Registracijos taisyklės** ([RegisterRequest.cs](../../src/HabitTracker.Application/Models/Auth/RegisterRequest.cs)): ≥ 8 simboliai, bent viena raidė ir skaitmuo, el. pašto formatas.
- **Laiko ataka:** login su neegzistuojančiu el. paštu vis tiek skaičiuoja hash'ą, kad atsakymo laikas neišduotų, kurie el. paštai registruoti. Abiem atvejais ta pati žinutė „Invalid email or password“.

---

## 8. Rolės ir autorizacija

### 3 rolės ([UserRole.cs](../../src/HabitTracker.Domain/UserRole.cs))
| Rolė | Gali |
|---|---|
| **User** | CRUD tik savo tikslams, įpročiams, atlikimams; dashboard |
| **Moderator** | + matyti **visų** naudotojų tikslus, šalinti netinkamus (`/api/moderation`) |
| **Admin** | + valdyti naudotojus: sąrašas, rolės keitimas, trynimas (`/api/admin/users`) |

### Kaip realizuota: 3 lygiai
1. **Autentifikacija visur pagal nutylėjimą.** `FallbackPolicy = RequireAuthenticatedUser()`. Viešus endpoint'us žymime `[AllowAnonymous]` (register, login, refresh, health). *Nauda:* pamiršus `[Authorize]` ant naujo controller'io, jis vis tiek neatsidaro visiems.
2. **Pagal rolę:** politikos [Policies.cs](../../src/HabitTracker.Host/Authorization/Policies.cs):
   - `[Authorize(Policy = Policies.AdminOnly)]` ant [AdminUsersController](../../src/HabitTracker.Host/Controllers/AdminUsersController.cs);
   - `[Authorize(Policy = Policies.ModeratorOrAdmin)]` ant [ModerationController](../../src/HabitTracker.Host/Controllers/ModerationController.cs).
   - Netinkama rolė → **403**.
3. **Pagal ID (nuosavybė)**, kai rolės neužtenka: User negali skaityti, redaguoti ar trinti **kito** naudotojo tikslo, nors rolė ta pati. Repozitorijos visada filtruoja `goal.UserId == _currentUser.UserId` (ID imamas iš tokeno `sub`, ne iš URL ar body!). Svetimas įrašas → **404**.
   - Kodėl 404, o ne 403? Neatskleidžiame, kad toks ID egzistuoja.
   - [HttpCurrentUser.cs](../../src/HabitTracker.Host/Infrastructure/HttpCurrentUser.cs) skaito claims iš patikrinto JWT.

### Papildomos apsaugos
- **Rolės negalima pasirinkti registruojantis:** `RegisterRequest` neturi `Role` lauko, todėl `"role":"Admin"` ignoruojamas (Postman testas). Nauji naudotojai visada `User`.
- **Admin negali keisti savo rolės ar ištrinti savęs** → 403 (`ForbiddenException`), kad sistema neliktų be admino.
- **Rolės kaip tekstas:** `JsonStringEnumConverter(allowIntegerValues: false)`, todėl `"role": 3` → 400.

---

## 9. Apsauga nuo grėsmių (kur realizuota)

| Grėsmė | Apsauga | Kur |
|---|---|---|
| **SQL injekcija** | EF Core LINQ generuoja parametrizuotas užklausas; jokio string'ų jungimo į SQL | Repozitorijos |
| **Teisių eskalacija (vertikali)**: User bando būti Admin | Rolė tik serverio pasirašytame tokene; register neturi role; politikos | `AuthenticationSetup`, `RegisterRequest` |
| **Teisių eskalacija (horizontali, IDOR)**: svetimi duomenys pakeitus ID URL'e | Filtras pagal `UserId` iš tokeno → 404 | Repozitorijos, `ICurrentUser` |
| **Tokeno klastojimas** | HS256 parašas, `ValidAlgorithms`, issuer/audience tikrinimas | `AuthenticationSetup` |
| **XSS → tokeno vagystė** | Refresh HttpOnly; access tik atmintyje; React automatiškai escape'ina tekstą | `AuthController`, `client.js` |
| **CSRF** | `SameSite=Strict`; API naudoja Bearer antraštę, kurios naršyklė neprideda pati | `AuthController` |
| **Slaptažodžių spėjimas (brute force)** | Rate limit: 20 užklausų/min. iš IP į login/register/refresh → **429** | `Program.cs` `AddRateLimiter`, `[EnableRateLimiting]` |
| **DB nutekėjimas** | Slaptažodžiai PBKDF2, refresh tokenai SHA-256 | `PasswordHasher`, `JwtTokenService` |
| **Pavogtas refresh tokenas** | Rotacija + reuse detection → sesija atšaukiama | `AuthService.RefreshAsync` |
| **El. paštų išsiaiškinimas (enumeration)** | Ta pati 401 žinutė; vienodas laikas | `AuthService.LoginAsync` |
| **Informacijos nutekėjimas per klaidas** | 500 be stack trace; `IncludeErrorDetails` tik Development | `GlobalExceptionHandler`, `AuthenticationSetup` |
| **Over-posting / mass assignment** | DTO tik su leistinais laukais | `Models/*Request.cs` |
| **Slaptas raktas git'e** | Raktas aplinkos kintamajame / gitignored faile | `JwtOptions`, `render.yaml` |
| **Perėmimas tinkle** | HTTPS (Render), `Secure` cookie | Render, `AuthController` |

---

## 10. Status kodai (demonstruoti!)

| Kodas | Situacija | Postman testas |
|---|---|---|
| **401 Unauthorized** | Nėra tokeno; netikras ar suklastotas tokenas; pasibaigęs; po logout; blogas slaptažodis; refresh be cookie arba senas refresh | „Klaida: be tokeno (401)“, „suklastotas tokenas role=Admin (401)“, „neteisingas slaptažodis (401)“, „senas refresh tokenas dar kartą (reuse, 401)“ |
| **403 Forbidden** | Žinome, kas tu, bet rolė per maža: User → `/api/moderation/goals`; Moderator → `/api/admin/users`; admin keičia savo rolę | „Jonas (User): moderavimas draudžiamas (403)“, „Moderatorius: admin draudžiamas (403)“ |
| **404** | Svetimas tikslas (nuosavybė) | „5. Rolės ir nuosavybė“ aplankas |
| **409** | Registracija su jau naudojamu el. paštu | |
| **429 Too Many Requests** | >20 login bandymų per minutę iš to paties IP | |
| 201 / 200 / 204 | register / login, refresh, me / logout | |

**401 ir 403 skirtumas:** 401 = „neautentifikuotas“, t.y. nežinau, kas tu (pavadinimas istoriškai klaidinantis). 403 = „autentifikuotas, bet neturi teisės“.

---

## 11. Demonstracijos scenarijus (~5 min.)

1. `GET /api/goals` **be tokeno** → 401 (parodyk ProblemDetails).
2. `POST /api/auth/register` → 201. Su `"role":"Admin"` body vis tiek sukuriamas User.
3. `POST /api/auth/login` (jonas) → 200: parodyk `accessToken` jwt.io svetainėje (claims) ir `Set-Cookie` flagus.
4. `GET /api/goals` su tokenu → 200 (tik Jono tikslai).
5. Jonas → `GET /api/goals/{demo tikslo id}` → 404 (nuosavybė).
6. Jonas → `GET /api/moderation/goals` → **403**; login kaip moderatorius → 200; moderatorius → `/api/admin/users` → 403; admin → 200.
7. Pakeisk vieną simbolį tokeno payload'e → 401.
8. `POST /api/auth/refresh` → naujas tokenas; pakartok su **senu** cookie → 401 (reuse), ir sesija atšaukta.
9. `POST /api/auth/logout` → 204; tas pats access tokenas → **401** iš karto.
10. (Nebūtina) Collection Runner'iu paleisk visą kolekciją: 91/91 žali.

---

## 12. Galimi klausimai ir atsakymai

**Q: Kas yra JWT ir iš ko jis susideda?**
A: JSON Web Token, standartas RFC 7519. Header (algoritmas), payload (claims), signature. Base64URL, atskirta taškais.

**Q: Kuo skiriasi autentifikacija ir autorizacija?**
A: Autentifikacija nustato, kas tu (login, tokeno tikrinimas). Autorizacija nustato, ką tau leidžiama (rolės, nuosavybė).

**Q: Kodėl reikia refresh tokeno, jei galima padaryti ilgą access?**
A: Ilgo access neįmanoma greitai atšaukti, o pavogtas jis būtų naudingas ilgai. Trumpas access + ilgas refresh, kurį serveris tikrina DB ir gali atšaukti.

**Q: Ar tavo sistema tikrai stateless, jei turi sesijų lentelę?**
A: Iš dalies. JWT tikrinamas be serverio atminties, tačiau kiekviena užklausa tikrina sesiją DB, kad logout veiktų iškart. Tai sąmoningas kompromisas: saugumas svarbiau už grynai stateless. Serveris vis tiek horizontaliai skalėjamas, nes būsena DB, ne procese.

**Q: Kas nutinka, kai access tokenas baigiasi?**
A: API grąžina 401. React klientas automatiškai kviečia `/refresh`, gauna naują ir pakartoja užklausą; naudotojas nieko nepastebi.

**Q: Kas, jei pavogs refresh tokeną?**
A: Kai vagis ar tikras naudotojas panaudos jį, kitam tas pats (jau pasuktas) tokenas bus „reuse“. Serveris atšaukia visą sesiją. Be to, HttpOnly + Secure + SameSite labai apsunkina vagystę.

**Q: Kur sukuriamas tokenas?** A: `JwtTokenService.CreateAccessToken`, kviečiamas `AuthService.CreateResult` (login ir refresh metu).

**Q: Kur tikrinamas tokenas?** A: JwtBearer middleware (`app.UseAuthentication()`), parametrai `AuthenticationSetup.cs`; papildomai `OnTokenValidated` tikrina sesiją.

**Q: Kokia middleware tvarka ir kodėl svarbi?**
A: `UseForwardedHeaders` → `UseExceptionHandler` → `UseStatusCodePages` → `UseCors` → `UseAuthentication` → `UseAuthorization` → `UseRateLimiter` → `MapControllers`. Autorizacija be autentifikacijos nežinotų naudotojo; exception handler turi būti pirmas, kad pagautų visų kitų klaidas.

**Q: Kodėl `MapInboundClaims = false`?**
A: Kitaip .NET pervadina `sub`, `role` į ilgus XML URI (`http://schemas.microsoft.com/...`). Paliekame trumpus vardus.

**Q: Ar galima atsijungti iš visų įrenginių?**
A: Kiekvienas login yra atskira sesija. Logout uždaro tik dabartinę. Keičiant rolę admin uždaro visas naudotojo sesijas (`RevokeAllSessionsAsync`); „logout everywhere“ būtų tas pats metodas.

**Q: Kas yra CORS ir ar tau jo reikia?**
A: Naršyklės taisyklė, ribojanti užklausas į kitą domeną. Produkcijoje nereikia: Render rewrite `/api/*` daro, kad svetainė ir API yra tas pats origin. CORS sukonfigūruotas `localhost:3000` atvejui.

**Q: Kodėl ne localStorage tokenui?**
A: localStorage pasiekiamas bet kuriam JS puslapyje, todėl XSS jį pavogtų. Atmintyje laikomas tokenas dingsta perkrovus puslapį, bet tada tyliai atnaujinamas per HttpOnly cookie.

**Q: Kodėl ne OAuth (Google)?**
A: Kriterijai leidžia vietinę autentifikaciją. Ji paprastesnė ir nepriklauso nuo išorinio tiekėjo. OAuth būtų patogus naudotojui (nereikia slaptažodžio), bet reikėtų registruoti programą pas tiekėją.

**Q: Kaip pridėti 2FA?**
A: Pvz. TOTP (Google Authenticator): naudotojui saugoti slaptą raktą; po slaptažodžio tikrinimo grąžinti „reikia kodo“ būseną; antras endpoint tikrina 6 skaitmenų kodą ir tik tada išduoda tokenus. Nerealizavau.

---

## 13. LLM naudojimas (Lab 2)

Sąžiningai: Lab 2 autentifikacija sugeneruota su Claude Code pagal mano pateiktus kriterijus. Aš sprendžiau, kokią strategiją rinktis (cookie vs localStorage, rotacija, 3 rolės), tikrinau Postman testais ir per Visual Studio. **Prieš gynimą perskaityk:** `AuthService.cs`, `AuthController.cs`, `JwtTokenService.cs`, `AuthenticationSetup.cs`, `UserSession.cs`, `UserAdminService.cs`. Tai visa Lab 2 esmė.
