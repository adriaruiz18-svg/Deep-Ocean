using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Control de plataformas estilo Mario Bros:
/// A/D o flechas = moverse, Espacio/W/Flecha arriba = saltar (mantener = salto más alto),
/// Shift = correr.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ControladorPlataformas : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 6f;
    public float velocidadCorrer = 9f;
    public float aceleracion = 60f;
    public float frenado = 70f;

    [Header("Salto")]
    public float fuerzaSalto = 14f;
    public float gravedad = 4f;
    [Tooltip("Gravedad extra al caer (da sensación de peso)")]
    public float multiplicadorCaida = 1.6f;
    [Range(0.1f, 1f)]
    [Tooltip("Al soltar el botón en la subida, la velocidad vertical se multiplica por esto")]
    public float cortarSalto = 0.5f;
    [Tooltip("Margen para saltar justo después de salir de una plataforma")]
    public float tiempoCoyote = 0.1f;
    [Tooltip("Margen para que cuente un salto pulsado justo antes de aterrizar")]
    public float bufferSalto = 0.12f;

    [Header("Pantalla")]
    [Tooltip("El personaje nunca sale de la pantalla (izquierda, derecha, arriba ni abajo)")]
    public bool mantenerEnPantalla = true;

    [Header("Sprite")]
    [Tooltip("Márcalo si tu sprite original mira a la derecha")]
    public bool spriteMiraDerecha = true;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Collider2D col;
    private Camera cam;

    private float dirX;
    private bool correr;
    private bool enSuelo;
    private bool contactoSuelo;
    private float ultimoTiempoSuelo = -999f;
    private float ultimoPulsoSalto = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravedad;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // Sin fricción para que no se quede pegado a las paredes
        rb.sharedMaterial = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };

        sr = GetComponentInChildren<SpriteRenderer>();
        col = GetComponent<Collider2D>();
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null) return;

        dirX = 0f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) dirX += 1f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) dirX -= 1f;
        correr = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;

        bool saltoPulsado = k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
        bool saltoSoltado = k.spaceKey.wasReleasedThisFrame || k.wKey.wasReleasedThisFrame || k.upArrowKey.wasReleasedThisFrame;

        if (saltoPulsado) ultimoPulsoSalto = Time.time;
        if (enSuelo) ultimoTiempoSuelo = Time.time;

        // Salto con coyote time + buffer
        if (Time.time - ultimoPulsoSalto <= bufferSalto && Time.time - ultimoTiempoSuelo <= tiempoCoyote)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerzaSalto);
            ultimoPulsoSalto = -999f;
            ultimoTiempoSuelo = -999f;
            enSuelo = false;
        }

        // Salto variable: soltar el botón corta la subida
        if (saltoSoltado && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * cortarSalto);

        // Girar el sprite
        if (sr != null && Mathf.Abs(dirX) > 0.01f)
            sr.flipX = spriteMiraDerecha ? dirX < 0f : dirX > 0f;
    }

    void FixedUpdate()
    {
        enSuelo = contactoSuelo;
        contactoSuelo = false;

        float objetivoVx = dirX * (correr ? velocidadCorrer : velocidad);
        float acel = Mathf.Abs(objetivoVx) > 0.01f ? aceleracion : frenado;
        float vx = Mathf.MoveTowards(rb.linearVelocity.x, objetivoVx, acel * Time.fixedDeltaTime);
        float vy = rb.linearVelocity.y;

        rb.gravityScale = vy < 0f ? gravedad * multiplicadorCaida : gravedad;
        rb.linearVelocity = new Vector2(vx, vy);
    }

    // Se ejecuta al final de cada frame: pase lo que pase (salto, cámara, empujón), el personaje
    // se queda dentro de lo que ve la cámara. Usa el collider, así que cuenta el tamaño real.
    void LateUpdate()
    {
        if (!mantenerEnPantalla) return;

        if (cam == null) cam = Camera.main;
        if (cam == null || !cam.orthographic) return;

        Bounds b;
        if (col != null && col.enabled) b = col.bounds;
        else if (sr != null) b = sr.bounds;
        else return;

        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;
        Vector3 c = cam.transform.position;

        float minX = c.x - mitadAncho + b.extents.x;
        float maxX = Mathf.Max(minX, c.x + mitadAncho - b.extents.x);
        float minY = c.y - mitadAlto + b.extents.y;
        float maxY = Mathf.Max(minY, c.y + mitadAlto - b.extents.y);

        float dx = 0f;
        float dy = 0f;
        if (b.center.x < minX) dx = minX - b.center.x;
        else if (b.center.x > maxX) dx = maxX - b.center.x;
        if (b.center.y < minY) dy = minY - b.center.y;
        else if (b.center.y > maxY) dy = maxY - b.center.y;

        if (dx == 0f && dy == 0f) return;

        rb.position += new Vector2(dx, dy);

        // Si empujaba contra el borde, anulamos esa velocidad para que no se quede "pegado" empujando
        Vector2 v = rb.linearVelocity;
        if ((dx > 0f && v.x < 0f) || (dx < 0f && v.x > 0f)) v.x = 0f;
        if ((dy > 0f && v.y < 0f) || (dy < 0f && v.y > 0f)) v.y = 0f;
        rb.linearVelocity = v;
    }

    void OnCollisionEnter2D(Collision2D c) { ComprobarSuelo(c); }
    void OnCollisionStay2D(Collision2D c) { ComprobarSuelo(c); }

    // Hay suelo si algún punto de contacto empuja hacia arriba
    void ComprobarSuelo(Collision2D c)
    {
        for (int i = 0; i < c.contactCount; i++)
        {
            if (c.GetContact(i).normal.y > 0.6f)
            {
                contactoSuelo = true;
                return;
            }
        }
    }
}