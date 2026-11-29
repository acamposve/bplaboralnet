# Reglas de negocio extraídas del sistema PHP heredado

Documento de trazabilidad. **Cada regla está citada con `archivo:línea` del código PHP original**
(`C:\proyectos\bpl\app`), que no se modifica. Lo que el código no determina se marca como
hipótesis a validar con el dueño del producto, no como requisito.

## 1. Valoración de cargos

| # | Regla | Evidencia |
| --- | --- | --- |
| 1 | Dos familias con tablas separadas: administrativa (`categoria = 1`, 14 factores, `valoracioncargosadmon`) y planta/taller (`categoria = 2`, 12 factores, `valoracioncargostaller`). | `cargos/class.crud.php:1311-1312`, `:1330-1331`, `:285`, `:405` |
| 2 | El puntaje total es una **suma aritmética simple, sin ponderaciones**: 14 sumandos en administrativa, 12 en planta (la familia de planta omite `supervision` y `financiera`). | `cargos/assets/js/valoracion-adm.js:424`, `cargos/assets/js/valoracion-taller.js:392` |
| 3 | Rangos por factor (administrativa): educación 17–125, experiencia 25–125, problemas 37–150, supervisión 17–100, financiera 15–60, maquinaria 17–50, contactos 10–40, decisiones 20–80, información 17–70, esfuerzo 10–30, mental 15–60, sensorial 7–30, ambiente 10–30, riesgo 17–50. | `valoracion-adm.js:449,477,502,528,554,579,604,630,655,680,706,732,758,783` |
| 4 | Rangos por factor (planta/taller): educación 40–120, experiencia 24–120, problemas 46–140, maquinaria 66–200, contactos 17–50, decisiones 6–20, información 6–20, esfuerzo 20–60, mental 12–60, sensorial 12–60, ambiente 20–60, riesgo 30–90. | `valoracion-taller.js:416,444,469,496,521,546,570,596,621,646,671,696` |
| 5 | **Grado por intervalo inclusivo**: `minimo <= puntaje AND maximo >= puntaje`. El número de grados es configurable por empresa. | `cargos/class.crud.php:1311-1312`, `:1330-1331` |
| 6 | Mínimos del formato detallado: 230 (administrativa) y 290 (planta). Con puntaje inferior, el grado se deja vacío (cargos en entrenamiento). | `cargos/valoracion-adm.php:135-137`, `cargos/valoracion-taller.php:108-110`, `valoracion-adm.js:858`, `valoracion-taller.js:755` |

## 2. El centinela `999` — qué es realmente

`999` **no es un puntaje**. Es el valor de la opción de interfaz que marca
**"acreditación por experiencia laboral"**:

- Al seleccionarlo, la interfaz pone `educacion` en `0`, deja el campo editable y **no lo suma** al
  total (`cargos/valoracion-taller.php:386-388`; bloque "ACREDITACIÓN POR EXPERIENCIA LABORAL" en
  `:355-362`; `valoracion-adm.js:161-165`, `valoracion-taller.js:177-181`).
- El backend **solo persiste una marca booleana** `acreditacion = 1` (o `0`), nunca el valor 999
  (`cargos/class.crud.php:277-282`, `:398-403`).
- El puntaje real de educación se digita a mano y sigue sujeto al rango del factor.

En consecuencia, en la solución .NET el centinela `999` se modela como marca (`acreditacion`) y
**no** como valor numérico de puntaje. Un `999` que llegue como puntaje de factor es un error de
entrada y se rechaza con excepción de dominio explícita.

### Regla confirmada por el dueño del producto

El `999` es **exclusivamente** acreditación por experiencia laboral, y su efecto es acotado:

| Aspecto | Comportamiento |
| --- | --- |
| Columna persistida | `acreditacion = 1` (y `0` cuando no aplica) |
| Puntaje total | **Nunca** se suma. El total es idéntico con y sin acreditación |
| Grado | **No** se modifica |
| Banda salarial | **No** se modifica |

En dominio se expone como `JobValuation.Acreditacion` (`int`, 1/0) y `JobValuation.CreditByLaborExperience`.
El grado se resuelve con `TotalScore` sin consultar la marca, y las bandas son función únicamente del
grado y de la configuración salarial, no de la valoración.

> **Hipótesis pendiente (menor):** ¿el puntaje de educación digitado manualmente tiene un tope propio
> distinto del rango del factor? Hoy se aplica el rango del factor.

