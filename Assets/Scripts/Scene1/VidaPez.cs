using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

// La vida y la muerte del pez se gestionan en ControladorPez,
// así que el pez grande y el pequeño comparten los mismos corazones.
// Este script se encarga del parpadeo rojo al recibir daño (en las dos fases)
// y de reenviar el daño a la vida compartida.
public class VidaPez : MonoBehaviour
{
    // Ya no se usan (la vida está en ControladorPez). Se mantienen por si otro script los lee.
    [HideInInspector] public int vidaMaxima = 5;
    [HideInInspector] public float invulnerabilidad = 0.8f;

    [Header("Movimiento y Velocidad")]
    public float velocidadBase = 5f;
    private float multiplicadorVelocidad = 1f; // Controlado por la zona lenta

    [Header("Sonidos")]
    [Tooltip("Sonido que se reproduce al recibir daño (opcional, ControladorPez ya tiene el suyo)")]
    public AudioClip sonidoGolpe;
    [Range(0f, 1f)] public float volumenGolpe = 1f;

    [Header("Animación de golpe")]
    [Tooltip("Sprite del cuerpo del pez GRANDE. Si está vacío se busca solo.")]
    public SpriteRenderer spriteRenderer;
    [Tooltip("Sprite del cuerpo del pez PEQUEÑO. Si está vacío se busca solo.")]
    public SpriteRenderer spriteRendererPequeno;
    public Color colorGolpe = Color.red;
    public float duracionAnimacion = 0.6f;
    public float velocidadParpadeo = 0.08f;
    public float intensidadLatido = 0.2f;

    [Tooltip("Opcional: si tienes un Animator con un parámetro bool llamado 'Golpe', se controlará automáticamente")]
    public Animator animator;

    [Header("Zona de impacto")]
    public Vector2 tamañoImpacto = new Vector2(1f, 0.7f);
    public Vector2 offsetImpacto = Vector2.zero;

    private AudioSource audioSource;
    private ControladorPez controlador;

    // Estado de la animación en curso
    private Coroutine animacionActual;
    private MonoBehaviour hostAnimacion;
    private SpriteRenderer objetivoActual;
    private Color colorGuardado;
    private Vector3 escalaGuardada;

    public Rect AreaImpacto
    {
        get
        {
            Vector2 centro = (Vector2)transform.position + offsetImpacto;
            return new Rect(centro - tamañoImpacto * 0.5f, tamañoImpacto);
        }
    }

