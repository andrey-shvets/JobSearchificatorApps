# API integration tests

- Tests call the API through RestEase interfaces (`I<Feature>Api`, next to the feature's tests), via `ApiFactory.ClientFor<T>()`.
- Tests read values such as the default page size from the API's constants, so a changed value does not need a renamed test.
- Each test creates its own `ApiFactory` and client.
