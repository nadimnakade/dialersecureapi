# Independent Offers API

The Dialer backend serves offers directly from `dbo.TBL_CIP_OFFERS` in the CIP
database. It does not make requests to CIPAdmin's API. The schema matches
`CIPAdmin/Backend/sql/OFFERS.sql`; if the table does not yet exist, run
[`sql/OFFERS.sql`](sql/OFFERS.sql) against CIP. The menu seed from CIPAdmin is
not needed for this API.

Routes (all require a Dialer bearer token and `X-Device-Id`):

| Route | Caller | Admin roles 1/2 |
| --- | --- | --- |
| `GET /api/offers?page=1&pageSize=20&offerType=BANK&search=...` | Current offers only | All offers |
| `GET /api/offers/{id}` | Current offers only | All offers |
| `GET /api/offers/{id}/file` | Current offers only | All offers |
| `GET /api/offers/{id}/files/{fileId}` | Current offers only | All offers |
| `GET /api/offers/login-announcements` | Current contests only | Current contests only |
| `POST /api/offers` (multipart form) | 403 | Create |
| `PUT /api/offers/{id}` (multipart form) | 403 | Update |
| `DELETE /api/offers/{id}` | 403 | Delete |

"Current" means `FROM_DATE <= today < TO_DATE` in the configured JWT time
zone (normally India Standard Time). The admin role is embedded in newly issued
Dialer JWTs; admins must sign in again after deploying this version to receive
the role claim. Form fields and response shape follow CIPAdmin's Offers API:
`offerType` (`BANK`/`CONTEST`), `title`, `contentMode` (`FILE`/`EDITOR`),
`contentJson`, `fromDate`, `toDate`, and optional `file`. Uploads are limited to
20 MB and PDF, Word, or Excel files.

Offer detail and login-announcement responses include a `files` array containing
`id`, `name`, `size`, and `contentType` for each attachment stored by CIPAdmin
(up to 10). `GET /files/{fileId}` serves only an attachment belonging to that
visible offer. Images are displayed inline in the Dialer app; other file types
remain downloadable. The legacy `/file` route serves the first attachment.

Set `Offers:StoragePath` (environment key `Offers__StoragePath`) to a folder
outside the web root. If CIPAdmin already stores offer attachments, point both
applications at the **same physical folder** and grant the Dialer app-pool
identity read access. Grant write/delete access too if admins will manage
offers through the Dialer API. Without this setting, the Dialer API uses its
own `App_Data/offers` directory and will not find files uploaded by CIPAdmin.
Do not copy the reference application's `appsettings.json` or deploy over it.
