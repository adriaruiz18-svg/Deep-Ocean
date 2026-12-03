using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D))]
public class ControladorPez : MonoBehaviour
{
    [Header("Referencias Visuales")]
    public GameObject objetoPezGrande;
    public GameObject objetoPezPequeno;

    [Header("Escala del Modo Pequeño")]
    [Range(0.1f, 1f)]
    public float escalaPequeña = 0.5f;

    [Header("Movimiento")]
    public float velocidad = 5f;
    public float multiplicadorVelocidadPequeño = 3f;

    [Header("Vida")]
    [Min(0.5f)] public float vidaMaxima = 3f;
    [Min(0.1f)] public float danoPorGolpe = 0.5f;
    public float invulnerabilidad = 0.8f;

    [Header("Daño en Modo Pequeño")]
    public bool recibirDanoModoPequeño = true;
    [Range(0.3f, 3f)] public float hitboxPequeño = 1f;

    [Header("Daño en Modo Grande")]
    [Tooltip("Detecta golpes por área (igual que el pez pequeño), sin depender de los colliders.")]
    public bool recibirDanoModoGrandePorArea = true;
    [Range(0.3f, 3f)] public float hitboxGrande = 1f;

    [Header("HUD de Corazones")]
    public bool mostrarCorazones = true;
    public Texture2D texturaCorazon;
    public Color colorCorazonLleno = new Color(0.95f, 0.12f, 0.18f, 1f);
    public Color colorCorazonVacio = new Color(0.2f, 0.2f, 0.2f, 0f);
    [Range(10f, 120f)] public float tamanoCorazon = 22f;
    [Range(0f, 40f)] public float separacionCorazones = 5f;
    public Vector2 margenEsquina = new Vector2(14f, 14f);

    [Header("Posición Inicial")]
    [Tooltip("Al empezar, el pez aparece en el centro de la cámara.")]
    public bool iniciarEnCentroDeCamara = true;
    [Tooltip("Ajuste fino respecto al centro (en unidades).")]
    public Vector2 ajusteCentroInicial = Vector2.zero;
    [Tooltip("Mide el tamaño real del sprite del pez para que ninguna parte se salga de la cámara.")]
    public bool medirTamanoAlIniciar = true;

    [Header("Efecto al recibir golpe")]
    public bool parpadeoRojoAlGolpe = true;
    public Color colorGolpe = new Color(1f, 0.15f, 0.15f, 1f);
    [Min(0.02f)] public float velocidadParpadeo = 0.08f;
    [Tooltip("Frames de pez herido que se intercalan rápido durante la invulnerabilidad (opcional).")]
    public Sprite[] framesHerido;
    [Tooltip("Alterna entre el sprite normal y los frames de herido.")]
    public bool intercalarConSpriteNormal = true;

    [Header("Límites de Cámara")]
    public bool limitarACamara = true;
    public Camera camara;
    public Vector2 margenPezGrande = new Vector2(0.8f, 0.5f);
    public bool ajustarBordesAlSprite = false;
    [Tooltip("Al medir el pez, usa solo el sprite principal y no los efectos hijos (brillos, estelas...).")]
    public bool soloSpritePrincipalParaLimites = true;
    [Tooltip("Tope de la medida del pez grande (mitad de ancho y alto). Evita que un sprite con mucho espacio transparente encoja la zona de movimiento.")]
    public Vector2 margenMaximoMedido = new Vector2(1.5f, 1f);

    [Header("Niebla al transformarse")]
    public Sprite spriteNiebla;
    public Color colorNiebla = new Color(0.85f, 0.92f, 1f, 0.85f);
    public float duracionNiebla = 0.5f;
    public float tamañoNiebla = 2f;
    [Range(1, 10)] public int cantidadNubes = 5;
    public float crecimientoNiebla = 1.5f;
    public bool nieblaTambienAlSoltar = false;
    public Vector2 offsetNiebla = new Vector2(0f, 0.8f);
    public float distanciaIzquierda = 2.5f;
    public bool nieblaSigueAlPez = true;
    public bool centrarNieblaEnElPez = true;

    [Header("Sprites principales")]
    public SpriteRenderer spritePrincipalGrande;
    public SpriteRenderer spritePrincipalPequeno;

    [Header("Sonidos")]
    public AudioClip sonidoDisparo;
    [Range(0f, 1f)] public float volumenDisparo = 1f;
    public AudioClip sonidoDanio;
    [Range(0f, 1f)] public float volumenDanio = 1f;
    public AudioClip sonidoMuerte;
    [Range(0f, 1f)] public float volumenMuerte = 1f;
    public AudioClip sonidoBombaHumo;
    [Range(0f, 1f)] public float volumenBombaHumo = 1f;

