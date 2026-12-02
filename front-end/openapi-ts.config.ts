import { defineConfig } from '@hey-api/openapi-ts';

// Source of truth: back-end/openapi/clinical.json (exported by `dotnet build`). Output is committed; never edit by hand.
export default defineConfig({
  input: '../back-end/openapi/clinical.json',
  output: 'src/app/api/generated',
  plugins: ['@hey-api/client-fetch', '@hey-api/typescript', '@hey-api/sdk'],
});
