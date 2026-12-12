using UnityEngine;

/// <summary>
/// Controlador sencillo con WASD o flechas para probar el comportamiento del enemigo.
/// </summary>
public class SimplePlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;

    private void Start()
    {
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
        {
            rend.material.color = new Color(0.2f, 0.5f, 1f); // Azul para distinguir al jugador
        }
    }

    private void Update()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        Vector3 movement = new Vector3(h, 0f, v).normalized;
        transform.position += movement * moveSpeed * Time.deltaTime;
    }
}
