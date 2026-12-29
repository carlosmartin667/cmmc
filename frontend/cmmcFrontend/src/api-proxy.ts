import type { Request, Response } from 'express';
import { request as httpsRequest } from 'node:https';

const api = new URL('https://localhost:7268');
const requestHeaders = [
  'accept', 'access-control-request-headers', 'access-control-request-method', 'authorization',
  'content-length', 'content-type', 'cookie', 'origin', 'user-agent', 'x-cmmc-csrf',
];
const responseHeaders = new Set([
  'content-disposition', 'content-encoding', 'content-length', 'content-type', 'location',
  'retry-after', 'set-cookie', 'vary', 'www-authenticate', 'x-correlation-id',
]);

export function proxyApi(request: Request, response: Response): void {
  response.set('Cache-Control', 'no-store');
  if (!request.secure) {
    response.status(400).json({ title: 'La API requiere HTTPS.' });
    return;
  }

  const headers = Object.fromEntries(requestHeaders.flatMap((name) => {
    const value = request.headers[name];
    return value === undefined ? [] : [[name, value]];
  }));
  const upstream = httpsRequest(api, {
    path: request.originalUrl,
    method: request.method,
    headers,
    rejectUnauthorized: true,
  }, (incoming) => {
    response.status(incoming.statusCode ?? 502);
    for (const [name, value] of Object.entries(incoming.headers)) {
      if (value !== undefined && (responseHeaders.has(name) || name.startsWith('access-control-'))) {
        response.setHeader(name, value);
      }
    }

    incoming.once('error', () => response.destroy());
    incoming.pipe(response);
  });

  upstream.setTimeout(15000, () => upstream.destroy());
  upstream.once('error', () => {
    if (response.destroyed) return;
    if (response.headersSent) {
      response.destroy();
    } else {
      response.status(502).json({ title: 'No se pudo contactar con la API local.' });
    }
  });
  request.once('error', () => upstream.destroy());
  response.once('close', () => {
    if (!response.writableFinished) upstream.destroy();
  });
  request.pipe(upstream);
}
