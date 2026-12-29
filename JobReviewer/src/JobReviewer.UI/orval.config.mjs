// Generates src/app/api/api.ts from the API contract, which each API build writes: npm run generate:api
export default {
  api: {
    input: '../JobReviewer.Api/openapi.json',
    output: {
      target: 'src/app/api/api.ts',
      client: 'angular',
      mode: 'single',
      formatter: 'prettier',
      override: { angular: { retrievalClient: 'httpResource' } },
    },
  },
};
