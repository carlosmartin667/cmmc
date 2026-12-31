import { test } from 'node:test';
import assert from 'node:assert/strict';
import https from 'node:https';
import { syncBuiltinESMExports } from 'node:module';
import { PassThrough, Readable } from 'node:stream';
import { once } from 'node:events';
import { readFileSync } from 'node:fs';
import proxy from '../api/proxy.mjs';
let sent;
const valid = {
  VERCEL_GIT_COMMIT_REF: 'dev',
  CMMC_BRANCH: 'dev',
  VERCEL_ENV: 'preview',
  CMMC_BACKEND: 'https://test.vercel.app',
  CMMC_PROXY_SECRET: 'x'.repeat(36),
  CMMC_PREVIEW_BYPASS: 'test',
};
async function run(vars = {}, url = '/api/auth/login', failure = false) {
  Object.assign(process.env, valid, vars);
  const req = Readable.from(['body']);
  req.url = url;
  req.method = 'POST';
  req.headers = {
    'x-real-ip': '127.0.0.1',
    origin: 'https://test.example',
    authorization: 'Bearer test',
    cookie: '__Secure-CmmcRefresh=unit; other=dummy',
    'x-cmmc-proxy': 'spoof',
  };
  const res = new PassThrough();
  res.resume();
  res.headers = {};
  res.setHeader = (k, v) => (res.headers[k] = v);
  res.writeHead = (code) => {
    res.status = code;
    res.headersSent = true;
    return res;
  };
  https.request = (uri, options, cb) => {
    sent = { uri, options };
    const stream = new PassThrough();
    stream.resume();
    stream.once('finish', () => {
      if (failure) {
        stream.emit('error', new Error());
        return;
      }
      const incoming = Readable.from(['result']);
      incoming.statusCode = 200;
      incoming.headers = {
        'set-cookie': ['__Secure-CmmcRefresh=unit2; Secure', 'other=0'],
        'content-type': 'application/json',
      };
      cb(incoming);
    });
    return stream;
  };
  syncBuiltinESMExports();
  const finish = once(res, 'finish');
  proxy(req, res);
  await finish;
  return res;
}
test('Vercel dirige las rutas anidadas al proxy y conserva la consulta', async () => {
  const config = JSON.parse(readFileSync(new URL('../vercel.json', import.meta.url), 'utf8'));
  assert.deepEqual(config.rewrites[0], { source: '/api/:path*', destination: '/api/proxy' });
  for (const path of ['/api/auth/me', '/api/users/123/sessions?offset=10&limit=5']) {
    await run({}, path);
    assert.equal(sent.uri.href, valid.CMMC_BACKEND + path);
  }
});
test('preview y cookies', async () => {
  const r = await run();
  assert.equal(r.status, 200);
  assert.equal(sent.options.headers.cookie, '__Secure-CmmcRefresh=unit');
  assert.equal(sent.options.headers['x-cmmc-proxy'], valid.CMMC_PROXY_SECRET);
  assert.equal(sent.options.headers.authorization, 'Bearer test');
  assert.equal(sent.options.headers['x-vercel-protection-bypass'], 'test');
  assert.equal(r.headers['Set-Cookie'].length, 1);
});
test('aislamiento', async () => {
  for (const vars of [
    { CMMC_BRANCH: 'pr' },
    { VERCEL_GIT_COMMIT_REF: 'homo' },
    { VERCEL_ENV: 'production' },
    { CMMC_PREVIEW_BYPASS: '' },
    { CMMC_PROXY_SECRET: '' },
    { CMMC_BACKEND: 'http://a.vercel.app' },
    { CMMC_BACKEND: 'https://test.vercel.app.example' },
  ])
    assert.equal((await run(vars)).status, 503);
});
test('sin reenvío fuera de API', async () => {
  assert.equal((await run({}, '//evil.invalid/api/')).status, 404);
  assert.equal((await run({}, '/api/../')).status, 404);
});
test('fallo de transporte', async () =>
  assert.equal((await run({}, '/api/auth/login', true)).status, 502));
test('producción', async () => {
  let r = await run(
    { CMMC_BRANCH: 'main', VERCEL_GIT_COMMIT_REF: 'main', VERCEL_ENV: 'production' },
    '/api/users',
  );
  assert.equal(r.status, 200);
  assert.equal(sent.options.headers.cookie, undefined);
});
import { proxyApi } from '../src/api-proxy.ts';
import { EventEmitter } from 'node:events';
function local(secure = true) {
  const req = Object.assign(new EventEmitter(), {
    secure,
    method: 'POST',
    originalUrl: '/api/auth/login',
    headers: { authorization: 'test', 'x-unknown': 'ignored' },
    pipe(o) {
      this.dest = o;
    },
  });
  const res = Object.assign(new EventEmitter(), {
    set() {},
    status(k) {
      this.code = k;
      return this;
    },
    json(v) {
      this.body = v;
    },
    setHeader(k, v) {
      this[k] = v;
    },
    destroy() {
      this.destroyed = true;
    },
  });
  const stream = Object.assign(new EventEmitter(), {
    setTimeout(t, cb) {
      this.timeout = cb;
    },
    destroy() {
      this.closed = true;
    },
  });
  https.request = (url, opt, cb) => {
    stream.cb = cb;
    stream.opt = opt;
    return stream;
  };
  syncBuiltinESMExports();
  proxyApi(req, res);
  return { req, res, stream };
}
test('local exige tls', () => assert.equal(local(false).res.code, 400));
test('local respuesta', () => {
  for (const code of [undefined, 200]) {
    const { req, res, stream } = local();
    assert.ok(stream.opt.rejectUnauthorized);
    assert.equal(req.dest, stream);
    assert.deepEqual(stream.opt.headers, { authorization: 'test' });
    const i = Object.assign(new EventEmitter(), {
      headers: {
        'set-cookie': 'test',
        'access-control-test': 'ok',
        'x-no': 'no',
        'content-length': undefined,
      },
      statusCode: code,
      pipe(r) {
        assert.equal(r, res);
      },
    });
    stream.cb(i);
    assert.equal(res.code, code ?? 502);
    assert.equal(res['set-cookie'], 'test');
    assert.equal(res['access-control-test'], 'ok');
    assert.equal(res['x-no'], undefined);
    i.emit('error');
    assert.ok(res.destroyed);
  }
});
test('local errores', () => {
  for (const state of ['headersSent', 'destroyed', 'normal']) {
    const { res, stream } = local();
    res[state] = true;
    stream.emit('error');
    if (state === 'normal') assert.equal(res.code, 502);
    else assert.ok(res.destroyed);
  }
});
test('local cortes', () => {
  for (const mode of ['error', 'timeout', 'close', 'done']) {
    const { req, res, stream } = local();
    if (mode === 'error') req.emit('error');
    else if (mode === 'timeout') stream.timeout();
    else {
      res.writableFinished = mode === 'done';
      res.emit('close');
    }
    assert.equal(!!stream.closed, mode !== 'done');
  }
});
