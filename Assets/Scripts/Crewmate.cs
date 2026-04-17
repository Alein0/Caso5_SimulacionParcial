using System.Collections.Generic;
using UnityEngine;

public class Crewmate : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 2f;
    public float visionRange = 2f;
    public float explorationRange = 5f;
    public float fleeRange = 6f;
    public bool isAlive = true;

    [Header("Task")]
    public float taskProgress = 0f;
    private TaskStation currentStation;

    private CrewmateState state = CrewmateState.Exploring;
    private Vector3 destination;
    private Transform knownTraitor;
    private Rigidbody2D rb;
    private float h;

    private float destinationTimer;
    private float stuckTimer;
    private Vector3 lastPos;
    private float distToStationLast = Mathf.Infinity;

    private const float DEST_CHANGE_TIME = 8f;
    private const float STUCK_TIME = 1.5f;
    private const float MOVE_THRESHOLD = 0.05f;
    private const float ARRIVAL_DISTANCE = 0.7f;
    private const float STOP_DISTANCE = 0.1f;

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
        if (!isAlive) return; // Si está muerto, no hacer nada
        h = deltaH;// Guardar el tiempo del paso

        HandleState();

        if (state != CrewmateState.DoingTask)
        {
            Move();
            UpdateDestinationTimer();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void HandleState()
    {
        // Huir si ve traidor
        if (state == CrewmateState.Fleeing)
        {
            if (knownTraitor == null || Vector3.Distance(transform.position, knownTraitor.position) > fleeRange)
            {
                // El traidor se fue lejos
                knownTraitor = null;
                state = CrewmateState.Exploring;
                SelectNewDestination();
            }
            else if (knownTraitor != null)
            {
                destination = transform.position + (transform.position - knownTraitor.position).normalized * fleeRange;
            }
            return;
        }

        // Detectar traidor cercano
        if (TraitorInRange(out Transform traitor))
        {
            knownTraitor = traitor;
            state = CrewmateState.Fleeing;
            return;
        }

        // Estados de tarea
        if (state == CrewmateState.DoingTask)
        {
            DoTask();
            return;
        }

        if (state == CrewmateState.MovingToTask)
        {
            MoveToTask();
            return;
        }

        // Exploración
        TaskStation station = FindNearestStation();
        if (station != null && station.isAvailable)
        {
            currentStation = station;
            destination = station.transform.position;
            state = CrewmateState.MovingToTask;
            distToStationLast = Mathf.Infinity;
            return;
        }

        if (Vector3.Distance(transform.position, destination) < 0.15f)
            SelectNewDestination();
    }

    private void MoveToTask()
    {
        if (currentStation == null || !currentStation.isAvailable)
        {
            currentStation = null;
            state = CrewmateState.Exploring;
            SelectNewDestination();
            return;
        }

        destination = currentStation.transform.position;
        float distToStation = Vector3.Distance(transform.position, currentStation.transform.position);

        if (distToStation < ARRIVAL_DISTANCE || (distToStation > distToStationLast && distToStationLast < 1f))
        {
            taskProgress = 0f; // Reiniciar progreso
            state = CrewmateState.DoingTask; //Cambiar a DOING_TASK
            rb.linearVelocity = Vector2.zero; // Detener movimiento
            destination = transform.position;// Quedarse en el lugar
        }

        distToStationLast = distToStation;
    }

    private void DoTask()
    {
        if (currentStation == null || !currentStation.isAvailable)
        {
            currentStation = null;
            state = CrewmateState.Exploring;
            SelectNewDestination();
            return;
        }

        // Si ve traidor mientras hace tarea, abandonar
        if (TraitorInRange(out Transform t))
        {
            knownTraitor = t;
            currentStation = null;
            state = CrewmateState.Fleeing;
            return;
        }

        // ACUMULAR PROGRESO
        taskProgress += h;

        if (taskProgress >= currentStation.taskDuration)
        {
            Debug.Log($" {name} completó tarea {currentStation.name}");
            currentStation.CompleteTask();
            currentStation = null;
            taskProgress = 0f;
            state = CrewmateState.Exploring;
            SelectNewDestination();
        }
    }

    private void Move()
    {
        float distToDest = Vector3.Distance(transform.position, destination);

        // Si está muy cerca del destino, parar
        if (distToDest < STOP_DISTANCE)
        {
            rb.linearVelocity = Vector2.zero;
            stuckTimer = 0f;
            lastPos = transform.position;
            return;
        }

        Vector3 direction = (destination - transform.position).normalized;
        rb.MovePosition((Vector2)transform.position + (Vector2)direction * speed * h);

        // Detectar si está atrapado en una pared
        float movement = Vector3.Distance(transform.position, lastPos);
        if (state == CrewmateState.Exploring || state == CrewmateState.Fleeing)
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
        if (state != CrewmateState.Exploring || currentStation != null) return;

        destinationTimer += h;
        if (destinationTimer >= DEST_CHANGE_TIME)
        {
            SelectNewDestination();
            destinationTimer = 0f;
        }
    }

    private void SelectNewDestination()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;// Ángulo aleatorio
        float distance = Random.Range(2f, explorationRange);
        destination = transform.position + new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f);
    }

    //Ver al traidor matar a alguien
    public void WitnessKill(Transform traitor)
    {
        knownTraitor = traitor;
        state = CrewmateState.Fleeing;
    }

    private bool TraitorInRange(out Transform traitorTransform)
    {
        Collider2D hit = Physics2D.OverlapCircle(transform.position, visionRange, LayerMask.GetMask("Traitors"));
        traitorTransform = hit?.transform;
        return hit != null;
    }

    private TaskStation FindNearestStation()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, visionRange, LayerMask.GetMask("Stations"));
        TaskStation nearest = null;
        float minDist = Mathf.Infinity;

        foreach (Collider2D c in hits)
        {
            TaskStation st = c.GetComponent<TaskStation>();
            if (st != null && st.isAvailable)
            {
                float d = Vector3.Distance(transform.position, st.transform.position);
                if (d < minDist)
                {
                    minDist = d;
                    nearest = st;
                }
            }
        }
        return nearest;
    }

    public void Die()
    {
        isAlive = false;
        rb.linearVelocity = Vector2.zero;
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, visionRange);
    }
}