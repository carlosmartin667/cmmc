import { request } from 'node:https';
import { isIP } from 'node:net';

function destination() {
  const { VERCEL_ENV, VERCEL_GIT_COMMIT_REF, CMMC_BRANCH, CMMC_BACKEND, CMMC_PROXY_SECRET, CMMC_PREVIEW_BYPASS } = process.env;
  if (!['dev', 'homo', 'main'].includes(CMMC_BRANCH) || VERCEL_GIT_COMMIT_REF !== CMMC_BRANCH ||
      VERCEL_ENV !== (CMMC_BRANCH === 'main' ? 'production' : 'preview') ||
      !CMMC_PROXY_SECRET || CMMC_PROXY_SECRET.length < 32 ||
      (CMMC_BRANCH !== 'main' && !CMMC_PREVIEW_BYPASS)) return null;
  if (!/^https:\/\/[a-z0-9-]+\.vercel\.app$/.test(CMMC_BACKEND)) return null;
  return new URL(CMMC_BACKEND);
}

export default function proxy(req, res) {
  res.setHeader('Cache-Control', 'private, no-store');
  const target = destination();
  const client = req.headers['x-vercel-forwarded-for'] || req.headers['x-real-ip'];
  if (!target || !isIP(client)) return res.writeHead(503).end();
  // La reescritura de Vercel conserva la ruta y la consulta de la solicitud original.
  const path = new URL(req.url, target);
  if (path.origin !== target.origin || !path.pathname.startsWith('/api/')) return res.writeHead(404).end();

  const headers = { 'x-cmmc-client-ip': client, 'x-cmmc-proxy': process.env.CMMC_PROXY_SECRET };
  for (const key of ['accept', 'authorization', 'content-type', 'origin', 'user-agent', 'x-cmmc-csrf']) {
    if (req.headers[key]) headers[key] = req.headers[key];
  }
  const refresh = req.headers.cookie?.split(';').map(value => value.trim())
    .find(value => value.startsWith('__Secure-CmmcRefresh='));
  if (refresh && path.pathname.startsWith('/api/auth/')) headers.cookie = refresh;
  if (process.env.CMMC_PREVIEW_BYPASS) headers['x-vercel-protection-bypass'] = process.env.CMMC_PREVIEW_BYPASS;

  const upstream = request(path, { method: req.method, headers, timeout: 15000 }, response => {
    for (const key of ['content-type', 'content-disposition', 'x-correlation-id', 'retry-after', 'www-authenticate']) {
      if (response.headers[key]) res.setHeader(key, response.headers[key]);
    }
    const cookies = response.headers['set-cookie']?.filter(value => value.startsWith('__Secure-CmmcRefresh='));
    if (cookies?.length) res.setHeader('Set-Cookie', cookies);
    res.writeHead(response.statusCode);
    response.on('error', () => res.destroy());
    response.pipe(res);
  });
  upstream.on('timeout', () => upstream.destroy());
  upstream.on('error', () => {
    if (!res.headersSent) res.writeHead(502).end();
    else res.destroy();
  });
  req.on('aborted', () => upstream.destroy());
  req.pipe(upstream);
}
