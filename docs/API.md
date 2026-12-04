# API metodų aprašymas

Kiekvienam metodui: paskirtis, prieiga, galimi atsako kodai ir tikrų užklausų bei atsakymų pavyzdžiai. Struktūrinė specifikacija: [api-spec.yaml](api-spec.yaml). Grįžti į [ataskaitą](../README.md#4-api-specifikacija).

Pavyzdžiai gauti siunčiant užklausas lokaliai paleistam API (Development aplinka), todėl `Set-Cookie` neturi `secure` požymio; Render serveryje jis pridedamas. Access žetonai sutrumpinti, refresh žetonų reikšmės paslėptos, ilgi sąrašai suvestinėje sutrumpinti iki 2 įrašų.

## Autentifikacija

Registracija, prisijungimas, žetonų atnaujinimas ir atsijungimas.

<a id="postapiauthregister"></a>

### `POST /api/auth/register` – Registracija

Sukuria naudotoją su role User. Laukas role nepriimamas (jei atsiųstas, ignoruojamas). Slaptažodis: 8–100 simbolių, bent viena raidė ir skaitmuo.

Prieiga: **viešas**.

| Kodas | Reikšmė |
|---|---|
| 201 Created | Resursas sukurtas; Location antraštėje jo adresas. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 409 Conflict | Naudotojas su tokiu el. paštu jau yra. |
| 429 Too Many Requests | Per daug bandymų: daugiau nei 20 užklausų per minutę iš to paties IP. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**201 Created**

```http
POST /api/auth/register HTTP/1.1
Content-Type: application/json

{
  "email": "pavyzdys1796363470@habittracker.lt",
  "password": "Pavyzdys3470",
  "nickName": "Pavyzdys"
}
```

```http
HTTP/1.1 201 Created
Location: /api/auth/me
Content-Type: application/json

{
  "id": 21,
  "email": "pavyzdys1796363470@habittracker.lt",
  "nickName": "Pavyzdys",
  "role": "User",
  "createdAt": "2026-12-04T05:51:10.5559246Z",
  "links": [
    {
      "href": "/api/auth/login",
      "rel": "login",
      "method": "POST"
    }
  ]
}
```

**400 Bad Request – per trumpas slaptažodis**

```http
POST /api/auth/register HTTP/1.1
Content-Type: application/json

{
  "email": "naujas@habittracker.lt",
  "password": "abc",
  "nickName": "Naujas"
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Password": [
      "The field Password must be a string or array type with a minimum length of '8'.",
      "Password must contain at least one letter and one digit."
    ]
  }
}
```

**409 Conflict – el. paštas jau užimtas**

```http
POST /api/auth/register HTTP/1.1
Content-Type: application/json

{
  "email": "pavyzdys1796363470@habittracker.lt",
  "password": "Pavyzdys3470",
  "nickName": "Pavyzdys"
}
```

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "A user with this email already exists."
}
```

</details>

<a id="postapiauthlogin"></a>

### `POST /api/auth/login` – Prisijungimas

Grąžina access žetoną (JWT, galioja 15 min.) ir nustato refresh žetono slapuką (HttpOnly, SameSite=Strict, Path=/api/auth, galioja 7 d.; produkcijoje dar ir Secure).

Prieiga: **viešas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Neteisingas el. paštas arba slaptažodis (abiem atvejais tas pats atsakymas). |
| 429 Too Many Requests | Per daug bandymų: daugiau nei 20 užklausų per minutę iš to paties IP. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
POST /api/auth/login HTTP/1.1
Content-Type: application/json

{
  "email": "demo@habittracker.lt",
  "password": "Demo123!"
}
```

```http
HTTP/1.1 200 OK
Set-Cookie: refreshToken=<atsitiktinis 64 baitų žetonas>; expires=Fri, 11 Dec 2026 05:51:10 GMT; path=/api/auth; samesite=strict; httponly
Content-Type: application/json

{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJIYWJpdFRyYWNrZXIuQ2xpZW50Iiwi...(sutrumpinta)",
  "tokenType": "Bearer",
  "expiresAt": "2026-12-04T06:06:10.6104712Z",
  "user": {
    "id": 3,
    "email": "demo@habittracker.lt",
    "nickName": "Demo",
    "role": "User",
    "createdAt": "2026-12-04T02:35:51.58486Z",
    "links": []
  }
}
```

**401 Unauthorized – neteisingas slaptažodis**

```http
POST /api/auth/login HTTP/1.1
Content-Type: application/json

{
  "email": "demo@habittracker.lt",
  "password": "Neteisingas123"
}
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Invalid email or password."
}
```

