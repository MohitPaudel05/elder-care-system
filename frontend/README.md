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

The preview works independently. To use **Check API connection**, run the [backend](../backend/README.md) with its HTTPS profile in a second terminal and a trusted ASP.NET development certificate. Vite proxies `/health` and `/api/` to `https://localhost:7045` using the system certificate store. To change the upstream, copy `.env.example` to `.env.local`, change `WECARE_API_TARGET` and restart Vite. Keep credentials and signing keys on the backend.

If Node rejects the local self-signed certificate, export only the public certificate from the frontend directory and restart Vite. Repeat after renewing the ASP.NET developer certificate. The file is ignored by Git and is used only for the local HTTPS proxy.

```powershell
New-Item -ItemType Directory -Force .certs
dotnet dev-certs https --export-path .certs/localhost.pem --format PEM
```

## Structure

- `src/index.css` defines the shared color palette, typography and radii. Inter is bundled locally.
- `src/components/ui` contains the button, badge and card. `components.json` sets shadcn aliases. The WeCare wordmark lives in `src/components/Brand.tsx`.
- `src/App.tsx` defines routes. The landing page uses an AI-generated illustration of a fictional home visit, stored locally as `public/home-visit.jpg`.
- `src/api/client.ts` exports the same-origin Axios client for `/api/v1`. Authentication is a later feature.
- `src/main.tsx` sets up the router and query provider. The production host must route API and health requests to the backend and other client routes to index.html.

## Checks

```powershell
npm.cmd run lint
npm.cmd test
npm.cmd run test:e2e
npm.cmd run build
```

Playwright starts its own server on port 5183 and tests phone and desktop viewports. It uses installed Microsoft Edge on Windows. On other platforms run `npx playwright install chromium` once. Set `PLAYWRIGHT_CHANNEL` to override the browser channel. The browser tests mock the health response so a running API is optional.
