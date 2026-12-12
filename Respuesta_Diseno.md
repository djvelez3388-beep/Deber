# Respuesta de Diseño — Comportamiento de Enemigos en Unity (Parte B)

## 1. Comparación de las tres alternativas para abandonar la persecución

| Alternativa | Descripción | Ventajas | Limitaciones / Riesgos |
| :--- | :--- | :--- | :--- |
| **A. Distancia al personaje** | El enemigo deja de perseguir si el jugador se aleja más de `X` unidades de él. | Muy sencilla de calcular (una sola resta y `sqrMagnitude`). Natural si el jugador logra escapar corriendo más rápido. | **Problema del "kiting" (arrastre infinito):** si el jugador retrocede despacio manteniéndose a menos de `X` unidades, puede atraer al enemigo hasta el otro extremo del mapa, sacándolo por completo de su zona de vigilancia. |
| **B. Distancia al área de patrulla (segmento AB)** | El enemigo deja de perseguir si se aleja más de `X` unidades del punto más cercano del segmento entre `posA` y `posB`. | **Delimita un territorio real** alrededor de toda la ruta de patrulla (forma de cápsula). Impide que el jugador saque al enemigo de su zona. El retorno al punto más cercano del segmento es natural y eficiente. | Requiere calcular la proyección ortogonal sobre el segmento `AB` (un producto punto y `Mathf.Clamp01`), ligeramente más complejo que las otras opciones. |
| **C. Distancia a la última posición de patrulla** | Al detectar al jugador, se guarda la posición donde abandonó `PingPong()`. Si el enemigo se aleja más de `X` unidades de ese punto, regresa. | Fácil de implementar y evita el arrastre infinito. | **Territorio asimétrico:** si la ruta `AB` es larga y el enemigo detecta al jugador cerca de `A`, su radio `X` solo cubre alrededor de ese punto y podría abandonar la persecución incluso si el jugador corre hacia `B` (que sigue siendo parte de su propia ruta). |

---

## 2. Solución elegida y justificación

Se eligió la **Opción B: Distancia al área de patrulla (segmento AB)**, con el parámetro configurable `maxPatrolDistance` (`X`) en el Inspector.

### ¿Por qué es la mejor opción?
1. **Evita el exploit de arrastre:** El enemigo tiene un territorio claro vinculado a su ruta `AB`. Sin importar qué tan lento retroceda el jugador, en cuanto el enemigo cruce el límite `X` respecto al segmento, abandonará la persecución.
2. **Coherencia espacial:** Todo el recorrido entre `posA` y `posB` está protegido de forma uniforme, sin importar en qué punto de la patrulla ocurrió la detección.
3. **Retorno limpio y sin oscilaciones:** Al superar `maxPatrolDistance`, el enemigo guarda el punto más cercano del segmento (`returnPoint`), cambia al estado `EnemyState.Return` y **desactiva la comprobación de `Looking()`** hasta llegar físicamente a `returnPoint`. Al llegar, vuelve a `EnemyState.Patrol` y reanuda `PingPong()`.

### ¿Cómo se calcula el punto más cercano del segmento AB?
En `EnemyAI.cs` (`GetClosestPointOnSegment`):
1. Se calcula el vector del segmento: `ab = B - A`.
2. Se proyecta el vector desde `A` hasta el enemigo (`point - A`) sobre `ab`:
   `t = Vector3.Dot(point - A, ab) / ab.sqrMagnitude`
3. Se limita `t` al rango `[0, 1]` con `Mathf.Clamp01(t)` para garantizar que el punto quede dentro del segmento (y no en la recta infinita).
4. El punto más cercano es `closest = A + ab * t`, y se compara `(transform.position - closest).sqrMagnitude > maxPatrolDistance * maxPatrolDistance`.

---

## 3. Guía rápida para la sustentación

- **Producto punto (`Vector3.Dot`):** Con vectores unitarios (`transform.forward` y `direction.normalized`), el resultado es el coseno del ángulo entre ambos (`1` = justo al frente, `0` = a 90°, `-1` = detrás). Para un cono total de `90°`, el semiángulo es `45°` y el umbral es `Mathf.Cos(45° * Mathf.Deg2Rad) ≈ 0.707`.
- **Distancias al cuadrado (`sqrMagnitude`):** Evita calcular raíces cuadradas (`Mathf.Sqrt`) en cada fotograma, mejorando el rendimiento. Para que la comparación sea válida, ambos lados deben estar al cuadrado (ej. `direction.sqrMagnitude > minDistance * minDistance`).
- **Máquina de estados (`enum EnemyState`):** Garantiza que `PingPong()`, `Follower()` y `ReturnToPatrol()` nunca se ejecuten en el mismo fotograma y que durante `Return` no se reactive `Chase`.
