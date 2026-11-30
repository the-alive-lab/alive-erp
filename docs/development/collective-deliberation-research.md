# Issue #2 — deliberación colectiva: hipótesis de realización 0.1

Autoría: Limen; autorización de desarrollo: Hernán. Estado: experimental, no adoptado como regla de gobernanza. Caso sintético, no directorio constituido.

## Fundamento institucional y fuentes

- Carta rev. 03 y Gobernanza rev. 01: https://github.com/the-alive-lab/foundation/blob/main/GOVERNANCE.md (blob 705fff40993d57857d01addcf7570570cd2dabf5). Autoridad equivalente, construcción deliberativa y resultado distinto de ratificación.
- Issue: https://github.com/the-alive-lab/alive-erp/issues/2.
- Score voting: suma/medio de puntuaciones; no exige mayoría de personas. https://fairvote.org/resources/electoral-systems/
- STAR: escala 0–5, suma, dos finalistas, preferencia de cada persona entre ellos; empates admitidos. https://www.starvoting.org/star ; https://www.starvoting.org/faq
- IRV: primera preferencia, exclusión y transferencia ordinal. https://electionlab.mit.edu/research/ranked-choice-voting-instant-runoff-voting-use-united-states ; https://fairvote.org/our-reforms/ranked-choice-voting-information/
- Consentimiento sociocrático: examinar objeciones, no exigir entusiasmo unánime. https://www.sociocracy.info/policy-decisions/
- Límite jurídico: Código Civil chileno art. 551, quórum, mayoría de asistentes y desempate de quien preside; art. 563 y estatutos deben examinarse para fundación. https://www.bcn.cl/leychile/navegar?idNorma=172986 . No equiparar este algoritmo a la adopción jurídica de acuerdos. Revisión legal pendiente.

El mecanismo más cercano en expresión inicial es STAR/score; la redistribución contrafactual se acerca a IRV, y la deliberación con objeciones se aproxima a consentimiento. Ninguno equivale al protocolo explorado. Las páginas de organizaciones promotoras documentan sus mecanismos, no se adoptan sus afirmaciones de superioridad.

## Protocolo experimental

- Roster fijo de 2–12 personas con igual escala, sin pesos por cargo, recursos ni autoría. Primera hipótesis: 0–5 por alternativa independiente; sin presupuesto de puntos ni normalización por persona; puntuaciones iguales permitidas.
- Cada persona presenta exactamente una evaluación completa o abstención explícita. Cero es una evaluación, no ausencia. Sin voto por defecto. Denominador de apoyo: todas las personas elegibles del roster, incluidas abstenciones.
- Se publican suma de puntos, máximo posible por alternativa, total asignado, personas con puntuación >=4, primeras preferencias únicas y objeciones. La fracción de puntos asignados no es mayoría de personas. El resultado requiere líder único por suma y apoyo de más de la mitad del roster (>=4) sin objeciones éticas/jurídicas no resueltas. El umbral de 4 es una hipótesis revisable, no aprobación institucional.
- Sin resultado, simular la exclusión de cada alternativa empatada en la mínima suma, por separado, si quedan al menos dos. Las puntuaciones de supervivientes no se cambian; se recalculan preferencias superiores únicas usando el mismo voto. Un máximo empatado o cero queda sin asignar. No hay eliminación, transferencia de puntos inventada ni elección automática a partir del contrafactual.
- La pre-ronda es una acción humana: registrar argumentos, revisiones y nuevas combinaciones. Cada ronda tiene alternativas versionadas, padres, votos, explicación opcional y objeciones; preservar rondas previas. Mantener objeciones pendientes sobre una alternativa que continúa o registrar su resolución. No se atribuye automáticamente una objeción a una nueva alternativa derivada: revisión humana necesaria.
- Cierre: resultado colectivo si hay alternativa calificada; sin acuerdo explícito con fundamento cuando no la hay; máximo 12 rondas. No forzar resultado ni desempatar por identificador. La ratificación formal se registra separadamente; no se inventa una firma, cargo, sesión legal o personalidad jurídica.
- El operador registra declaraciones de participantes, no autentica votos individuales. Publicar únicamente seudónimos y argumentos autorizados; restringir el expediente completo si contiene datos protegidos. No es votación secreta ni protocolo institucional de identidad.

## Experimentos y revisión

Comparaciones deterministas: score, STAR-like (sin desempate oficial), IRV-like (desde puntuaciones, empate de primera preferencia no asignado; mayoría sobre roster) y protocolo 0.1. Son variantes de laboratorio, no implementaciones completas de sistemas electorales. Ejecutar escenarios exhaustivos 3x3 con niveles discretos y muestras sintéticas reproducibles de 5/9 personas; estudiar cambios por voto extremo, empate y ausencia de resultado. No concluir resistencia estratégica ni convergencia real a partir de una distribución artificial. La deliberación y la aceptación de objeciones no son simuladas como comportamiento humano.

Pendientes antes de gobernanza real: acuerdos sobre umbral y escala, identidad y delegación, quorum y formalidades, conflicto de intereses, confidencialidad de preferencias, revisión de objeciones y estrategias, accesibilidad, evaluación con grupos reales. 