    [Header("Disparo y Zona Lenta")]
    public Tilemap tilemapLento;
    public float multiplicadorZonaLenta = 0.4f;
    public GameObject proyectilPrefab;
    public Transform puntoDisparo;
    public float velocidadProyectil = 15f;
    public float cadenciaDisparo = 0.12f;
    public bool disparoSoloDerecha = true;
    public bool igualarSeparacionDeDisparos = true;

    private Rigidbody2D rb;
    private Rigidbody2D[] rigidbodiesHijos;
    private AudioSource audioSource;
    private Vector2 ultimaDireccion = Vector2.right;
    private float tiempoSiguienteDisparo;
    private bool enZonaLenta;
    private int zonasLentasActivas;
    private bool modoPequeño;

    private Vector2 velocidadMundo;
    private Vector2 posFixedAnterior;

    private SpriteRenderer srGrandeCache;
    private SpriteRenderer srPequenoCache;
    private SpriteRenderer[] srsGrande;
    private SpriteRenderer[] srsPequeno;

    private Vector3 offsetCentroGrande;
    private bool offsetCentroValido;

    private float vidaActual;
    private float ultimoGolpe = -999f;
    private bool muerto;

    private readonly Collider2D[] bufferDano = new Collider2D[16];
    private ContactFilter2D filtroDano;

    private Coroutine corrutinaNiebla;
    private List<GameObject> nubesActivas = new List<GameObject>();

    private static Sprite spriteNieblaGenerado;
    private static Texture2D texturaCorazon8BitGenerada;

    private VidaPez vidaPezVisual;

    private Vector2 ultimaMedidaBruta;
    private bool efectoHeridoActivo;
    private SpriteRenderer[] srsEfecto;
    private Color[] coloresOriginales;
    private Sprite[] spritesOriginales;
    private bool[] spriteTocado;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.None;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;

        filtroDano = new ContactFilter2D();
        filtroDano.NoFilter();

        srGrandeCache = spritePrincipalGrande;
        srPequenoCache = spritePrincipalPequeno;

