using UnityEngine;

public class Traitor : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 2.5f;
    public float visionRange = 2f;
    public float killRange = 1.2f;
    public float explorationRange = 5f;
    public float killCooldown = 5f;
    public float hideDuration = 2f;
    public bool isAlive = true;

    private TraitorState state = TraitorState.Exploring;
    private Vector3 destination;
    private Crewmate targetCrewmate;
    private Rigidbody2D rb;
    private float h;

    private float killTimer;
    private float hideTimer;
    private float destinationTimer;
    private float stuckTimer;
    private Vector3 lastPos;

    private const float DEST_CHANGE_TIME = 8f;
    private const float STUCK_TIME = 1.5f;
    private const float MOVE_THRESHOLD = 0.05f;
    private const float STOP_DISTANCE = 0.1f;
    private const float WITNESS_RADIUS = 3f;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>() ?? gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        destination = transform.position;
        lastPos = transform.position;
        SelectNewDestination();
    }

    public void Simulate(float deltaH)
    {
        if (!isAlive) return;
        h = deltaH;
        killTimer += h;

        HandleState();

        if (state != TraitorState.Hiding)
            Move();// Moverse ( cuando está escondido no)
        else
            rb.linearVelocity = Vector2.zero; //quieto al estar escondido

        UpdateDestinationTimer();
    }

    private void HandleState()
    {
        switch (state)
        {
            case TraitorState.Exploring:
                if (killTimer < killCooldown || (targetCrewmate = FindIsolatedCrewmate()) == null)
                {
                    if (Vector3.Distance(transform.position, destination) < 0.15f)
                        SelectNewDestination();
                }
                else
                {
                    state = TraitorState.Hunting;
                }
                break;

            case TraitorState.Hunting:
                if (targetCrewmate == null || !targetCrewmate.isAlive || WitnessNearTarget(targetCrewmate))
                {
                    // El objetivo desapareció
                    targetCrewmate = null;
                    state = TraitorState.Exploring;
                    SelectNewDestination();
                }
                else
                {
                    destination = targetCrewmate.transform.position;
                    if (Vector3.Distance(transform.position, targetCrewmate.transform.position) < killRange)
                        state = TraitorState.Killing;
                }
                break;

            case TraitorState.Killing:
                if (targetCrewmate != null && targetCrewmate.isAlive)
                {
                    // Verificar si hay testigos
                    if (HasWitnessNear(targetCrewmate))
                        NotifyWitnesses(targetCrewmate.transform.position);//notificar a todos

                    Debug.Log($" {name} mató a {targetCrewmate.name}");
                    targetCrewmate.Die();
                    killTimer = 0f;
                }
                targetCrewmate = null;
                state = TraitorState.Hiding;
                hideTimer = 0f;
                break;

            case TraitorState.Hiding:
                hideTimer += h;
                if (hideTimer >= hideDuration)
                {
                    hideTimer = 0f;
                    state = TraitorState.Exploring;
                    SelectNewDestination();
                }
                break;
        }
    }

    private void Move()
    {
        float distToDest = Vector3.Distance(transform.position, destination);

        if (distToDest < STOP_DISTANCE)
        {
            rb.linearVelocity = Vector2.zero;
            stuckTimer = 0f;
            lastPos = transform.position;
            return;
        }

        Vector3 direction = (destination - transform.position).normalized;
        rb.MovePosition((Vector2)transform.position + (Vector2)direction * speed * h);

        float movement = Vector3.Distance(transform.position, lastPos);
        if (state == TraitorState.Exploring || state == TraitorState.Hunting)
        {
            stuckTimer = movement < MOVE_THRESHOLD ? stuckTimer + h : 0f;
            if (stuckTimer >= STUCK_TIME)
            {
                SelectNewDestination();
                stuckTimer = 0f;
            }
        }

        lastPos = transform.position;
    }

    private void UpdateDestinationTimer()
    {
        if (state != TraitorState.Exploring) return;

        destinationTimer += h;
        if (destinationTimer >= DEST_CHANGE_TIME)
        {
            SelectNewDestination();
            destinationTimer = 0f;
        }
    }

    private Crewmate FindIsolatedCrewmate()
    {
        // Buscar todos los tripulantes en rango de visión
        foreach (Collider2D c in Physics2D.OverlapCircleAll(transform.position, visionRange, LayerMask.GetMask("Crewmates")))
        {
            Crewmate cm = c.GetComponent<Crewmate>();
            if (cm != null && cm.isAlive && !WitnessNearTarget(cm))
                // Tripulante vivo Y aislado (sin testigos)
                return cm;
        }
        return null;
    }

    private bool WitnessNearTarget(Crewmate target)
    {
        foreach (Collider2D c in Physics2D.OverlapCircleAll(target.transform.position, WITNESS_RADIUS, LayerMask.GetMask("Crewmates")))
        {
            Crewmate other = c.GetComponent<Crewmate>();
            if (other != null && other != target && other.isAlive)
                return true;
        }
        return false;
    }

    private bool HasWitnessNear(Crewmate target)
    {
        foreach (Collider2D c in Physics2D.OverlapCircleAll(target.transform.position, WITNESS_RADIUS, LayerMask.GetMask("Crewmates")))
        {
            Crewmate cm = c.GetComponent<Crewmate>();
            if (cm != null && cm.isAlive && cm != target)
                return true;
        }
        return false;
    }

    private void NotifyWitnesses(Vector3 killPosition)
    {
        // Buscar todos los tripulantes dentro de 5 unidades del asesinato
        foreach (Collider2D c in Physics2D.OverlapCircleAll(killPosition, 5f, LayerMask.GetMask("Crewmates")))
        {
            Crewmate cm = c.GetComponent<Crewmate>();
            if (cm != null && cm.isAlive)
                // Notificar que vio un asesinato
                cm.WitnessKill(transform); // Pasar quién fue el asesino
        }
    }

    private void SelectNewDestination()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(2f, explorationRange);
        destination = transform.position + new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, visionRange);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, killRange);
    }
}