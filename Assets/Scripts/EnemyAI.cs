using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Patrol,
        Chase,
        Return
    }

    [Header("Referencias de Escena")]
    public Transform posA;
    public Transform posB;
    public Transform targetCharacter;

    [Header("Movimiento")]
    public float speed = 3.5f;
    public float rotationSpeed = 10f;
    public float minDistance = 2f;

    [Header("Detección Visual (Parte A)")]
    [Range(1f, 360f)]
    public float viewAngle = 90f;
    public float detectionRange = 8f;

    [Header("Abandono de Persecución (Parte B - Opción B)")]
    [Tooltip("Distancia máxima X que el enemigo puede alejarse del segmento de patrulla AB.")]
    public float maxPatrolDistance = 8f;

    [Header("Estado Actual (Solo lectura)")]
    [SerializeField] private EnemyState currentState = EnemyState.Patrol;

    private Vector3 target;
    private Vector3 returnPoint;
    private Renderer enemyRenderer;

    private void Start()
    {
        if (posB != null)
        {
            target = posB.position;
        }

        enemyRenderer = GetComponent<Renderer>();
        UpdateVisualState();
    }

    private void Update()
    {
        if (posA == null || posB == null) return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                PingPong();
                if (Looking())
                {
                    ChangeState(EnemyState.Chase);
                }
                break;

            case EnemyState.Chase:
                Follower();

                // Condición de abandono (Opción B): distancia al segmento de patrulla AB
                Vector3 closestOnSegment = GetClosestPointOnSegment(transform.position, posA.position, posB.position);
                float sqrDistToPatrol = (transform.position - closestOnSegment).sqrMagnitude;

                if (targetCharacter == null || sqrDistToPatrol > maxPatrolDistance * maxPatrolDistance)
                {
                    returnPoint = closestOnSegment;
                    ChangeState(EnemyState.Return);
                }
                break;

            case EnemyState.Return:
                // Durante el retorno se ignora Looking() para evitar oscilaciones de estado
                ReturnToPatrol();
                break;
        }
    }

    /// <summary>
    /// 01 / Desplazamiento continuo entre posA y posB.
    /// </summary>
    private void PingPong()
    {
        RotateTowards(target);

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );

        Vector3 goals = target - transform.position;
        if (goals.sqrMagnitude < 0.001f)
        {
            target = (target == posB.position) ? posA.position : posB.position;
        }
    }

    /// <summary>
    /// 02 / Sigue al personaje sin avanzar si ya está dentro de minDistance.
    /// </summary>
    private void Follower()
    {
        if (targetCharacter == null) return;

        RotateTowards(targetCharacter.position);

        Vector3 direction = targetCharacter.position - transform.position;
        if (direction.sqrMagnitude > minDistance * minDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetCharacter.position,
                speed * Time.deltaTime
            );
        }
    }

    /// <summary>
    /// 03 - Parte A / Determina si el personaje está dentro del campo de visión y alcance.
    /// </summary>
    private bool Looking()
    {
        if (targetCharacter == null) return false;

        Vector3 direction = targetCharacter.position - transform.position;
        float sqrDistance = direction.sqrMagnitude;

        // Caso de distancia cero (el personaje está exactamente encima del enemigo)
        if (sqrDistance < 0.0001f) return true;

        // Comprobar distancia máxima de detección (usando distancias al cuadrado)
        if (sqrDistance > detectionRange * detectionRange) return false;

        // Producto punto entre el frente del enemigo y la dirección normalizada hacia el personaje
        Vector3 dirNormalized = direction.normalized;
        float dot = Vector3.Dot(transform.forward, dirNormalized);

        // Umbral del coseno para la mitad del ángulo total de visión
        float cosThreshold = Mathf.Cos((viewAngle * 0.5f) * Mathf.Deg2Rad);

        return dot >= cosThreshold;
    }

    /// <summary>
    /// Regresa físicamente al punto más cercano del segmento AB y luego reanuda PingPong().
    /// </summary>
    private void ReturnToPatrol()
    {
        RotateTowards(returnPoint);

        transform.position = Vector3.MoveTowards(
            transform.position,
            returnPoint,
            speed * Time.deltaTime
        );

        Vector3 toReturn = returnPoint - transform.position;
        if (toReturn.sqrMagnitude < 0.001f)
        {
            ChangeState(EnemyState.Patrol);
        }
    }

    /// <summary>
    /// Calcula el punto más cercano al segmento definido por A y B usando proyección vectorial.
    /// </summary>
    private Vector3 GetClosestPointOnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float abSqrMag = ab.sqrMagnitude;

        if (abSqrMag < 0.0001f) return a;

        float t = Vector3.Dot(point - a, ab) / abSqrMag;
        t = Mathf.Clamp01(t);

        return a + ab * t;
    }

    /// <summary>
    /// Mantiene la orientación frontal (transform.forward) coherente con la dirección de movimiento.
    /// </summary>
    private void RotateTowards(Vector3 destination)
    {
        Vector3 flatDir = destination - transform.position;
        flatDir.y = 0f;

        if (flatDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    private void ChangeState(EnemyState newState)
    {
        currentState = newState;
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        if (enemyRenderer == null) return;

        switch (currentState)
        {
            case EnemyState.Patrol:
                enemyRenderer.material.color = new Color(0.2f, 0.8f, 0.3f); // Verde: Patrullando
                break;
            case EnemyState.Chase:
                enemyRenderer.material.color = new Color(0.9f, 0.2f, 0.2f); // Rojo: Persiguiendo
                break;
            case EnemyState.Return:
                enemyRenderer.material.color = new Color(0.95f, 0.75f, 0.1f); // Amarillo: Retornando
                break;
        }
    }

    private void OnDrawGizmos()
    {
        // Dibujar ruta de patrulla A - B
        if (posA != null && posB != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(posA.position, posB.position);
            Gizmos.DrawWireSphere(posA.position, 0.3f);
            Gizmos.DrawWireSphere(posB.position, 0.3f);
        }

        // Dibujar cono de visión
        Vector3 leftBoundary = Quaternion.Euler(0, -viewAngle * 0.5f, 0) * transform.forward * detectionRange;
        Vector3 rightBoundary = Quaternion.Euler(0, viewAngle * 0.5f, 0) * transform.forward * detectionRange;

        Gizmos.color = (currentState == EnemyState.Chase) ? Color.red : Color.yellow;
        Gizmos.DrawRay(transform.position, leftBoundary);
        Gizmos.DrawRay(transform.position, rightBoundary);
        Gizmos.DrawLine(transform.position + leftBoundary, transform.position + rightBoundary);

        // Dibujar distancia mínima de seguimiento
        Gizmos.color = new Color(0f, 1f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, minDistance);
    }
}