    void Awake()
    {
        var pez = ObtenerControlador();

        if (spriteRenderer == null)
        {
            if (pez != null && pez.objetoPezGrande != null)
                spriteRenderer = pez.objetoPezGrande.GetComponentInChildren<SpriteRenderer>(true);
            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRendererPequeno == null && pez != null && pez.objetoPezPequeno != null)
            spriteRendererPequeno = pez.objetoPezPequeno.GetComponentInChildren<SpriteRenderer>(true);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    // Busca el ControladorPez (en el mismo objeto, en el padre, en los hijos o en la escena)
    ControladorPez ObtenerControlador()
    {
        if (controlador != null) return controlador;

        controlador = GetComponentInParent<ControladorPez>();
        if (controlador == null) controlador = GetComponentInChildren<ControladorPez>(true);
        if (controlador == null) controlador = FindFirstObjectByType<ControladorPez>();
        return controlador;
    }

    void Update()
    {
        var pez = ObtenerControlador();
        if (pez != null && pez.EstaMuerto) return;

        // Movimiento básico del pez afectado por la velocidad base y la zona lenta
        float movimientoX = Input.GetAxis("Horizontal");
        float movimientoY = Input.GetAxis("Vertical");

        Vector2 direccion = new Vector2(movimientoX, movimientoY).normalized;
        float velocidadFinal = velocidadBase * multiplicadorVelocidad;

        transform.Translate(direccion * velocidadFinal * Time.deltaTime);
    }

    // Método público para que la zona lenta modifique la velocidad
    public void CambiarMultiplicador(float nuevoMultiplicador)
    {
        multiplicadorVelocidad = nuevoMultiplicador;
    }

    // Los enemigos pueden seguir llamando a este método: el daño va a la vida compartida.
    // El parpadeo rojo lo lanza ControladorPez desde AnimarGolpe().
    public void RecibirDaño(int cantidad)
    {
        ControladorPez pez = ObtenerControlador();
        if (pez == null)
        {
            Debug.LogWarning("VidaPez: no encuentro el ControladorPez.");
            return;
        }

        if (pez.EstaMuerto || pez.EstaInvulnerable) return;

        pez.RecibirDaño(cantidad);

        if (sonidoGolpe != null && audioSource != null)
            audioSource.PlayOneShot(sonidoGolpe, volumenGolpe);
    }

    // Mata al pez al instante (en las dos fases)
    public void Matar()
    {
        ControladorPez pez = ObtenerControlador();
        if (pez != null) pez.Matar();
    }

    // Pone al pez (grande o pequeño, el que se vea) de color rojo parpadeando
    public void AnimarGolpe()
    {
        if (animator != null)
            animator.SetBool("Golpe", true);

        SpriteRenderer sr = ElegirObjetivo();
        if (sr == null) return;

        // La corrutina se ejecuta en ControladorPez, que siempre está activo,
        // así funciona aunque este script esté en un objeto que se desactiva.
        MonoBehaviour host = ObtenerControlador();
        if (host == null) host = this;
        if (!host.gameObject.activeInHierarchy) return;

        if (animacionActual != null)
        {
            if (hostAnimacion != null) hostAnimacion.StopCoroutine(animacionActual);
            animacionActual = null;
            RestaurarNormal();
        }

        objetivoActual = sr;
        colorGuardado = sr.color;
        escalaGuardada = sr.transform.localScale;

        hostAnimacion = host;
        animacionActual = host.StartCoroutine(AnimacionGolpe(sr));
    }

    SpriteRenderer ElegirObjetivo()
    {
        var pez = ObtenerControlador();
        if (pez != null && pez.objetoPezPequeno != null &&
            pez.objetoPezPequeno.activeInHierarchy && spriteRendererPequeno != null)
            return spriteRendererPequeno;

        return spriteRenderer;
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

    IEnumerator AnimacionGolpe(SpriteRenderer sr)
    {
        float t = 0f;
        bool rojo = true;
        float siguienteCambio = 0f;

        while (t < duracionAnimacion)
        {
            if (sr == null) yield break;

            t += Time.deltaTime;

            if (t >= siguienteCambio)
            {
                rojo = !rojo;
                sr.color = rojo
                    ? colorGolpe
                    : new Color(colorGolpe.r, colorGolpe.g, colorGolpe.b, 0.4f);
                siguienteCambio = t + velocidadParpadeo;
            }

            float progreso = Mathf.Clamp01(t / duracionAnimacion);
            float pulso = 1f + Mathf.Sin(progreso * Mathf.PI * 6f) * intensidadLatido * (1f - progreso);
            sr.transform.localScale = escalaGuardada * pulso;

            yield return null;
        }

        // Desactivamos el bool del Animator al terminar la animación
        if (animator != null)
            animator.SetBool("Golpe", false);

        RestaurarNormal();
        animacionActual = null;
    }

    void RestaurarNormal()
    {
        if (objetivoActual == null) return;
        objetivoActual.color = colorGuardado;
        objetivoActual.transform.localScale = escalaGuardada;
        objetivoActual = null;
    }

    void OnDisable()
    {
        if (animacionActual != null)
        {
            if (hostAnimacion != null) hostAnimacion.StopCoroutine(animacionActual);
            animacionActual = null;
        }
        RestaurarNormal();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Vector3 centro = transform.position + (Vector3)offsetImpacto;
        Gizmos.DrawWireCube(centro, tamañoImpacto);
    }
}