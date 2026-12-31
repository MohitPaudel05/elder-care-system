# WeCare frontend

The foundation includes React, TypeScript, Vite, Tailwind CSS, shadcn/ui, React Router, TanStack Query and Axios. The root page introduces WeCare. The component preview at `/preview` shows two fictional visits. No patient data is loaded or saved.

## Start locally

Use Node 22.19 or a compatible newer LTS release and npm. From the repository root run the following commands in PowerShell.

```powershell
Set-Location frontend
npm.cmd ci
npm.cmd run dev
```

After the initial install, only the dev command is needed. Open [the local preview](http://127.0.0.1:5173/). Vite prints the actual URL if the port is busy.

The preview works independently. For account actions and **Check API connection**, run the [backend](../backend/README.md) with its HTTPS profile in a second terminal and a trusted ASP.NET development certificate. Vite proxies `/health` and `/api/` to `https://localhost:7045` using the system certificate store. To change the upstream, copy `.env.example` to `.env.local`, change `WECARE_API_TARGET` and restart Vite. Keep credentials and signing keys on the backend.

If Node rejects the local self-signed certificate, export only the public certificate from the frontend directory and restart Vite. Repeat after renewing the ASP.NET developer certificate. The file is ignored by Git and is used only for the local HTTPS proxy.

```powershell
New-Item -ItemType Directory -Force .certs
dotnet dev-certs https --export-path .certs/localhost.pem --format PEM
```

## Account flows

- Use `/register` for a family account or `/login` for any existing account. Registration opens `/verify-email`. Signed-in users can return to verification from their account and request another token.
- Use `/forgot-password` to request a token, then paste it into `/reset-password`. Both email flows require working backend mail delivery.
- The API supplies the role through `/auth/me`. Family members land on `/family` and open Settings for account details and logout. Nurses land on `/nurse` and open Profile for account details and logout. The protected Admin route shows account details pending dashboard development. The API enforces permissions.
- The session lives in memory. Refreshing or closing the tab requires signing in again. Use **Sign out on all devices** to revoke sessions on the server.
- Browser tests intercept the account API with fictional responses. They do not exercise PostgreSQL or SMTP.

## Family dashboard

The dashboard loads linked parents and their visits from the API. My parents supports registration and viewing profiles. Primary family members can view the access list. Notifications can be opened and marked as read. The unread count refreshes every minute while the dashboard is active.

Dates use Nepal time. The overview shows the latest visit with measurements and the three most recent completed or missed visits. Missing readings remain blank or marked as unrecorded. Health records shows up to 100 entries, with older visit details available in Visit history.

## Nurse dashboard

The nurse schedule uses Nepal dates. Select a day in the week strip or use Schedule to choose another week. Parents lists active assignments with care notes and emergency contacts. The bell opens the account inbox.

Record visit is available for scheduled visits through today. Enter the visit time for a prior day. For today, leave it blank to use the server time when saving. Nurses can submit measurements, condition, notes or a flag with a reason. Input limits follow the API validators and do not classify clinical risk. Completed visits are read-only.

## Structure

- `src/index.css` defines the shared color palette, typography and radii. Inter is bundled locally.
- `src/components/ui` contains the button, badge and card. `components.json` sets shadcn aliases. The WeCare wordmark lives in `src/components/Brand.tsx`.
- `src/App.tsx` defines routes. The landing page uses an AI-generated illustration of a fictional home visit, stored locally as `public/home-visit.jpg`.
- `src/api/client.ts` exports the same-origin Axios client for `/api/v1`. `src/api/auth.ts` loads the authenticated profile and defines role destinations.
- `src/main.tsx` sets up the router and query provider. The production host must route API and health requests to the backend and other client routes to index.html.

## Checks

```powershell
npm.cmd run lint
npm.cmd test
npm.cmd run test:e2e
npm.cmd run build
```

Playwright starts its own server on port 5183 and tests phone and desktop viewports. It uses installed Microsoft Edge on Windows. On other platforms run `npx playwright install chromium` once. Set `PLAYWRIGHT_CHANNEL` to override the browser channel. The browser tests mock the health response so a running API is optional.
