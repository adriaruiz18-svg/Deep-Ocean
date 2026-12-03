using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class MovimientoPez2D : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 5f;
    public float fuerzaSalto = 11f;

    [Header("Fisica")]
    public float gravedad = 3f;

    [Header("Orientacion")]
    public bool mirarDerechaPorDefecto = true;

    private Rigidbody2D rb;
    private BoxCollider2D col;
    private SpriteRenderer[] sprites;

    private float movimientoHorizontal;
    private bool solicitarSalto;
    private bool enSuelo;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<BoxCollider2D>();

        sprites = GetComponentsInChildren<SpriteRenderer>(true);

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravedad;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // para que OnCollisionStay2D siempre se llame
        rb.simulated = true;

        col.isTrigger = false;

        // Material sin rozamiento: evita que el pez se quede pegado a las paredes
        PhysicsMaterial2D sinRozamiento = new PhysicsMaterial2D("SinRozamiento");
        sinRozamiento.friction = 0f;
        sinRozamiento.bounciness = 0f;
        col.sharedMaterial = sinRozamiento;
    }

    void Update()
    {
        movimientoHorizontal = 0f;

        if (Keyboard.current == null)
            return;

        // A: izquierda
        if (Keyboard.current.aKey.isPressed)
        {
            movimientoHorizontal = -1f;
            MirarIzquierda();
        }
        // D: derecha
        else if (Keyboard.current.dKey.isPressed)
        {
            movimientoHorizontal = 1f;
            MirarDerecha();
        }

        // ESPACIO: saltar
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            solicitarSalto = true;
        }
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        Vector2 velocidadActual = rb.linearVelocity;

        velocidadActual.x = movimientoHorizontal * velocidad;

        if (solicitarSalto && enSuelo)
        {
            velocidadActual.y = fuerzaSalto;
        }

        rb.linearVelocity = velocidadActual;

        solicitarSalto = false;

        // Se recalcula en cada paso de fisica:
        // OnCollisionStay2D lo vuelve a poner a true si sigue pisando suelo
        enSuelo = false;
    }

    void MirarIzquierda()
    {
        foreach (SpriteRenderer sprite in sprites)
        {
            if (sprite != null)
                sprite.flipX = mirarDerechaPorDefecto;
        }
    }

    void MirarDerecha()
    {
        foreach (SpriteRenderer sprite in sprites)
        {
            if (sprite != null)
                sprite.flipX = !mirarDerechaPorDefecto;
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contacto = collision.GetContact(i);

            if (contacto.normal.y > 0.5f)
            {
                enSuelo = true;
                return;
            }
        }
    }
}