        rigidbodiesHijos = GetComponentsInChildren<Rigidbody2D>(true);
    }

    void Start()
    {
        vidaActual = vidaMaxima;
        muerto = false;
        Time.timeScale = 1f;

        if (camara == null)
            camara = Camera.main;

        if (medirTamanoAlIniciar)
            ajustarBordesAlSprite = true;

        ActualizarVisuales();
        ForzarSinGravedad();

        if (iniciarEnCentroDeCamara)
            ColocarEnCentroDeCamara();

        posFixedAnterior = transform.position;

        if (camara != null && camara.orthographic)
        {
            Vector2 mUsado;
            Vector2 dUsado;
            ObtenerCajaPez(out mUsado, out dUsado);
            Debug.Log("ControladorPez: margen usado = " + mUsado +
                ", medida bruta del sprite = " + ultimaMedidaBruta +
                ", desfase = " + dUsado +
                ", tamano camara = " + camara.orthographicSize);
        }
    }

    void ColocarEnCentroDeCamara()
    {
        if (camara == null)
            return;

        Vector3 centroCam = camara.transform.position;

        // Distancia entre el pivote del pez y el centro de su dibujo
        Vector3 offset =
            CentroVisual(objetoPezGrande, ref srGrandeCache) -
            transform.position;

        Vector3 destino = new Vector3(
            centroCam.x + ajusteCentroInicial.x - offset.x,
            centroCam.y + ajusteCentroInicial.y - offset.y,
            transform.position.z
        );

        transform.position = destino;
        rb.position = new Vector2(destino.x, destino.y);
        Physics2D.SyncTransforms();
    }

    void OnDisable()
    {
        LimpiarNubes();
    }

    void Update()
    {
        if (muerto || Keyboard.current == null)
            return;

        bool shiftPresionado =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;

        if (shiftPresionado != modoPequeño)
        {
            modoPequeño = shiftPresionado;
            ActualizarVisuales();

            if (modoPequeño || nieblaTambienAlSoltar)
                LanzarNiebla();
        }

        MoverPez();

        if (!modoPequeño && Keyboard.current.spaceKey.isPressed)
        {
            if (Time.time >= tiempoSiguienteDisparo)
            {
                Disparar();
                tiempoSiguienteDisparo =
                    Time.time + IntervaloDisparo();
            }
        }
    }

    void MoverPez()
    {
        if (Keyboard.current == null)
            return;

        float x = 0f;
        float y = 0f;

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
            x = 1f;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
            x = -1f;

        if (Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed)
            y = 1f;

        if (Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed)
            y = -1f;

        Vector2 movimiento = new Vector2(x, y).normalized;

        if (movimiento.sqrMagnitude > 0.01f)
            ultimaDireccion = movimiento;

        enZonaLenta = EstaEnTileLento() || zonasLentasActivas > 0;

        bool shiftPresionado =
            Keyboard.current.leftShiftKey.isPressed ||
            Keyboard.current.rightShiftKey.isPressed;

        float velocidadActual = velocidad;

        // AUMENTO DE VELOCIDAD AL MANTENER SHIFT.
        if (shiftPresionado)
            velocidadActual *= Mathf.Max(1f, multiplicadorVelocidadPequeño);

        if (enZonaLenta)
            velocidadActual *= multiplicadorZonaLenta;

        Vector3 pos3 = transform.position;

        Vector2 nuevaPosicion =
            new Vector2(pos3.x, pos3.y) +
            movimiento * velocidadActual * Time.deltaTime;

        nuevaPosicion = LimitarACamara(nuevaPosicion);

        transform.position = new Vector3(
            nuevaPosicion.x,
            nuevaPosicion.y,
            pos3.z
        );

        if (Time.deltaTime > 0f)
        {
            Vector2 medida =
                (nuevaPosicion - posFixedAnterior) / Time.deltaTime;

            velocidadMundo = Vector2.Lerp(
                velocidadMundo,
                medida,
                0.5f
            );
        }

        posFixedAnterior = nuevaPosicion;
    }

    void FixedUpdate()
    {
        if (muerto)
            return;

        ForzarSinGravedad();
        ComprobarDanoModoPequeño();
    }

    Vector2 LimitarACamara(Vector2 posicion)
    {
        if (!limitarACamara)
            return posicion;

        if (camara == null)
            camara = Camera.main;

        if (camara == null || !camara.orthographic)
            return posicion;

        float mitadAlto = camara.orthographicSize;
        float mitadAncho = mitadAlto * camara.aspect;
        Vector3 centroCam = camara.transform.position;

        Vector2 margen;
        Vector2 desfaseCentro;

        ObtenerCajaPez(out margen, out desfaseCentro);

        float minX = centroCam.x - mitadAncho + margen.x;
        float maxX = Mathf.Max(minX, centroCam.x + mitadAncho - margen.x);
        float minY = centroCam.y - mitadAlto + margen.y;
        float maxY = Mathf.Max(minY, centroCam.y + mitadAlto - margen.y);

        Vector2 centroPez = posicion + desfaseCentro;

        centroPez.x = Mathf.Clamp(centroPez.x, minX, maxX);
        centroPez.y = Mathf.Clamp(centroPez.y, minY, maxY);

        return centroPez - desfaseCentro;
    }

    void ObtenerCajaPez(out Vector2 mitad, out Vector2 desfaseCentro)
    {
        mitad = margenPezGrande * (modoPequeño ? escalaPequeña : 1f);
        desfaseCentro = Vector2.zero;

        if (!ajustarBordesAlSprite)
            return;

        GameObject visual = modoPequeño
            ? objetoPezPequeno
            : objetoPezGrande;

        if (visual == null || !visual.activeInHierarchy)
            return;

        SpriteRenderer[] srs = modoPequeño
            ? ObtenerSrs(visual, ref srsPequeno)
            : ObtenerSrs(visual, ref srsGrande);

        if (srs == null)
            return;

        SpriteRenderer principal = modoPequeño
            ? ObtenerSr(objetoPezPequeno, ref srPequenoCache)
            : ObtenerSr(objetoPezGrande, ref srGrandeCache);

        bool hay = false;
        Bounds total = default;

        for (int i = 0; i < srs.Length; i++)
        {
            SpriteRenderer r = srs[i];

            if (soloSpritePrincipalParaLimites && principal != null && r != principal)
                continue;

            if (r == null || !r.enabled ||
                r.sprite == null || !r.gameObject.activeInHierarchy)
                continue;

            if (!hay)
            {
                total = r.bounds;
                hay = true;
            }
            else
            {
                total.Encapsulate(r.bounds);
            }
        }

        if (!hay)
            return;

        ultimaMedidaBruta = new Vector2(total.extents.x, total.extents.y);

        // La medida nunca supera el tope (escalado en modo pequeño)
        mitad = Vector2.Min(
            ultimaMedidaBruta,
            margenMaximoMedido * (modoPequeño ? escalaPequeña : 1f)
        );

        desfaseCentro = new Vector2(
            total.center.x - transform.position.x,
            total.center.y - transform.position.y
        );
    }

    SpriteRenderer[] ObtenerSrs(
        GameObject obj,
        ref SpriteRenderer[] cache)
    {
        if (cache == null && obj != null)
            cache = obj.GetComponentsInChildren<SpriteRenderer>(true);

        return cache;
    }

    void LateUpdate()
    {
        if (muerto)
            return;

        ActualizarEfectoHerido();

        if (!modoPequeño)
        {
            if (objetoPezGrande != null &&
                objetoPezGrande.activeInHierarchy)
            {
                offsetCentroGrande =
                    CentroVisual(objetoPezGrande, ref srGrandeCache)
                    - transform.position;

                offsetCentroValido = true;
            }
        }
        else if (offsetCentroValido &&
                 objetoPezPequeno != null &&
                 objetoPezPequeno.activeInHierarchy)
        {
            Vector3 objetivo =
                transform.position + offsetCentroGrande;

            Vector3 desfase =
                objetivo - CentroVisual(objetoPezPequeno, ref srPequenoCache);

            desfase.z = 0f;

            if (desfase.sqrMagnitude > 0.000001f)
                objetoPezPequeno.transform.position += desfase;
        }

        Vector3 p = transform.position;

        Vector2 limitada =
            LimitarACamara(new Vector2(p.x, p.y));

        if (Mathf.Abs(limitada.x - p.x) > 0.0001f ||
            Mathf.Abs(limitada.y - p.y) > 0.0001f)
        {
            transform.position = new Vector3(
                limitada.x,
                limitada.y,
                p.z
            );
        }
    }

    void OnDrawGizmosSelected()
    {
        Camera cam = camara != null ? camara : Camera.main;

        if (cam == null || !cam.orthographic)
            return;

        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;
        Vector3 c = cam.transform.position;

        Vector2 margen;
        Vector2 desfase;

        ObtenerCajaPez(out margen, out desfase);

        Gizmos.color = Color.green;

        Gizmos.DrawWireCube(
            new Vector3(c.x, c.y, 0f),
            new Vector3(
                Mathf.Max(0f, (mitadAncho - margen.x) * 2f),
                Mathf.Max(0f, (mitadAlto - margen.y) * 2f),
                0f
            )
        );

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            transform.position + (Vector3)desfase,
            new Vector3(margen.x * 2f, margen.y * 2f, 0f)
        );
    }

    SpriteRenderer ObtenerSr(
        GameObject obj,
        ref SpriteRenderer cache)
    {
        if (obj == null)
            return null;

        if (cache == null)
            cache = obj.GetComponentInChildren<SpriteRenderer>(true);

        return cache;
    }

    Vector3 CentroVisual(
        GameObject obj,
        ref SpriteRenderer cache)
    {
        if (obj == null)
            return transform.position;

        SpriteRenderer sr = ObtenerSr(obj, ref cache);

        return sr != null
            ? sr.bounds.center
            : obj.transform.position;
    }

    void ActualizarVisuales()
    {
        if (modoPequeño)
        {
            Vector3 centroGrande =
                CentroVisual(objetoPezGrande, ref srGrandeCache);

            if (objetoPezGrande != null)
                objetoPezGrande.SetActive(false);

            if (objetoPezPequeno != null)
            {
                if (objetoPezGrande != null)
                {
                    objetoPezPequeno.transform.localPosition =
                        objetoPezGrande.transform.localPosition;
                }

                objetoPezPequeno.transform.localScale =
                    Vector3.one * escalaPequeña;

                objetoPezPequeno.SetActive(true);

                AsegurarVisible(objetoPezPequeno);

                Vector3 centroPequeno =
                    CentroVisual(objetoPezPequeno, ref srPequenoCache);

                Vector3 desfase = centroGrande - centroPequeno;
                desfase.z = 0f;

                objetoPezPequeno.transform.position += desfase;
            }
        }
        else
        {
            if (objetoPezPequeno != null)
                objetoPezPequeno.SetActive(false);

            if (objetoPezGrande != null)
                objetoPezGrande.SetActive(true);
        }

        ForzarSinGravedad();
    }

    // Mantiene al pez sin gravedad (el juego es de nadar, no de plataformas)
    void ForzarSinGravedad()
    {
        if (rb == null)
            return;

        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        if (rigidbodiesHijos == null)
            return;

        foreach (Rigidbody2D r in rigidbodiesHijos)
        {
            if (r == null || r == rb)
                continue;

            r.gravityScale = 0f;
            r.linearVelocity = Vector2.zero;
            r.angularVelocity = 0f;
        }
    }

    void AsegurarVisible(GameObject obj)
    {
        var sr = obj.GetComponentInChildren<SpriteRenderer>(true);

        if (sr != null)
        {
            sr.enabled = true;

            Color c = sr.color;
            c.a = 1f;
            sr.color = c;

            if (objetoPezGrande != null)
            {
                var srGrande =
                    objetoPezGrande.GetComponentInChildren<SpriteRenderer>(true);

                if (srGrande != null)
                {
                    sr.sortingLayerID = srGrande.sortingLayerID;
                    sr.sortingOrder = srGrande.sortingOrder;
                }
            }
        }

        var anim = obj.GetComponentInChildren<Animator>(true);

        if (anim != null)
        {
            anim.Rebind();
            anim.Update(0f);
        }
    }

    void LanzarNiebla()
    {
        if (sonidoBombaHumo != null && audioSource != null)
            audioSource.PlayOneShot(sonidoBombaHumo, volumenBombaHumo);

        if (corrutinaNiebla != null)
            StopCoroutine(corrutinaNiebla);

        LimpiarNubes();
        corrutinaNiebla = StartCoroutine(RutinaNiebla());
    }

    IEnumerator RutinaNiebla()
    {
        Sprite sprite = spriteNiebla != null
            ? spriteNiebla
            : ObtenerSpriteGenerado();

        int capaID = 0;
        int orden = 10;

        if (objetoPezGrande != null)
        {
            var srRef =
                objetoPezGrande.GetComponentInChildren<SpriteRenderer>(true);

            if (srRef != null)
            {
                capaID = srRef.sortingLayerID;
                orden = srRef.sortingOrder + 5;
            }
        }

        Vector3 centroVisual = modoPequeño
            ? CentroVisual(objetoPezPequeno, ref srPequenoCache)
            : CentroVisual(objetoPezGrande, ref srGrandeCache);

        Vector3 origen = centroVisual +
            (centrarNieblaEnElPez
                ? Vector3.zero
                : (Vector3)offsetNiebla);

        Vector3 posPezInicial = transform.position;

        List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        List<Vector3> posIniciales = new List<Vector3>();
        List<Vector3> escalasIniciales = new List<Vector3>();
        List<float> velocidadesRelativas = new List<float>();

        for (int i = 0; i < cantidadNubes; i++)
        {
            GameObject nube = new GameObject("Niebla");

            Vector2 jitter =
                Random.insideUnitCircle * tamañoNiebla * 0.2f;

            Vector3 pos = origen +
                new Vector3(jitter.x, jitter.y, 0f);

            nube.transform.position = pos;

            Vector3 escala = Vector3.one *
                tamañoNiebla * Random.Range(0.7f, 1.2f);

            nube.transform.localScale = escala;
            nube.transform.rotation =
                Quaternion.Euler(0, 0, Random.Range(0f, 360f));

            var sr = nube.AddComponent<SpriteRenderer>();

            sr.sprite = sprite;
            sr.color = colorNiebla;
            sr.sortingLayerID = capaID;
            sr.sortingOrder = orden;

            nubesActivas.Add(nube);
            renderers.Add(sr);
            posIniciales.Add(pos);
            escalasIniciales.Add(escala);
            velocidadesRelativas.Add(Random.Range(0.7f, 1.2f));
        }

        float t = 0f;

        while (t < duracionNiebla)
        {
            t += Time.deltaTime;

            float p = Mathf.Clamp01(t / duracionNiebla);
            float suave = 1f - (1f - p) * (1f - p);

            Vector3 acompanar = nieblaSigueAlPez
                ? transform.position - posPezInicial
                : Vector3.zero;

            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] == null)
                    continue;

                Color c = colorNiebla;
                c.a = Mathf.Lerp(colorNiebla.a, 0f, p);

                renderers[i].color = c;

                Vector3 deriva = centrarNieblaEnElPez
                    ? Vector3.zero
                    : Vector3.left * distanciaIzquierda *
                      velocidadesRelativas[i] * suave;

                renderers[i].transform.position =
                    posIniciales[i] + acompanar + deriva;

                renderers[i].transform.localScale =
                    escalasIniciales[i] *
                    Mathf.Lerp(1f, crecimientoNiebla, p);
            }

            yield return null;
        }

        LimpiarNubes();
        corrutinaNiebla = null;
    }

    void LimpiarNubes()
    {
        foreach (var n in nubesActivas)
        {
            if (n != null)
                Destroy(n);
        }

        nubesActivas.Clear();
    }

    static Sprite ObtenerSpriteGenerado()
    {
        if (spriteNieblaGenerado != null)
            return spriteNieblaGenerado;

        int tam = 64;

        Texture2D tex = new Texture2D(
            tam,
            tam,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 centro = new Vector2(tam / 2f, tam / 2f);
        float radio = tam / 2f;

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(
                    new Vector2(x, y),
                    centro
                ) / radio;

                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);

                tex.SetPixel(
                    x,
                    y,
                    new Color(1f, 1f, 1f, a)
                );
            }
        }

        tex.Apply();

        spriteNieblaGenerado = Sprite.Create(
            tex,
            new Rect(0, 0, tam, tam),
            new Vector2(0.5f, 0.5f),
            tam
        );

        return spriteNieblaGenerado;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (muerto || other == null)
            return;

        if (other.CompareTag("Player") ||
            other.GetComponent<Proyectil>() != null)
            return;

        if (other.GetComponent<ProyectilEnemigo>() != null ||
            other.GetComponent<ProyectilSimple>() != null ||
            other.GetComponent<Enemigo>() != null ||
            other.GetComponent<Enemigo2>() != null ||
            other.GetComponent<EnemigoSubeBaja>() != null ||
            other.GetComponent<EnemigoRonda>() != null ||
            other.CompareTag("EnemyProjectile") ||
            other.CompareTag("Enemy"))
        {
            RecibirDaño(danoPorGolpe);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (muerto || collision == null || collision.gameObject == null)
            return;

        GameObject other = collision.gameObject;

        if (other.CompareTag("Player") ||
            other.GetComponent<Proyectil>() != null)
            return;

        if (other.GetComponent<ProyectilEnemigo>() != null ||
            other.GetComponent<ProyectilSimple>() != null ||
            other.GetComponent<Enemigo>() != null ||
            other.GetComponent<Enemigo2>() != null ||
            other.GetComponent<EnemigoSubeBaja>() != null ||
            other.GetComponent<EnemigoRonda>() != null ||
            other.CompareTag("EnemyProjectile") ||
            other.CompareTag("Enemy"))
        {
            RecibirDaño(danoPorGolpe);
        }
    }

    void ComprobarDanoModoPequeño()
    {
        if (muerto)
            return;

        if (modoPequeño && !recibirDanoModoPequeño)
            return;

        if (!modoPequeño && !recibirDanoModoGrandePorArea)
            return;

        if (Time.time < ultimoGolpe + invulnerabilidad)
            return;

        Vector2 centro;
        Vector2 tamano;

        if (modoPequeño)
        {
            centro = objetoPezPequeno != null
                ? (Vector2)CentroVisual(
                    objetoPezPequeno,
                    ref srPequenoCache
                )
                : rb.position;

            tamano =
                margenPezGrande * escalaPequeña * 2f * hitboxPequeño;
        }
        else
        {
            centro = objetoPezGrande != null
                ? (Vector2)CentroVisual(
                    objetoPezGrande,
                    ref srGrandeCache
                )
                : rb.position;

            tamano = margenPezGrande * 2f * hitboxGrande;
        }

        int n = Physics2D.OverlapBox(
            centro,
            tamano,
            0f,
            filtroDano,
            bufferDano
        );

        for (int i = 0; i < n; i++)
        {
            Collider2D c = bufferDano[i];

            if (c == null)
                continue;

            if (c.transform.IsChildOf(transform))
                continue;

            if (EsAmenaza(c.gameObject))
            {
                RecibirDaño(danoPorGolpe);
                break;
            }
        }
    }

    bool EsAmenaza(GameObject o)
    {
        if (TieneTag(o, "Player"))
            return false;

        if (TieneTag(o, "EnemyProjectile") ||
            TieneTag(o, "Enemy"))
            return true;

        if (o.GetComponentInParent<Proyectil>() != null)
            return false;

        return o.GetComponentInParent<ProyectilEnemigo>() != null ||
               o.GetComponentInParent<ProyectilSimple>() != null ||
               o.GetComponentInParent<Enemigo>() != null ||
               o.GetComponentInParent<Enemigo2>() != null ||
               o.GetComponentInParent<EnemigoSubeBaja>() != null ||
               o.GetComponentInParent<EnemigoRonda>() != null;
    }

    private static readonly HashSet<string> tagsNoDefinidos =
        new HashSet<string>();

    static bool TieneTag(GameObject o, string tag)
    {
        if (tagsNoDefinidos.Contains(tag))
            return false;

        try
        {
            return o.CompareTag(tag);
        }
        catch
        {
            tagsNoDefinidos.Add(tag);
            return false;
        }
    }

    public void RecibirDaño(int cantidad = 1)
    {
        RecibirDaño(danoPorGolpe);
    }

    public void RecibirDano(int cantidad = 1)
    {
        RecibirDaño(danoPorGolpe);
    }

    public void RecibirDaño(float cantidad)
    {
        if (muerto)
            return;

        if (Time.time < ultimoGolpe + invulnerabilidad)
            return;

        ultimoGolpe = Time.time;

        float danoAplicado =
            cantidad > 0f ? cantidad : danoPorGolpe;

        vidaActual = Mathf.Max(0f, vidaActual - danoAplicado);

        ReproducirSonidoDanio();

        if (vidaActual <= 0.0001f)
        {
            vidaActual = 0f;
            Morir();
        }
        else
        {
            AnimarGolpeVisual();
        }
    }

    void IniciarEfectoHerido()
    {
        bool hayFrames = framesHerido != null && framesHerido.Length > 0;

        if (!parpadeoRojoAlGolpe && !hayFrames)
            return;

        // Si ya habia un efecto en marcha, se restaura antes de guardar los originales
        if (efectoHeridoActivo)
            RestaurarEfectoHerido();

        srsEfecto = GetComponentsInChildren<SpriteRenderer>(true);
        coloresOriginales = new Color[srsEfecto.Length];
        spritesOriginales = new Sprite[srsEfecto.Length];
        spriteTocado = new bool[srsEfecto.Length];

        for (int i = 0; i < srsEfecto.Length; i++)
        {
            coloresOriginales[i] = srsEfecto[i].color;
            spritesOriginales[i] = srsEfecto[i].sprite;
        }

        efectoHeridoActivo = true;
    }

    // Se ejecuta en LateUpdate (despues del Animator) para que no lo pise
    void ActualizarEfectoHerido()
    {
        if (!efectoHeridoActivo)
            return;

        float t = Time.time - ultimoGolpe;

        if (t >= invulnerabilidad)
        {
            RestaurarEfectoHerido();
            return;
        }

        int tick = Mathf.FloorToInt(t / Mathf.Max(0.02f, velocidadParpadeo));
        bool fase = tick % 2 == 0;

        SpriteRenderer principal = modoPequeño
            ? ObtenerSr(objetoPezPequeno, ref srPequenoCache)
            : ObtenerSr(objetoPezGrande, ref srGrandeCache);

        bool hayFrames = framesHerido != null && framesHerido.Length > 0;

        for (int i = 0; i < srsEfecto.Length; i++)
        {
            SpriteRenderer sr = srsEfecto[i];

            if (sr == null || !sr.gameObject.activeInHierarchy)
                continue;

            if (parpadeoRojoAlGolpe)
            {
                Color c = fase ? colorGolpe : coloresOriginales[i];
                c.a = coloresOriginales[i].a;
                sr.color = c;
            }

            if (hayFrames && sr == principal)
            {
                if (intercalarConSpriteNormal)
                {
                    if (fase)
                    {
                        int idx = (tick / 2) % framesHerido.Length;
                        sr.sprite = framesHerido[idx];
                        spriteTocado[i] = true;
                    }
                    // en la otra fase se deja el sprite normal (el del Animator)
                }
                else
                {
                    sr.sprite = framesHerido[tick % framesHerido.Length];
                    spriteTocado[i] = true;
                }
            }
        }
    }

    void RestaurarEfectoHerido()
    {
        efectoHeridoActivo = false;

        if (srsEfecto == null)
            return;

        for (int i = 0; i < srsEfecto.Length; i++)
        {
            SpriteRenderer sr = srsEfecto[i];

            if (sr == null)
                continue;

            sr.color = coloresOriginales[i];

            if (spriteTocado[i])
                sr.sprite = spritesOriginales[i];
        }
    }

    void AnimarGolpeVisual()
    {
        IniciarEfectoHerido();

        if (vidaPezVisual == null)
            vidaPezVisual = GetComponentInChildren<VidaPez>(true);

        if (vidaPezVisual == null)
            vidaPezVisual = GetComponentInParent<VidaPez>();

        if (vidaPezVisual != null)
            vidaPezVisual.AnimarGolpe();
    }

    public bool EstaMuerto => muerto;

    // Centro del dibujo del pez activo (grande o pequeño). Los enemigos apuntan aquí.
    public Vector3 CentroActual
    {
        get
        {
            return modoPequeño
                ? CentroVisual(objetoPezPequeno, ref srPequenoCache)
                : CentroVisual(objetoPezGrande, ref srGrandeCache);
        }
    }

    public bool EstaInvulnerable =>
        Time.time < ultimoGolpe + invulnerabilidad;

    public void ReproducirSonidoDanio()
    {
        if (sonidoDanio != null && audioSource != null)
            audioSource.PlayOneShot(sonidoDanio, volumenDanio);
    }

    public void Matar()
    {
        if (muerto)
            return;

        vidaActual = 0f;
        Morir();
    }

    void Morir()
    {
        if (muerto)
            return;

        muerto = true;
        vidaActual = 0f;

        if (sonidoMuerte != null)
        {
            GameObject goAudio =
                new GameObject("SonidoMuertePez");

            goAudio.transform.position = transform.position;
            DontDestroyOnLoad(goAudio);

            AudioSource src = goAudio.AddComponent<AudioSource>();
            src.clip = sonidoMuerte;
            src.volume = volumenMuerte;
            src.playOnAwake = false;
            src.ignoreListenerPause = true;
            src.Play();

            Destroy(goAudio, sonidoMuerte.length + 0.2f);
        }

        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            sr.enabled = false;

        foreach (var col in GetComponentsInChildren<Collider2D>())
            col.enabled = false;

        MuertePez menu = FindFirstObjectByType<MuertePez>();

        if (menu != null)
        {
            menu.Morir();
        }
        else
        {
            Debug.LogWarning(
                "ControladorPez: no hay ningún MuertePez en la escena."
            );

            Time.timeScale = 0f;
        }
    }

    public void Reintentar()
    {
        Time.timeScale = 1f;
        Scene escenaActual = SceneManager.GetActiveScene();
        SceneManager.LoadScene(escenaActual.buildIndex);
    }

    public void SalirDelJuego()
    {
        Time.timeScale = 1f;
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void DibujarCorazonesArribaIzquierda()
    {
        if (!mostrarCorazones)
            return;

        int totalCorazones =
            Mathf.Max(1, Mathf.CeilToInt(vidaMaxima));

        Texture2D tex = texturaCorazon != null
            ? texturaCorazon
            : ObtenerTexturaCorazon8Bit();

        Color colorPrevio = GUI.color;

        for (int i = 0; i < totalCorazones; i++)
        {
            float x = margenEsquina.x +
                i * (tamanoCorazon + separacionCorazones);

            float y = margenEsquina.y;

            Rect rectCorazon = new Rect(
                x,
                y,
                tamanoCorazon,
                tamanoCorazon
            );

            float llenado = Mathf.Clamp01(vidaActual - i);

            if (llenado > 0.001f)
            {
                float anchoLleno = tamanoCorazon * llenado;

                Rect rectLleno = new Rect(
                    x,
                    y,
                    anchoLleno,
                    tamanoCorazon
                );

                Rect coordsUV = new Rect(0f, 0f, llenado, 1f);

                GUI.color = colorCorazonLleno;

                GUI.DrawTextureWithTexCoords(
                    rectLleno,
                    tex,
                    coordsUV
                );
            }
            else if (colorCorazonVacio.a > 0.001f)
            {
                GUI.color = colorCorazonVacio;
                GUI.DrawTexture(rectCorazon, tex);
            }
        }

        GUI.color = colorPrevio;
    }

    static Texture2D ObtenerTexturaCorazon8Bit()
    {
        if (texturaCorazon8BitGenerada != null)
            return texturaCorazon8BitGenerada;

        string[] mapa =
        {
            ".BB...BB...",
            "B##B.B##B..",
            "B###BB###B.",
            "B########B.",
            "B########B.",
            ".B######B..",
            "..B####B...",
            "...B##B....",
            "....BB.....",
            "..........."
        };

        int alto = mapa.Length;
        int ancho = mapa[0].Length;

        Texture2D tex = new Texture2D(
            ancho,
            alto,
            TextureFormat.RGBA32,
            false
        );

        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Point;

        Color brillo = new Color(1f, 0.65f, 0.7f, 1f);

        for (int fila = 0; fila < alto; fila++)
        {
            string linea = mapa[alto - 1 - fila];

            for (int col = 0; col < ancho; col++)
            {
                char c = linea[col];

                if (c == 'B')
                {
                    tex.SetPixel(col, fila, Color.white);
                }
                else if (c == '#')
                {
                    bool esBrillo =
                        (alto - 1 - fila == 2 && col == 2) ||
                        (alto - 1 - fila == 3 && col == 2);

                    tex.SetPixel(
                        col,
                        fila,
                        esBrillo
                            ? brillo
                            : new Color(0.88f, 0.88f, 0.88f, 1f)
                    );
                }
                else
                {
                    tex.SetPixel(col, fila, Color.clear);
                }
            }
        }

        tex.Apply();
        texturaCorazon8BitGenerada = tex;

        return texturaCorazon8BitGenerada;
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        DibujarCorazonesArribaIzquierda();
    }

    bool EstaEnTileLento()
    {
        if (tilemapLento == null)
            return false;

        Vector3 punto = transform.position;

        return tilemapLento.HasTile(
            tilemapLento.WorldToCell(punto)
        );
    }

    public void EntrarZonaLenta(float m)
    {
        zonasLentasActivas++;
    }

    public void SalirZonaLenta(float m)
    {
        zonasLentasActivas =
            Mathf.Max(0, zonasLentasActivas - 1);
    }

    float IntervaloDisparo()
    {
        if (!igualarSeparacionDeDisparos ||
            velocidadProyectil <= 0.01f)
            return cadenciaDisparo;

        Vector2 dir = disparoSoloDerecha
            ? Vector2.right
            : ultimaDireccion;

        float velPez = Vector2.Dot(velocidadMundo, dir);

        float relativa = Mathf.Max(
            velocidadProyectil - velPez,
            velocidadProyectil * 0.25f
        );

        return cadenciaDisparo *
            velocidadProyectil / relativa;
    }

    void Disparar()
    {
        if (proyectilPrefab == null || puntoDisparo == null)
            return;

        if (sonidoDisparo != null && audioSource != null)
        {
            audioSource.PlayOneShot(
                sonidoDisparo,
                volumenDisparo
            );
        }

        Vector2 dir = disparoSoloDerecha
            ? Vector2.right
            : ultimaDireccion;

        GameObject proj = PoolObjetos.Obtener(
            proyectilPrefab,
            puntoDisparo.position,
            Quaternion.identity
        );

        Proyectil scriptP = proj.GetComponent<Proyectil>();

        if (scriptP != null)
            scriptP.Lanzar(dir, velocidadProyectil);
    }
}