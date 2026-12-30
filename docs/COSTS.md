# Presupuesto gratuito

Solo se admiten recursos sin tarjeta, facturación adicional ni pruebas de pago. Revisar Usage y las condiciones del plan antes de cada promoción. Si cambia una cuota o el uso deja de ser elegible, detener la parte afectada.

| Servicio | Límites de referencia al revisar |
|---|---|
| [Neon Free](https://neon.com/pricing) | Hasta 100 proyectos. Por proyecto, 100 CU-h al mes, 1 GB de almacenamiento con 20 GB totales por organización, 5 GB de transferencia de salida al mes y 10 ramas. Hasta 2 CU y suspensión tras 5 minutos de inactividad. Recuperación de hasta 6 horas o 1 GB de cambios, lo que se alcance primero. Un snapshot. |
| [Vercel Hobby](https://vercel.com/docs/plans/hobby) | 100 GB de transferencia rápida, 10 GB desde origen, 4 horas de CPU activa, 360 GB-h de memoria, un millón de invocaciones y un millón de solicitudes CDN por ciclo mensual. Los dos proyectos comparten cuota. |
| [Compilaciones de Vercel](https://vercel.com/docs/limits) | Un build simultáneo, 45 minutos por build, 100 despliegues diarios, carga de 100 MB por CLI y logs de ejecución durante una hora. |
| [GitHub Actions](https://docs.github.com/en/billing/concepts/product-billing/github-actions) | Repositorio público con runners Linux estándar gratuitos. Evitar runners grandes, almacenamiento de artefactos y cachés innecesarios. Revisar condiciones si cambia la visibilidad. |

Hobby está limitado a uso personal no comercial por las [condiciones de Vercel](https://vercel.com/legal/terms). El titular declaró uso personal y sin fines comerciales para Development. El runtime de contenedor comparte los límites de Functions. Si no corresponde Hobby, mantener el entorno local y solicitar autorización antes de cambiar de proveedor.

Una entrega completa consume dos despliegues por ambiente, seis al recorrer las tres ramas. Una base activa a 0,25 CU durante ocho horas al día por 30 días consume 60 CU-h. Es una estimación por proyecto. Las peticiones periódicas a ready pueden impedir la suspensión. Medir el crecimiento semanal de auditoría e índices y detener cargas de prueba antes de agotar la cuota. Se hicieron comprobaciones desde un proceso local sobre Neon de Development. La medición del consumo de ambas aplicaciones desde Internet sigue pendiente.