**429 Too Many Requests – per daug bandymų per minutę**

```http
POST /api/auth/login HTTP/1.1
Content-Type: application/json

{
  "email": "demo@habittracker.lt",
  "password": "Spejimas123"
}
```

```http
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json

{
  "title": "Too Many Requests",
  "status": 429
}
```

</details>

<a id="postapiauthrefresh"></a>

### `POST /api/auth/refresh` – Žetonų atnaujinimas

Refresh žetonas imamas iš slapuko. Grąžinamas naujas access žetonas, o slapuke įrašomas naujas refresh žetonas (rotacija). Pakartotinai panaudotas senas refresh žetonas uždaro visą sesiją.

Prieiga: **viešas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Slapuko nėra arba refresh žetonas pasibaigęs, atšauktas ar jau panaudotas. |
| 429 Too Many Requests | Per daug bandymų: daugiau nei 20 užklausų per minutę iš to paties IP. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
POST /api/auth/refresh HTTP/1.1
Cookie: refreshToken=<refresh žetonas>
```

```http
HTTP/1.1 200 OK
Set-Cookie: refreshToken=<atsitiktinis 64 baitų žetonas>; expires=Fri, 11 Dec 2026 05:51:10 GMT; path=/api/auth; samesite=strict; httponly
Content-Type: application/json

{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJIYWJpdFRyYWNrZXIuQ2xpZW50Iiwi...(sutrumpinta)",
  "tokenType": "Bearer",
  "expiresAt": "2026-12-04T06:06:10.7096531Z",
  "user": {
    "id": 21,
    "email": "pavyzdys1796363470@habittracker.lt",
    "nickName": "Pavyzdys",
    "role": "User",
    "createdAt": "2026-12-04T05:51:10.555924Z",
    "links": []
  }
}
```

**401 Unauthorized – be refresh cookie**

```http
POST /api/auth/refresh HTTP/1.1
```

```http
HTTP/1.1 401 Unauthorized
Set-Cookie: refreshToken=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/api/auth; samesite=strict; httponly
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Refresh token is missing, expired or revoked. Please log in again."
}
```

</details>

<a id="postapiauthlogout"></a>

### `POST /api/auth/logout` – Atsijungimas

Uždaro dabartinę sesiją: nustoja galioti jos refresh žetonas ir dar nepasibaigę access žetonai. Slapukas ištrinamas.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba sesija jau uždaryta. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
POST /api/auth/logout HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
Set-Cookie: refreshToken=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/api/auth; samesite=strict; httponly
```

**401 Unauthorized – sesija jau uždaryta**

```http
POST /api/auth/logout HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401
}
```

</details>

<a id="getapiauthme"></a>

### `GET /api/auth/me` – Prisijungusio naudotojo profilis

Grąžina naudotoją, kuriam priklauso žetonas.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/auth/me HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 3,
  "email": "demo@habittracker.lt",
  "nickName": "Demo",
  "role": "User",
  "createdAt": "2026-12-04T02:35:51.58486Z",
  "links": [
    {
      "href": "/api/auth/me",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/auth/refresh",
      "rel": "refresh",
      "method": "POST"
    },
    {
      "href": "/api/auth/logout",
      "rel": "logout",
      "method": "POST"
    },
    {
      "href": "/api/goals",
      "rel": "goals",
      "method": "GET"
    }
  ]
}
```

**401 Unauthorized – be tokeno**

```http
GET /api/auth/me HTTP/1.1
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401
}
```

</details>

## Tikslai

Prisijungusio naudotojo tikslai (Goal).

<a id="getapigoals"></a>

### `GET /api/goals` – Tikslų sąrašas

Prisijungusio naudotojo tikslai su puslapiavimu ir paieška pagal pavadinimą ar aprašymą.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals?page=1&pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 11,
      "name": "Perskaityti 24 knygas per metus",
      "description": "Kas mėnesį perskaityti po dvi knygas ir užsirašyti svarbiausias mintis.",
      "links": [
        {
          "href": "/api/goals/11",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/11",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/11",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/11/habits",
          "rel": "habits",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits",
          "rel": "create-habit",
          "method": "POST"
        }
      ]
    },
    {
      "id": 12,
      "name": "Pasiruošti pusmaratoniui",
      "description": "Iki gegužės nubėgti 21 km be sustojimo.",
      "links": [
        {
          "href": "/api/goals/12",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/12",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/12",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/12/habits",
          "rel": "habits",
          "method": "GET"
        },
        {
          "href": "/api/goals/12/habits",
          "rel": "create-habit",
          "method": "POST"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 6,
  "totalPages": 3,
  "links": [
    {
      "href": "/api/goals?page=1&pageSize=2",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals?page=2&pageSize=2",
      "rel": "next",
      "method": "GET"
    },
    {
      "href": "/api/goals?page=3&pageSize=2",
      "rel": "last",
      "method": "GET"
    }
  ]
}
```

