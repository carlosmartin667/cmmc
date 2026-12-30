import assert from 'node:assert/strict';
import '@angular/compiler';
import { once } from 'node:events';
import { createServer } from 'node:http';
import { registerHooks } from 'node:module';
import { test, mock } from 'node:test';
import { writeResponseToNodeResponse, createNodeRequestHandler } from '@angular/ssr/node';

// Resolver la extensión de TypeScript sin el empaquetador de Angular.
registerHooks({
  resolve(specifier, context, next) {
    return next(specifier === './api-proxy' ? './api-proxy.ts' : specifier, context);
  },
});
class EngineFixture {
  handle(req) {
    return Promise.resolve(req.url === '/inexistente' ? null : new Response('Angular'));
  }
}
mock.module('@angular/ssr/node', {
  namedExports: {
    AngularNodeAppEngine: EngineFixture,
    createNodeRequestHandler,
    isMainModule: () => false,
    writeResponseToNodeResponse,
  },
});
const { reqHandler } = await import('../src/server.ts');

test('Express protege rutas privadas, propaga el 404 y rechaza API sin TLS', async (t) => {
  const server = createServer(reqHandler);
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  t.after(() => server.close());
  const read = (path) => fetch('http://127.0.0.1:' + server.address().port + path);
  const page = await read('/perfil');
  assert.equal(page.headers.get('cache-control'), 'no-store');
  assert.equal(page.headers.get('referrer-policy'), 'no-referrer');
  assert.equal(page.headers.get('x-frame-options'), 'DENY');
  assert.equal(page.headers.get('x-powered-by'), null);
  assert.equal(await page.text(), 'Angular');
  assert.equal((await read('/ingresar')).headers.has('cache-control'), false);
  assert.equal((await read('/inexistente')).status, 404);
  assert.equal((await read('/api/auth/me')).status, 400);
});

test('el inicio autónomo rechaza puertos inválidos y archivos TLS ausentes', async (t) => {
  const old = { ...process.env };
  t.after(() => {
    process.env = old;
  });
  process.env.pm_id = 'local';
  delete process.env.CMMC_TLS_CERT;
  delete process.env.CMMC_TLS_KEY;
  for (const port of ['0', '65536', 'abc', '1.5']) {
    process.env.PORT = port;
    await assert.rejects(import('../src/server.ts?port=' + port), /PORT/);
  }
  delete process.env.PORT;
  await assert.rejects(import('../src/server.ts?cert'), /CMMC_TLS_CERT/);
  process.env.CMMC_TLS_CERT = 'missing';
  await assert.rejects(import('../src/server.ts?key'), /CMMC_TLS_KEY/);
});
