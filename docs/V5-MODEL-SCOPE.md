# Alcance y supuestos explícitos de ASUL v5

Este documento distingue reglas ya operables dentro de la simulación de conceptos que todavía necesitan un modelo más profundo. Una entidad o formulario no equivale por sí mismo a una institución completa.

## Reglas incorporadas

| Área | Comportamiento disponible | Límite conocido |
|---|---|---|
| Hogares y vivienda | Un hogar agrupa residentes voluntariamente. Una vivienda admite uno o varios hogares hasta su capacidad. | No se infieren parentescos; no hay nacimiento, mortalidad ni tutelas. |
| Demografía | La edad aumenta una vez cada 360 días simulados, hasta 120. | No hay curvas de mortalidad, migración poblacional ni cohortes de nacimiento. |
| Elecciones vecinales | Voto por persona, abstención, mandato temporal y revocación. | No hay campañas, partidos ni representación proporcional. |
| Congreso | Los representantes activos votan por representantes candidatos; se exige que cada uno registre voto o abstención. | La propuesta de origen no define fórmula ni tamaño del Congreso. La implementación usa como miembros a los representantes que reciben al menos un voto; es un supuesto visible del modelo, no una regla universal. |
| Consejo Ejecutivo | Cinco integrantes elegidos por el Congreso; el proceso exige voto o abstención de todos sus miembros activos. | No hay ministerios, administración profesional ni ejecución presupuestaria integral. |
| Contraloría | Siete integrantes por sorteo y términos iniciales escalonados 3/2/2 años (36/24/12 meses). | El perfil profesional y la independencia se declaran en los datos del cargo; no se verifica una credencial externa. |
| Rendición de cuentas | Límite salarial configurable con máximo de cinco veces el salario público mínimo; activos versionados; bitácora encadenada; auditoría con dos auditores y dos firmas; muestra externa aleatoria del 10%. | La cadena detecta alteraciones posteriores, pero no es un registro criptográfico externo inmutable. La región del auditor externo se declara y requiere verificación fuera del simulador. |
| Trabajo comunitario | De 10 a 20 horas por semana; tareas registradas; exenciones por minoría de edad, estudio, cuidado, discapacidad o enfermedad. | La asignación de tarea y elegibilidad económica son abstractas; no hay inspección de condiciones laborales ni mercado completo de servicios de cuidado. |
| Competencia | Investigación, evidencia, multa con techo de 17% de ventas afectadas, colaboración y revisión de fusiones. | Mercado de competencia simplificado; la valoración de daño, reincidencia y suspensión de licencias necesita calibración normativa. |
| Extracción | Requiere consentimiento afirmativo e informado de todos los barrios afectados y conserva evidencia/versión del estudio. | No existe un modelo ecológico o físico de reservas, externalidades, emisiones y regeneración. |
| Justicia restaurativa | Cada parte requerida registra su propio sí/no; la mediación solo inicia si todos aceptan y el caso no es grave. Cualquier parte puede retirar su aceptación durante el proceso, lo que lo pausa y lo devuelve a estado abierto. | No hay mediadores acreditados, protocolos de seguridad ni evaluación experta del riesgo de coerción. |
| Justicia formal | Fiscal y defensa diferentes; sorteo de tres jueces y siete jurados; el jurado decide culpabilidad; sentencia limitada por escala legal publicada; apelación. | El usuario del escenario configura las escalas; no se entrega un catálogo penal oficial. La investigación, peritajes, ejecución y seguimiento no están modelados integralmente. |
| Protección | Medidas de exclusión, refugio y apoyo psicosocial pueden registrarse y revisarse. | No hay capacidad real de refugios, personal clínico ni seguimiento individual de riesgo. |
| Consejo Científico | Recomendaciones no vinculantes, incertidumbre explícita y respuesta humana atribuida. | No modela laboratorios, presupuestos de investigación ni validación científica automatizada. |
| Bioética | Revisión y responsable humano; consentimiento y revisión clínica requeridos. | No gestiona expedientes médicos personales, tratamientos clínicos ni ensayos reales. |
| Igualdad | Revisión agregada de paridad y auditoría anual de impacto presupuestario. | No asigna género a residentes ni simula todos los indicadores de brecha, cuidados y violencia. |
| Espacio público | Carril de emergencia de al menos 3 m; permiso neutral; silencio positivo tras diez días hábiles sujeto a seguridad; apelación judicial. | Festivos se administran como datos del calendario del simulador; no hay cartografía de aforo ni evaluación física de rutas. |
| Constitución | Revisión de restricciones a derechos y panel de revisión constitucional. | La propuesta no define composición/procedimiento completo del tribunal; el panel de tres y la votación de dos tercios son supuestos de implementación. |
| IA | Registro público, responsable humano, auditoría, explicación y evaluación de impacto para sistemas de alto impacto. | No se ejecutan modelos de IA ni se audita técnicamente su código o datos. |

## Supuestos electorales adicionales

El documento no detalla la papeleta del Consejo Ejecutivo. Para que pueda elegirse un órgano de cinco personas incluso cuando el Congreso tenga menos de cinco integrantes, cada congresista selecciona cinco candidaturas residentes distintas o se abstiene; se suman las selecciones y se eligen las cinco personas con mayor apoyo. En empate se usa un orden determinista por identificador. Las candidaturas deben ser residentes y no pueden conservar otro cargo público activo al asumir (salvo la reelección a ese mismo Consejo Ejecutivo). Este mecanismo es una convención experimental que debe sustituirse si se define otra fórmula electoral.

## Convenciones temporales

- Un día de simulación equivale a un tick.
- Los ciclos económicos siguen el calendario de v4: el periodo mensual cierra cada 30 días.
- Los mandatos políticos ordinarios de dos años se expresan como 24 meses; la Contraloría usa 36 meses con escalonamiento inicial.
- El envejecimiento se procesa cada 360 días. No debe confundirse el año demográfico simplificado con un calendario civil de 365/366 días.

## Persistencia y migraciones

El snapshot v5 conserva los módulos económicos v4 y agrega estados institucionales. Cargar un snapshot v1–v4 no debe crear hogares, consentimientos, elecciones, auditorías o edades históricas ficticias. El marcador demográfico se inicia en el último múltiplo de 360 que no supera el día guardado, evitando envejecer a residentes al migrar.

Las identidades que aparecen en registros cerrados se conservan como referencias históricas incluso si el residente deja la ciudad. En cambio, los expedientes abiertos y mandatos/responsabilidades vigentes deben referenciar personas presentes; el motor bloquea la salida de residentes cuando su salida dejaría una obligación activa sin titular.

## Verificación requerida para una publicación

1. Instalar .NET 10 SDK.
2. Ejecutar `dotnet restore .\ASUL.slnx`, `dotnet build .\ASUL.slnx` y `dotnet test .\ASUL.slnx`.
3. Probar manualmente los formularios v5 en un navegador y comprobar guardado/carga JSON.
4. Migrar archivos de partida v1, v2, v3 y v4, comparar balances e historia, y verificar ausencia de cambios retroactivos.
5. Ejecutar pruebas de estrés, seguridad de datos y accesibilidad antes de un despliegue público.

La v5 es una simulación experimental, no asesoría legal, una institución pública desplegable ni un pronóstico empírico de cómo funcionaría una sociedad.