**200 OK – paieška**

```http
GET /api/goals?search=knyg HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 11,
      "name": "Perskaityti 24 knygas per metus",
      "description": "Kas mėnesį perskaityti po dvi knygas ir užsirašyti svarbiausias mintis.",
      "links": [
        {
          "href": "/api/goals/11",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/11",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/11",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/11/habits",
          "rel": "habits",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits",
          "rel": "create-habit",
          "method": "POST"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "links": [
    {
      "href": "/api/goals?page=1&pageSize=10&search=knyg",
      "rel": "self",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – neteisingas puslapis**

```http
GET /api/goals?page=0 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Page": [
      "The field Page must be between 1 and 10000."
    ]
  }
}
```

**401 Unauthorized – be tokeno**

```http
GET /api/goals HTTP/1.1
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401
}
```

</details>

<a id="postapigoals"></a>

### `POST /api/goals` – Sukurti tikslą

Sukuria tikslą prisijungusiam naudotojui.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 201 Created | Resursas sukurtas; Location antraštėje jo adresas. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**201 Created**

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
    {
      "href": "/api/goals/31",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31/habits",
      "rel": "habits",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits",
      "rel": "create-habit",
      "method": "POST"
    }
  ]
}
```

**400 Bad Request – tuščias pavadinimas**

```http
POST /api/goals HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "",
  "description": "Aprašymas"
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": [
      "The Name field is required."
    ]
  }
}
```

**400 Bad Request – sugadintas JSON**

```http
POST /api/goals HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{"name": 
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "request": [
      "The request field is required."
    ],
    "$.name": [
      "Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. Path: $.name | LineNumber: 0 | BytePositionInLine: 9."
    ]
  }
}
```

</details>

<a id="getapigoalsgoalid"></a>

### `GET /api/goals/{goalId}` – Gauti tikslą

Vienas tikslas su hypermedia nuorodomis.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals/11 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 11,
  "name": "Perskaityti 24 knygas per metus",
  "description": "Kas mėnesį perskaityti po dvi knygas ir užsirašyti svarbiausias mintis.",
  "links": [
    {
      "href": "/api/goals/11",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/11",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/11",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/11/habits",
      "rel": "habits",
      "method": "GET"
    },
    {
      "href": "/api/goals/11/habits",
      "rel": "create-habit",
      "method": "POST"
    }
  ]
}
```

**404 Not Found – tikslas neegzistuoja arba priklauso kitam naudotojui**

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

</details>

<a id="putapigoalsgoalid"></a>

### `PUT /api/goals/{goalId}` – Atnaujinti tikslą

Pakeičia visus tikslo laukus.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
PUT /api/goals/31 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Nubėgti pusmaratonį per 2 val.",
  "description": "Iki gegužės nubėgti 21 km greičiau nei per 2 valandas."
}
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 31,
  "name": "Nubėgti pusmaratonį per 2 val.",
  "description": "Iki gegužės nubėgti 21 km greičiau nei per 2 valandas.",
  "links": [
    {
      "href": "/api/goals/31",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31/habits",
      "rel": "habits",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits",
      "rel": "create-habit",
      "method": "POST"
    }
  ]
}
```

**400 Bad Request – pavadinimas per ilgas**

```http
PUT /api/goals/31 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
  "description": null
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Name": [
      "The field Name must be a string or array type with a maximum length of '100'."
    ]
  }
}
```

**404 Not Found – tikslas nerastas**

```http
PUT /api/goals/999999 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Bet kas",
  "description": null
}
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

</details>

<a id="deleteapigoalsgoalid"></a>

### `DELETE /api/goals/{goalId}` – Ištrinti tikslą

Ištrina tikslą kartu su jo įpročiais ir atlikimais (cascade).

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
DELETE /api/goals/31 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
```

**404 Not Found – jau ištrintas**

