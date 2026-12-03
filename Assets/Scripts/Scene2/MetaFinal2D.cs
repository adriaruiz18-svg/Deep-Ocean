
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider2D))]
public class MetaFinal2D : MonoBehaviour
{
    [Header("Mensaje")]
    public string titulo = "¡Has ganado!";

    [TextArea(2, 5)]
    public string mensaje = "Has llegado al final del juego. ¡Gracias por jugar!";

    [Header("Tipografía")]
    [Tooltip("Arrastra aquí la fuente que quieras utilizar.")]
    public Font tipoFuente;

    [Header("Botones")]
    public bool mostrarBotonReintentar = true;
    public string textoBotonReintentar = "Volver a jugar";

    public bool mostrarBotonSalir = true;
    public string textoBotonSalir = "Salir";

    [Header("Música principal")]
    [Tooltip("Arrastra aquí el AudioSource de la música de fondo.")]
    public AudioSource musicaPrincipal;

    [Header("Comportamiento")]
    public bool pausarJuego = true;
    public float retardoMensaje = 0.3f;

    [Header("Sonido final (opcional)")]
    public AudioClip sonidoFinal;

    [Range(0f, 1f)]
    public float volumenFinal = 1f;

    private bool terminado;
    private float tiempoMostrar;

    private GUIStyle estiloTitulo;
    private GUIStyle estiloMensaje;
    private GUIStyle estiloBoton;

    private Texture2D texturaFondo;

    private void Reset()
    {
        ConfigurarCollider();
    }

    private void Awake()
    {
        ConfigurarCollider();

        texturaFondo = new Texture2D(1, 1);
        texturaFondo.SetPixel(0, 0, Color.white);
        texturaFondo.Apply();
    }

    private void ConfigurarCollider()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();

        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (terminado || other == null)
            return;

        MovimientoPez2D jugador =
            other.GetComponentInParent<MovimientoPez2D>();

        if (jugador == null)
            return;

        Terminar(jugador);
    }

    private void Terminar(MovimientoPez2D jugador)
    {
        terminado = true;

        tiempoMostrar =
            Time.unscaledTime + Mathf.Max(0f, retardoMensaje);

        // DETENER LA MÚSICA PRINCIPAL
        if (musicaPrincipal != null)
        {
            musicaPrincipal.Stop();
        }

        // REPRODUCIR SONIDO FINAL
        if (sonidoFinal != null)
        {
            AudioSource.PlayClipAtPoint(
                sonidoFinal,
                transform.position,
                volumenFinal
            );
        }

        // DETENER AL JUGADOR
        jugador.enabled = false;

        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (pausarJuego)
        {
            Time.timeScale = 0f;
        }
    }

    private void OnGUI()
    {
        if (!terminado || Time.unscaledTime < tiempoMostrar)
            return;

        PrepararEstilos();

        float ancho = Screen.width;
        float alto = Screen.height;

        // FONDO OSCURO
        Color previo = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.75f);

        GUI.DrawTexture(
            new Rect(0, 0, ancho, alto),
            texturaFondo
        );

        GUI.color = previo;

        float anchoPanel = Mathf.Min(ancho * 0.8f, 900f);
        float x = (ancho - anchoPanel) * 0.5f;
        float y = alto * 0.25f;

        // TÍTULO
        GUI.Label(
            new Rect(x, y, anchoPanel, alto * 0.15f),
            titulo,
            estiloTitulo
        );

        // MENSAJE
        GUI.Label(
            new Rect(x, y + alto * 0.16f, anchoPanel, alto * 0.2f),
            mensaje,
            estiloMensaje
        );

        // BOTONES
        float altoBoton = alto * 0.09f;
        float anchoBoton = Mathf.Min(anchoPanel * 0.45f, 320f);

        float yBoton = y + alto * 0.40f;

        int botones =
            (mostrarBotonReintentar ? 1 : 0) +
            (mostrarBotonSalir ? 1 : 0);

        float separacion = 20f;

        float anchoTotal =
            botones * anchoBoton +
            Mathf.Max(0, botones - 1) * separacion;

        float xBoton = (ancho - anchoTotal) * 0.5f;

        if (mostrarBotonReintentar)
        {
            if (GUI.Button(
                new Rect(xBoton, yBoton, anchoBoton, altoBoton),
                textoBotonReintentar,
                estiloBoton))
            {
                Reiniciar();
            }

            xBoton += anchoBoton + separacion;
        }

        if (mostrarBotonSalir)
        {
            if (GUI.Button(
                new Rect(xBoton, yBoton, anchoBoton, altoBoton),
                textoBotonSalir,
                estiloBoton))
            {
                Salir();
            }
        }
    }

    private void PrepararEstilos()
    {
        int baseFuente = Mathf.RoundToInt(Screen.height * 0.035f);

        // ESTILO DEL TÍTULO
        if (estiloTitulo == null)
        {
            estiloTitulo = new GUIStyle(GUI.skin.label);
            estiloTitulo.alignment = TextAnchor.MiddleCenter;
            estiloTitulo.fontStyle = FontStyle.Bold;
            estiloTitulo.normal.textColor = Color.white;
        }

        // ESTILO DEL MENSAJE
        if (estiloMensaje == null)
        {
            estiloMensaje = new GUIStyle(GUI.skin.label);
            estiloMensaje.alignment = TextAnchor.UpperCenter;
            estiloMensaje.wordWrap = true;
            estiloMensaje.normal.textColor = Color.white;
        }

        // ESTILO DE LOS BOTONES
        if (estiloBoton == null)
        {
            estiloBoton = new GUIStyle(GUI.skin.button);
            estiloBoton.fontStyle = FontStyle.Bold;
        }

        // APLICAR FUENTE PERSONALIZADA
        if (tipoFuente != null)
        {
            estiloTitulo.font = tipoFuente;
            estiloMensaje.font = tipoFuente;
            estiloBoton.font = tipoFuente;
        }

        estiloTitulo.fontSize = baseFuente * 2;
        estiloMensaje.fontSize = baseFuente;
        estiloBoton.fontSize = Mathf.RoundToInt(baseFuente * 0.9f);
    }

    private void Reiniciar()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().buildIndex
        );
    }

    private void Salir()
    {
        Time.timeScale = 1f;

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnDestroy()
    {
        if (texturaFondo != null)
        {
            Destroy(texturaFondo);
        }
    }

    private void OnDrawGizmos()
    {
        BoxCollider2D col = GetComponent<BoxCollider2D>();

        if (col == null)
            return;

        Gizmos.color = new Color(1f, 0.85f, 0f, 0.9f);

        Gizmos.DrawWireCube(
            col.bounds.center,
            col.bounds.size
        );
    }
}