## 3. Bandas salariales

| # | Regla | Evidencia |
| --- | --- | --- |
| 7 | Banda mensual: `min = round(base, 2)`; `medio = round(min + min * pasos, 2)`; `max = round(medio + medio * pasos, 2)`. La progresión es **compuesta**, no sobre una base fija. | `matriz-resultados/class.crud.php:136-138`, `:153-155` |
| 8 | Banda del grado siguiente: su `min` es `round(min_anterior + min_anterior * grados, 2)`. | `matriz-resultados/class.crud.php:136-138` |
| 9 | Banda anual del **primer grado**: mezcla bases mensuales (`medio_anual` se calcula sobre `minimo`, `maximo_anual` sobre `medio`). En los grados siguientes se usan bases anuales. **Defecto conocido que se reproduce tal cual**, no se "arregla" sin decisión. | `matriz-resultados/class.crud.php:147-148` |
| 10 | Diferencia real frente a banda: `ROUND(real - banda, 2)`. | `matriz-resultados/class.crud.php:215-252` |
| 11 | Sugerencia de `sueldomin`: `MIN(campo) - MIN(campo) * 0.20`. | `matriz-jerarquizacion/class.crud.php:551-552` |

## 3-bis. Umbrales mínimos obligatorios: 230 y 290

**Regla confirmada por el dueño del producto.** Son umbrales **obligatorios**:

| Familia | Mínimo | Efecto |
| --- | --- | --- |
| Administrativa | **230** | Bloquea el guardado por debajo del mínimo |
| Planta / taller | **290** | Bloquea el guardado por debajo del mínimo |

Cuando el cargo queda por debajo del mínimo correspondiente **permanece sin grado asignado**, aunque
alguna banda de la escala cubra ese puntaje. El control es de borde inclusivo: `230` y `290` ya son
válidos.

En el original (`valoracion-adm.php:135-137`, `valoracion-taller.php:108-110`, y la validación de
`valoracion-adm.js:858` / `valoracion-taller.js:755`) el control era una validación de interfaz. Aquí
es una regla de dominio (`DetailedMinimumPolicy`) que:

- expone `IsMet` / `EnsureMet` y lanza `MinimumScoreNotMetException` con familia, mínimo y puntaje real;
- `JobValuation.EnsureSavable()` es la puerta que debe invocar todo camino de guardado;
- `JobValuation.AssignGrade` y `DetailedMinimumPolicy.AssignGrade` devuelven `null` por debajo del mínimo.

**Nota de alcanzabilidad (hecho verificado):** con los rangos de factores vigentes, la suma de los
mínimos de cada factor es **234** en administrativa y **299** en planta/taller, ambas por encima de su
umbral. Es decir, hoy ninguna valoración construida con factores válidos puede quedar por debajo del
mínimo. El control se mantiene como **invariante defensiva** frente a cambios de catálogo, datos
importados de otras fuentes o cargas parciales. La prueba
`LowestReachableScore_IsNotBelowTheMandatoryMinimum` fija esa cota: si alguien relaja un rango y rompe
el umbral, la suite falla de inmediato.

## 4. Porcentajes relativos al máximo observado (antes llamados "percentiles")

**Los "percentiles" del sistema no son cuantiles estadísticos.** El máximo se toma con
`MAX(paqueteanual)` y los intervalos se cortan en el 75 %, 50 % y 25 % de **ese máximo**:

| Código | Intervalo |
| --- | --- |
| 1 | `>= 75 %` del máximo y `<= máximo` |
| 2 | `>= 50 %` y `< 75 %` |
| 3 | `>= 25 %` y `< 50 %` |
| 4 | `< 25 %` |
| 99 | sin filtro |

Evidencia: `matriz-resultados/class.crud.php:2498-2535`; selector en
`matriz-resultados/percentiles.php:193-223`.

### Decisión confirmada por el dueño del producto

- **Se mantiene el cálculo** actual, relativo al máximo observado.
- **Se corrige la nomenclatura** en dominio, API, interfaz y documentación para no confundirlo con
  percentiles estadísticos reales.

En consecuencia, el código y la API **no usan la palabra "percentil"**: hablan de segmentos y de
porcentaje del máximo observado.

