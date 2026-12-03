using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoRafaga : MonoBehaviour
{
    [Header("Vida")]
    public int vidaMaxima = 10;
    private int vidaActual;

    [Header("Movimiento")]
    public float velocidadEntrada = 5f;
    public float velocidadSalida = 7f;
    [Tooltip("A cuántas unidades del borde derecho se detiene para disparar")]
    public float distanciaAlBordeDerecho = 4f;
    [Tooltip("Cuánto sube y baja mientras está en pantalla")]
    public float amplitudOnda = 0.5f;
    public float frecuenciaOnda = 2f;
    [Tooltip("Margen vertical respecto a los bordes de la cámara")]
    public float paddingY = 1f;

    [Header("Ciclo")]
    public float pausaAntesDeDisparar = 0.5f;
    public float pausaDespuesDeDisparar = 0.8f;
    [Tooltip("Si está activo, vuelve a aparecer tras irse. Si no, se destruye")]
    public bool repetirCiclo = true;
    public float tiempoEntreApariciones = 2f;

    [Header("Ataque en ráfaga")]
    public GameObject proyectilEnemigoPrefab;
    public Transform puntoAtaque;
    public int numeroBolas = 5;
    public float velocidadProyectil = 6f;
    [Tooltip("Hacia dónde mira el enemigo (izquierda por defecto)")]
    public Vector2 direccionMirada = Vector2.left;
    [Tooltip("Las bolas salen con un ángulo aleatorio entre -X y +X grados respecto a la mirada")]
    public float anguloDispersion = 40f;
    [Tooltip("Si está activo, la mirada apunta al pez en el momento de disparar")]
    public bool apuntarAlPez = false;

    [Header("Explosión")]
    public GameObject explosionPrefab;
    [Tooltip("Animator del enemigo con la animación de explosión (trigger 'Explosion')")]
    public Animator animator;
    [Tooltip("Solo se usa si no se encuentra el clip de explosión en el Animator")]
    public float tiempoAnimacionMuerte = 0.6f;

    [Header("Feedback visual")]
    public SpriteRenderer spriteRenderer;
    public Color colorGolpe = Color.red;
    public float duracionParpadeo = 0.15f;

    private Rigidbody2D rb;
    private Transform pez;
    private Color colorOriginal = Color.white;
    private Coroutine parpadeoActual;
    private float yBase;
    private float tiempoOnda;
    private bool muerto;

    // Renderers cacheados: los usa Proyectil para la detección por área sin reservar memoria cada frame
    private Renderer[] renderers;
    public Renderer[] Renderers
    {
        get
        {
            if (renderers == null) renderers = GetComponentsInChildren<Renderer>();
            return renderers;
        }
    }

    void Awake() { RegistroEnemigos.rafagas.Add(this); }
    void OnDestroy() { RegistroEnemigos.rafagas.Remove(this); }
    public bool EstaMuerto => muerto;

    void Start()
    {
        vidaActual = vidaMaxima;

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            colorOriginal = spriteRenderer.color;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        ControladorPez controlador = FindFirstObjectByType<ControladorPez>();
        if (controlador != null) pez = controlador.transform;

        StartCoroutine(Ciclo());
    }

    // ---------- Ciclo: entra, dispara, sale ----------
    IEnumerator Ciclo()
    {
        while (!muerto)
        {
            Camera cam = Camera.main;
            if (cam == null) yield break;

            float mitadAncho = cam.orthographicSize * cam.aspect;
            float bordeDerecho = cam.transform.position.x + mitadAncho;
            float xFuera = bordeDerecho + 2f;
            float xParada = bordeDerecho - distanciaAlBordeDerecho;

            float minY = cam.transform.position.y - cam.orthographicSize + paddingY;
            float maxY = cam.transform.position.y + cam.orthographicSize - paddingY;

            // Aparece fuera de la pantalla, a una altura aleatoria
            yBase = Random.Range(minY, maxY);
            tiempoOnda = 0f;
            Colocar(xFuera);

            // Entra hacia la izquierda
            while (rb.position.x > xParada && !muerto)
            {
                Mover(Mathf.Max(xParada, rb.position.x - velocidadEntrada * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }

            // Pausa, dispara y pausa
            yield return Esperar(pausaAntesDeDisparar);
            if (muerto) yield break;
            Disparar();
            yield return Esperar(pausaDespuesDeDisparar);

            // Se va hacia la derecha
            while (rb.position.x < xFuera && !muerto)
            {
                Mover(rb.position.x + velocidadSalida * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }

            if (muerto) yield break; // si murió, la animación de explosión se encarga de destruirlo

            if (!repetirCiclo)
            {
                Destroy(gameObject);
                yield break;
            }

            yield return new WaitForSeconds(tiempoEntreApariciones);
        }
    }

    IEnumerator Esperar(float segundos)
    {
        float t = 0f;
        while (t < segundos && !muerto)
        {
            t += Time.fixedDeltaTime;
            Mover(rb.position.x); // sigue ondulando
            yield return new WaitForFixedUpdate();
        }
    }

    void Colocar(float x)
    {
        Vector2 p = new Vector2(x, yBase);
        transform.position = p;
        rb.position = p;
    }

    void Mover(float x)
    {
        tiempoOnda += Time.fixedDeltaTime;
        float y = yBase + Mathf.Sin(tiempoOnda * frecuenciaOnda) * amplitudOnda;
        rb.MovePosition(new Vector2(x, y));
    }

    // ---------- Ataque: varias bolas en direcciones aleatorias ----------
    void Disparar()
    {
        if (proyectilEnemigoPrefab == null)
        {
            Debug.LogWarning("EnemigoRafaga: falta asignar el Proyectil Enemigo Prefab.");
            return;
        }

        Vector3 origen = puntoAtaque != null ? puntoAtaque.position : transform.position;

        Vector2 mirada = direccionMirada.normalized;
        if (apuntarAlPez && pez != null)
            mirada = ((Vector2)(pez.position - origen)).normalized;

        for (int i = 0; i < numeroBolas; i++)
        {
            float angulo = Random.Range(-anguloDispersion, anguloDispersion);
            Vector2 dir = Quaternion.Euler(0f, 0f, angulo) * mirada;

            GameObject bola = Instantiate(proyectilEnemigoPrefab, origen, Quaternion.identity);
            ProyectilEnemigo p = bola.GetComponent<ProyectilEnemigo>();
            if (p != null) p.Lanzar(dir, velocidadProyectil);
        }
    }

    // ---------- Daño ----------
    public void RecibirDaño(int cantidadDaño)
    {
        if (muerto) return;

        vidaActual -= cantidadDaño;

        if (spriteRenderer != null)
        {
            if (parpadeoActual != null) StopCoroutine(parpadeoActual);
            parpadeoActual = StartCoroutine(Parpadeo());
        }

        if (vidaActual <= 0)
            Morir();
    }

    IEnumerator Parpadeo()
    {
        spriteRenderer.color = colorGolpe;
        yield return new WaitForSeconds(duracionParpadeo);
        if (spriteRenderer != null)
            spriteRenderer.color = colorOriginal;
        parpadeoActual = null;
    }

    void Morir()
    {
        if (muerto) return;
        muerto = true;

        EnemigoRonda er = GetComponent<EnemigoRonda>();
        if (er != null) er.MarcarMuerto();

        CrearExplosion();

        // Sin colliders para que no reciba más impactos ni haga daño mientras explota
        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        // Animación de explosión (trigger "Explosion"); desaparece cuando termina el clip
        if (Explosiones.ReproducirAnimacion(animator))
            Destroy(gameObject, Explosiones.DuracionAnimacion(animator, tiempoAnimacionMuerte));
        else
            Destroy(gameObject);
    }

    void CrearExplosion()
    {
        Explosiones.Crear(transform.position, explosionPrefab);
    }
}