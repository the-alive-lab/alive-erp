# Checkpoint de ejecución — 2026-11-30

Objetivo: primera realización funcional y verificable de Alive ERP; bootstrap del 30 de noviembre. Rama: feat/institutional-transparency-mvp. Base main: 375308b27cf1175740607b197528952f7a2d4446 (README mínimo para inicializar el repositorio vacío; no merge).

## Realizado

- Descubrimiento de VSlices v0.6.0-preview.2; release y workflow de publicación exitosos; contratos y guías inspeccionados.
- b6b80e301365ecb2799081bf596430ac031ad104: core, Spaces, Work, Grounding local, especificaciones.
- d530c0d065d235f8a8239b8a8a39576476d8449a: aplicación Blazor, portal, workspace, clasificación y demo.
- El commit que contiene este documento añade endurecimiento de sesión, smoke HTTP, workflow y documentación.

## Validación

- Escrituras y actualización de refs confirmadas mediante GitHub.
- No hay SDK .NET en el contenedor y no tiene DNS para clonar GitHub. No se ejecutó compilación local.
- Pendiente: restauración NuGet, compilación Release, specs, smoke HTTP, revisión visual. Abrir PR en borrador y consultar el resultado real del workflow Verify Alive ERP. No afirmar éxito hasta observarlo.
- No se ha realizado despliegue, merge, gasto ni modificación del Framework. Licencia no decidida.

## Próxima acción

Consultar el PR de la rama y sus runs; corregir cualquier fallo demostrado en logs y actualizar este checkpoint con SHA, resultado, alcance y limitaciones. Si CI no se puede ejecutar, proporcionar instrucciones de ejecución local y registrar el impedimento exacto. Después, verificar demo, accesibilidad y flujo completo en navegador. Mantener el PR en borrador hasta cumplir la evidencia exigida por el bootstrap. No hacer merge a main sin autorización explícita.

## Iteración de compilación

PR: https://github.com/the-alive-lab/alive-erp/pull/1 (borrador). Run inicial: https://github.com/the-alive-lab/alive-erp/actions/runs/46386764657. Restore de los tres proyectos: exitoso. Build: falló con CS0121 en LocalJournal.ReadJournal (sobrecarga IO.lift) y CS0104 (Identity de LanguageExt frente a la alternativa del dominio). Esta revisión aplica un delegado Func explícito y alias de tipo en todos los consumidores afectados. Specs/HTTP todavía no ejecutados. Reconsultar CI del nuevo HEAD.

## Evidencia inicial aprobada

Commit adbfbd4ee0f5e7ab84ddd463dd87476544a9c7d8: https://github.com/the-alive-lab/alive-erp/actions/runs/46386895310 terminó success. Restore efectivo de VSlices 0.6.0-preview.2, build Release 0 warnings/0 errors, 27 especificaciones y smoke HTTP aprobados. Se añade ahora un endurecimiento de proyección para ocultar la historia completa de un dependiente cuya relación vigente queda restringida; especificaciones de ingreso/egreso y smoke completo del escenario y demo. La evidencia del nuevo HEAD deberá verificarse antes de declarar estas ampliaciones aprobadas. Visualización manual pendiente.
