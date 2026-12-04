# Lab 3 gynimas: React naudotojo sąsaja ir talpinimas (Render)

Konspektas mokymuisi. Nuorodos veda į tikrus projekto failus.

**Gyva sistema:**
- Svetainė: https://habittracker-web-97ti.onrender.com
- API: https://habittracker-api-3y3m.onrender.com (`/health` turi grąžinti `{"status":"ok"}`)

> ⚠️ Render nemokamas planas „užmigdo“ API po ~15 min. neveikimo; pirmas atsakymas trunka ~1 min. **Prieš gynimą atsidaryk svetainę ir API `/health` likus 2–3 min.**
> ⚠️ Nemokama Render PostgreSQL DB galioja ribotą laiką (~30 dienų). Patikrink datą Render dashboard'e prieš gynimą.

---

## 0. Ką vertina (10 b.)

| Kriterijus | Balai | Kur mano projekte |
|---|---|---|
| Sąsaja leidžia naudoti API: CRUD 3 objektams, registracija, login, tokenų atnaujinimas; ≥4 skirtingi įvesties elementai; JSON | 2 | Puslapiai Goals / GoalDetail / HabitDetail, Login / Register, automatinis refresh [client.js](../../client/src/api/client.js); input elementai žemiau |
| Paveiksliukai (keičia dydį), SVG ikonėlės meniu, header ir footer, modalai | 2 | `public/images/*.svg`, `img { max-width: 100% }`; `lucide-react` ikonėlės [Header.jsx](../../client/src/components/Header.jsx); [Modal.jsx](../../client/src/components/Modal.jsx) |
| Animacijos (kraunant duomenis, užvedus pelę) | 1 | [animations.css](../../client/src/styles/animations.css): shimmer, modal-in, toast-in, hover |
| Vientisa stilistika, nestandartinis šriftas, grįžtamasis ryšys be `alert` | 2 | [variables.css](../../client/src/styles/variables.css) paletė; Nunito per `@fontsource`; [Toast.jsx](../../client/src/components/Toast.jsx) |
| Responsive: ≥1 breakpoint, hamburgeris | 1 | [responsive.css](../../client/src/styles/responsive.css): 1024px ir 768px |
| Publikavimas: backend 1 + frontend 1 | 2 | Render: Docker web service + PostgreSQL + Static Site ([render.yaml](../../render.yaml)) |

**Gynime klaus:**
- kodėl React, kokios alternatyvos;
- kokią architektūrą naudoja karkasas, kaip saugoma būsena;
- kaip įtrauktas šriftas;
- kur ir kaip padarytos animacijos;
- kaip padarytas breakpoint (ir **pakeisti jį gyvai**);
- kodėl vektorinė grafika, iš kur ji paimta.

---

## 1. Technologijos per 30 sekundžių

> „Frontend: **React 19 + Vite**, JavaScript. Maršrutai per **react-router-dom**, ikonėlės per **lucide-react** (SVG), šriftas **Nunito** per `@fontsource`. UI bibliotekos (Bootstrap, MUI) nenaudoju: visas CSS mano, suskirstytas į 6 failus.
> Klientas kalba su API per `fetch` ir JSON. Access tokenas laikomas atmintyje, refresh tokenas yra HttpOnly cookie; 401 atveju tyliai atnaujinama.
> Viskas talpinama **Render**: API kaip Docker konteineris, PostgreSQL valdoma DB, React kaip statinė svetainė. Statinė svetainė `/api/*` peradresuoja į API, todėl naršyklei tai vienas domenas."

---

## 2. Kodėl React? Alternatyvos

| Karkasas | + | − |
|---|---|---|
| **React** (pasirinkau) | Populiariausias, didžiausia ekosistema ir darbo rinka; tik „view“ biblioteka, todėl lankstus; JSX = JS + HTML viename | Daug sprendimų reikia rinktis pačiam (router, state); ne pilnas karkasas |
| **Angular** | Pilnas karkasas (router, HTTP, formos, DI), TypeScript | Sunkesnis, daug „boilerplate“, ilgesnis mokymasis |
| **Vue** | Paprastas, geri dokumentai, single-file components | Mažesnė ekosistema nei React |
| **Svelte** | Kompiliuojamas, mažas bundle, mažai kodo | Mažesnė bendruomenė |
| **Blazor** | C# naršyklėje, tinka .NET komandai | Didelis pradinis atsisiuntimas (WebAssembly), mažiau bibliotekų |

