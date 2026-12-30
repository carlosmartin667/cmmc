import { setTimeout as wait } from "node:timers/promises";

const env = process.env;
const branch = env.GITHUB_REF_NAME;
const sha = env.GITHUB_SHA;
const repository = Number(env.REPOSITORY_ID);
const production = branch === "main";
const target = production ? "production" : "preview";

if (
  env.GITHUB_EVENT_NAME !== "push" ||
  env.DEPLOY_ENABLED !== "true" ||
  !["dev", "homo", "main"].includes(branch) ||
  !/^[a-f0-9]{40}$/.test(sha) ||
  !Number.isSafeInteger(repository) ||
  repository < 1
) {
  throw new Error("Evento o revisión incompatible.");
}
for (const key of [
  "VERCEL_FRONTEND_TOKEN",
  "VERCEL_BACKEND_TOKEN",
  "BACKEND_ID",
  "FRONTEND_ID",
  "BACKEND_ALIAS",
  "FRONTEND_ALIAS",
]) {
  if (!env[key]) throw new Error("Falta " + key);
}
if (!production && (!env.FRONTEND_BYPASS || !env.BACKEND_BYPASS)) {
  throw new Error("Falta el acceso de automatización de Preview.");
}

function host(value) {
  if (!/^[a-z0-9-]+\.vercel\.app$/.test(value))
    throw new Error("Destino de Vercel inválido");
  return "https://" + value;
}

async function vercel(project, path, body) {
  if (project !== env.BACKEND_ID && project !== env.FRONTEND_ID) {
    throw new Error("Proyecto fuera del alcance de Development");
  }
  const token = project === env.BACKEND_ID ? env.VERCEL_BACKEND_TOKEN : env.VERCEL_FRONTEND_TOKEN;
  const url = new URL(path, "https://api.vercel.com");
  const res = await fetch(url, {
    method: body ? "POST" : "GET",
    redirect: "error",
    signal: AbortSignal.timeout(30000),
    headers: {
      Authorization: "Bearer " + token,
      "Content-Type": "application/json",
    },
    body: body ? JSON.stringify(body) : undefined,
  });
  if (!res.ok) throw new Error("Vercel API HTTP " + res.status);
  return res.json();
}

async function deploy(name, project) {
  console.log("Compilando", name, sha);
  const build = await vercel(project, "/v13/deployments", {
    name,
    project,
    gitSource: { type: "github", repoId: repository, ref: branch, sha },
    // Los builds de la integración Git se omiten en el panel. Este proviene de Actions.
    projectSettings: { commandForIgnoringBuildStep: "exit 1" },
    ...(production
      ? { target: "production", autoAssignCustomDomains: false }
      : {}),
  });
  if (!/^dpl_[a-zA-Z0-9]+$/.test(build.id))
    throw new Error("Identificador de entrega inesperado");
  for (let i = 0; i < 120; i++) {
    const result = await vercel(project, "/v13/deployments/" + build.id);
    if (result.readyState === "READY") {
      if (
        result.projectId !== project ||
        result.meta?.githubCommitSha !== sha ||
        result.meta?.githubCommitRef !== branch ||
        (result.target ?? "preview") !== target
      ) {
        throw new Error("Proyecto, revisión o ambiente inesperado");
      }
      return { id: build.id, projectId: project, origin: host(result.url) };
    }
    if (["ERROR", "CANCELED"].includes(result.readyState))
      throw new Error(name + " " + result.readyState);
    await wait(8000);
  }
  throw new Error(name + " excedió el tiempo de espera");
}

async function check(origin, path, bypass, expected = 200) {
  const headers = bypass ? { "x-vercel-protection-bypass": bypass } : {};
  for (let attempt = 0; attempt < 4; attempt++) {
    const res = await fetch(origin + path, {
      headers,
      redirect: "manual",
      signal: AbortSignal.timeout(30000),
    });
    await res.body?.cancel();
    if (res.status === expected) return;
    if (res.status < 500 || attempt === 3)
      throw new Error(path + " HTTP " + res.status);
    await wait(3000);
  }
}

async function publish(deployment, alias) {
  if (production) {
    await vercel(
      deployment.projectId,
      "/v10/projects/" + deployment.projectId + "/promote/" + deployment.id,
      {},
    );
  } else {
    await vercel(deployment.projectId, "/v2/deployments/" + deployment.id + "/aliases", { alias });
  }
}

const apiOrigin = host(env.BACKEND_ALIAS);
const frontOrigin = host(env.FRONTEND_ALIAS);
if (apiOrigin === frontOrigin || env.BACKEND_ID === env.FRONTEND_ID)
  throw new Error("Dos proyectos independientes obligatorios.");
const api = await deploy("cmmc-backend", env.BACKEND_ID);
await check(api.origin, "/health/live", env.BACKEND_BYPASS);
await check(api.origin, "/health/ready", env.BACKEND_BYPASS);
if (branch === "dev") {
  await check(api.origin, "/swagger/index.html", env.BACKEND_BYPASS);
  await check(api.origin, "/openapi/v1.json", env.BACKEND_BYPASS);
}
const front = await deploy("cmmc-frontend", env.FRONTEND_ID);
await check(front.origin, "/ingresar", env.FRONTEND_BYPASS);
await check(front.origin, "/usuarios", env.FRONTEND_BYPASS);
await publish(api, env.BACKEND_ALIAS);
await check(apiOrigin, "/health/ready", env.BACKEND_BYPASS);
await check(front.origin, "/api/auth/me", env.FRONTEND_BYPASS, 401);
await publish(front, env.FRONTEND_ALIAS);
await check(frontOrigin, "/ingresar", env.FRONTEND_BYPASS);
await check(frontOrigin, "/api/auth/me", env.FRONTEND_BYPASS, 401);
console.log("Verificación HTTPS correcta", frontOrigin, apiOrigin);
