import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const mode = process.argv[2];
const project = fileURLToPath(new URL('../', import.meta.url));
const tls = join(homedir(), 'CMMC-local', 'tls');
const certificate = process.env.CMMC_TLS_CERT || join(tls, 'localhost.pem');
const key = process.env.CMMC_TLS_KEY || join(tls, 'localhost.key');
const authority = process.env.CMMC_API_CA || certificate;

if (![certificate, key, authority].every(existsSync)) {
  console.error('Faltan los archivos TLS locales. Consultá docs/SETUP.md.');
  process.exit(1);
}

const commands = {
  angular: ['node_modules/@angular/cli/bin/ng.js', 'serve', '--ssl-cert', certificate, '--ssl-key', key],
  express: ['dist/cmmcFrontend/server/server.mjs'],
};
const command = commands[mode];
if (!command) {
  console.error('Elegí el servidor local angular o express.');
  process.exit(1);
}

const server = spawn(process.execPath, [...command, ...process.argv.slice(3)], {
  cwd: project,
  env: {
    ...process.env,
    CMMC_TLS_CERT: certificate,
    CMMC_TLS_KEY: key,
    NODE_EXTRA_CA_CERTS: authority,
  },
  stdio: 'inherit',
});
server.on('exit', (code, signal) => {
  process.exitCode = code ?? (signal === 'SIGINT' ? 130 : 1);
});
server.on('error', () => {
  console.error('No se pudo iniciar el servidor local de CMMC.');
  process.exitCode = 1;
});