```http
DELETE /api/goals/31 HTTP/1.1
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

</details>

## Įpročiai

Tikslo įpročiai (Habit). Kelias apima tikslą: /api/goals/{goalId}/habits.

<a id="getapigoalsgoalidhabits"></a>

### `GET /api/goals/{goalId}/habits` – Tikslo įpročių sąrašas

Filtrai: paieška pagal pavadinimą ir dienos atlygio intervalas (minDailyReward ≤ maxDailyReward).

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals/11/habits?minDailyReward=0&page=1&pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 1,
      "goalId": 11,
      "name": "Skaityti 30 minučių",
      "description": "Skaityti popierinę arba elektroninę knygą prieš miegą.",
      "dailyReward": 2.0,
      "weeklyReward": 5.0,
      "links": [
        {
          "href": "/api/goals/11/habits/1",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/1",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/11/habits/1",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/11",
          "rel": "goal",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/1/completions",
          "rel": "completions",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/1/completions",
          "rel": "complete",
          "method": "POST"
        }
      ]
    },
    {
      "id": 2,
      "goalId": 11,
      "name": "Užsirašyti perskaitytos knygos mintis",
      "description": "Į užrašų knygutę įrašyti bent tris mintis iš perskaitytos dalies.",
      "dailyReward": 1.0,
      "weeklyReward": null,
      "links": [
        {
          "href": "/api/goals/11/habits/2",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/2",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/11/habits/2",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/11",
          "rel": "goal",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/2/completions",
          "rel": "completions",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/2/completions",
          "rel": "complete",
          "method": "POST"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 2,
  "totalPages": 1,
  "links": [
    {
      "href": "/api/goals/11/habits?page=1&pageSize=2&minDailyReward=0",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/11",
      "rel": "goal",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – min didesnis už max**

```http
GET /api/goals/11/habits?minDailyReward=5&maxDailyReward=1 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "MaxDailyReward": [
      "MinDailyReward can't be greater than MaxDailyReward."
    ],
    "MinDailyReward": [
      "MinDailyReward can't be greater than MaxDailyReward."
    ]
  }
}
```

**404 Not Found – tikslas nerastas**

```http
GET /api/goals/999999/habits HTTP/1.1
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

</details>

<a id="postapigoalsgoalidhabits"></a>

### `POST /api/goals/{goalId}/habits` – Sukurti įprotį

dailyReward skiriamas už kiekvieną atliktą dieną, weeklyReward (neprivalomas) už visas 7 savaitės dienas.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 201 Created | Resursas sukurtas; Location antraštėje jo adresas. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**201 Created**

```http
POST /api/goals/31/habits HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Rytinis bėgimas",
  "description": "Bent 5 km ryte.",
  "dailyReward": 2.5,
  "weeklyReward": 10
}
```

```http
HTTP/1.1 201 Created
Location: /api/goals/31/habits/24
Content-Type: application/json

{
  "id": 24,
  "goalId": 31,
  "name": "Rytinis bėgimas",
  "description": "Bent 5 km ryte.",
  "dailyReward": 2.5,
  "weeklyReward": 10,
  "links": [
    {
      "href": "/api/goals/31/habits/24",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31",
      "rel": "goal",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "completions",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "complete",
      "method": "POST"
    }
  ]
}
```

**400 Bad Request – neigiamas atlygis**

```http
POST /api/goals/31/habits HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Tempimo pratimai",
  "dailyReward": -1
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "DailyReward": [
      "The field DailyReward must be between 0 and 9999.99."
    ]
  }
}
```

**404 Not Found – tikslas nerastas**

```http
POST /api/goals/999999/habits HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Tempimo pratimai",
  "dailyReward": 1
}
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

</details>

<a id="getapigoalsgoalidhabitshabitid"></a>

### `GET /api/goals/{goalId}/habits/{habitId}` – Gauti įprotį

Įprotis su dabartine ir ilgiausia serija (streak).

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals/31/habits/24 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 24,
  "goalId": 31,
  "name": "Rytinis bėgimas",
  "description": "Bent 5 km ryte.",
  "dailyReward": 2.5,
  "weeklyReward": 10.0,
  "links": [
    {
      "href": "/api/goals/31/habits/24",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31",
      "rel": "goal",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "completions",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "complete",
      "method": "POST"
    }
  ]
}
```

**404 Not Found – įprotis nepriklauso šiam tikslui**