**Vite:** kūrimo serveris (greitas HMR, t.y. pakeitimai matomi iškart) ir build įrankis (`npm run build` → `dist/` su optimizuotais JS ir CSS failais). Pakeitė seną `create-react-app`.

---

## 3. React architektūra ir būsena (labai tikėtinas klausimas)

### Architektūra
- **Komponentinė:** UI sudalytas į komponentus (funkcijas, grąžinančias JSX). Pvz. `Header`, `Modal`, `GoalsPage`.
- **Vienakryptis duomenų srautas:** duomenys keliauja žemyn per **props**, įvykiai keliauja aukštyn per callback funkcijas (`onClose`, `onConfirm`).
- **Virtual DOM / deklaratyvumas:** aprašai, *kaip turi atrodyti* pagal būseną; React pats apskaičiuoja, ką pakeisti tikrame DOM.
- **SPA (Single Page Application):** naršyklė gauna vieną `index.html`; puslapiai keičiami JS'u be perkrovimo (react-router). Todėl Render'yje `/*` → `/index.html`.

### Mano projekto struktūra (`client/src`)
```
main.jsx         įėjimo taškas: šriftas, CSS, BrowserRouter, ToastProvider, AuthProvider
App.jsx          maršrutai (Routes) + Header/Footer
api/client.js    fetch apvalkalas: Bearer tokenas, 401 → refresh, ProblemDetails klaidos
api/endpoints.js po funkciją kiekvienam API endpoint'ui
auth/            AuthContext (globali prisijungimo būsena), ProtectedRoute (apsaugoti puslapiai)
components/      pakartotinai naudojami: Modal, ConfirmDialog, Toast, Pagination, Skeleton, forms...
pages/           po komponentą kiekvienam puslapiui
styles/          variables, base, layout, components, animations, responsive
utils/           format.js (datos, pinigai), useDebounce.js
```

### Kaip saugoma būsena (state)
| Būsenos rūšis | Kur | Pavyzdys |
|---|---|---|
| **Vietinė komponento** | `useState` | `GoalsPage`: `search`, `page`, `data`, `modal` (kuris modalas atidarytas) |
| **Globali** | **React Context** (`createContext` + `useContext`) | [AuthContext.jsx](../../client/src/auth/AuthContext.jsx): `user`, `status`, `login()`, `logout()`; [Toast.jsx](../../client/src/components/Toast.jsx): pranešimai |
| **URL** | react-router | `/goals/:goalId` → `useParams()` |
| **Modulio kintamasis (ne React)** | [client.js](../../client/src/api/client.js) | `accessToken` (atmintyje), `refreshPromise` |
| **Naršyklė** | HttpOnly cookie | refresh tokenas (JS jo nemato) |
| **Serveris** | API / DB | visi duomenys; klientas jų neišsaugo, kiekvieną kartą atsisiunčia |

**Hook'ai, kuriuos naudoju:**
- `useState`: būsena;
- `useEffect`: šalutiniai efektai (duomenų krovimas, Esc klavišo klausymas);
- `useCallback`, `useMemo`: kad funkcijos ir objektai nebūtų kuriami iš naujo kiekvieno render metu;
- `useContext`: globali būsena;
- `useRef`: nuoroda į DOM (fokusas modale);
- savas `useDebounce`: paieška siunčiama tik po 350 ms nuo paskutinio klavišo.

**Kodėl ne Redux?** Globalios būsenos mažai (tik naudotojas ir pranešimai), todėl Context pakanka. Redux / Zustand būtų perteklinis.

---

## 4. Ryšys su API ir tokenai

