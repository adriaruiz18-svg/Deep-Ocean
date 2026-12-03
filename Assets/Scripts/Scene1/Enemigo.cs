using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemigo : MonoBehaviour
{
    [Header("Vida")]
    public int vidaMaxima = 10;
    private int vidaActual;

    [Header("Movimiento")]
    public float velocidad = 2f;
    public float amplitudVertical = 3f;

    [Header("Ataque")]
    public GameObject proyectilEnemigoPrefab;
    public Transform puntoAtaque;
    public float cadenciaAtaque = 1.5f;
    public float velocidadProyectil = 7f;
    [Tooltip("Reutiliza los proyectiles (PoolObjetos) en vez de crear uno nuevo con Instantiate.")]
    public bool usarPool = true;

    [Header("Sonidos")]
    [Tooltip("Sonido en bucle mientras el enemigo se mueve")]
    public AudioClip sonidoMovimiento;
    [Range(0f, 1f)] public float volumenMovimiento = 0.5f;

    [Tooltip("Sonido que se reproduce al atacar")]
    public AudioClip sonidoAtaque;
    [Range(0f, 1f)] public float volumenAtaque = 1f;

    [Tooltip("Sonido que se reproduce al morir")]
    public AudioClip sonidoMuerte;
    [Range(0f, 1f)] public float volumenMuerte = 1f;

    [Header("Explosión")]
    [Tooltip("Opcional. Si lo dejas vacío se crea una explosión de partículas por código")]
    public GameObject explosionPrefab;
    [Tooltip("Animator del enemigo que contiene la animación de explosión")]
    public Animator animator;

    [Header("Feedback visual")]
    public SpriteRenderer spriteRenderer;
    public Color colorGolpe = Color.red;
    public float duracionParpadeo = 0.15f;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private Transform pez;
    private ControladorPez controlador;
    private Color colorOriginal = Color.white;
    private Coroutine parpadeoActual;
    private float yInicial;
    private float tiempo;
    private float proximoAtaque;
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

    void Awake() { RegistroEnemigos.enemigos1.Add(this); }
    public bool EstaMuerto => muerto;
    void OnDestroy() { RegistroEnemigos.enemigos1.Remove(this); }

    void Start()
    {
        vidaActual = vidaMaxima;

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        yInicial = rb.position.y;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        ConfigurarSonidoMovimiento();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            colorOriginal = spriteRenderer.color;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        controlador = FindFirstObjectByType<ControladorPez>();
        if (controlador != null) pez = controlador.transform;

        proximoAtaque = Time.time + cadenciaAtaque;
    }

    void ConfigurarSonidoMovimiento()
    {
        if (audioSource == null) return;

        if (sonidoMovimiento != null && !muerto)
        {
            audioSource.clip = sonidoMovimiento;
            audioSource.loop = true;
            audioSource.volume = volumenMovimiento;
            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        else
        {
            audioSource.loop = false;
            if (audioSource.clip == sonidoMovimiento)
                audioSource.Stop();
        }
    }

    void Update()
    {
        if (muerto) return;

        if (audioSource != null && sonidoMovimiento != null)
        {
            audioSource.volume = volumenMovimiento;
            if (audioSource.clip != sonidoMovimiento)
            {
                audioSource.clip = sonidoMovimiento;
                audioSource.loop = true;
            }
            if (!audioSource.isPlaying)
                audioSource.Play();
        }

        if (Time.time >= proximoAtaque)
        {
            Atacar();
            proximoAtaque = Time.time + cadenciaAtaque;
        }
    }

    void FixedUpdate()
    {
        if (muerto) return;

        tiempo += Time.fixedDeltaTime;
        float nuevaY = yInicial + Mathf.Sin(tiempo * velocidad) * amplitudVertical;

        if (Camera.main != null)
        {
            Camera cam = Camera.main;
            float limite = cam.orthographicSize - 0.8f;
            nuevaY = Mathf.Clamp(nuevaY, cam.transform.position.y - limite, cam.transform.position.y + limite);
        }

        rb.MovePosition(new Vector2(rb.position.x, nuevaY));
    }

    void Atacar()
    {
        if (proyectilEnemigoPrefab == null || pez == null) return;

        if (sonidoAtaque != null && audioSource != null)
            audioSource.PlayOneShot(sonidoAtaque, volumenAtaque);

        if (controlador != null && controlador.EstaMuerto) return;

        Vector3 origen = puntoAtaque != null ? puntoAtaque.position : transform.position;

        // Apunta al centro del dibujo del pez, no a su pivote (que esta desplazado
        // y hacia que los disparos salieran hacia atras al acercarte)
        Vector3 objetivo = controlador != null ? controlador.CentroActual : pez.position;

        Vector2 direccion = (Vector2)(objetivo - origen);
        if (direccion.sqrMagnitude < 0.0001f)
            direccion = Vector2.left;
        direccion.Normalize();

        GameObject bola = usarPool
            ? PoolObjetos.Obtener(proyectilEnemigoPrefab, origen, Quaternion.identity)
            : Instantiate(proyectilEnemigoPrefab, origen, Quaternion.identity);
        ProyectilEnemigo p = bola.GetComponent<ProyectilEnemigo>();
        if (p != null) p.Lanzar(direccion, velocidadProyectil);
    }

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

    void ReproducirSonidoMuerte()
    {
        if (sonidoMuerte == null) return;

        GameObject goAudio = new GameObject("SonidoMuerte");
        goAudio.transform.position = transform.position;

        AudioSource src = goAudio.AddComponent<AudioSource>();
        src.clip = sonidoMuerte;
        src.volume = volumenMuerte;
        src.playOnAwake = false;
        src.Play();

        Destroy(goAudio, sonidoMuerte.length + 0.2f);
    }

    void Morir()
    {
        if (muerto) return; // Evita que se ejecute dos veces
        muerto = true;

        if (audioSource != null)
        {
            audioSource.loop = false;
            audioSource.Stop();
        }

        // Contamos la muerte ya (igual que Enemigo2), no cuando termina la animación
        EnemigoRonda er = GetComponent<EnemigoRonda>();
        if (er != null) er.MarcarMuerto();

        ReproducirSonidoMuerte();
        CrearExplosion();

        // Desactivamos el collider inmediatamente para que no reciba más impactos
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Animación de explosión (trigger "Explosion"); desaparece cuando termina el clip
        if (Explosiones.ReproducirAnimacion(animator))
            Destroy(gameObject, Explosiones.DuracionAnimacion(animator, 0.6f));
        else
            Destroy(gameObject);
    }

    void CrearExplosion()
    {
        Explosiones.Crear(transform.position, explosionPrefab);
    }

    void OnDisable()
    {
        if (audioSource != null)
        {
            audioSource.loop = false;
            audioSource.Stop();
        }
    }
}