```http
GET /api/goals/11/habits/24 HTTP/1.1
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

</details>

<a id="putapigoalsgoalidhabitshabitid"></a>

### `PUT /api/goals/{goalId}/habits/{habitId}` – Atnaujinti įprotį

Pakeičia visus įpročio laukus.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
PUT /api/goals/31/habits/24 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Rytinis bėgimas",
  "description": "Bent 7 km ryte.",
  "dailyReward": 3,
  "weeklyReward": 15
}
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 24,
  "goalId": 31,
  "name": "Rytinis bėgimas",
  "description": "Bent 7 km ryte.",
  "dailyReward": 3,
  "weeklyReward": 15,
  "links": [
    {
      "href": "/api/goals/31/habits/24",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31",
      "rel": "goal",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "completions",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions",
      "rel": "complete",
      "method": "POST"
    }
  ]
}
```

**400 Bad Request – trūksta dienos atlygio**

```http
PUT /api/goals/31/habits/24 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Rytinis bėgimas"
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "DailyReward": [
      "The DailyReward field is required."
    ]
  }
}
```

**404 Not Found – įprotis nerastas**

```http
PUT /api/goals/31/habits/999999 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "name": "Rytinis bėgimas",
  "dailyReward": 1
}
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

</details>

<a id="deleteapigoalsgoalidhabitshabitid"></a>

### `DELETE /api/goals/{goalId}/habits/{habitId}` – Ištrinti įprotį

Ištrina įprotį kartu su jo atlikimais.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
DELETE /api/goals/31/habits/24 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
```

**404 Not Found – jau ištrintas**

```http
DELETE /api/goals/31/habits/24 HTTP/1.1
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

</details>

## Atlikimai

Įpročio atlikimai (HabitCompletion). Hierarchinis kelias per visus 3 objektus.

<a id="getapigoalsgoalidhabitshabitidcompletions"></a>

### `GET /api/goals/{goalId}/habits/{habitId}/completions` – Įpročio atlikimų sąrašas

Atlikimai nuo naujausio. Filtras pagal datų intervalą from–to.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals/31/habits/24/completions?from=2026-11-28&to=2026-12-04&page=1&pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 243,
      "habitId": 24,
      "date": "2026-12-04",
      "note": "Nubėgau 7 km per 38 min.",
      "links": [
        {
          "href": "/api/goals/31/habits/24/completions/243",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/31/habits/24/completions/243",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/31/habits/24/completions/243",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/31/habits/24",
          "rel": "habit",
          "method": "GET"
        }
      ]
    },
    {
      "id": 244,
      "habitId": 24,
      "date": "2026-12-03",
      "note": "Lengvas tempas.",
      "links": [
        {
          "href": "/api/goals/31/habits/24/completions/244",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/goals/31/habits/24/completions/244",
          "rel": "update",
          "method": "PUT"
        },
        {
          "href": "/api/goals/31/habits/24/completions/244",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/goals/31/habits/24",
          "rel": "habit",
          "method": "GET"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 2,
  "totalPages": 1,
  "links": [
    {
      "href": "/api/goals/31/habits/24/completions?page=1&pageSize=2&from=2026-11-28&to=2026-12-04",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "habit",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – from vėlesnė už to**

```http
GET /api/goals/31/habits/24/completions?from=2026-12-04&to=2026-11-28 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "To": [
      "From can't be later than To."
    ],
    "From": [
      "From can't be later than To."
    ]
  }
}
```

</details>

<a id="postapigoalsgoalidhabitshabitidcompletions"></a>

### `POST /api/goals/{goalId}/habits/{habitId}/completions` – Pažymėti atlikimą

Pažymi, kad įprotis atliktas nurodytą dieną. Data negali būti ateityje, viena diena žymima tik kartą.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 201 Created | Resursas sukurtas; Location antraštėje jo adresas. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |
| 409 Conflict | Ši diena šiam įpročiui jau pažymėta. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**201 Created**

```http
POST /api/goals/31/habits/24/completions HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-04",
  "note": "Nubėgau 7 km per 38 min."
}
```

```http
HTTP/1.1 201 Created
Location: /api/goals/31/habits/24/completions/243
Content-Type: application/json

{
  "id": 243,
  "habitId": 24,
  "date": "2026-12-04",
  "note": "Nubėgau 7 km per 38 min.",
  "links": [
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "habit",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – data ateityje**

```http
POST /api/goals/31/habits/24/completions HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-07"
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Validation error",
  "status": 400,
  "detail": "Date can't be in the future."
}
```

**404 Not Found – įprotis nerastas**

```http
POST /api/goals/31/habits/999999/completions HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-04"
}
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

**409 Conflict – ši diena jau pažymėta**

```http
POST /api/goals/31/habits/24/completions HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-04",
  "note": null
}
```

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "This habit is already completed on 2026-12-04."
}
```

</details>

<a id="getapigoalsgoalidhabitshabitidcompletionscompletionid"></a>

### `GET /api/goals/{goalId}/habits/{habitId}/completions/{completionId}` – Gauti atlikimą

Vienas atlikimas.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/goals/31/habits/24/completions/243 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 243,
  "habitId": 24,
  "date": "2026-12-04",
  "note": "Nubėgau 7 km per 38 min.",
  "links": [
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "habit",
      "method": "GET"
    }
  ]
}
```

**404 Not Found – atlikimas nerastas**

```http
GET /api/goals/31/habits/24/completions/999999 HTTP/1.1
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

