# JobReviewer.UI

Angular 22 app that shows the jobs from `JobReviewer.Api`. Requires Node.js (`^22.22.3`, `^24.15.0` or `>=26.0.0`).

Commands run from this folder unless stated otherwise.

## Build

```
npm ci
npm run build
```

`npm ci` is needed once, and again when `package-lock.json` changes. The build goes to `dist/JobReviewer.UI/browser`.

## Run

1. Start the API on `http://localhost:5224`, with real or sample data: see [JobReviewer.Api](../JobReviewer.Api/README.md#run).
2. Start the UI:

   ```
   npm start
   ```

3. Open `http://127.0.0.1:63181`.

The dev server forwards `/api` requests to the API; the address is set in `proxy.conf.json`.

## Test

### Component tests (Vitest)

`*.spec.ts` files next to the code. They run without a browser, and API responses are mocked.

```
npm test
```

This reruns the tests on every change. For a single run:

```
npm test -- --watch=false
```

### Browser tests (Playwright)

A separate C# project, `JobReviewer/tests/JobReviewer.UI.Tests`. It tests the files in `dist`, so build the UI first (`npm run build`).

Run these from the solution root (`JobSearchificatorApps`). Install the browser once, and again after a Playwright update:

```
dotnet build JobReviewer/tests/JobReviewer.UI.Tests
pwsh JobReviewer/tests/JobReviewer.UI.Tests/bin/Debug/net11.0/playwright.ps1 install chromium
```

Run the tests:

```
dotnet test --project JobReviewer/tests/JobReviewer.UI.Tests
```

To see the browser window, set `$env:HEADED = "1"` first (PowerShell).

## Coverage

```
npm run test:coverage
```

Covers the component tests only. It prints a summary and writes a line-by-line report to `coverage/JobReviewer.UI/index.html`.
