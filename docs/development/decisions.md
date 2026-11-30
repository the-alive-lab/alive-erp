# Decisiones de realización inicial — 2026-11-30

Autoría de la realización: Limen; autorización de ejecución: Hernán. Los registros del demo son sintéticos y no establecen atribución institucional real.

## Evidencia técnica de VSlices

- Release v0.6.0-preview.2 del 14-11-2026, commit 5431c91d77ce42d46b4d96c539972fa0c1a755d3: https://github.com/vslices/framework/releases/tag/v0.6.0-preview.2
- Publicación NuGet exitosa, incluida la tarea Publish packages: https://github.com/vslices/framework/actions/runs/43594137412
- Se inspeccionaron Feature.cs, DiscreteSpace.cs, Transformable.cs, las Laws y las guías Spaces/Work en el tag. Las referencias del README y del valor Version de Directory.Build.props no son autoridad de versión publicada; el workflow de release deriva Version del tag. Discrepancia documental: https://github.com/vslices/framework/issues/204
- Restauración efectiva del consumidor sigue siendo una obligación de verificación independiente.

## Semántica y Work

- Una afirmación institucional validada (InstitutionalStatement) tiene alternativas de entrada nominales: identidad, patrimonio, caja, iniciativa, decisión y contribución. La estructura es una hipótesis deliberada para descubrir las fronteras antes de multiplicar contextos y tipos básicos.
- Las alternativas no se presentan como Spaces autónomos completos. Sus primitivas y estados se revisarán según presión real. La transformación del Space preserva las invariantes locales; JournalRules posee las condiciones contextuales de revisión. La igualdad del Space es por contenido de la afirmación, no por identidad jurídica.
- El Guid técnico de los registros es provisional: no se especificó un esquema de identificadores. La identidad de un registro no es identidad jurídica.
- Las declaraciones propuesta/recibida, propuesta/adoptada y proyectada/en constitución/constituida no certifican hechos. Exigen referencia a evidencia, y una declaración de constitución exige una referencia adicional. Verificar autoridad formal y evidencia real no está realizado.
- Features de Work: SaveStatement, ReadPublicJournal y ReadWorkspaceJournal. Cada una declara su Algebra mínimo (FM011), Request y Response nominales. SaveStatement valida el Space y delega un append condicional; Grounding realiza el mecanismo atómico en un proceso y llama a las reglas puras. No se atribuyen esas garantías al trait Feature.
- Una revisión puede cambiar una declaración anterior (incluido su estado) porque es una corrección de lo registrado, no una transición jurídica. La historia conserva la revisión previa. Para registrar acontecimientos temporales independientes y documentos firmados hará falta modelado específico. No imponer Event Sourcing universal.

## Persistencia

Una instalación, una organización, un escritor local. Journal JSON privado fuera de wwwroot, exclusión mediante lease, exclusión mutua y control optimista de revisiones. Persistir a archivo temporal en el mismo directorio, vaciar stream y reemplazar el archivo antes de actualizar memoria. Validar la historia al reabrir. Elegido por ausencia de servicios externos y mínima carga operacional. No es garantía de durabilidad ante todo fallo de hardware, ni base multiusuario/multinodo, ni registro resistente a la manipulación por el administrador del filesystem. No existe aún backup gestionado, firma, anclaje externo, migraciones versionadas ni recuperación de desastres. No ejecutar dos instancias sobre el mismo journal.

## Transparencia y seguridad

La proyección pública se deriva de la historia operacional por allowlist de campos. Notas privadas y justificaciones de restricción nunca se incluyen. No exponer registros actualmente restringidos, ni revisiones históricamente restringidas; tampoco registros dependientes de iniciativas actualmente restringidas. Se oculta la historia completa si la relación vigente es restringida, además de comprobar la relación de cada revisión histórica. Al volver a publicar un registro, sus antiguas revisiones publicables pueden reaparecer. No es revocación de copias ya obtenidas por terceros. Respuestas no-store. Los campos explícitamente publicables aún requieren criterio humano: no existe clasificación automatizada de datos personales. El saldo publicable suma aportes registrados como recibidos más ingresos menos egresos publicables; no es saldo bancario ni saldo institucional total, y no debe duplicarse un aporte en un movimiento.

Blazor static SSR + formularios HTTP, sin necesidad de circuitos, JS ni paquetes UI. Cookie de un único operador, antiforgery, rate-limit local de login, contraseña externa, cierre de sesión, invalidación de cookies al reiniciar, cookies de demo separadas. UI y mutaciones requieren autorización. No es un modelo de identidad personal, roles, revocación multiusuario o autorización por recurso; el actor local registrado es un alias técnico. No desplegar hasta revisar TLS, secretos, autorización, protección de datos, backup y controles de operación.

## Recursos y continuidad

Se usa .NET 10, dos paquetes VSlices fijados, ninguna dependencia cloud o comercial. Runner estándar de repositorio público, sin artifacts, cachés ni infraestructura contratada. Se inspeccionaron las guías propietarias del Framework. El router antiguo referencia planifications, trasladado a vslices/protocols. El documento autonomous-execution de agent-harness es específico de otro proyecto; se aplicó su ciclo general (inspección, realización, evidencia, checkpoint) sin importar su alcance.
