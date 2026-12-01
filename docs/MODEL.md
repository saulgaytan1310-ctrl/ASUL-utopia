# Modelo conceptual y supuestos de ASUL v4

## 1. Tiempo y reproducibilidad

- Un tick equivale a un día simulado.
- Cada 30 ticks se procesa un ciclo mensual.
- La semilla predeterminada es `12345`.
- Los identificadores de la población inicial se derivan de la semilla.
- El snapshot usa `SchemaVersion = 4` y puede leer versiones 1, 2 y 3.
- Las personas y organizaciones añadidas por el usuario conservan sus identificadores al guardar y cargar. El orden de inserción de la población se conserva y gobierna la rotación de acceso a servicios.

## 2. Ciudadanos

Cada ciudadano tiene identificador, nombre, edad, ocupación, dinero disponible, ingreso mensual recurrente, salud, felicidad, deuda fiscal y relación laboral.

- `Money` es saldo disponible, no patrimonio neto.
- `MonthlyIncome` es ingreso bruto recurrente asignado al escenario; no prueba que exista un contrato laboral.
- El salario laboral se añade únicamente cuando una organización puede pagarlo.
- Los impuestos pueden pagarse parcialmente; el resto se conserva como deuda fiscal.
- Salud y felicidad están en [0, 100]. En v4 evolucionan con una heurística de cumplimiento mensual de necesidades; no es un modelo médico ni psicológico.
- La población inicial es sintética y no representa datos reales.

## 3. Empresas, cooperativas y producción

El modelo diferencia empresa privada, cooperativa de trabajadores y empresa pública. Cada organización mantiene capital aportado, caja, ingresos, gastos, salarios pagados, unidades producidas/vendidas e inventario por tipo de bien.

`Caja = capital aportado + ingresos - gastos`.

La producción agregada descuenta `cantidad × coste unitario` de la caja antes de añadir existencias. Si la organización no tiene fondos suficientes, no produce. La venta requiere inventario y acredita el importe al vendedor. Todavía no hay materias primas, recetas, turnos, productividad ni capacidad instalada.

## 4. Empleo

- Un ciudadano adulto puede tener como máximo un contrato activo.
- La nómina sale de la caja de la organización.
- Si no hay fondos suficientes, se paga una parte y el saldo pendiente se conserva como deuda salarial.
- La deuda salarial puede liquidarse en periodos posteriores.
- La nómina efectivamente cobrada se agrega al ingreso laboral gravable.
- Los procesos por periodo son idempotentes.
- No existen todavía negociación colectiva, salario mínimo, vacaciones, licencias, seguridad laboral, desempleo voluntario o indemnización por despido.

## 5. Impuestos e ingreso básico

El ciclo acredita el ingreso recurrente, procesa nóminas, calcula el impuesto progresivo sobre ingresos recurrentes y nómina efectivamente cobrada, cobra hasta donde permita el saldo y conserva deuda. El tesoro recibe únicamente el dinero cobrado. El ingreso básico se distribuye si el tesoro puede cubrir el coste total. No se crea dinero para completar una distribución fallida.

Las tasas son parámetros experimentales del prototipo, no una propuesta fiscal ya calibrada.

## 6. Mercado y consumo

Una oferta tiene vendedor, bien, precio unitario y periodo de entrada en vigor. El historial conserva precios futuros sin modificar los vigentes antes de su fecha. Las compras usan inventario real y saldo real. Se permite una fracción de paquete cuando no se puede adquirir una unidad completa.

La canasta define costes de referencia distintos para adulto y menor. Una unidad de paquete equivale a un mes de cobertura para una persona; no representa una cantidad física uniforme. Los costes de referencia no fijan automáticamente el precio de venta: el precio es el que publica la organización.

El consumo sigue el orden de prioridad del catálogo. Si el dinero se agota en una categoría anterior, las posteriores quedan parcial o totalmente sin cubrir.

## 7. Servicios públicos

El presupuesto público recibe dinero solo mediante transferencia desde el tesoro. Cada servicio tiene capacidad mensual y coste por persona atendida. El sistema sirve a los residentes dentro de la capacidad y el presupuesto. El orden de prioridad es agua, energía, salud básica, vivienda social, educación, transporte público y cuidados infantiles. La prioridad de acceso rota entre residentes para distribuir capacidad limitada.

Educación aplica a edades de 5 a 22 años; cuidados infantiles, a menores de 6. El servicio público cubre una unidad de la categoría correspondiente y evita la compra privada de ese paquete. El medio ambiente no se trata como un servicio individual: requiere un futuro modelo de proyectos.

El modelo aún no representa redes de agua/energía, clínicas, escuelas, viviendas físicas, plantillas, calidad, tiempos de espera ni pagos a proveedores públicos.

## 8. Condición social

La cobertura ponderada de necesidades produce un ajuste mensual limitado de salud y felicidad:

- Salud: `(cobertura ponderada − 0.75) × 1`.
- Felicidad: `(cobertura ponderada − 0.50) × 2`.

Es una heurística experimental para probar consecuencias, no causalidad demostrada ni evaluación clínica. No debe usarse para inferir efectos reales de políticas de salud.

## 9. Gobierno, derechos, justicia, ambiente y tecnología

Estos módulos existen como prototipos iniciales: propuestas, asambleas, revisión constitucional, casos restaurativos, registro de recursos y registro de sistemas de IA. Todavía faltan las instituciones completas de Asul, incluidos Congreso, Consejo Ejecutivo, Contraloría, jueces, jurados, fiscalía, apelaciones, auditorías, presupuestos participativos y flujos ambientales.

Los derechos fundamentales no son variables económicas ni controles que se puedan apagar desde la interfaz.

## 10. Historial

Cada cierre mensual agrega una fila compacta con indicadores de población, empleo, necesidades, servicios, mercado, impuestos, nómina, tesoro, presupuesto y organizaciones. No conserva nombres ni saldos individuales en la serie histórica. Informes detallados por residente se mantienen para el último periodo disponible.

Una partida v3 migrada no inventa retrospectivamente servicios, consumo ni historial; empieza a acumular historial en el siguiente cierre mensual que procese v4.
