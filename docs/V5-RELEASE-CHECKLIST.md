# Lista de aceptación de ASUL v5

## Estado de esta entrega

- Implementación v5 integrada sobre la solución v4 original.
- Snapshot v5 con lectura compatible con snapshots v1, v2, v3 y v4.
- 172 casos de prueba definidos: 166 `[Fact]` y 6 casos parametrizados `[InlineData]`; 29 `[Fact]` cubren funcionalidades v5.
- Revisión estática realizada: archivos de proyecto XML válidos, JavaScript verificado con `node --check`, 79 archivos C# con delimitadores balanceados, y referencias directas de eventos y bindings del dashboard revisadas.
- **Pendiente:** compilación y ejecución real de las pruebas con .NET 10 SDK. El entorno donde se preparó esta copia no tiene instalado `dotnet`; por eso no se declara que la v5 compile o que los 172 casos pasen.
- **Pendiente:** recorrido funcional en navegador y verificación manual de partidas JSON v1–v4.

## Validación local requerida

Desde la carpeta que contiene `ASUL.slnx`, en PowerShell:

```powershell
dotnet --info
dotnet restore .\ASUL.slnx
dotnet build .\ASUL.slnx
dotnet test .\ASUL.slnx --logger "console;verbosity=normal"
```

También está disponible `scripts/build-and-test.ps1`.

## Recorrido manual recomendado

1. Iniciar la aplicación, avanzar días y cerrar un mes; observar el dashboard económico.
2. Crear un hogar, añadir residentes y asignarlo a una vivienda; descargar y volver a cargar la partida.
3. Avanzar hasta el día 360 y comprobar que la edad cambia una sola vez.
4. Convocar elecciones vecinales, conformar el Congreso y elegir el Consejo Ejecutivo; revisar mandatos.
5. Registrar activos y contrato público, completar una auditoría a dos firmas y revisar la bitácora.
6. Registrar extracción y comprobar que no se ejecuta hasta contar con consentimiento informado afirmativo de todos los barrios afectados.
7. Abrir una mediación, obtener consentimiento de todas las partes, iniciarla y retirar una aceptación; el proceso debe volver a estado abierto.
8. Guardar, cargar y comprobar que el estado institucional se conserva.

## Alcance que sigue siendo experimental

La v5 no es una ciudad de precisión geográfica ni un modelo empírico completo. Los módulos y sus límites conocidos se enumeran en `V5-MODEL-SCOPE.md` y `ROADMAP.md`. Los pendientes no deben confundirse con funciones ya implementadas ni usarse para tomar decisiones públicas reales.