| Antes | Ahora |
| --- | --- |
| `POST /api/percentiles/segments` | `POST /api/annual-packages/relative-segments` |
| `PercentileRequest` / `PercentileResponse` / `PercentileSegmentResponse` | `AnnualPackageSegmentsRequest` / `AnnualPackageSegmentsResponse` / `AnnualPackageSegmentResponse` |
| `InvalidPercentileInputException` | `InvalidAnnualPackageDistributionException` |
| "Paquete Anual por encima del percentil 75" | "Paquete anual desde el 75 % del máximo observado hasta el máximo (incluye el máximo)" |

La clase `AnnualPackageDistribution` expone `RelativePercentOfMaximum(valor)` para que la interfaz
muestre «62,5 % del máximo observado» en lugar de un percentil inexistente.

**Borde heredado que se conserva:** si el máximo observado es `0`, el umbral del 75 % también es `0`,
de modo que todos los valores caen en el segmento 1. Se fija con prueba para que un cambio de criterio
sea visible, no se "mejora" por suposición.

## 5. Paquete anual

Se **ingresa o importa directamente**. No se recalcula, no se deriva de otro campo y **no se
sobrescribe a ciegas**: la importación exige confirmación explícita para sobrescribir un valor
existente distinto.

## 6. Reglas no implementadas (postergadas)

- **Beneficios**: postergado hasta tener casos numéricos aprobados.
- **Evaluación de desempeño**: postergado hasta tener casos numéricos aprobados.

No existen entidades, tablas, fórmulas ni pruebas de estos módulos en la solución.

## 7. Hallazgos del PHP no replicados

- `valoracion-adm.js:628-652`: el `case "decisiones"` no tiene `break` y cae en `case "informacion"`.
  Es un defecto de interfaz sin efecto numérico; no se replica.
- El formulario administrativo no renderiza la opción `999` aunque el backend la soporta para ambas
  familias.
- Puntaje y grado se duplican en la tabla `cargos` (`class.crud.php:328-339`): deuda de
  desnormalización que **no** se replica.

## 8. Límites conocidos de esta entrega

Riesgos aceptados del andamiaje actual. No son reglas de negocio y no se corrigen sin decisión
explícita del dueño del producto.

| # | Límite | Qué implica hoy | Qué lo cierra |
| --- | --- | --- | --- |
| C1 | **La API no tiene autenticación.** `BPlaboral.Api` expone `/api/valuations`, `/api/salary-bands`, `/api/annual-packages/relative-segments` y `/api/imports/preview` sin middleware de autenticación ni autorización: no hay `UseAuthentication`/`UseAuthorization` y ningún endpoint está protegido. | Cualquiera que alcance el puerto puede calcular valoraciones, bandas salariales y `sueldomin` a partir de los datos cargados. **No debe exponerse fuera de localhost ni publicarse en un entorno compartido**, y no se despliega detrás de un proxy público mientras esto siga así. Es un andamiaje para validar el dominio, no un servicio. | Un esquema de identidad decidido (token del emisor que corresponda, scopes por empresa) y el middleware que lo exige en cada endpoint; hasta entonces la única defensa es no publicarla. |
| C2 | **El parseo de importes es ambiguo** con un único punto y tres dígitos a la derecha: `"1.234"` se interpreta como el decimal **1,234** (mil doscientos treinta y cuatro milésimas), no como mil doscientos treinta y cuatro. En `BPlaboral.Application.ImportPayrollUseCase.TryParseAmount` solo se normaliza la coma cuando el texto **no** contiene punto, y el parseo se hace con `CultureInfo.InvariantCulture` y `AllowDecimalPoint`: el punto siempre es separador decimal y los separadores de miles nunca se aceptan (`"1.234,56"` se rechaza por completo). | Un origen que exporte miles con punto (formato es-VE/co) subestima el importe en un factor de 1000 sin producir ningún error: `1.234` entra como `1.234`. El informe de vista previa (`ConsoleReportWriter`, `ImportPayrollUseCase.DescribeDecision`) muestra la **decisión** por fila, no el **importe parseado**, así que el error no se ve antes de aplicar los cambios: se descubre en los datos ya escritos. | Una decisión de formato del dueño del producto (formato de entrada declarado por columna o por archivo, o rechazo de importes ambiguos) y, en paralelo, mostrar el importe normalizado en la vista previa para que la simulación sirva como control. Ambas cosas se implementan juntas: normalizar sin decidir el formato solo cambia el error de sitio. |
