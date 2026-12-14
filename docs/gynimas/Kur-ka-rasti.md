# Kur ką rasti: reikalavimas → vieta kode

Gynimo „špargalkė“: prie kiekvieno vertinimo kriterijaus nurodyta, **ką atidaryti** ir **ką parodyti**.
Skaičius po dvitaškio yra eilutės numeris (pvz. `GoalsController.cs:64`).
Kelias `src/...` reiškia backend, `client/src/...` reiškia React klientą.

---

## Lab 1: REST API (12 b.)

### ≥3 objektai su CRUD + LIST (3 b.)
| Ką parodyti | Kur |
|---|---|
| 3 esybės | `src/HabitTracker.Domain/Goal.cs`, `Habit.cs`, `HabitCompletion.cs` |
| Tikslų CRUD | `src/HabitTracker.Host/Controllers/GoalsController.cs` |
| Įpročių CRUD | `src/HabitTracker.Host/Controllers/HabitsController.cs` |
| Atlikimų CRUD | `src/HabitTracker.Host/Controllers/CompletionsController.cs` |
| Verslo logika (ne controller'yje) | `src/HabitTracker.Application/Services/GoalService.cs`, `HabitService.cs`, `HabitCompletionService.cs` |
| **Puslapiavimas** (`?page=&pageSize=`) | `src/HabitTracker.Persistence/Repositories/QueryableExtensions.cs:17` (`Skip`/`Take`) |
| **Paieška** (`?search=`) | `src/HabitTracker.Persistence/Repositories/GoalRepository.cs:41` |
| **Filtravimas** pagal reward | `src/HabitTracker.Persistence/Repositories/HabitRepository.cs:41` |
| **Filtravimas** pagal datas (`?from=&to=`) | `src/HabitTracker.Persistence/Repositories/HabitCompletionRepository.cs:42` |
| **Hypermedia** (`links`) | `src/HabitTracker.Application/Models/LinkDto.cs`, kuriama `src/HabitTracker.Host/Controllers/ApiControllerBase.cs:17` |
| **Dashboard** iš kelių esybių | `src/HabitTracker.Host/Controllers/DashboardController.cs`, logika `src/HabitTracker.Application/Services/DashboardService.cs:26`, serijos `src/HabitTracker.Domain/StreakCalculator.cs` |

### Hierarchinis ryšys Goal → Habit → Completion (1 b.)
| Ką parodyti | Kur |
|---|---|
| 1:N Goal → Habit | `src/HabitTracker.Persistence/Configurations/GoalConfiguration.cs:13` |
| 1:N Habit → Completion | `src/HabitTracker.Persistence/Configurations/HabitConfiguration.cs:14` |
| Viena diena = vienas atlikimas (unikalus indeksas, iš čia 409) | `src/HabitTracker.Persistence/Configurations/HabitCompletionConfiguration.cs:14` |

### REST semantika, hierarchinis URL (2 b.)
| Ką parodyti | Kur |
|---|---|
| `api/goals` | `GoalsController.cs:8` |
| `api/goals/{goalId}/habits` | `HabitsController.cs:8` |
| `api/goals/{goalId}/habits/{habitId}/completions` | `CompletionsController.cs:9` |
| POST → 201 + `Location` | `GoalsController.cs:64` (`CreatedAtAction`), `CompletionsController.cs:85` |
| Visų metodų sąrašas | `README.md` 4 skyrius, `docs/API.md`, `docs/api-spec.yaml` |

### Teisingi status kodai, jokio 500 (2 b.)
| Ką parodyti | Kur |
|---|---|
| Klaidos → kodai (400, 403, 409, 500 be detalių) | `src/HabitTracker.Host/Infrastructure/GlobalExceptionHandler.cs:34-38` |
| Tuščios klaidos (401, 404, 405) taip pat grąžina ProblemDetails | `src/HabitTracker.Host/Program.cs:76` (`UseStatusCodePages`) |
| Validacija (400) | `src/HabitTracker.Application/Models/**/…Request.cs` (atributai `[Required]`, `[MaxLength]`, `[Range]`) |

### Testavimo aplinka (1 b.)
| Ką parodyti | Kur |
|---|---|
| Postman kolekcija (91 užklausa su testais) | `postman/HabitTracker.postman_collection.json` → Collection Runner |

### DB užpildyta (≥5 įrašai) (1 b.)
| Ką parodyti | Kur |
|---|---|
| Seed duomenys | `src/HabitTracker.Persistence/Seeding/DatabaseSeeder.cs` (tikslai nuo `:78`) |
| Paleidžiama startuojant | `src/HabitTracker.Host/Program.cs:107` |

### Jei paprašys „pridėk naują objektą su CRUD“
Eilė: `Domain/NaujasObjektas.cs` → `Persistence/Configurations/…Configuration.cs` + `DbSet` `Persistence/Data/HabitTrackerDbContext.cs` → migracija (`dotnet ef migrations add …`) → `Application/Interfaces/I…Repository.cs` + `Persistence/Repositories/…Repository.cs` → `Application/Services/…Service.cs` + `Models/…Request/Response.cs` → `Host/Controllers/…Controller.cs`. Kaip šabloną kopijuok `Goal` failus.

---

## Lab 2: autentifikacija ir autorizacija (10 b.)

### JWT, endpoint'ai tik prisijungusiems, tokene rolė ir ID (3 b.)
| Ką parodyti | Kur |
|---|---|
| Visi endpoint'ai pagal nutylėjimą reikalauja tokeno | `src/HabitTracker.Host/Authorization/AuthenticationSetup.cs:76` (`FallbackPolicy`) |
| Tokeno claims: `sub`, `email`, `name`, **`role`**, `sid` | `src/HabitTracker.Infrastructure/Authentication/JwtTokenService.cs:50-54` |
| Pasirašymas HS256 | `JwtTokenService.cs:26` |
| Tikrinimas: algoritmas, galiojimas | `AuthenticationSetup.cs:40-41` |
| Po logout tokenas nebegalioja (`sid` tikrinimas) | `AuthenticationSetup.cs:52` (`OnTokenValidated`) |
| Raktas ne git'e | `appsettings.Development.json` (gitignored), Render: `render.yaml:28` (`generateValue`) |
| Tokeno galiojimo laikai | `src/HabitTracker.Host/appsettings.json:13-14` (15 min., 7 d.) |

### Tokenų atnaujinimo strategija (2 b.)
| Ką parodyti | Kur |
|---|---|
| Refresh + rotacija + reuse aptikimas | `src/HabitTracker.Application/Services/AuthService.cs:96` (`RefreshAsync`) |
| Sesija DB, saugomas tik hash | `src/HabitTracker.Domain/UserSession.cs` (`Rotate`, `Revoke`) |
| Cookie flagai: HttpOnly, Secure, SameSite, Path | `src/HabitTracker.Host/Controllers/AuthController.cs:139-141`, `:17`, `:32` |
| Logout atšaukia sesiją | `AuthService.cs:128` (`LogoutAsync`) |

### Register, login, logout (2 b.)
| Ką parodyti | Kur |
|---|---|
| Endpoint'ai | `AuthController.cs`: register `:35`, login `:49`, refresh `:73`, logout `:95`, me `:106` |
| Logika | `AuthService.cs`: `RegisterAsync :45`, `LoginAsync :62` |
| Slaptažodžio hash (PBKDF2) | `src/HabitTracker.Infrastructure/Authentication/PasswordHasher.cs` |
| Rate limit (429) | `src/HabitTracker.Host/Program.cs:32-44`, `AuthController.cs:37` (`[EnableRateLimiting]`) |

### Rolės (≥3) ir savininko tikrinimas (3 b.)
| Ką parodyti | Kur |
|---|---|
| 3 rolės | `src/HabitTracker.Domain/UserRole.cs` |
| Politikos | `src/HabitTracker.Host/Authorization/Policies.cs:6-7` |
| Tik Admin (403 kitiems) | `src/HabitTracker.Host/Controllers/AdminUsersController.cs:12` |
| Moderator arba Admin | `src/HabitTracker.Host/Controllers/ModerationController.cs:12` |
| Vartotojo ID iš tokeno | `src/HabitTracker.Host/Infrastructure/HttpCurrentUser.cs:25` |
| **Svetimi duomenys → 404** (filtras `UserId`) | `src/HabitTracker.Persistence/Repositories/GoalRepository.cs:20` |
| Admin negali keisti savo rolės / ištrinti savęs | `src/HabitTracker.Application/Services/UserAdminService.cs:57`, `:83` |
| Pakeitus rolę seni tokenai atšaukiami | `UserAdminService.cs:72` |

### Postman demonstracija
`0. Autentifikacija` (401, register, login), `5. Rolės ir nuosavybė` (403 / 404), `7. Refresh token rotacija ir logout`.

---

## Lab 3: sąsaja ir talpinimas (12 b.)

### UI naudoja API: CRUD, auth, refresh, ≥4 įvesties elementai (2 b.)
| Ką parodyti | Kur |
|---|---|
| API klientas: tokenas antraštėje, automatinis refresh gavus 401 | `client/src/api/client.js:57` (`refreshPromise`) |
| Prisijungimo būsena (tokenas tik atmintyje) | `client/src/auth/AuthContext.jsx` |
| Puslapiai tik prisijungusiems / pagal rolę | `client/src/App.jsx:29`, `:37`, `:41` |
| Tikslų CRUD | `client/src/pages/GoalsPage.jsx` |
| Įpročių CRUD | `client/src/pages/GoalDetailPage.jsx` |
| Atlikimų CRUD | `client/src/pages/HabitDetailPage.jsx` |
| Login / Register | `client/src/pages/LoginPage.jsx`, `RegisterPage.jsx` |
| **Įvesties elementai** | `client/src/components/forms.jsx`: `textarea :59`, `number :136`, `checkbox :146`, `date :173`; `select`: `AdminUsersPage.jsx:70`; `search`: `GoalsPage.jsx` |
| Puslapiavimas URL'e | `client/src/utils/useQueryState.js` |

### Paveiksliukai, SVG ikonėlės, header/footer, modalai (2 b.)
| Ką parodyti | Kur |
|---|---|
| Paveiksliukai (SVG) | `client/public/images/hero.svg`, `auth.svg`, `empty.svg` |
| Keičia dydį | `client/src/styles/base.css:44-46` (`img { max-width: 100% }`) |
| SVG ikonėlės meniu (`lucide-react`) | `client/src/components/Header.jsx:5` |
| Header | `client/src/components/Header.jsx:41` |
| Footer | `client/src/components/Footer.jsx:7` |
| Modalai | `client/src/components/Modal.jsx`, `ConfirmDialog.jsx`, formos `forms.jsx` |

### Animacijos (1 b.)
| Ką parodyti | Kur |
|---|---|
| Visi `@keyframes` | `client/src/styles/animations.css:4-40` (fade-in, modal-in, toast-in, spin, shimmer, pop, grow) |
| Kraunant duomenis (skeleton shimmer) | `animations.css:61`, `client/src/components/Skeleton.jsx` |
| Užvedus pelę | `client/src/styles/components.css:17` (mygtukai), `:92` (kortelės) |

### Stilistika, šriftas, pranešimai be `alert` (2 b.)
| Ką parodyti | Kur |
|---|---|
| Spalvų paletė (CSS kintamieji) | `client/src/styles/variables.css` |
| Šriftas Nunito | įtraukiamas `client/src/main.jsx:6-8` (`@fontsource`), naudojamas `variables.css:20` |
| Toast vietoj `alert` | `client/src/components/Toast.jsx` |

### Responsive: breakpoint, hamburgeris (1 b.)
| Ką parodyti | Kur |
|---|---|
| Breakpoint'ai | `client/src/styles/responsive.css:8` (1024px), `:17` (768px) |
| Hamburgeris | `client/src/components/Header.jsx:50` |
| Gyvai: pakeisk `768px`, pvz. į `900px`, ir susiaurink langą | `responsive.css:17` |

### Publikavimas (2 b.)
| Ką parodyti | Kur |
|---|---|
| Visa infrastruktūra (DB + API + svetainė) | `render.yaml` (db `:4`, api `:12`, web `:35`) |
| `/api/*` nukreipimas į API (tas pats domenas) | `render.yaml:43-44` |
| API Docker konteineris | `Dockerfile` |
| HTTPS už Render proxy | `src/HabitTracker.Host/Program.cs:63-72` (`ForwardedHeaders`) |
| Nuorodos | Svetainė https://habittracker-web-97ti.onrender.com, API https://habittracker-api-3y3m.onrender.com |

---

## Galutinė ataskaita
| Ką parodyti | Kur |
|---|---|
| Ataskaita | `README.md`, Word: `docs/Ataskaita.docx` |
| OpenAPI specifikacija | `docs/api-spec.yaml` |
| Diegimo diagrama, wireframe'ai, ekranvaizdžiai | `docs/images/` |
