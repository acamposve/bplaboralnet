# BPlaboral (.NET)

Modernización de **BPlaboral** desde el sistema PHP heredado (`C:\proyectos\bpl\app`) hacia una
solución .NET mantenible.

Repositorio de trabajo: `https://github.com/acamposve/bplaboralnet`

## Alcance de esta entrega

| Incluido | Fuera de alcance (postergado) |
| --- | --- |
| Valoración de cargos: 14 factores (administrativa) y 12 factores (planta/taller) | Beneficios |
| Centinela `999` (acreditación por experiencia laboral): `acreditacion = 1`, nunca suma, no altera grado ni banda | Evaluación de desempeño |
| Umbrales mínimos obligatorios **230** (administrativa) y **290** (planta/taller) que bloquean el guardado; por debajo, sin grado | Matriz de nómina completa |
| Bandas salariales mensuales/anuales y bandas por grado | Factor anual y autorizaciones por departamento |
| Segmentación por **porcentaje del máximo observado** (antes llamada "percentiles") | Persistencia en base de datos (hoy: almacén JSON provisional) |
| Esqueleto de importación de datos históricos acotado por ámbito (inquilino/organización/empresa), con autorización local fail-closed, importes canónicos y reconciliación por checksum; dry-run por defecto e idempotente | |

**Beneficios y desempeño no se implementan y no se inventan reglas.** Quedan marcados como
postergados hasta disponer de casos numéricos aprobados por el dueño del producto.

## Stack

- .NET `net10.0`, SDK fijado en `global.json` (`11.0.100`, `rollForward: latestFeature`).
- Gestión central de paquetes (`Directory.Packages.props`), solución en formato `.slnx`.
- `TreatWarningsAsErrors`, `Nullable` e `ImplicitUsings` habilitados.
- Pruebas con xUnit.

## Estructura

```
src/BPlaboral.Domain/        Valoración, factores, grados, bandas, paquete anual (sin framework)
src/BPlaboral.Application/   Casos de uso de importación y puertos
src/BPlaboral.Importer/      Consola de importación (dry-run por defecto)
src/BPlaboral.Api/           API mínima (health, valoración, bandas, segmentos por % del máximo, importación)
tests/BPlaboral.Domain.Tests/ Pruebas numéricas de borde
docs/domain/valuation-rules.md  Reglas extraídas del PHP, con cita archivo:línea
```

## Verificación

```powershell
dotnet build BPlaboral.slnx -warnaserror
dotnet test  BPlaboral.slnx
```

## Gobernanza

`main` está protegida: Pull Request obligatorio, force push y borrado bloqueados, y `acamposve`
como único actor con bypass. Ver [docs/governance/branching-and-pr-flow.md](docs/governance/branching-and-pr-flow.md).
