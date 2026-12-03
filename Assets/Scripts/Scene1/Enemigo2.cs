using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class Enemigo2 : MonoBehaviour
{
    public enum PatronDisparo
    {
        ApuntarAlPez,   // Hacia el pez con precisión
        Radial,         // Círculo repartido a partes iguales
        Aleatorio,      // Dirección totalmente al azar
        Abanico,        // El arco ordenado de bolas en fila
        Escopeta        // Todos los perdigones de golpe en todas direcciones (360º)
    }

    [Header("Vida")]
    public int vidaMaxima = 10;
    private int vidaActual;

    [Header("Movimiento")]
    public float velocidadVertical = 2f;
    public float amplitudVertical = 3f;
    public float velocidadHorizontal = -2f; 
    public bool rebotarEnBordes = true;

    [Header("Ataque")]
    public GameObject proyectilEnemigoPrefab;
    public Transform puntoAtaque;
    public float cadenciaAtaque = 1.5f;
    public float velocidadProyectil = 7f;

    [Header("Ráfaga")]
    [Min(1)] public int cantidadBolas = 5;
    public PatronDisparo patron = PatronDisparo.Abanico;
    
    [Range(0f, 360f)] public float anguloAbanico = 50f;
    [Range(0f, 0.5f)] public float variacionVelocidad = 0f;
    public float tiempoEntreBolas = 0.06f;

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
    private Color colorOriginal = Color.white;
    private Coroutine parpadeoActual;
    private float yInicial;
    private float tiempo;
    private float proximoAtaque;
    private bool muerto;
    private float direccionXActual;

    // Entrada controlada por el GestorRondas
    private bool entrando;
    private Vector2 destinoEntrada;
    private float velocidadEntrada = 5f;
    private bool anclarX;
    private float xAncla;

    // Lo llama el GestorRondas: el enemigo entra hasta 'destino', se queda en esa X
    // y desde ahí hace su movimiento vertical y sus ataques como siempre.
    public void ConfigurarEntrada(Vector2 destino, float velocidad)
    {
        entrando = true;
        destinoEntrada = destino;
        velocidadEntrada = velocidad;
        anclarX = true;
        xAncla = destino.x;
    }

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

    void Awake() { RegistroEnemigos.enemigos2.Add(this); }
    public bool EstaMuerto => muerto;
    void OnDestroy() { RegistroEnemigos.enemigos2.Remove(this); }

    void Start()
    {
        vidaActual = vidaMaxima;
        direccionXActual = Mathf.Sign(velocidadHorizontal);

        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        ConfigurarSonidoMovimiento();
        
        // Se ajusta para tomar la posición actual y evitar que caiga al iniciar la entrada
        yInicial = transform.position.y;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            colorOriginal = spriteRenderer.color;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        ControladorPez controlador = FindFirstObjectByType<ControladorPez>();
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
        if (muerto || entrando) return;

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

        // Fase de entrada: avanza desde fuera de la pantalla hasta su sitio
        if (entrando)
        {
            Vector2 nueva = Vector2.MoveTowards(rb.position, destinoEntrada, velocidadEntrada * Time.fixedDeltaTime);
            rb.MovePosition(nueva);
            if ((nueva - destinoEntrada).sqrMagnitude < 0.0001f)
            {
                entrando = false;
                tiempo = 0f;
                yInicial = destinoEntrada.y; // Fijamos la Y exacta en el punto de destino
                proximoAtaque = Time.time + cadenciaAtaque;
            }
            return;
        }

        tiempo += Time.fixedDeltaTime;
        float nuevaY = yInicial + Mathf.Sin(tiempo * Mathf.Abs(velocidadVertical)) * amplitudVertical;
        float nuevaX = anclarX ? xAncla : rb.position.x + velocidadHorizontal * Time.fixedDeltaTime;

        if (Camera.main != null)
        {
            Camera cam = Camera.main;
            float limiteVertical = cam.orthographicSize - 0.8f;
            nuevaY = Mathf.Clamp(nuevaY, cam.transform.position.y - limiteVertical, cam.transform.position.y + limiteVertical);

            float limiteHorizontal = cam.orthographicSize * cam.aspect - 0.8f;
            float camX = cam.transform.position.x;

            if (rebotarEnBordes && !anclarX)
            {
                if (nuevaX > camX + limiteHorizontal)
                {
                    nuevaX = camX + limiteHorizontal;
                    velocidadHorizontal = -Mathf.Abs(velocidadHorizontal);
                }
                else if (nuevaX < camX - limiteHorizontal)
                {
                    nuevaX = camX - limiteHorizontal;
                    velocidadHorizontal = Mathf.Abs(velocidadHorizontal);
                }
            }
        }

        rb.MovePosition(new Vector2(nuevaX, nuevaY));
    }

    // ---------- ATAQUE ----------

    void Atacar()
    {
        if (proyectilEnemigoPrefab == null) return;

        if (sonidoAtaque != null && audioSource != null)
            audioSource.PlayOneShot(sonidoAtaque, volumenAtaque);

        if (patron == PatronDisparo.Escopeta)
        {
            Vector3 origen = puntoAtaque != null ? puntoAtaque.position : transform.position;
            int n = Mathf.Max(1, cantidadBolas);

            for (int i = 0; i < n; i++)
            {
                float angulo = Random.Range(0f, 360f);
                float rad = angulo * Mathf.Deg2Rad;
                Vector2 direccion = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float vel = velocidadProyectil * (1f + Random.Range(-variacionVelocidad, variacionVelocidad));

                GameObject bola = Instantiate(proyectilEnemigoPrefab, origen, Quaternion.identity);
                ProyectilEnemigo p = bola.GetComponent<ProyectilEnemigo>();
                if (p != null) p.Lanzar(direccion, vel);
            }
        }
        else
        {
            StartCoroutine(RutinaDisparoRafaga());
        }
    }

    IEnumerator RutinaDisparoRafaga()
    {
        Vector3 origen = puntoAtaque != null ? puntoAtaque.position : transform.position;

        bool necesitaPez = patron == PatronDisparo.ApuntarAlPez || patron == PatronDisparo.Abanico;
        if (necesitaPez && pez == null) yield break;

        float anguloBase = 0f;
        if (necesitaPez)
        {
            Vector2 haciaPez = (pez.position - origen).normalized;
            anguloBase = Mathf.Atan2(haciaPez.y, haciaPez.x) * Mathf.Rad2Deg;
        }
        else
        {
            anguloBase = Random.Range(0f, 360f);
        }

        int n = Mathf.Max(1, cantidadBolas);

        for (int i = 0; i < n; i++)
        {
            if (muerto) yield break;

            origen = puntoAtaque != null ? puntoAtaque.position : transform.position;
            float angulo = anguloBase;

            switch (patron)
            {
                case PatronDisparo.ApuntarAlPez:
                    angulo = anguloBase;
                    break;

                case PatronDisparo.Radial:
                    angulo = anguloBase + i * (360f / n);
                    break;

                case PatronDisparo.Aleatorio:
                    angulo = Random.Range(0f, 360f);
                    break;

                case PatronDisparo.Abanico:
                    if (n > 1)
                        angulo = anguloBase - anguloAbanico * 0.5f + i * (anguloAbanico / (n - 1));
                    break;
            }

            float rad = angulo * Mathf.Deg2Rad;
            Vector2 direccion = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            float vel = velocidadProyectil * (1f + Random.Range(-variacionVelocidad, variacionVelocidad));

            GameObject bola = Instantiate(proyectilEnemigoPrefab, origen, Quaternion.identity);
            ProyectilEnemigo p = bola.GetComponent<ProyectilEnemigo>();
            if (p != null) p.Lanzar(direccion, vel);

            if (i < n - 1 && tiempoEntreBolas > 0f)
            {
                yield return new WaitForSeconds(tiempoEntreBolas);
            }
        }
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

    void Morir()
    {
        if (muerto) return; 
        muerto = true;

        if (audioSource != null)
        {
            audioSource.loop = false;
            audioSource.Stop();
        }

        EnemigoRonda er = GetComponent<EnemigoRonda>();
        if (er != null) er.MarcarMuerto();

        CrearExplosion();

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Animación de explosión (trigger "Explosion"); desaparece cuando termina el clip
        if (Explosiones.ReproducirAnimacion(animator))
            Destroy(gameObject, Explosiones.DuracionAnimacion(animator, 0.6f));
        else
            Destroy(gameObject);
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

    void CrearExplosion()
    {
        ReproducirSonidoExplosion();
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