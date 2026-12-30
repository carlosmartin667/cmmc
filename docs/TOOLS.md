# Herramientas y auditoría del entorno

En Development se usaron los conectores de Neon, Vercel y GitHub, Browser y Computer Use, PowerShell, DPAPI de Windows, Git, Docker, Npgsql, EF, Angular CLI, Vitest, el runner de Node, xUnit y los analizadores instalados. SonarScanner y la API HTTP del servidor local aportaron las mediciones actuales. La automatización usa la API REST de Vercel desde Node.


## Preparación para Vercel y Neon

Se verificaron SDK .NET 11.0.101 con roll-forward de parche, EF Core 11.0.1, Npgsql 11.0.0, Angular 22.3.2, Node 26.13.1, npm 12.2.3 y Docker 29.10.1. El manifiesto fija dotnet-ef 11.0.0 y la herramienta avisa de la diferencia de parche. Se conservaron las herramientas instaladas.

Se usaron Vercel MCP para proyectos y variables públicas, la consola de Neon para los proyectos, GitHub en lectura y SonarScanner con SonarQube local. La API de Vercel evita instalar la CLI en el runner. El equipo no tenía Vercel CLI, Neon CLI ni psql local. Las pruebas usaron psql dentro de PostgreSQL en Docker. [Operación](DEPLOYMENT.md)

