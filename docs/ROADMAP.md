# Hoja de ruta de ASUL

## Estado de la versión 5

La implementación v5 se encuentra integrada en la copia de trabajo y cuenta con 172 casos definidos (166 `[Fact]` y 6 filas `[InlineData]`). La compilación, ejecución de pruebas y revisión manual de la interfaz son pasos de aceptación pendientes; no se considera una versión final validada hasta completarlos.

La v5 amplía la base económica y social de v4. Ya hay módulos ejecutables para hogares/vivienda, envejecimiento anual, representación vecinal, Congreso, Consejo Ejecutivo, Contraloría, auditoría pública, servicio comunitario, competencia, consentimiento de extracción, justicia restaurativa y formal, Consejo Científico, bioética, género, permisos de espacio público, revisión constitucional y supervisión de IA. Sus formularios principales están conectados al dashboard Blazor y sus estados se guardan en snapshots v5.

Esto no significa que la ciudad sea un modelo socioeconómico completo ni que las instituciones estén listas para uso real. La simulación trabaja con abstracciones y decisiones configurables; sus límites y supuestos están inventariados en `V5-MODEL-SCOPE.md`.

## Áreas implementadas y pendientes

### 1. Economía, producción y competencia

Implementado: tesoro, impuestos, ingreso básico, organizaciones privadas/cooperativas/públicas, empleo y nómina, producción agregada, inventario, ofertas, transacciones, consumo, servicios públicos, expedientes de competencia, límites de multas y revisión de fusiones.

Pendiente: materias primas conectadas a recetas, capacidad productiva por instalación, productividad laboral, costes fijos, depreciación, cadenas logísticas, energía/agua por proceso, precios endógenos y gobierno democrático interno de cooperativas.

### 2. Población, hogares y vivienda

Implementado: ciudadanos, barrios, hogares voluntarios sin parentesco supuesto, co-residencia en viviendas con capacidad, perfiles de exención y envejecimiento cada 360 días; los snapshots antiguos no envejecen al cargarse.

Pendiente: nacimiento, mortalidad, migración con motivos y destinos, composición familiar/parentesco explícito, tutela, cuidados como actividad detallada, formación escolar, atención clínica, movilidad residencial y dinámica demográfica probabilística.

### 3. Democracia y administración pública

Implementado: elección y revocación vecinal, mandatos temporales, formación del Congreso, elección del Consejo Ejecutivo, Contraloría por sorteo con renovación escalonada, votaciones vecinales de leyes, consulta ciudadana, declaraciones patrimoniales, límite de salario, contratos abiertos y auditoría de dos integrantes.

Pendiente: campañas y pluralismo partidario, representación proporcional definida por norma, reglas completas de quórum/abstención, proceso presupuestario integral, administración territorial, contratación pública competitiva completa y un sistema formal de recusaciones/conflictos de interés para cada órgano.

### 4. Justicia, Constitución y derechos

Implementado: consentimiento individual para mediación, exclusión de delitos graves de justicia restaurativa, expediente formal, fiscalía/defensa diferenciadas, sorteo de tribunal y jurado, escalas legales configuradas, apelación, medidas de protección, impugnación constitucional y revisión de restricciones.

Pendiente: catálogo penal completo y proporcionalidad calibrada, investigación criminal y peritajes como procesos, ejecución y seguimiento de sentencias, reparación integral, protección de testigos, revisión periódica de todas las medidas, tribunal constitucional con procedimiento de selección y jurisdicción detallados, y auditoría judicial interregional con garantías procesales completas.

### 5. Ambiente, ciencia y tecnología

Implementado: propuesta de extracción, estudio divulgado, consentimiento informado de todos los barrios afectados, registro de material extraído, proyectos de restauración, pasaportes materiales, Consejo Científico asesor, revisión bioética y registro de IA con responsable humano.

Pendiente: modelo físico de ecosistemas, balances de agua/energía/carbono, contaminación, biodiversidad, residuos, reciclaje y regeneración cuantificados; capacidad científica y presupuestos de investigación; pruebas técnicas de IA, ciclo de vida y fondo de compensación.

### 6. Igualdad, cuidados y espacio público

Implementado: revisión de paridad en listas, registro anual agregado de impacto presupuestario de género, exenciones al servicio comunitario y permisos neutrales de espacio público con carril de emergencia de 3 m, silencio positivo sujeto a seguridad y apelación.

Pendiente: modelo de cuidados y corresponsabilidad, licencias y permisos, estadísticas desagregadas a lo largo de la economía, prevención/atención de violencia con redes de refugio reales y evaluación de sesgos longitudinal.

### 7. Interfaz y simulación visual

Implementado: dashboard económico v4 y paneles administrativos v5, persistencia JSON y registros visibles.

Pendiente: mapa 2D interactivo completo con ciudadanos/edificios, visualización temporal, escenarios guiados, informes comparativos y herramientas de análisis de sensibilidad.

## Criterio de finalización

Un sistema no se considerará completo por tener una clase o una pantalla. Debe tener reglas explícitas, validación de entradas, persistencia si modifica estado, pruebas de límites e integración con los módulos dependientes. Los resultados deben ser observables, los supuestos deben estar documentados y la solución completa debe compilar y pasar las pruebas en un entorno con .NET 10 SDK. La validación final debe incluir pruebas de integración, migraciones desde cada versión de snapshot, pruebas de rendimiento y revisión funcional de la interfaz. El entorno de preparación usado para esta entrega no dispone del SDK .NET 10, por lo que no se afirma que `dotnet build` o `dotnet test` se hayan ejecutado aquí.
