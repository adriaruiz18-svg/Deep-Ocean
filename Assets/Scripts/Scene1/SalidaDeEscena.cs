using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Al superar la 'Ronda Transicion' del GestorRondas (la 5):
///  1) el pez deja de controlarse y nada hacia la derecha hasta salir de la cámara,
///  2) fundido a negro,
///  3) carga la escena siguiente (que entra fundiendo desde negro).
///
/// Se engancha solo al evento alCompletarRondaTransicion del GestorRondas.
/// </summary>
public class SalidaDeEscena : MonoBehaviour
{
    [Header("Referencias (si se dejan vacías se buscan solas)")]
    public GestorRondas gestor;
    public ControladorPez pez;
    public Camera camara;

    [Header("Escena siguiente")]
    [Tooltip("Nombre EXACTO de la escena (tiene que estar en Build Settings). " +
             "Si lo dejas vacío, carga la siguiente escena de la lista.")]
    public string nombreEscenaSiguiente = "";

    [Tooltip("Quita el paso a plataformas de ESTA escena (TransicionPlataformas) para que no se active a la vez. " +
             "Desmárcalo si algún día quieres que vuelva.")]
    public bool desactivarTransicionPlataformas = true;

    [Header("El pez se va nadando")]
    public float velocidadInicialSalida = 2f;
    public float velocidadSalida = 9f;
    [Tooltip("Lo rápido que coge velocidad (unidades/segundo al cuadrado)")]
    public float aceleracionSalida = 8f;
    [Tooltip("Distancia extra fuera del borde derecho antes de empezar el fundido")]
    public float margenFueraDeCamara = 0.5f;
    [Tooltip("Por seguridad: si en este tiempo no ha salido, se sigue igualmente")]
    public float tiempoMaximoSalida = 8f;

    [Header("Fundido en negro")]
    public float pausaAntesDelFundido = 0.3f;
    public float duracionFundido = 1.2f;
    public float pausaEnNegro = 0.2f;
    [Tooltip("Duración del fundido desde negro cuando empieza la escena nueva")]
    public float duracionFundidoEntrada = 1f;
    [Tooltip("La música y los sonidos bajan de volumen a la vez que la pantalla")]
    public bool fundirAudio = true;

    private bool enCurso;
    private bool avisoEscenaMostrado;

    void Start()
    {
        if (gestor == null) gestor = FindFirstObjectByType<GestorRondas>();
        if (gestor == null)
        {
            Debug.LogWarning("SalidaDeEscena: no encuentro el GestorRondas.");
            return;
        }

        if (gestor.alCompletarRondaTransicion != null)
            gestor.alCompletarRondaTransicion.AddListener(Iniciar);

        if (desactivarTransicionPlataformas)
            StartCoroutine(DesconectarPlataformas());

        // Avisamos ya, no cuando sea demasiado tarde
        string nombre; int indice; bool soloEditor;
        bool valida = ResolverEscena(out nombre, out indice, out soloEditor);
        if (!valida) AvisarEscena(false, false);
        else if (soloEditor) AvisarEscena(true, true);
    }

    void OnDestroy()
    {
        if (gestor != null && gestor.alCompletarRondaTransicion != null)
            gestor.alCompletarRondaTransicion.RemoveListener(Iniciar);
    }

    // TransicionPlataformas se engancha al mismo evento en su Start; esperamos un frame y lo desenganchamos
    IEnumerator DesconectarPlataformas()
    {
        yield return null;

        TransicionPlataformas plataformas = FindFirstObjectByType<TransicionPlataformas>();
        if (plataformas != null && gestor != null && gestor.alCompletarRondaTransicion != null)
            gestor.alCompletarRondaTransicion.RemoveListener(plataformas.Iniciar);
    }

    /// <summary>Se llama sola al terminar la ronda. También puedes lanzarla a mano para probar.</summary>
    [ContextMenu("Probar salida de escena")]
    public void Iniciar()
    {
        if (enCurso) return;
        enCurso = true;
        StartCoroutine(Secuencia());
    }

    IEnumerator Secuencia()
    {
        if (pez == null) pez = FindFirstObjectByType<ControladorPez>();
        if (camara == null) camara = Camera.main;

        string nombre; int indice; bool soloEditor;
        bool escenaValida = ResolverEscena(out nombre, out indice, out soloEditor);
        if (!escenaValida) AvisarEscena(false, false);

        // 1) Congelar el control del pez y limpiar lo que pueda quedar disparando
        if (pez != null)
        {
            pez.enabled = false; // sin control, sin disparo y sin límites de pantalla

            Rigidbody2D rb = pez.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false; // no puede chocar con nada mientras se va
            }
        }