El inventario conserva los usos históricos de cada etapa. El trabajo actual usa Git local y GitHub en modo de solo lectura. Los commits, las publicaciones y los disparos manuales de workflows requieren autorización expresa para la tarea. [Reglas de Git y GitHub](../AGENTS.md#git-y-github)

## Etapa 6

- La skill ASP.NET Core y Microsoft Learn guiaron Identity, JWT Bearer, OpenAPI y EF Core. La documentación de Angular y OWASP aportó las referencias de SSR, interceptores y prevención CSRF. OpenAI Developers se consultó para la configuración MCP. [Docs MCP](https://developers.openai.com/learn/docs-mcp)
- SQL Server, `sqlcmd` y `dotnet ef` verificaron el backup, la migración, los metadatos y la conectividad. PowerShell conservó la credencial inicial y la firma fuera de Git.
- Browser mediante Chrome y Computer Use confirmaron la redirección del área privada y la pantalla de ingreso. Vitest y las solicitudes HTTP aisladas ejercitaron las rutas de la aplicación.
- SonarScanner CLI, SonarScanner para .NET y SonarQube MCP midieron y verificaron cada proyecto. Git y GitHub Actions se utilizaron para la publicación y la verificación. [SonarQube](SONARQUBE.md) · [CI](CI-CD.md)

## Recuperación de SQL Server 2025

- Microsoft Learn y el medio oficial de SQL Server confirmaron la ruta de cambio de Enterprise Evaluation a Enterprise Developer. PowerShell verificó la firma de Microsoft y el Visor de eventos registró el error de vencimiento.
- PowerShell y Robocopy generaron el respaldo en frío. Se verificaron los tamaños y los SHA-256 antes de abrir el asistente. Computer Use comprobó la edición seleccionada en la ventana de Setup elevada. [Base de datos](DATABASE.md)
- Vitest y `dotnet-coverage` generaron cobertura auxiliar fuera del repositorio. SonarScanner la importó y SonarQube MCP confirmó ambos Quality Gates. [Métricas](SONARQUBE.md)

## Uso en la segunda etapa

| Herramienta autorizada | Uso comprobado |
|---|---|
| OpenAI Developers | Consulta de capacidades de Codex y MCP a través de la documentación oficial y la búsqueda WebMCP del sitio |
| Browser | Panel, estado con API activa y detenida, navegación por teclado, tema, dimensiones responsive y solicitud real desde Swagger |
| Computer Use | Navegación a la pantalla de estado en la ventana nativa de Chrome y comprobación de sus indicadores |
| SonarQube MCP | Consulta autenticada del servidor, los proyectos, el Quality Gate y los resultados |
| SonarScanner CLI 8.5.0.16571 y para .NET 11.3.0 | Programas de análisis para Angular y C# |
| GitHub y Git | Consulta del remoto y de workflows, y operaciones históricas de la segunda etapa |
| Skills y herramientas nativas | ASP.NET Core, Computer Use, documentación de OpenAI, terminal, edición, compilación y validación |
| SQL Server, `sqlcmd`, SSMS y `dotnet-ef` | Inventario del motor, comprobación de permisos de arranque y verificación del contexto SQL Server |

Las solicitudes de documentación de OpenAI se limitaron a términos públicos. SonarScanner envió el código de análisis al servicio local autorizado. CodeRabbit y Expo quedaron fuera del flujo. El escáner CLI se ejecutó fuera del repositorio después de identificar avisos en las dependencias del wrapper npm. [SonarQube](SONARQUBE.md) · [Dependencias](DEPENDENCIES.md)

## Inventario de la configuración inicial

Inventario observado el 5 de diciembre de 2026 en Codex de escritorio para Windows. La lista de herramientas de la sesión, el archivo global de Codex y la caché local de plugins son fuentes distintas. Una copia en caché confirma que hay archivos locales. El estado de conexión se comprobó para GitHub, dentro del alcance de CMMC.

## Herramientas nativas, servicios y herramientas del proyecto

| Herramienta | Tipo | Proveedor | Versión | Ámbito | Finalidad | Estado | Utilizada en esta tarea |
|---|---|---|---|---|---|---|---|
| Terminal y seguimiento de procesos de Codex | Nativa | OpenAI | Sesión administrada | Chat y workspace | Ejecutar PowerShell y consultar procesos en curso | Disponible | Sí, inspección, compilación y pruebas |
| Edición por parches | Nativa | OpenAI | Sesión administrada | Workspace | Aplicar cambios en archivos versionables | Disponible | Sí |
| Búsqueda web | Nativa | OpenAI | Servicio administrado | Web pública | Consultar documentación y metadatos públicos | Disponible | Sí, Microsoft Learn, Angular, NuGet y repositorios públicos |
| Hora de la sesión | Nativa | OpenAI | Servicio administrado | Chat | Controlar tiempos de validación | Disponible | Sí |
| Coordinación de agentes y subagentes | Nativa | OpenAI | Sesión administrada | Chat | Delegar y coordinar trabajo | Capacidad expuesta | No. Trabajó el agente principal |
| Browser, Computer Use e ImageGen | Nativas e integraciones oficiales | OpenAI | Sesión administrada | Chat | Automatización visual y generación de imágenes | Capacidad expuesta | No |
| Codex Desktop / Codex CLI | Aplicación y terminal oficiales | OpenAI | CLI local 0.174.0-alpha.17 | Equipo y chat | Ejecutar el entorno de trabajo | Desktop activo, CLI detectable | Sí. CLI solo para consultar su versión |
| Codex App Tools | Plugin oficial de escritorio | OpenAI | 26.1201.41126 | Chat | Registrar el avance | Habilitado | Sí, resumen de trabajo |
| Conector GitHub | Plugin y MCP gestionado | GitHub y OpenAI | Caché remota 0.1.13-77c10e110b37; distribución curada local 1dc19589 | Cuenta y repositorio | Consultar repositorio, identidad y permisos | Conexión comprobada en el inventario | Solo lectura en el trabajo habitual |
| Plugin Management | Conector oficial | OpenAI | 0.1.0 en caché | Chat y conexiones | Consultar política y permisos de apps | Disponible | Sí, lectura de permisos de GitHub |
| PowerShell y utilidades de Windows | Terminal | Microsoft | 7.7.0 | Equipo | Inspección, JSON, procesos, solicitudes HTTP y certificado temporal | Disponible | Sí |
| Git para Windows | Terminal de terceros | Git for Windows | 2.56.0.windows.4 | Repositorio | Consultar estado, comparar cambios y leer historial | Instalado | Sí |
| Git Credential Manager | Autenticación local | Git Credential Manager | 2.9.1 | Usuario y Git | Autenticar Git por HTTPS | Helper configurado para Git | Sí |
| GitHub CLI | Terminal de terceros | GitHub | 2.100.0 | Equipo | Diagnóstico del cliente GitHub | Instalado. Sin sesión de `gh` detectada | Solo versión y estado de autenticación |
| ripgrep | Terminal de terceros | Proyecto ripgrep | 15.2.0 | Workspace | Inventario y búsquedas por nombres o patrones | Instalado | Sí |
| curl con Schannel | Terminal de terceros | curl y Microsoft | 8.23.0 | Localhost | Comprobar TLS con el certificado público temporal | Instalado | Sí |
| Node.js y npm | Runtime y gestor | OpenJS Foundation, npm | 26.13.1 y 12.2.3 | Frontend | Instalar el lockfile, ejecutar Angular y Express | Instalados | Sí |
| SDK .NET y NuGet | SDK y gestor oficiales | Microsoft | SDK 11.0.100, runtime ASP.NET Core 11.0.0 | Backend | Restaurar, compilar, inventariar y ejecutar | Instalados | Sí |
| Angular CLI y Vitest | Herramientas del proyecto | Angular y Vitest | 22.3.0 y 5.1.2 | Frontend | Compilar, servir y ejecutar pruebas | Resueltas por npm | Sí |
| ASP.NET Core, OpenAPI y Swagger UI | Runtime y dependencias del proyecto | Microsoft y Swashbuckle | 11.0.0, OpenAPI 3.2, middleware Swagger UI 11.0.1 | Backend | Servir la API y su documentación | Verificados en localhost | Sí |
| Express | Dependencia del proyecto | Proyecto Express | 5.3.0 | Frontend | Servir el build de Angular | Verificado en localhost | Sí |
| Tabler | Template del proyecto | The Tabler Authors | 1.8.1, revisión `be1af0416` | Copia de referencia | Recursos visuales, fuentes y licencias | Copia presente, integración pendiente en el inventario inicial | Inspección de la copia |
| Visual Studio Code | Editor | Microsoft | 1.149.0 | Equipo | Editar y depurar | Instalado | CLI para consultar versión y extensiones |
| Visual Studio Community 2026 | IDE | Microsoft | 18.13.12412.241 | Equipo | Ejecutar y depurar .NET | Instalado | Solo consulta de inventario |
| Lanzador Python `py` | Terminal | Python Software Foundation | Intérprete sin verificar | Equipo | Detectar si hay un intérprete | Lanzador visible. `py -3` no encontró un intérprete | Solo comprobación de disponibilidad |

## Plugins y MCP

| Herramienta | Tipo | Proveedor | Versión | Ámbito | Finalidad | Estado | Utilizada en esta tarea |
|---|---|---|---|---|---|---|---|
| Browser, Chrome, Computer Use y Unified Computer Use | Plugins incluidos | OpenAI | 26.1201.41126 en caché | Global | Operar navegadores y aplicaciones | Habilitados en el archivo global | No |
| Visualize | Plugin oficial | OpenAI | 1.0.130 incluido, 1.0.109 en caché remota | Global y catálogo | Visualizaciones | Habilitado en el archivo global | No |
| Documents, Spreadsheets, Presentations, PDF y Template Creator | Plugins oficiales | OpenAI | 26.1205.10035 en caché | Global | Trabajo con archivos y plantillas | Habilitados en el archivo global | No |
| OpenAI Developers, Codex Security | Plugins curados | OpenAI | Revisión local 1dc19589 | Global | Documentación y análisis de código, según el plugin | Habilitados en el archivo global | No |
| Expo y CodeRabbit | Plugins de terceros | Expo y CodeRabbit | Revisión local 1dc19589 | Global | Desarrollo móvil y revisión de código | Habilitados en el archivo global | No |
| Gmail, Calendar, Contacts y Drive | Conectores gestionados | Google y OpenAI | Cachés remotas 0.1.10, 1.2.7, 1.0.0 y 0.1.28 | Catálogo y sesión | Correo, agenda, contactos y archivos | Gmail habilitado en el archivo global. Herramientas de todos visibles en la sesión | No |
| Outlook Email | Conector gestionado | Microsoft y OpenAI | 0.1.8 en caché | Catálogo y sesión | Correo | Herramientas visibles | No |
| Canva, Gamma, iLovePDF | Conectores de terceros | Canva, Gamma, iLovePDF y OpenAI | Cachés 17.0.4, 8.0.0 y 1.0.2 | Catálogo y sesión | Diseño, presentaciones y PDF | Herramientas visibles | No |
| LinkedIn e iScanner | Conectores de terceros | LinkedIn, iScanner y OpenAI | Versión efectiva sin verificar | Catálogo y sesión | Búsqueda de perfiles y escaneo | Herramientas visibles | No |
| Pages y Spaces, Sites, Data, Pets | Herramientas oficiales gestionadas | OpenAI | Cachés 0.1.26, 1.1.7, 1.2.3-winfix.1 y 0.1.6 | Catálogo y sesión | Contenido, sitios, análisis y acompañantes | Herramientas visibles | No |
| Artifact Session y Document Control | MCP oficiales | OpenAI | Versión efectiva sin verificar | Sesión | Edición de artefactos y documentos | Herramientas visibles | No |
| Search Service y servicios especializados de ayuda y seguridad | Servicios gestionados | OpenAI | Versión efectiva sin verificar | Sesión | Búsqueda y funciones especializadas | Herramientas visibles | No. Se usó la búsqueda web nativa |
| `node_repl` | Servidor MCP por comando | OpenAI | Versión efectiva sin verificar | Global y sesión | REPL JavaScript persistente | Declarado en `config.toml` y expuesto en la sesión | No |
| `sonarqube` | Servidor MCP por comando | Sonar | Versión efectiva sin verificar | Configuración global | Integración de análisis de código | Declarado en `config.toml`. Ejecución y conexión sin verificar | No |

GitHub fue el único conector de terceros consultado. Plugin Management reportó que GitHub hereda la política de permisos de la cuenta para acciones de bajo riesgo. La consulta no devolvió scopes OAuth registrados. El acceso de lectura se comprobó con el conector y la publicación se comprobó por HTTPS con Git.

## Extensiones de Visual Studio Code

Inventario de la CLI para el perfil local que respondió. La extensión `angular.ng-template` figura también en las recomendaciones de Angular. Tabler recomienda `astro-build.astro-vscode` en su propia configuración y la CLI consultada no la listó. El estado de activación en perfiles remotos, contenedores o WSL queda sin verificar.

| Herramienta | Tipo | Proveedor | Versión | Ámbito | Finalidad | Estado | Utilizada en esta tarea |
|---|---|---|---|---|---|---|---|
| `angular.ng-template` | Extensión | Angular | 22.2.0 | VS Code local, recomendación del frontend | Angular Language Service | Instalada | No |
| `christian-kohler.npm-intellisense`, `christian-kohler.path-intellisense` | Extensiones | Christian Kohler | 1.4.5, 2.10.0 | VS Code local | Completar paquetes y rutas | Instaladas | No |
| `davidanson.vscode-markdownlint` | Extensión | David Anson | 0.63.1 | VS Code local | Revisar Markdown | Instalada | No |
| `dsznajder.es7-react-js-snippets` | Extensión | dsznajder | 4.4.3 | VS Code local | Snippets JavaScript y React | Instalada | No |
| `eamodio.gitlens`, `github.vscode-pull-request-github` | Extensiones | GitKraken y GitHub | 19.7.0, 0.184.0 | VS Code local | Git y pull requests | Instaladas | No |
| `esbenp.prettier-vscode`, `johnpapa.angular2` | Extensiones | Prettier y John Papa | 12.4.0, 22.0.0 | VS Code local | Formato y snippets Angular | Instaladas | No |
| `killer.lsp-theme`, `pkief.material-icon-theme` | Extensiones | killer y Material Icon Theme | 1.0.1, 5.41.0 | VS Code local | Apariencia e iconos | Instaladas | No |
| `lintangwisesa.arduino`, `moozzyk.arduino`, `ronaldosena.arduino-snippets` | Extensiones | Publicadores de Arduino de VS Code | 0.3.4, 0.0.4, 1.0.2 | VS Code local | Arduino y snippets | Instaladas | No |
| `ms-azuretools.vscode-azure-github-copilot`, `vscode-azure-mcp-server`, `vscode-azureresourcegroups` | Extensiones | Microsoft, `ms-azuretools` | 1.0.256, 4.0.13, 0.13.3 | VS Code local | Azure, MCP y recursos | Instaladas. Sesiones y credenciales de Azure sin verificar | No |
| `ms-azuretools.vscode-containers`, `vscode-docker` | Extensiones | Microsoft, `ms-azuretools` | 2.5.3, 2.0.0 | VS Code local | Contenedores y Docker | Instaladas | No |
| `ms-ceintl.vscode-language-pack-es` | Extensión | Microsoft | 1.148.2026120321 | VS Code local | Interfaz en español | Instalada | No |
| `ms-dotnettools.csdevkit`, `csharp`, `vscode-dotnet-runtime` | Extensiones | Microsoft, `ms-dotnettools` | 11.12.6, 11.11.56, 3.2.0 | VS Code local | C# y runtimes .NET | Instaladas | No |
| `ms-vscode-remote.remote-containers`, `remote-wsl` | Extensiones | Microsoft, `ms-vscode-remote` | 0.486.0, 1.104.7 | VS Code local | Contenedores y WSL | Instaladas | No |
| `ms-windows-ai-studio.windows-ai-studio`, `msjsdiag.vscode-react-native` | Extensiones | Microsoft | 1.6.23, 1.13.0 | VS Code local | IA en Windows y React Native | Instaladas | No |
| `openai.chatgpt`, `openai.codex-audio` | Extensiones oficiales | OpenAI | 26.1201.41126, ambas | VS Code local | Integración de Codex y audio | Instaladas | No. Se usó Codex Desktop |
| `redhat.vscode-xml` | Extensión | Red Hat | 0.29.3 | VS Code local | Edición XML | Instalada | No |
| `streetsidesoftware.code-spell-checker-spanish`, `code-spell-checker` | Extensiones | Street Side Software | 3.0.2, 4.10.0 | VS Code local | Ortografía | Instaladas | No |
| `thekalinga.bootstrap4-vscode` | Extensión | The Kalinga | 6.1.0 | VS Code local | Snippets Bootstrap 4 | Instalada | No |
| `xabikos.javascriptsnippets`, `xabikos.reactsnippets` | Extensiones | xabikos | 1.8.0, 2.4.0 | VS Code local | Snippets JavaScript y React | Instaladas | No |

## Skills

| Herramienta | Tipo | Proveedor | Versión | Ámbito | Finalidad | Estado | Utilizada en esta tarea |
|---|---|---|---|---|---|---|---|
| `aspnet-core` | Skill local | Catálogo local de Codex | Sin versión declarada | Usuario | Guiar la revisión de la API y su pipeline | Archivo leído | Sí |
| `plugin-management` | Skill oficial | OpenAI | 0.1.0 | Catálogo remoto | Inspeccionar la conexión de GitHub | Archivo leído | Sí |
| `archify`, `pdf`, `microsoft-foundry`, `deploy-model`, `capacity`, `customize`, `preset`, `finetuning` | Skills locales | Catálogo local de Codex | Sin versión verificada | Usuario | Diagramas, PDF y Azure AI | Archivos detectados | No |
| `imagegen`, `openai-docs`, `skill-creator`, `skill-installer`, `create-statusline`, `review-agent` | Skills de sistema | OpenAI | Versión efectiva sin verificar | Usuario | Generación visual, documentación, gestión de skills y revisión | Archivos detectados. Las dos últimas se observaron en disco | No |
| `desktop-review`, `computer-use`, `visualize` | Skills oficiales | OpenAI | Según sus plugins | Catálogo de sesión | Revisión de escritorio, operación visual y visualizaciones | Listadas | No |
| `documents`, `pdf`, `Presentations`, `Spreadsheets`, `excel-live-control`, `template-creator` | Skills oficiales | OpenAI | 26.1205.10035, según plugin | Catálogo de sesión | Documentos y artefactos | Listadas | No |
| Familias Ads Manager, Canva, Gamma, iLovePDF, Data, Drive, Pages, Sites y Work Pets | Skills de plugins | OpenAI y proveedores de las apps | Según la tabla de plugins | Catálogo de sesión | Flujos de las apps respectivas | Listadas | No |
| Skills incluidas en Tabler | Archivos de terceros versionados | The Tabler Authors | Revisión `be1af0416` | Copia de referencia | Desarrollo y mantenimiento de Tabler | 20 guías en `.agents/skills/` y dos en `skills/` dentro de Tabler | No |

Skills de las familias expuestas en el catálogo de esta sesión.

- **Ads Manager** `ads-manager-account-admin`, `ads-manager-ad-creation`, `ads-manager-business-agent-setup`, `ads-manager-delivery-recovery`, `ads-manager-entity-management`, `ads-manager-feed-setup`, `ads-manager-help`, `ads-manager-insights`, `ads-manager-onboarding`, `ads-manager-review`, `ads-manager-setup`, `ads-manager-starter-campaign`, `ads-manager-start-agent`, `draft-business-agent`.
- **Canva** `canva-agent-guide`, `canva-autofill`, `canva-brand-check`, `canva-bulk-create`, `canva-cli`, `canva-create-flyer`, `canva-design-feedback`, `canva-edit-design`, `canva-implement-feedback`, `canva-instagram-post`, `canva-product-ad`, `canva-resize-for-social-media`, `canva-social-media-campaign`, `canva-thumbnail-maker`.
- **Gamma e iLovePDF** `revise-deck`, `setup`, `ilovepdf-compress-pdf`, `ilovepdf-image-to-pdf`, `ilovepdf-merge-pdf`, `ilovepdf-office-to-pdf`, `ilovepdf-pagenumber`, `ilovepdf-pdf-ocr`, `ilovepdf-pdf-to-jpg`, `ilovepdf-split-pdf`, `ilovepdf-watermark`.
- **Data** `analyze-data-quality`, `answers-follow-up`, `build-dashboard`, `build-report`, `customize-data-plugin`, `design-kpis`, `index`, `jupyter-notebooks`, `kpi-reporting`, `market-sizing`, `metric-diagnostics`, `onboarding`, `product-business-analysis`, `publish-artifact-to-sites`, `validate-data`, `visualize-data`.
- **Drive, Pages, Sites y Pets** `google-docs`, `google-drive`, `google-drive-comments`, `google-sheets`, `google-slides`, `maintain-space`, `manage-schedules`, `organize-space`, `write-page`, `sites`, `sites-remix`, `create-pet`, `pets`, `update-pet`.

## Configuración, hooks y automatizaciones

- **CMMC.** Durante el inventario inicial, la raíz carecía de archivos `AGENTS.md`, `AGENTS.override.md`, `config.toml`, `.mcp.json` y de directorios propios `.agents/`, `.codex/`, `.vscode/` o `.github/`. Las instrucciones de CMMC se incorporaron en esta preparación. [Reglas del proyecto](../AGENTS.md)
- **Angular.** `frontend/cmmcFrontend/.vscode/` contiene recomendaciones, tareas npm y perfiles de depuración. La auditoría consultó esos archivos como configuración del proyecto y realizó las pruebas con CLI.
- **Tabler.** Incluye configuración de editores, agentes y workflows upstream dentro de su subdirectorio. GitHub Actions busca workflows en `.github/workflows/` de la raíz del repositorio. [Workflows de Tabler](../frontend/template/tabler/.github/workflows)
- **Codex global.** `~/.codex/AGENTS.md` está vacío. De `~/.codex/config.toml` se inspeccionaron las secciones, los estados de plugins y los nombres de servidores MCP. Hay una entrada global `notify`. Su ejecución no se verificó. No se observó `hooks.json` ni un directorio local `automations/` en las rutas consultadas. La configuración remota de automatizaciones y políticas administrativas queda sin verificar.
- **Git.** `core.hooksPath` usa la ruta predeterminada. `.git/hooks/` contenía solo ejemplos `.sample`. Los dos historiales internos iniciales quedaron en `.git/nested-repositories/` como copias locales.
- **VS Code global.** El `mcp.json` de usuario está vacío. El `settings.json` de usuario contiene claves de Git, GitHub y Angular. El inventario de extensiones se obtuvo aunque la CLI reportó una restricción al escribir su log global. Las sesiones remotas y las conexiones de extensiones quedan sin verificar.
- **Aplicaciones gestionadas.** La sesión expone conectores adicionales. La visibilidad de una herramienta se comprobó mediante su catálogo. La autenticación, los scopes y la actividad de las demás cuentas se dejaron sin verificar.

## Acceso, servicios externos y costos

| Herramienta o servicio | Acceso a código y permisos | Información enviada | Credenciales | Costos posibles | Indispensable para CMMC |
|---|---|---|---|---|---|
| Codex, terminal y edición | Lectura del workspace y escritura controlada. Git y operaciones de red usaron el mecanismo de autorización del entorno | El servicio de Codex procesa la solicitud, los archivos o fragmentos usados en el chat y resultados de herramientas | Sesión de Codex | Según el plan y los límites de la cuenta | Herramientas de asistencia opcionales |
| Búsqueda web y resumen de Codex | Acceso a documentación pública y al estado del chat | Términos de búsqueda, URLs públicas y etiquetas de avance | Sesión de Codex | Según el plan | Opcionales |
| Git por HTTPS y GitHub | Lectura habitual. Las escrituras requieren autorización por operación | Estado, metadatos e historial del repositorio | Git Credential Manager para operaciones HTTPS que requieran autenticación | Según servicios y plan de GitHub | Local para revisión de cambios. La consulta remota es opcional |
| Conector GitHub y Plugin Management | Consultas de metadatos, identidad y permisos | Identificador del repositorio y consultas de permisos a los servicios conectados | Conexión gestionada | Según el plan aplicable | Opcionales |
| npm y NuGet.org | Leen manifiestos y escriben dependencias y cachés locales. npm ejecuta únicamente scripts permitidos por su política | Solicitudes de paquetes y metadatos de dependencias para las consultas de auditoría. Los registros públicos identificados fueron `registry.npmjs.org` y `api.nuget.org` | Las fuentes públicas utilizadas no exigieron credenciales adicionales en esta tarea | Posibles costos de fuentes privadas o servicios contratados por separado | Sí, para preparar dependencias en un entorno nuevo |
| Angular, Express, ASP.NET Core, clientes HTTP y certificado de prueba | Leen código o artefactos y generan salidas ignoradas. Las comprobaciones se hicieron contra localhost | Consultas HTTP y TLS locales, además del acceso a registros descrito para los gestores de paquetes | Certificado temporal con clave privada fuera del repositorio para la prueba HTTPS | Sin cargos de servicio observados para la ejecución local | Sí para compilar y ejecutar. Clientes de prueba intercambiables |
| Editores, extensiones, otros MCP y servicios gestionados | Los permisos dependen de la herramienta y la conexión. Solo se comprobó el inventario de las herramientas ajenas al flujo | Durante esta tarea solo se ejecutaron consultas locales de versiones y configuración para este grupo | Sin verificar para cada integración | Dependen de proveedor y plan | Opcionales |

La comprobación desactivó la telemetría de la CLI de .NET y Angular mediante variables de entorno por proceso. Se conservaron las configuraciones globales. No se instalaron ni habilitaron extensiones, plugins, servidores MCP o herramientas adicionales durante la tarea.
