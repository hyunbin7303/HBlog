# HBlog
A small content API that hosts several independent sites. Each person writes on their own site and shows the content on their own frontend.

## Technology Stacks
* ASP.NET Web API on .NET 10
* EF Core
* PostgreSQL
* .NET Aspire (`HBlog.AppHost`) for local orchestration
* React, TypeScript and Vite for the admin screen (`admin/`)


# Technology implementations
## Backend (ASP.NET Web API) Side
* SOLID Principle
* A RESTful API design
* Service layer for business logic
* Repository Pattern for persisting data
* CQRS with MediatR
* Authentication via JWT with refresh tokens
* External sign-in via OAuth (Google, Apple) with a short-lived ticket flow for first-time profile completion
* Pagination for handling large data
* Infrastructure layer (Extensions, Helpers, Data migrations/seed)
* AutoMapper for Domain–DTO mapping
* Global exception handling via `GlobalExceptionHandler` + RFC 7807 ProblemDetails
* Request correlation via `CorrelationMiddleware`
* OpenAPI documentation via both Swagger UI and [Scalar](https://scalar.com/)
* Unit tests and Integration tests

## Sites and roles
Everything belongs to a site, and people reach a site through a membership:

* **Editor** works on content.
* **Owner** also manages the site's settings and members. A site always keeps at least one owner.

Every route containing `{siteId}` must carry `[RequireSiteRole(...)]`; a test fails if one does not. People who are not members get a 404.

### Accounts are by invite only
Owners create invite links on the settings page. A link works once, for 7 days, and either adds the person to the site or lets them start their own. Google and Apple sign-up need an invite as well.

Nobody can send an invite on a new, empty server. Set `Registration__SetupCode` to a random text of at least 16 characters (`openssl rand -hex 16`) and open `/admin/invite#YOUR_CODE` to create the first account. The code stops working after that. That account also becomes the server's administrator.

### Forgotten passwords
The server sends no email. The administrator creates a link with **Reset a password** at the top of the admin screen and passes it on. It works once, within 24 hours, and signs the account out everywhere. Site owners cannot do this, because it would let them into a member's other sites.

In development, the first sample user is the administrator.

## Content
A site holds two kinds of entry: **posts** and **galleries**. Both have Markdown text, tags, and an ordered list of photos and videos with captions.

* New entries are drafts. `POST .../publish` and `POST .../unpublish` switch them.
* `PUT` replaces the whole entry. Only the slug is kept when it is left out.
* Videos are YouTube or Vimeo links. Responses include an `embedUrl` that is safe to put in an iframe.
* Photos are uploaded to the site's library first, then added to entries by id. A photo that is still used cannot be deleted.
* Every lookup of content takes the site id as well as the content id.

### Photos
Uploads can be JPEG, PNG, WebP or HEIC, up to 25 MB and 60 megapixels. Each one is stored as WebP in up to three sizes (longest side 480, 1200 and 2400 pixels). The original is not kept, and location and camera details are removed.

Files live in a publicly readable S3-compatible bucket. Docker Compose starts a local one. For Cloudflare R2, set these environment variables:

| Variable | Value |
|---|---|
| `Media__ServiceUrl` | `https://ACCOUNT_ID.r2.cloudflarestorage.com` |
| `Media__AccessKey`, `Media__SecretKey` | An R2 API token with read and write access to the bucket |
| `Media__Bucket` | The bucket's name |
| `Media__PublicBaseUrl` | The bucket's public address, such as `https://media.example.com` |

Without them the API still runs, but uploads return 503.

## Public API
People's own websites read from `/v1`. It is read-only and returns published content only.

| Request | Returns |
|---|---|
| `GET /v1/site` | The site's name |
| `GET /v1/posts`, `GET /v1/galleries` | A page of entries, newest first. Optional: `tag`, `search`, `page`, `pageSize` |
| `GET /v1/posts/{slug}`, `GET /v1/galleries/{slug}` | One entry with its text as HTML and Markdown, photos and videos |
| `GET /v1/tags` | Tags in use |

```
curl -H "X-Api-Key: hb_..." http://localhost:8090/v1/posts
```

* Owners create keys on the Website page of the admin screen, which also has ready-made instructions for AI tools and a connection check. A key reads one site and is not a secret, because websites carry it in code that visitors can open.
* Owners can list the websites that may use the keys. Browsers on other websites get a 403. An empty list allows any website, and localhost always works.
* `html` is sanitized: scripts, frames, forms and styles are removed.
* Answers may be cached for a minute. Each visitor address can make 600 requests a minute (`PublicApi__RequestsPerMinute`).
* The OpenAPI description for this part alone is at `/openapi/public.json`, with a readable version at `/scalar/public`.

Websites that nobody maintains depend on this API. Add to it, but never rename or remove anything.

## Admin screen
`admin/` is where people write posts, build galleries, upload photos and manage their site. It is served by the API at `/admin`; the Docker image builds it in. Public sites are separate frontends that each person makes themselves.

To work on it, start the API with Docker Compose, then:

```
cd admin
npm install
npm run dev      # http://localhost:5173/admin/
npm test
npm run types    # after changing the API: regenerates src/api/*.d.ts
```

Set `API_URL` if the API is not at `http://localhost:8090`.

The instructions for AI tools are in `src/prompt.ts`. Their examples are type-checked against the public API, so `npm run build` fails when they no longer match.

The visual editor saves Markdown. Text with HTML tags or linked photos opens in Markdown mode, because the visual editor cannot keep those.

## Tests
Run `dotnet test src/HBlog.slnx`. The integration tests start their own Postgres and storage containers, so Docker must be running.

## Getting started
1. Clone the git repository.
2. Turn on Docker Desktop.
3. From the repository root, start the containers: `docker compose up -d --build`.
4. Open the admin screen at `http://localhost:8090/admin` and sign in as one of the sample users in `UserSeedData.json`. Their password is in `Seed.cs`.
5. Open the API docs:
   * Swagger UI: `http://localhost:8090/swagger/index.html`
   * Scalar: `http://localhost:8090/scalar/v1`
6. Get an authentication token by calling the `/account/login` endpoint with your seeded test user credentials.

To put it online, follow [Going live](docs/going-live.md).

### OAuth configuration
The `/account/oauth/{provider}` endpoints validate ID tokens against a configured audience list. Set these before running the OAuth flows:

* `GoogleAuth:AllowedAudiences` — Google OAuth client IDs (one per platform).
* `AppleAuth:AllowedAudiences` — Apple client IDs.
* `OAuthTicket:SigningKey` — signing key for the short-lived ticket returned when a first-time OAuth user needs to complete their profile. In hosted environments this can be supplied via the `OAUTH_TICKET_SIGNING_KEY` environment variable.


## Contribution

If you have any suggestions for how HP could be improved, feel free to create a issue and do some works for me!
For more, checkout the [Contributing guidelines](https://github.com/hyunbin7303/HBlog/blob/main/.github/CONTRIBUTING.md).