</details>

<a id="putapigoalsgoalidhabitshabitidcompletionscompletionid"></a>

### `PUT /api/goals/{goalId}/habits/{habitId}/completions/{completionId}` – Atnaujinti atlikimą

Pakeičia datą ir pastabą.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |
| 409 Conflict | Nauja data jau pažymėta kitu atlikimu. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
PUT /api/goals/31/habits/24/completions/243 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-04",
  "note": "Nubėgau 8 km per 42 min."
}
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 243,
  "habitId": 24,
  "date": "2026-12-04",
  "note": "Nubėgau 8 km per 42 min.",
  "links": [
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "update",
      "method": "PUT"
    },
    {
      "href": "/api/goals/31/habits/24/completions/243",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/goals/31/habits/24",
      "rel": "habit",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – pastaba per ilga**

```http
PUT /api/goals/31/habits/24/completions/243 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-04",
  "note": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Note": [
      "The field Note must be a string or array type with a maximum length of '500'."
    ]
  }
}
```

**409 Conflict – data jau užimta kito atlikimo**

```http
PUT /api/goals/31/habits/24/completions/243 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "date": "2026-12-03",
  "note": null
}
```

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "This habit is already completed on 2026-12-03."
}
```

</details>

<a id="deleteapigoalsgoalidhabitshabitidcompletionscompletionid"></a>

### `DELETE /api/goals/{goalId}/habits/{habitId}/completions/{completionId}` – Ištrinti atlikimą

Ištrina atlikimą.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
DELETE /api/goals/31/habits/24/completions/244 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
```

**404 Not Found – jau ištrintas**

