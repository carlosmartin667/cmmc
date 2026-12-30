import { execFileSync } from 'node:child_process';

const args = ['node_modules/@angular/cli/bin/ng.js', 'build'];
if (process.env.VERCEL_GIT_COMMIT_REF === 'dev') {
  const origin = process.env.CMMC_BACKEND;
  if (!/^https:\/\/[a-z0-9-]+\.vercel\.app$/.test(origin)) {
    throw new Error('Falta el origen HTTPS de la documentación de Development.');
  }
  args.push('--define', 'CMMC_DOCS_ORIGIN=' + JSON.stringify(origin));
}
execFileSync(process.execPath, args, { stdio: 'inherit' });
