# JobReviewer.UI

Angular 22 app that shows the jobs from [JobReviewer.Api](../JobReviewer.Api/README.md). Requires the .NET 11 SDK for the API, and Node.js (`^22.22.3`, `^24.15.0` or `>=26.0.0`).

Commands run from this folder unless stated otherwise.

## Build

```
npm ci
npm run build
```

`npm ci` is needed once, and again when `package-lock.json` changes. The build goes to `dist/JobReviewer.UI/browser`.

## Run

The app needs two terminals (PowerShell), both opened in the solution root (`JobSearchificatorApps`). Before the first run, install the UI packages:

```
npm ci --prefix JobReviewer/src/JobReviewer.UI
```

1. In the first terminal, choose the database. For the test database with 55 sample jobs, use a copy:

   ```
   Copy-Item JobReviewer/tests/JobReviewer.UI.Tests/TestData/JobSearch.test.db $env:TEMP
   $env:ConnectionStrings__Default = "Data Source=$env:TEMP\JobSearch.test.db"
   ```

   For your own database, set its path instead:

   ```
   $env:ConnectionStrings__Default = "Data Source=C:\path\to\JobSearch.db"
   ```

2. In the same terminal, start the API. It listens on `http://localhost:5224`:

   ```
   dotnet run --project JobReviewer/src/JobReviewer.Api
   ```

3. In the second terminal, start the UI:

   ```
   npm start --prefix JobReviewer/src/JobReviewer.UI
   ```

4. Open `http://127.0.0.1:63181`.

Stop each one with Ctrl+C. The dev server forwards `/api` requests to the API; the address is set in `proxy.conf.mjs`.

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

A separate C# project, `JobReviewer/tests/JobReviewer.UI.Tests`. The test run starts the API with a copy of the test database (`TestData/JobSearch.test.db` in that project) and the Angular dev server, both on free ports, and the tests open the site in Chromium. Nothing has to be started first, and servers you already run are not affected. It needs `npm ci` to have been run in this folder.

Run these from the solution root (`JobSearchificatorApps`). Install the browser once, and again after a Playwright update:

```
dotnet build JobReviewer/tests/JobReviewer.UI.Tests
pwsh JobReviewer/tests/JobReviewer.UI.Tests/bin/Debug/net11.0/playwright.ps1 install chromium
```

Run the tests:

```
dotnet test --project JobReviewer/tests/JobReviewer.UI.Tests
```

To run one test class:

```
dotnet test --project JobReviewer/tests/JobReviewer.UI.Tests --treenode-filter "/*/*/VerdictFilterTests/*"
```

To watch the tests in a visible browser, set `HEADED` first (PowerShell). Tests run in parallel, each in its own window, so one class is easier to follow than the whole suite:

```
$env:HEADED = "1"
dotnet test --project JobReviewer/tests/JobReviewer.UI.Tests --treenode-filter "/*/*/VerdictFilterTests/*"
```

The variable stays set in that terminal. To hide the browser again:

```
Remove-Item Env:HEADED
```

## Coverage

```
npm run test:coverage
```

Covers the component tests only. It prints a summary and writes a line-by-line report to `coverage/JobReviewer.UI/index.html`.