- **JSON:** visi atsakymai JSON (`Accept: application/json`, `Content-Type: application/json`). API niekada negrąžina HTML.
- **Endpoint'ai:** [endpoints.js](../../client/src/api/endpoints.js), pvz. `goalsApi.create(data)` → `POST /api/goals`.
- **Tokenų atnaujinimas** ([client.js](../../client/src/api/client.js)):
  1. Kiekviena užklausa prideda `Authorization: Bearer <accessToken>`.
  2. Gavus **401**, kviečiamas `POST /api/auth/refresh` (cookie siunčiamas automatiškai, `credentials: 'include'`).
  3. Pavyko → naujas tokenas atmintyje, užklausa **pakartojama**. Nepavyko → `AuthContext` gauna `null` ir naudotojas nukreipiamas į login.
  4. Kelios lygiagrečios 401 užklausos laukia **vieno** bendro refresh (`refreshPromise`). Kitaip antras refresh su jau pasuktu cookie būtų palaikytas vagyste (Lab 2 reuse detection).
- **Po puslapio perkrovimo** `AuthProvider` iškart kviečia `refreshSession()`: jei cookie dar galioja, naudotojas lieka prisijungęs (rodomas `Spinner` „Tikrinama sesija...“).
- **Klaidos:** ProblemDetails → `ApiError` su lietuviška žinute → toast.
- **Apsaugoti puslapiai:** [ProtectedRoute.jsx](../../client/src/auth/ProtectedRoute.jsx). Neprisijungęs → `/login`; netinkama rolė → `/forbidden`. **Tai tik UI patogumas**: tikra apsauga yra serveryje (401/403).

**Demonstracija:** F12 → Network, perkrauk puslapį. Matysi `refresh` užklausą (200), o tu vis dar prisijungęs. Konsolėje `document.cookie` refresh tokeno **neparodys** (HttpOnly), ir tai yra privalumas.

---

## 5. UI elementai pagal kriterijus

### ≥4 skirtingi įvesties elementai
| Elementas | Kur |
|---|---|
| `input type="text"` | tikslo, įpročio pavadinimas ([forms.jsx](../../client/src/components/forms.jsx)) |
| `textarea` | aprašymas, atlikimo pastaba (`forms.jsx`) |
| `input type="number"` (spinner) | dienos ir savaitės atlygis (`forms.jsx`); min/max filtras [GoalDetailPage.jsx](../../client/src/pages/GoalDetailPage.jsx) |
| `input type="checkbox"` | „Savaitės premija“ (`forms.jsx`) |
| `input type="date"` (date picker) | atlikimo data (`forms.jsx`), from/to filtrai [HabitDetailPage.jsx](../../client/src/pages/HabitDetailPage.jsx), savaitės pasirinkimas [DashboardPage.jsx](../../client/src/pages/DashboardPage.jsx) |
| `select` (dropdown) | puslapio dydis [GoalsPage.jsx](../../client/src/pages/GoalsPage.jsx), rolė [AdminUsersPage.jsx](../../client/src/pages/AdminUsersPage.jsx) |
| `input type="search"`, `email`, `password` | paieška, login / register |

### CRUD per UI
- **Goal:** `/goals`, kortelės; „Naujas tikslas“ (modalas), redaguoti (modalas), ištrinti (`ConfirmDialog` modalas).
- **Habit:** `/goals/:goalId`, tas pats principas.
- **HabitCompletion:** `/goals/:goalId/habits/:habitId`, mygtukas „Atlikta šiandien“, modalas su data ir pastaba.
- Papildomai: `/dashboard`, `/profile`, `/moderation` (Moderator, Admin), `/admin/users` (Admin).

### Modalai
[Modal.jsx](../../client/src/components/Modal.jsx):
- `createPortal` į `document.body`, kad modalas būtų virš viso turinio;
- uždaromas Esc arba spustelėjus foną;
- fokusas į pirmą lauką;
- `role="dialog"`, `aria-modal`;
- kol atidarytas, puslapis už jo neslenka (`no-scroll`).

[ConfirmDialog.jsx](../../client/src/components/ConfirmDialog.jsx) skirtas trynimui.

### Header / footer / ikonėlės
- `<header>` [Header.jsx](../../client/src/components/Header.jsx), `<footer>` [Footer.jsx](../../client/src/components/Footer.jsx), `<main>` [App.jsx](../../client/src/App.jsx).
- Kiekvienas meniu punktas turi SVG ikonėlę iš `lucide-react` (`LayoutDashboard`, `Target`, `ShieldCheck`, `Users`, `LogOut`...). Meniu priklauso nuo rolės.

