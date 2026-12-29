# JobSearchificatorApps

Rules for all C# code in this solution. Check every file against them before reporting a task done.

Other rules are checked by the analyzers and by the architecture tests in `Core/tests/CodeRules.Tests`. `./scripts/check.ps1` runs them all and fails on any warning.

## C# style
- Current .NET 11 / C# idioms, not older patterns.
- A value with meaning (e.g. a path that must not exist) goes into a descriptively named variable before use.
- Variable names state what the object is: an `ApiFactory` is `apiFactory`, a health client is `healthClient`.
- Code follows what was agreed. When an approach is agreed (e.g. RestEase clients in tests), every place uses it, trivial cases included.
- Versions of .NET tools go into `dotnet-tools.json`.