        foreach (var p in FindObjectsByType<ProyectilEnemigo>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        foreach (var p in FindObjectsByType<ProyectilSimple>(FindObjectsSortMode.None)) Destroy(p.gameObject);

        // 2) El pez nada hasta salir por la derecha
        yield return StartCoroutine(NadarFueraDeCamara());
        yield return new WaitForSecondsRealtime(pausaAntesDelFundido);

        // 3) Empezamos a cargar la escena en segundo plano (si existe) MIENTRAS se hace el fundido
        AsyncOperation carga = escenaValida ? IniciarCarga(nombre, indice, soloEditor) : null;
        if (carga != null) carga.allowSceneActivation = false;

        // El fundido se hace SIEMPRE, haya o no escena a la que ir
        FundidoNegro fundido = FundidoNegro.Obtener();
        yield return StartCoroutine(fundido.FundirANegro(duracionFundido, fundirAudio));

        if (carga == null)
        {
            // No hay a dónde ir: lo decimos EN PANTALLA para que no parezca que el juego se ha colgado
            fundido.MostrarMensaje(MensajeError());
            yield return new WaitForSecondsRealtime(6f);
            yield return StartCoroutine(fundido.FundirDesdeNegro(1f, fundirAudio));
            yield break;
        }

        yield return new WaitForSecondsRealtime(pausaEnNegro);
        while (carga.progress < 0.9f) yield return null;

        // La escena nueva entrará sola fundiendo desde negro
        fundido.PrepararEntrada(duracionFundidoEntrada, fundirAudio);
        carga.allowSceneActivation = true;
    }

    IEnumerator NadarFueraDeCamara()
    {
        if (pez == null || camara == null || !camara.orthographic) yield break;

        SpriteRenderer[] sprites = pez.GetComponentsInChildren<SpriteRenderer>();
        float velocidad = velocidadInicialSalida;
        float t = 0f;

        while (t < tiempoMaximoSalida)
        {
            float bordeDerecho = camara.transform.position.x + camara.orthographicSize * camara.aspect;

            // Borde izquierdo del dibujo del pez: cuando pasa del borde de la cámara, ya no se ve
            float izquierdaDelPez = float.MaxValue;
            for (int i = 0; i < sprites.Length; i++)
            {
                SpriteRenderer r = sprites[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                izquierdaDelPez = Mathf.Min(izquierdaDelPez, r.bounds.min.x);
            }
            if (izquierdaDelPez == float.MaxValue) izquierdaDelPez = pez.transform.position.x;

            if (izquierdaDelPez > bordeDerecho + margenFueraDeCamara) break;

            velocidad = Mathf.MoveTowards(velocidad, velocidadSalida, aceleracionSalida * Time.deltaTime);
            pez.transform.position += Vector3.right * (velocidad * Time.deltaTime);

            t += Time.deltaTime;
            yield return null;
        }
    }

    // ---------- ESCENA ----------

    // soloEditor = la escena no está en Build Settings, pero el editor puede cargarla igualmente.
    bool ResolverEscena(out string nombre, out int indice, out bool soloEditor)
    {
        nombre = nombreEscenaSiguiente != null ? nombreEscenaSiguiente.Trim() : "";
        if (nombre.EndsWith(".unity")) nombre = nombre.Substring(0, nombre.Length - ".unity".Length);
        indice = -1;
        soloEditor = false;

        if (nombre.Length > 0)
        {
            if (Application.CanStreamedLevelBeLoaded(nombre)) return true;

#if UNITY_EDITOR
            if (BuscarRutaEnProyecto(nombre) != null)
            {
                soloEditor = true;
                return true;
            }
#endif
            return false;
        }

        int siguiente = SceneManager.GetActiveScene().buildIndex + 1;
        if (siguiente < SceneManager.sceneCountInBuildSettings)
        {
            indice = siguiente;
            return true;
        }
        return false;
    }

    AsyncOperation IniciarCarga(string nombre, int indice, bool soloEditor)
    {
        if (indice >= 0) return SceneManager.LoadSceneAsync(indice);

#if UNITY_EDITOR
        if (soloEditor)
        {
            string ruta = BuscarRutaEnProyecto(nombre);
            if (ruta != null)
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    ruta, new LoadSceneParameters(LoadSceneMode.Single));
            return null;
        }
#endif
        return SceneManager.LoadSceneAsync(nombre);
    }

#if UNITY_EDITOR
    // En el editor podemos probar aunque la escena aún no esté en Build Settings
    static string BuscarRutaEnProyecto(string nombre)
    {
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:Scene " + nombre))
        {
            string ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(ruta) == nombre) return ruta;
        }
        return null;
    }
#endif

    string MensajeError()
    {
        string nombre = nombreEscenaSiguiente != null ? nombreEscenaSiguiente.Trim() : "";
        if (nombre.Length > 0)
            return "No encuentro la escena '" + nombre + "'.\n\nGuárdala y añádela en File > Build Profiles > Scene List " +
                   "(botón 'Add Open Scenes'), y comprueba que el nombre está escrito igual.";
        return "No hay ninguna escena después de esta en Build Settings.\n\nEscribe el nombre de la escena siguiente en " +
               "'Nombre Escena Siguiente' del objeto SalidaDeEscena y añádela en File > Build Profiles > Scene List.";
    }

    void AvisarEscena(bool soloEditor, bool valida)
    {
        if (avisoEscenaMostrado) return;
        avisoEscenaMostrado = true;

        if (soloEditor)
            Debug.LogWarning("SalidaDeEscena: la escena '" + nombreEscenaSiguiente + "' funciona en el editor, pero NO está en " +
                             "Build Settings: en el juego final no se cargaría. Añádela en File > Build Profiles > Scene List.");
        else
            Debug.LogError("SalidaDeEscena: " + MensajeError().Replace("\n\n", " "));
    }
}