### Paveiksliukai, kurie keičia dydį
- `client/public/images/hero.svg`, `auth.svg`, `empty.svg` ir logotipas `favicon.svg`. Tai **mano (LLM sugeneruoti) SVG** failai, ne iš interneto.
- [base.css](../../client/src/styles/base.css): `img { max-width: 100%; height: auto; }`, todėl paveiksliukas mažėja kartu su konteineriu.
- ≤768px: hero paveiksliukas perkeliamas virš teksto (`order: -1`, `max-width: 340px`), login paveiksliukas paslepiamas.
- **Demonstracija:** F12 → Toggle device toolbar (Ctrl+Shift+M) arba tiesiog keisk lango plotį.

### Kodėl vektorinė grafika (SVG)?
- **Ryški bet kokiu dydžiu ir ekrane** (Retina): aprašyta formomis, ne pikseliais.
- **Mažas failas** (tekstas, gerai suspaudžiamas).
- **Keičiama CSS'u:** ikonėlės paveldi `color` (`currentColor`), dydis per `size`.
- Ikonėlės `lucide-react` (atviro kodo, ISC licencija) kaip React komponentai, todėl į bundle patenka tik naudojamos (*tree-shaking*).

---

## 6. Šriftas (klaus „kaip įtrauktas“)

1. `npm install @fontsource/nunito`: šrifto failai (woff2) ateina kaip npm paketas.
2. [main.jsx](../../client/src/main.jsx): `import '@fontsource/nunito/400.css'` (ir 600, 700, 800 storiai). Šie CSS failai turi `@font-face` taisykles.
3. [variables.css](../../client/src/styles/variables.css): `--font-family: 'Nunito', system-ui, sans-serif;`
4. [base.css](../../client/src/styles/base.css): `body { font-family: var(--font-family); }`

**Kodėl ne Google Fonts `<link>`?** Šriftas įtraukiamas į build ir talpinamas kartu su svetaine: nėra užklausų į Google (privatumas, GDPR), veikia offline, nėra papildomo DNS. `system-ui, sans-serif` yra atsarginiai šriftai, jei Nunito neužsikrautų.

**Alternatyva:** pačiam įdėti `.woff2` į `public/fonts` ir parašyti `@font-face { font-family: ...; src: url(...) }`.

---

## 7. Animacijos (klaus „kur kodas“)

Visi `@keyframes` yra [animations.css](../../client/src/styles/animations.css); jie pritaikomi [components.css](../../client/src/styles/components.css).

| Animacija | Kada | Kodas |
|---|---|---|
| `shimmer` | **Kraunant duomenis**: Skeleton blokai su judančia šviesia juosta | `.skeleton { animation: shimmer 1.2s linear infinite; }` |
| `slide-up` | Kortelės atsiranda po vieną (`animation-delay` 50/100/150 ms) | `.card-grid > .card` |
| `modal-in`, `fade-in` | Modalas „išauga“, fonas ryškėja | `.modal`, `.modal-backdrop` |
| `toast-in` | Pranešimas įslysta iš dešinės | `.toast` |
| `spin` | Krovimo ratukas | `.spinner` |
| `pop` | Pažymėta diena „pašoka“ | `.week-day__dot` |
| `grow` | Progreso juosta pildosi | dashboard |
| `float` | Hero paveiksliukas lėtai plaukioja | `.hero__image` |
| **Hover** (`transition`) | Kortelė pakyla (`transform: translateY(-4px)` + šešėlis), mygtukai, lentelės eilutės | `.card--interactive:hover`, `.btn:hover` |
| Hamburgerio meniu | Išsiskleidžia (`opacity`, `transform` transition) | `responsive.css` `.main-nav` |

**Skirtumas:** `transition` animuoja perėjimą tarp dviejų būsenų (pvz. hover). `@keyframes` + `animation` aprašo savo kadrų seką ir gali kartotis.

