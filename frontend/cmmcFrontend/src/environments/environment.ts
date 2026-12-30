// Angular sustituye esta constante pública solo en la compilación de dev en Vercel.
declare const CMMC_DOCS_ORIGIN: string | undefined;
const docs = typeof CMMC_DOCS_ORIGIN === 'string' ? CMMC_DOCS_ORIGIN : '';

export const environment = {
  apiBaseUrl: '/api',
  swaggerUrl: docs && docs + '/swagger/index.html',
  openApiUrl: docs && docs + '/openapi/v1.json',
} as const;