```http
DELETE /api/goals/31/habits/24/completions/244 HTTP/1.1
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

</details>

## Suvestinė

Savaitės suvestinė, sudaryta iš tikslų, įpročių ir jų atlikimų.

<a id="getapidashboard"></a>

### `GET /api/dashboard` – Savaitės suvestinė

Savaitė (pirmadienis–sekmadienis), kuriai priklauso date (numatytai šiandien): atlikimai, procentas, uždirbtas atlygis, serijos kiekvienam įpročiui. Sudaroma iš Goal, Habit ir HabitCompletion.

Prieiga: **prisijungęs naudotojas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/dashboard?date=2026-12-04 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "weekStart": "2026-11-30",
  "weekEnd": "2026-12-06",
  "goalCount": 7,
  "habitCount": 11,
  "completionsThisWeek": 43,
  "possibleCompletionsThisWeek": 77,
  "completionRate": 55.8,
  "rewardEarned": 69.0,
  "bestCurrentStreak": 28,
  "habits": [
    {
      "goalId": 11,
      "goalName": "Perskaityti 24 knygas per metus",
      "habitId": 1,
      "habitName": "Skaityti 30 minučių",
      "completedDates": [
        "2026-11-30",
        "2026-12-01",
        "2026-12-02",
        "2026-12-03",
        "2026-12-04"
      ],
      "completionsThisWeek": 5,
      "currentStreak": 13,
      "longestStreak": 13,
      "dailyRewardEarned": 10.0,
      "weeklyBonusEarned": 0,
      "totalRewardEarned": 10.0,
      "links": [
        {
          "href": "/api/goals/11/habits/1",
          "rel": "habit",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/1/completions",
          "rel": "completions",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/1/completions",
          "rel": "complete",
          "method": "POST"
        }
      ]
    },
    {
      "goalId": 11,
      "goalName": "Perskaityti 24 knygas per metus",
      "habitId": 2,
      "habitName": "Užsirašyti perskaitytos knygos mintis",
      "completedDates": [
        "2026-11-30",
        "2026-12-02",
        "2026-12-04"
      ],
      "completionsThisWeek": 3,
      "currentStreak": 1,
      "longestStreak": 1,
      "dailyRewardEarned": 3.0,
      "weeklyBonusEarned": 0,
      "totalRewardEarned": 3.0,
      "links": [
        {
          "href": "/api/goals/11/habits/2",
          "rel": "habit",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/2/completions",
          "rel": "completions",
          "method": "GET"
        },
        {
          "href": "/api/goals/11/habits/2/completions",
          "rel": "complete",
          "method": "POST"
        }
      ]
    }
  ],
  "links": [
    {
      "href": "/api/dashboard?date=2026-11-30",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/dashboard?date=2026-11-23",
      "rel": "previous-week",
      "method": "GET"
    },
    {
      "href": "/api/dashboard?date=2026-12-07",
      "rel": "next-week",
      "method": "GET"
    },
    {
      "href": "/api/goals",
      "rel": "goals",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – neteisinga data**

```http
GET /api/dashboard?date=vakar HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Date": [
      "The value 'vakar' is not valid for Date."
    ]
  }
}
```

</details>

## Moderavimas

Visų naudotojų tikslų peržiūra ir šalinimas. Rolės Moderator ir Admin.

<a id="getapimoderationgoals"></a>

### `GET /api/moderation/goals` – Visų naudotojų tikslai

Moderatoriui ir administratoriui: visų naudotojų tikslai su savininku. Filtrai search ir userId.

Prieiga: **Moderator, Admin**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Naudotojo rolė neleidžia atlikti veiksmo. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/moderation/goals?search=reklama&page=1&pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 32,
      "name": "Reklama: pigūs batai",
      "description": "Netinkamas turinys moderavimo pavyzdžiui.",
      "ownerId": 21,
      "ownerNickName": "Pavyzdys",
      "links": [
        {
          "href": "/api/moderation/goals/32",
          "rel": "delete",
          "method": "DELETE"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 1,
  "totalPages": 1,
  "links": [
    {
      "href": "/api/moderation/goals?page=1&pageSize=2&search=reklama",
      "rel": "self",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – per didelis puslapis**

```http
GET /api/moderation/goals?pageSize=500 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "PageSize": [
      "The field PageSize must be between 1 and 100."
    ]
  }
}
```

**401 Unauthorized – be tokeno**

```http
GET /api/moderation/goals HTTP/1.1
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401
}
```

**403 Forbidden – paprastas naudotojas (rolė User)**

```http
GET /api/moderation/goals HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403
}
```

</details>

<a id="deleteapimoderationgoalsgoalid"></a>

### `DELETE /api/moderation/goals/{goalId}` – Pašalinti netinkamą tikslą

Pašalina bet kurio naudotojo tikslą kartu su jo įpročiais ir atlikimais.

Prieiga: **Moderator, Admin**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Naudotojo rolė neleidžia atlikti veiksmo. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
DELETE /api/moderation/goals/32 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
```

**403 Forbidden – paprastas naudotojas (rolė User)**

```http
DELETE /api/moderation/goals/11 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403
}
```

**404 Not Found – tikslas nerastas**

```http
DELETE /api/moderation/goals/32 HTTP/1.1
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

</details>

## Administravimas

Naudotojų valdymas. Tik rolė Admin.

<a id="getapiadminusers"></a>

### `GET /api/admin/users` – Naudotojų sąrašas

Filtrai: search (el. paštas ar slapyvardis) ir role.

Prieiga: **Admin**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Naudotojo rolė neleidžia atlikti veiksmo. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/admin/users?role=Moderator&page=1&pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 5,
      "email": "moderatorius@habittracker.lt",
      "nickName": "Moderatorius",
      "role": "Moderator",
      "createdAt": "2026-12-04T02:35:52.327831Z",
      "links": [
        {
          "href": "/api/admin/users/5",
          "rel": "self",
          "method": "GET"
        },
        {
          "href": "/api/admin/users/5/role",
          "rel": "change-role",
          "method": "PUT"
        },
        {
          "href": "/api/admin/users/5",
          "rel": "delete",
          "method": "DELETE"
        },
        {
          "href": "/api/moderation/goals?userId=5",
          "rel": "goals",
          "method": "GET"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 1,
  "totalPages": 1,
  "links": [
    {
      "href": "/api/admin/users?page=1&pageSize=2&role=Moderator",
      "rel": "self",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – nežinoma rolė**

```http
GET /api/admin/users?role=Boss HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Role": [
      "The value 'Boss' is not valid for Role."
    ]
  }
}
```

**401 Unauthorized – be tokeno**

```http
GET /api/admin/users HTTP/1.1
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401
}
```

**403 Forbidden – moderatorius (ne Admin)**

```http
GET /api/admin/users HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403
}
```

</details>

<a id="getapiadminusersuserid"></a>

### `GET /api/admin/users/{userId}` – Gauti naudotoją

Vienas naudotojas.

Prieiga: **Admin**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Naudotojo rolė neleidžia atlikti veiksmo. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /api/admin/users/21 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 21,
  "email": "pavyzdys1796363470@habittracker.lt",
  "nickName": "Pavyzdys",
  "role": "User",
  "createdAt": "2026-12-04T05:51:10.555924Z",
  "links": [
    {
      "href": "/api/admin/users/21",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/admin/users/21/role",
      "rel": "change-role",
      "method": "PUT"
    },
    {
      "href": "/api/admin/users/21",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/moderation/goals?userId=21",
      "rel": "goals",
      "method": "GET"
    }
  ]
}
```