**Kodėl `transform` ir `opacity`?** Juos naršyklė animuoja GPU, todėl sklandu; `top`, `width` ir pan. sukeltų perskaičiavimą (reflow).

**Prieinamumas:** `@media (prefers-reduced-motion: reduce)` išjungia animacijas tiems, kas jas išjungė OS nustatymuose.

---

## 8. Stilistika ir grįžtamasis ryšys

- **Vienoda paletė:** [variables.css](../../client/src/styles/variables.css), CSS custom properties `--color-primary` (#4f46e5, indigo), `--color-accent` (amber), `--color-success`, `--color-danger`, spindulys, šešėliai. Pakeitus vieną reikšmę, keičiasi visur.
- **CSS failų tvarka:** variables → base (reset, šriftas) → layout (header, footer, konteineris) → components → animations → responsive (paskutinis, kad perrašytų).
- **Grįžtamasis ryšys be `alert`:**
  - **Toast** pranešimai ([Toast.jsx](../../client/src/components/Toast.jsx)): sėkmė (žalia), klaida (raudona), info; dingsta po 4 s;
  - formų klaidos po laukais;
  - `Skeleton` kraunant;
  - mygtukai `disabled` + spinner siunčiant;
  - `EmptyState`, kai nėra duomenų;
  - 403 ir 404 puslapiai.
- **Logiška seka:** kiekviename puslapyje antraštė → įrankių juosta (paieška, filtrai, „Naujas“) → sąrašas → puslapiavimas.

---

## 9. Responsive ir breakpoint (klaus „pakeisk“)

[responsive.css](../../client/src/styles/responsive.css):
```css
@media (max-width: 1024px) { /* planšetė: mažiau stulpelių, logotipo tekstas paslepiamas */ }
@media (max-width: 768px)  { /* telefonas: hamburgeris, 1 stulpelis */ }
```
- **Media query** = CSS taisyklės, kurios galioja tik kai sąlyga tenkinama (lango plotis ≤ 768px).
- ≤768px: `.hamburger { display: inline-flex }` (normaliai `display: none`, [layout.css](../../client/src/styles/layout.css)); `.main-nav` tampa išskleidžiamu skydeliu (`position: absolute`, paslėptas `opacity: 0; visibility: hidden`); `.main-nav--open` jį parodo.
- **Hamburgerio logika** [Header.jsx](../../client/src/components/Header.jsx): `const [menuOpen, setMenuOpen] = useState(false)`; mygtukas perjungia; paspaudus nuorodą meniu užsidaro. Ikonėlė keičiasi `Menu` ↔ `X`.
- **Kiti responsive įrankiai:** CSS Grid (`grid-template-columns: repeat(...)` → `1fr`), Flexbox (`flex-direction: column`), `max-width: 100%` paveiksliukams, `<meta name="viewport">` [index.html](../../client/index.html).

**Kaip pakeisti breakpoint gyvai:** `responsive.css` → `@media (max-width: 768px)` pakeisk į `900px` → išsaugok. Vite HMR iškart atnaujina naršyklę; sumažink langą iki ~850px, ir atsiras hamburgeris. Grąžink atgal.
> Jei ruošiesi tai daryti gynime, lokaliai turi veikti `npm run dev` (žr. 11 skyrių).

**Desktop-first vs mobile-first:** aš naudoju `max-width` (desktop-first: bazinis stilius kompiuteriui, mažiems ekranams perrašoma). Mobile-first naudotų `min-width`.

---

## 10. Talpinimas (Render)

```
Naršyklė ──HTTPS──> habittracker-web (Static Site: React dist/)
                       │  /api/*  rewrite (proxy)
                       ▼
                    habittracker-api (Web Service: Docker konteineris, ASP.NET Core, :8080)
                       │  Npgsql (TLS)
                       ▼
                    habittracker-db (Render PostgreSQL)
```

- **[render.yaml](../../render.yaml)** (Blueprint, „Infrastructure as Code“): vienu kartu sukuria DB, API ir svetainę.
- **API, [Dockerfile](../../Dockerfile)** (multi-stage):
  1. `sdk:10.0` image: `dotnet restore` + `dotnet publish -c Release`;
  2. `aspnet:10.0` image (mažesnis, tik runtime) + publikuoti failai; `USER $APP_UID` (ne root); portas 8080.
  - Kodėl Docker? Render neturi gimtojo .NET palaikymo; Docker veikia visur vienodai.
- **Aplinkos kintamieji** (ne git'e):
  - `ConnectionStrings__Default` (Render paduoda iš DB `postgresql://...` URL; [ConnectionStringParser.cs](../../src/HabitTracker.Persistence/ConnectionStringParser.cs) paverčia į Npgsql formatą);
  - `Jwt__Key` (sugeneruotas atsitiktinai);
  - `Seed__Password` (įvestas ranka);
  - `ASPNETCORE_ENVIRONMENT=Production`.
- **Migracijos:** API paleidžiant `MigrateAsync()` pati sukuria lenteles, tada seed.
- **HTTPS:** Render proxy nutraukia TLS. API gauna `X-Forwarded-Proto: https`, todėl `UseForwardedHeaders()` ([Program.cs](../../src/HabitTracker.Host/Program.cs)), kad `Request.IsHttps` ir `Secure` cookie veiktų teisingai.
- **Frontend:** `cd client && npm ci && npm run build` → `client/dist`. Rewrite:
  - `/api/*` → API URL. Naršyklė mato **vieną domeną**, todėl `SameSite=Strict` cookie veikia, CORS nereikia;
  - `/*` → `/index.html`: SPA, kad perkrovus `/goals/5` nebūtų 404.
- **Health check:** `/health`, kurį Render tikrina, ar konteineris gyvas.
- **Auto-deploy:** kiekvienas `git push` į `main` iš naujo sukuria ir paleidžia abu servisus.

**Alternatyvos:** Azure App Service + Azure Database for PostgreSQL + Static Web Apps (studentams kreditai, bet sudėtingiau); DigitalOcean App Platform; Railway; Fly.io; Vercel/Netlify (tik frontend).

**Ar duomenys išsaugomi?** Taip, Render PostgreSQL yra atskiras DB servisas; konteinerio perkrovimas duomenų neištrina.

---

## 11. Lokalus paleidimas (jei reikės keisti kodą gynime)

1. Visual Studio paleisk API (F5); jis klauso `http://localhost:5073` (arba profilio porte).
2. Terminale:
```powershell
cd client
```
```powershell
npm install
```
```powershell
npm run dev
```
3. Atidaryk http://localhost:3000. Vite proxy (`vite.config.js`) `/api` siunčia į API.
   - Jei API kitame porte, `client/.env.development.local`: `API_PROXY_TARGET=http://localhost:PORTAS`.

---

## 12. Demonstracijos scenarijus (~5 min.)

1. Atidaryk Render svetainę → landing puslapis (hero paveiksliukas plaukioja, kortelės pakyla užvedus pelę).
2. **Registracija** naujo naudotojo → automatiškai prisijungia → toast „Sveiki“.
3. **Tikslai:** sukurk (modalas, text + textarea) → redaguok → (vėliau) ištrink su patvirtinimo modalu. Parodyk paiešką ir puslapiavimą.
4. **Įpročiai:** sukurk su number + checkbox; filtruok min/max.
5. **Atlikimai:** „Atlikta šiandien“ → antrą kartą 409 → **toast su klaida** (ne alert); pridėk su date picker praeities datai.
6. **Dashboard:** savaitės juosta, procentai, serijos.
7. **Perkrauk puslapį** → vis dar prisijungęs (refresh cookie). F12 → Application → Cookies: `HttpOnly`, `Secure`, `SameSite=Strict`.
8. **Responsive:** F12 → mobilus vaizdas → hamburgeris → meniu išsiskleidžia.
9. Atsijunk → prisijunk kaip `moderatorius` (yra „Moderavimas“) ir `admin` (yra „Vartotojai“); User adresu `/admin/users` gauna 403 puslapį.
10. F12 → Network: parodyk, kad atsakymai JSON.

---

## 13. Galimi klausimai ir atsakymai

**Q: Kas yra JSX?** A: Sintaksė, leidžianti rašyti HTML panašų kodą JS'e. Vite (per Babel/OXC) jį paverčia į `React.createElement` / `jsx()` kvietimus.

**Q: Kuo skiriasi props ir state?** A: Props perduoda tėvinis komponentas, jie tik skaitomi. State yra paties komponento būsena; ją pakeitus (`setState`), komponentas perpiešiamas.

**Q: Kada vykdomas `useEffect`?** A: Po atvaizdavimo; iš naujo, kai pasikeičia priklausomybės masyvo reikšmės. Grąžinama funkcija yra „cleanup“ (pvz. `removeEventListener`).

**Q: Kam `key` sąraše?** A: Kad React žinotų, kuris elementas kuris, ir atnaujintų tik pasikeitusius. Naudoju `id` iš DB.

**Q: Kodėl `StrictMode` dukart kviečia efektus?** A: Tik kūrimo režime, kad aptiktų efektus be cleanup. Produkcijoje vieną kartą.

**Q: Kaip veikia React Router?** A: `BrowserRouter` naudoja History API (`pushState`): keičia URL be puslapio perkrovimo; `Routes` parenka komponentą pagal kelią; `useParams` duoda `:goalId`.

**Q: Kodėl SPA reikia rewrite `/*` → `/index.html`?** A: Serveryje nėra failo `/goals/5`; atidarius tiesiogiai būtų 404. Grąžinamas `index.html`, o React Router pats parodo teisingą puslapį.

**Q: Kodėl access tokenas ne localStorage?** A: XSS galėtų jį perskaityti. Atmintyje jį sunkiau pasiekti; po perkrovimo jis atnaujinamas per HttpOnly cookie.

**Q: Ar `ProtectedRoute` yra saugumas?** A: Ne, tik patogumas UI. Klientas gali pakeisti JS'ą; tikra apsauga yra API (401/403/404).

**Q: Kaip apsisaugota nuo XSS UI'e?** A: React automatiškai escape'ina tekstą `{...}`; nenaudoju `dangerouslySetInnerHTML`.

**Q: Kas yra CSS kintamieji?** A: `--vardas: reikšmė` `:root`'e, naudojami per `var(--vardas)`. Vienoje vietoje keičiama visa tema.

**Q: Kodėl UI biblioteka (Bootstrap, MUI) nenaudota?** A: Norėjau valdyti stilių pats ir gynime parodyti savo animacijų bei breakpoint'ų kodą.

**Q: Kas yra `npm ci` vs `npm install`?** A: `ci` diegia tiksliai pagal `package-lock.json` ir nekeičia jo, todėl build atkuriamas (naudojama serveryje).

**Q: Kas yra Docker multi-stage build?** A: Pirmas etapas su SDK kompiliuoja; galutinis image turi tik runtime ir rezultatus, todėl mažesnis ir saugesnis.

**Q: Kaip veikia Vite proxy?** A: Kūrimo serveris (`localhost:3000`) persiunčia `/api/*` užklausas į API (`localhost:5073`). Naršyklei vienas origin, todėl cookie ir CORS nesukelia problemų. Produkcijoje tą pačią rolę atlieka Render rewrite.

**Q: Kodėl debounce paieškoje?** A: Kad nesiųstų užklausos kiekvienam klavišui; siunčia tik po 350 ms pertraukos.

---

## 14. LLM naudojimas (Lab 3)

Sąžiningai: React klientas, CSS ir Render konfigūracija sugeneruoti su Claude Code pagal Lab 3 kriterijus. Aš pasirinkau hostingą (Render), pats sukūriau Render paskyrą, Blueprint ir slaptažodžių kintamuosius, tikrinau puslapius naršyklėje. SVG iliustracijos taip pat sugeneruotos.

**Prieš gynimą perskaityk:** `main.jsx`, `App.jsx`, `api/client.js`, `auth/AuthContext.jsx`, `components/Header.jsx`, `components/Modal.jsx`, `styles/animations.css`, `styles/responsive.css`, `styles/variables.css`, `render.yaml`, `Dockerfile`. **Pabandyk pats pakeisti breakpoint ir spalvą `--color-primary`** ir pažiūrėti rezultatą.
