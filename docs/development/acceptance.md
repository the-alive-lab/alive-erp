# Escenario de aceptación inicial

Estado: la primera batería (27 especificaciones y smoke HTTP) fue aprobada en el run 46386895310. Esta revisión amplía la cobertura; consultar CI del HEAD para evidencia actual. Un caso escrito no equivale a una prueba aprobada.

| Requisito | Realización | Evidencia a ejecutar |
|---|---|---|
| Representar una organización en constitución | Identidad y etapas; demo separado | Specs + HTTP |
| Propósito y principios | Alternativa Identity | Specs + HTTP |
| Aporte de 10.000 CLP propuesto, no recibido | Patrimony, cálculo separado | Specs |
| Movimientos monetarios | Movement, ingreso/egreso | Specs: ingreso y egreso publicables |
| Iniciativa Alive ERP | Initiative, pregunta y propósito | Specs + HTTP + demo |
| Decisiones y fundamentos | Decision con referencia a iniciativa y estado | Specs + HTTP |
| Contribuyentes y recursos facilitados | Contribution, atribución separada de apoyo | Specs + HTTP |
| Portal público sin autenticación | Blazor SSR y JSON | HTTP smoke |
| Evidencia y revisiones | Journal, actor técnico, fecha, motivo, evidencia | Specs + HTTP |
| Correcciones conservan historia | Append con revisión esperada, mismo tipo | Specs + HTTP |
| Datos protegidos no salen al portal | Clasificación, proyección allowlist y dependencias | Specs + HTTP |
| Reinicio conserva datos | Reapertura y verificación de historia | Specs |

## Aún fuera del alcance

Contabilidad formal, nómina, remuneraciones, impuestos, donaciones avanzadas, cuentas bancarias, multi-tenant, catálogo completo de activos, evidencia firmada, gobierno institucional formal, control granular de roles, certificación y despliegue. La protección de campos públicos depende de la clasificación humana. El resultado no debe usarse como sistema operacional de una fundación sin revisión posterior.

Validación visual manual y revisión de accesibilidad quedan pendientes aunque el smoke HTTP resulte satisfactorio. La licencia sigue pendiente.
