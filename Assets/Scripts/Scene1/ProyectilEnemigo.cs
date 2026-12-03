using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ProyectilEnemigo : MonoBehaviour
{
    [Header("Configuración del Proyectil")]
    public int daño = 1;
    public float tiempoDeVida = 4f;

    private Rigidbody2D rb;
    private bool yaImpacto;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Los colliders de la bola son trigger, pero la detección real se hace por área
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.isTrigger = true;
    }

    void Start()
    {
        Destroy(gameObject, tiempoDeVida);
    }

    public void Lanzar(Vector2 direccion, float velocidad)
    {
        rb.linearVelocity = direccion.normalized * velocidad;
    }

    void Update()
    {
        if (yaImpacto) return;

        Vector2 pos = transform.position;

        foreach (VidaPez pez in FindObjectsByType<VidaPez>(FindObjectsSortMode.None))
        {
            if (pez.AreaImpacto.Contains(pos))
            {
                Impactar(pez);
                return;
            }
        }
    }

    void Impactar(VidaPez pez)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        pez.RecibirDaño(daño);
        Destroy(gameObject);
    }
}