**403 Forbidden – paprastas naudotojas (rolė User)**

```http
GET /api/admin/users/21 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403
}
```

**404 Not Found – naudotojas nerastas**

```http
GET /api/admin/users/999999 HTTP/1.1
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

</details>

<a id="deleteapiadminusersuserid"></a>

### `DELETE /api/admin/users/{userId}` – Ištrinti naudotoją

Ištrina naudotoją ir visus jo duomenis.

Prieiga: **Admin**.

| Kodas | Reikšmė |
|---|---|
| 204 No Content | Įvykdyta, atsakymas be turinio. |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Rolė ne Admin arba bandoma ištrinti save. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**204 No Content**

```http
DELETE /api/admin/users/21 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 204 No Content
```

**403 Forbidden – bandymas ištrinti save**

```http
DELETE /api/admin/users/6 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "detail": "You cannot delete your own account here."
}
```

**404 Not Found – naudotojas nerastas**

```http
DELETE /api/admin/users/21 HTTP/1.1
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

</details>

<a id="putapiadminusersuseridrole"></a>

### `PUT /api/admin/users/{userId}/role` – Pakeisti rolę

Rolė nurodoma tekstu (User, Moderator, Admin). Pakeitus rolę, visos naudotojo sesijos uždaromos, kad senuose žetonuose likusi rolė nebegaliotų.

Prieiga: **Admin**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |
| 400 Bad Request | Neteisingi duomenys arba parametrai (ProblemDetails su klaidų sąrašu). |
| 401 Unauthorized | Nėra žetono arba jis neteisingas, pasibaigęs ar atšauktas. |
| 403 Forbidden | Rolė ne Admin arba bandoma keisti savo paties rolę. |
| 404 Not Found | Resursas nerastas arba priklauso kitam naudotojui. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
PUT /api/admin/users/21/role HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "role": "Moderator"
}
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 21,
  "email": "pavyzdys1796363470@habittracker.lt",
  "nickName": "Pavyzdys",
  "role": "Moderator",
  "createdAt": "2026-12-04T05:51:10.555924Z",
  "links": [
    {
      "href": "/api/admin/users/21",
      "rel": "self",
      "method": "GET"
    },
    {
      "href": "/api/admin/users/21/role",
      "rel": "change-role",
      "method": "PUT"
    },
    {
      "href": "/api/admin/users/21",
      "rel": "delete",
      "method": "DELETE"
    },
    {
      "href": "/api/moderation/goals?userId=21",
      "rel": "goals",
      "method": "GET"
    }
  ]
}
```

**400 Bad Request – rolė skaičiumi**

```http
PUT /api/admin/users/21/role HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "role": 3
}
```

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "request": [
      "The request field is required."
    ],
    "$.role": [
      "The JSON value could not be converted to System.Nullable`1[HabitTracker.Domain.UserRole]. Path: $.role | LineNumber: 0 | BytePositionInLine: 10."
    ]
  }
}
```

**403 Forbidden – bandymas keisti savo rolę**

```http
PUT /api/admin/users/6/role HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "role": "User"
}
```

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "detail": "You cannot change your own role."
}
```

**404 Not Found – naudotojas nerastas**

```http
PUT /api/admin/users/999999/role HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
Content-Type: application/json

{
  "role": "User"
}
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

</details>

## Sistema

Techniniai metodai.

<a id="gethealth"></a>

### `GET /health` – Serverio būsena

Naudoja Render, kad patikrintų, ar konteineris veikia. Prisijungti nereikia.

Prieiga: **viešas**.

| Kodas | Reikšmė |
|---|---|
| 200 OK | Užklausa įvykdyta. |

<details>
<summary>Užklausų ir atsakymų pavyzdžiai</summary>

**200 OK**

```http
GET /health HTTP/1.1
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "status": "ok"
}
```

</details>
