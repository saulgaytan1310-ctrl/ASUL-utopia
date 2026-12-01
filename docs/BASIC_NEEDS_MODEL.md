# Necesidades, servicios y consumo — ASUL v4

## 1. Catálogo de necesidades

Cada residente tiene siete categorías de necesidad con coste de referencia mensual para adultos y menores:

| Categoría | Adulto | Menor |
|---|---:|---:|
| Alimentación | 2,100 | 1,500 |
| Agua potable | 180 | 120 |
| Vivienda | 1,800 | 900 |
| Energía doméstica | 400 | 200 |
| Salud | 350 | 250 |
| Educación | 250 | 450 |
| Transporte | 400 | 180 |
| **Total** | **5,480** | **3,600** |

Los valores son parámetros experimentales. No constituyen una canasta oficial, precio de mercado ni estimación actual del coste de vida. Se pueden sustituir por un catálogo validado antes de la primera evaluación mensual.

## 2. Evaluación de asequibilidad

`BasicNeedsManager.Assess` reparte el saldo disponible de manera hipotética siguiendo el orden del catálogo. Cada categoría recibe como máximo su coste de referencia y el saldo asignado se resta del presupuesto **solo dentro del cálculo**. El método no modifica el dinero real del ciudadano.

La asequibilidad responde: «¿Qué proporción de la canasta podría cubrir el saldo disponible?». No prueba que el producto exista ni que se haya comprado.

## 3. Oferta de mercado

Cada oferta incluye:

- organización vendedora;
- tipo de bien o paquete;
- precio por unidad;
- periodo desde el cual puede vender.

Se conserva una programación de precios por vendedor, bien y periodo. Una oferta futura no borra el precio vigente del periodo anterior; publicar de nuevo para el mismo periodo actualiza únicamente esa entrada. En cada periodo se utiliza la oferta más reciente cuya fecha efectiva ya comenzó. Solo una organización previamente registrada puede publicar; los empates de precio se resuelven por nombre de vendedor y después por identificador. Las ofertas se filtran por periodo y por inventario positivo.

Al comprar, el mercado prioriza menor precio. Puede usar varios vendedores y aceptar una compra parcial si se termina el inventario o el dinero del residente. Cada operación registra comprador, vendedor, bien, cantidad, precio unitario, total y periodo.

## 4. Unidad de consumo

Una unidad equivale a **un paquete mensual de referencia para una persona**. Las cantidades son fraccionables para que el modelo represente una cobertura parcial cuando solo queda una fracción de inventario o saldo. Una unidad no equivale a una cantidad física uniforme: no debe interpretarse como kilogramos, litros, horas de atención o metros cuadrados.

El mapeo de paquetes es:

| Necesidad | Bien/paquete del mercado | Servicio público sustituto |
|---|---|---|
| Alimentación | Food | Ninguno en esta versión |
| Agua | PotableWaterPackage | Water |
| Vivienda | HousingServicePackage | SocialHousing |
| Energía | Energy | Energy |
| Salud | HealthcareServicePackage | BasicHealthcare |
| Educación | EducationServicePackage | Education |
| Transporte | PublicTransportServicePackage | PublicTransport |

Las compras recorren el catálogo en orden de prioridad. Si se agota el dinero en categorías anteriores, las posteriores pueden quedar sin cubrir. Esta es una regla del prototipo; el orden puede afectar resultados y debe ser objeto de escenarios.

## 5. Servicios públicos

La entidad `PublicServiceManager` mantiene una capacidad máxima mensual y un coste por residente atendido para cada servicio. El gestor intenta atender primero agua, energía, salud básica, vivienda social, educación, transporte público y cuidados infantiles.

- Educación: residentes de 5 a 22 años.
- Cuidados infantiles: residentes menores de 6 años.
- Los demás servicios individuales: toda la población.
- Medio ambiente: no se presta como una unidad individual. Su categoría queda reservada para futuros proyectos de restauración, energía y conservación.

Cada plaza atendida consume fondos del presupuesto público. Si no hay saldo para la siguiente plaza de una prioridad superior, el modelo bloquea servicios de prioridad inferior durante ese mismo ciclo. La selección rota entre residentes por mes usando el orden estable de la población para no beneficiar siempre a las primeras posiciones.

Una plaza pública registrada y financiada cubre una unidad del paquete correspondiente para el residente. El consumo privado de esa categoría queda en cero; las existencias de las empresas no se consumen. La entrega aún no implica infraestructura física, personal, calidad, distancia geográfica ni cobertura de red: esos factores siguen pendientes.

## 6. Consumo efectivo

Una vez registrado el servicio público, `NeedsConsumptionManager` intenta comprar un paquete de cada necesidad que no haya sido cubierta públicamente. El motor usa:

- la oferta vigente en el periodo;
- existencias reales de la organización;
- saldo del ciudadano;
- precio publicado.

El resultado de cada residente guarda saldo anterior y posterior, gasto total, cobertura pública, cantidad comprada, necesidad no cubierta y razón de satisfacción. No se realiza una compra si falta inventario, oferta vigente o dinero suficiente.

## 7. Índice experimental de cumplimiento

El cumplimiento individual se pondera por costes de referencia:

`cumplimiento = suma(coste de referencia × razón de cobertura) / suma(costes de referencia)`

La cobertura de cada categoría es `servicio público (0 o 1) + cantidad comprada`, limitada a 1.

El modelo actual aplica una heurística mensual declarada:

- `cambio de salud = (cumplimiento ponderado − 0.75) × 1`
- `cambio de felicidad = (cumplimiento ponderado − 0.50) × 2`

Los valores finales quedan limitados a [0, 100]. Esto no es un modelo médico, psicológico ni evidencia causal; es una regla de juego explícita que permite probar hipótesis. Debe calibrarse o sustituirse antes de extraer conclusiones sobre bienestar real.

## 8. Informes e historial

El informe mensual registra por persona la cobertura y el dinero gastado, y a nivel de sociedad el gasto total, residentes totalmente cubiertos, residentes con faltantes, promedio de cumplimiento y unidades no cubiertas. `SimulationHistory` conserva un resumen agregado de cada mes para comparar tendencias sin duplicar nombres ni saldos individuales.

## 9. Límites pendientes

- Hogares y vivienda compartida.
- Calidad, cantidad física y diversidad de productos.
- Caducidad, desperdicio y almacenamiento.
- Recetas, materias primas, productividad, infraestructura y logística.
- Precios endógenos, elasticidad, competencia y escasez.
- Calidad y tiempos de espera de servicios públicos.
- Diferencias territoriales y accesibilidad.
- Salud y educación como procesos de largo plazo, no solo como paquetes.
- Necesidades especiales y cuidados individualizados.
- Prestadores públicos, plantillas, instalaciones y pagos de operación.
