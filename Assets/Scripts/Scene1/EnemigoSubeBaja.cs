using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoSubeBaja : MonoBehaviour
{
    [Header("Vida")]
    public int vidaMaxima = 10;
    private int vidaActual;

    [Header("Movimiento")]
    [Tooltip("Velocidad al subir")]
    public float velocidadSubida = 3f;
    [Tooltip("Velocidad al bajar")]
    public float velocidadBajada = 5f;
    [Tooltip("Cuánto se sale de la cámara por arriba y por abajo (0 = justo en el borde)")]
    public float margenFueraCamara = 2f;
    [Tooltip("Pausa al llegar arriba o abajo (fuera de pantalla)")]
    public float pausaEnExtremos = 0.2f;
    [Tooltip("Si está marcado, baja boca abajo (se voltea en vertical arriba)")]
    public bool voltearAlGirar = true;

    [Header("Ataque")]
    public GameObject proyectilEnemigoPrefab;
    public Transform puntoAtaque;
    public float velocidadProyectil = 7f;
    [Min(1)] public int disparosPorSubida = 3;

    [Header("Sonidos")]
    [Tooltip("Sonido en bucle mientras el enemigo se mueve")]
    public AudioClip sonidoMovimiento;
    [Range(0f, 1f)] public float volumenMovimiento = 0.5f;

    [Tooltip("Sonido que se reproduce al atacar")]
    public AudioClip sonidoAtaque;
    [Range(0f, 1f)] public float volumenAtaque = 1f;

    [Tooltip("Sonido que se reproduce al explotar")]
    public AudioClip sonidoExplosion;
    [Range(0f, 1f)] public float volumenExplosion = 1f;

    [Header("Explosión")]
    [Tooltip("Opcional. Si lo dejas vacío se destruye directamente")]
    public GameObject explosionPrefab;
    public Animator animator;
    public float tiempoAnimacionMuerte = 0.6f;

    [Header("Feedback visual")]
    public SpriteRenderer spriteRenderer;
    public Color colorGolpe = Color.red;
    public float duracionParpadeo = 0.15f;

    private Rigidbody2D rb;
    private AudioSource audioSource;
    private Color colorOriginal = Color.white;
    private Coroutine parpadeoActual;
    private bool subiendo = true;
    private int disparosHechos = 0;
    private float pausaHasta = 0f;
    private bool muerto;
    private Vector3 escalaBase;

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

    void Awake() { RegistroEnemigos.pulpos.Add(this); }
    public bool EstaMuerto => muerto;
    void OnDestroy() { RegistroEnemigos.pulpos.Remove(this); }

    void Start()
    {
        vidaActual = vidaMaxima;

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        escalaBase = transform.localScale;
        escalaBase.y = Mathf.Abs(escalaBase.y);
        AplicarVoltearVertical(false);

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            colorOriginal = spriteRenderer.color;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        // Si aparece a mitad de pantalla, no dispara los tiros de la parte que ya pasó
        ObtenerLimitesVisibles(out float visMin, out float visMax);
        float progreso = Mathf.InverseLerp(visMin, visMax, rb.position.y);
        disparosHechos = 0;
        while (disparosHechos < disparosPorSubida && progreso >= UmbralDisparo(disparosHechos))
            disparosHechos++;

        ActualizarSonidoMovimiento(Time.time >= pausaHasta);
    }

    void ActualizarSonidoMovimiento(bool debeSonar)
    {
        if (audioSource == null) return;

        if (sonidoMovimiento != null && !muerto && debeSonar)
        {
            audioSource.volume = volumenMovimiento;
            if (audioSource.clip != sonidoMovimiento || !audioSource.loop)
            {
                audioSource.clip = sonidoMovimiento;
                audioSource.loop = true;
            }
            if (!audioSource.isPlaying)
                audioSource.Play();
        }
        else if (audioSource.clip == sonidoMovimiento)
        {
            audioSource.loop = false;
            if (audioSource.isPlaying)
                audioSource.Stop();
        }
    }

    void FixedUpdate()
    {
        if (muerto)
        {
            ActualizarSonidoMovimiento(false);
            return;
        }

        if (Time.time < pausaHasta)
        {
            ActualizarSonidoMovimiento(false);
            return;
        }

        ActualizarSonidoMovimiento(true);

        ObtenerLimitesVisibles(out float visMin, out float visMax);
        float yMin = visMin - margenFueraCamara;
        float yMax = visMax + margenFueraCamara;

        float y = rb.position.y;
        float vel = subiendo ? velocidadSubida : velocidadBajada;
        y += (subiendo ? 1f : -1f) * vel * Time.fixedDeltaTime;

        if (subiendo && y >= yMax)
        {
            // Arriba, fuera de la cámara: se gira en vertical y empieza a bajar
            y = yMax;
            subiendo = false;
            if (voltearAlGirar) AplicarVoltearVertical(true);
            pausaHasta = Time.time + pausaEnExtremos;
        }
        else if (!subiendo && y <= yMin)
        {
            // Abajo, fuera de la cámara: se vuelve a girar y empieza otra subida
            y = yMin;
            subiendo = true;
            disparosHechos = 0;
            if (voltearAlGirar) AplicarVoltearVertical(false);
            pausaHasta = Time.time + pausaEnExtremos;
        }

        rb.MovePosition(new Vector2(rb.position.x, y));

        // Dispara solo mientras sube y está dentro de la pantalla
        if (subiendo && disparosHechos < disparosPorSubida)
        {
            float progreso = Mathf.InverseLerp(visMin, visMax, y);
            if (progreso >= UmbralDisparo(disparosHechos))
            {
                Disparar();
                disparosHechos++;
            }
        }
    }

    void AplicarVoltearVertical(bool bocaAbajo)
    {
        transform.localScale = new Vector3(
            escalaBase.x,
            bocaAbajo ? -escalaBase.y : escalaBase.y,
            escalaBase.z);
    }

    // Con 3 disparos salen al 25%, 50% y 75% del tramo visible
    float UmbralDisparo(int indice)
    {
        return (indice + 1f) / (disparosPorSubida + 1f);
    }

    void ObtenerLimitesVisibles(out float yMin, out float yMax)
    {
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            yMin = cam.transform.position.y - cam.orthographicSize;
            yMax = cam.transform.position.y + cam.orthographicSize;
        }
        else
        {
            yMin = -5f;
            yMax = 5f;
        }
    }

    void Disparar()
    {
        if (proyectilEnemigoPrefab == null) return;

        if (sonidoAtaque != null && audioSource != null)
            audioSource.PlayOneShot(sonidoAtaque, volumenAtaque);

        Vector3 origen = puntoAtaque != null ? puntoAtaque.position : transform.position;
        GameObject bola = Instantiate(proyectilEnemigoPrefab, origen, Quaternion.identity);
        ProyectilEnemigo p = bola.GetComponent<ProyectilEnemigo>();
        if (p != null) p.Lanzar(Vector2.left, velocidadProyectil);
    }

    // ---------- DAÑO Y MUERTE ----------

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

    void ReproducirSonidoExplosion()
    {
        if (sonidoExplosion == null) return;

        GameObject goAudio = new GameObject("SonidoExplosion");
        goAudio.transform.position = transform.position;

        AudioSource src = goAudio.AddComponent<AudioSource>();
        src.clip = sonidoExplosion;
        src.volume = volumenExplosion;
        src.playOnAwake = false;
        src.Play();

        Destroy(goAudio, sonidoExplosion.length + 0.2f);
    }

    void Morir()
    {
        if (muerto) return;
        muerto = true;

        EnemigoRonda er = GetComponent<EnemigoRonda>();
        if (er != null) er.MarcarMuerto();

        ActualizarSonidoMovimiento(false);
        ReproducirSonidoExplosion();

        if (explosionPrefab != null)
        {
            GameObject e = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            Destroy(e, 3f);
        }

        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        // Animación de explosión (trigger "Explosion"); desaparece cuando termina el clip
        if (Explosiones.ReproducirAnimacion(animator))
            Destroy(gameObject, Explosiones.DuracionAnimacion(animator, tiempoAnimacionMuerte));
        else
            Destroy(gameObject);
    }

    void OnDisable()
    {
        ActualizarSonidoMovimiento(false);
    }
}