# Contribuir a CMMC

1. Prepara los perfiles locales y las herramientas fijadas para el repositorio. [Configuración](docs/SETUP.md)
2. Mantén los cambios dentro de la funcionalidad solicitada. Ubica cada cambio en el componente o capa que lo posee. [Arquitectura](docs/ARCHITECTURE.md)
3. Actualiza juntos `package.json` y `package-lock.json` si cambia una dependencia. Verifica la instalación con `npm ci`.
4. Ejecuta las validaciones del componente, la compilación y el flujo real en el entorno local. Registra el alcance y los resultados de las pruebas y de SonarQube. [CI](docs/CI-CD.md) · [SonarQube](docs/SONARQUBE.md)
5. Revisa el diff, actualiza la documentación y conserva las licencias del código de terceros. Deja los cambios locales y entrega un informe.

Mantén los archivos descargados, los resultados generados y la configuración privada fuera de Git. Conserva las suites existentes y ejecuta las pruebas auxiliares fuera del repositorio. [Instrucciones permanentes](AGENTS.md)

Solicita autorización expresa del mantenedor para cada operación de escritura en Git o GitHub, incluidos commits, ramas remotas, publicación y disparos manuales de workflows. [Reglas de Git y GitHub](AGENTS.md#git-y-github)
