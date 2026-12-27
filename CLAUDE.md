# JobSearchificatorApps

Rules for all C# code in this solution. Check every file against them before reporting a task done.

## C# style
- Branching results: `if (...) return a;` then `return b;`. No multi-line ternary assigned to a variable and then returned.
- No private fields where an auto-property works: constructor-assigned get-only properties, or the `field` keyword. No nullable backing field with a `?? throw` accessor.
- Current .NET 11 / C# idioms (primary constructors, `field`, collection expressions), not older patterns.
- Classes configured with a fluent API: private constructor and a static creator (`ApiFactory.Create()`), not `new X()`.
- No chained calls such as `factory.ClientFor<T>().Method()`: assign the intermediate object to a named variable, then call it.
- An empty line after a statement that spans several lines (e.g. an object initializer ending in `};`) when another statement follows.
- A value with meaning (e.g. a path that must not exist) goes into a descriptively named variable before use.
- Variable names state what the object is: an `ApiFactory` is `apiFactory`, a health client is `healthClient`.
- Code follows what was agreed. When an approach is agreed (e.g. RestEase clients in tests), every place uses it, trivial cases included.
- Builds stay at 0 warnings. Package versions go only into the root `Directory.Packages.props`; versions of .NET tools go into `dotnet-tools.json`.
- No comments that only control a tool, such as `// Stryker disable once`.

## API integration tests
- Tests call the API through RestEase interfaces (`I<Feature>Api`, next to the feature's tests), via `ApiFactory.ClientFor<T>()`.
- `ApiFactory` (fluent): `Create()` makes a new database at a new path; `WithDatabase(path)` uses a file as it is; `WithNewDatabase(path)` creates one at `path`; a created database always has all tables; `WithJobs(...)` / `WithEvaluations(...)` seed rows; `DatabasePath` returns the path in use.
- Test classes mirror the API's `Features/<Feature>/` folders.
- No concrete values in test names (`ReturnsFirstPageOfDefaultSize`, not `ReturnsFirst50`); tests read such values from the API's constants, so a changed value does not need a renamed test.
- Class-level fixture (`ApiFixture<TClient>`, one client created once) only when every test in the class can share one service instance. If tests need different instances (different database state or configuration), the class has no fixture and each test creates its own `ApiFactory` and client.
- Test database files live in `bin/<config>/<tfm>/TestDatabases`; the folder is cleared once at the start of each test session, except in a mutation run (`mutation-tests.ps1` clears it instead).
- Run: `dotnet test --project JobReviewer/tests/JobReviewer.Api.Tests` from this folder.
