using UnityEngine;

public class TaskStation : MonoBehaviour
{
    [Header("Settings")]
    public float taskDuration = 3f;
    public float cooldown = 10f;
    public bool isAvailable = true;

    private float cooldownTimer;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateColor();
    }

    public void Simulate(float h)
    {
        if (!isAvailable)
        {
            cooldownTimer += h;
            if (cooldownTimer >= cooldown)
            {
                isAvailable = true;
                cooldownTimer = 0f;
                UpdateColor();
            }
        }
    }

    public void CompleteTask()
    {
        isAvailable = false;
        cooldownTimer = 0f;
        UpdateColor();
    }

    private void UpdateColor()
    {
        if (spriteRenderer != null)
            spriteRenderer.color = isAvailable ? Color.red : Color.green;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isAvailable ? Color.red : Color.green;
        Gizmos.DrawWireCube(transform.position, Vector3.one);
    }
}