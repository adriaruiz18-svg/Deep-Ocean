using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public class MuertePez : MonoBehaviour
{
    [Header("Textos")]
    public string textoTitulo = "HAS MUERTO";
    public string textoReintentar = "Reintentar";
    public string textoMenuInicio = "Menú inicio";

    [Header("Cuenta atrás")]
    public int segundosParaReintentar = 5;

    [Header("Escena del menú inicio")]
    [Tooltip("Nombre de la escena. Si está vacío, carga la escena 0 del Build Settings.")]
    public string escenaMenuInicio = "";

    [Header("Fuente")]
    [Tooltip("Arrastra aquí tu fuente (.ttf / .otf). Si está vacío, usa la de por defecto.")]
    public Font fuentePersonalizada;

    [Header("Tamaño de los botones")]
    [Tooltip("Tamaño de las letras de Reintentar y Menú inicio")]
    public int tamanoTextoBotones = 90;
    [Tooltip("Ancho y alto de cada botón")]
    public Vector2 tamanoBotones = new Vector2(760f, 180f);

    [Header("Música")]
    [Tooltip("La música principal que se apaga al morir. Si está vacío, busca un objeto llamado 'Main Theme'.")]
    public AudioSource musicaPrincipal;
    [Tooltip("Arrastra aquí la música que quieras que suene en la pantalla de muerte.")]
    public AudioClip musicaMuerte;
    [Range(0f, 1f)] public float volumenMusicaMuerte = 0.8f;
    public bool repetirMusicaMuerte = true;

    [Header("Colores")]
    public Color colorFondo = new Color(0f, 0f, 0f, 0.8f);
    public Color colorTitulo = new Color(0.9f, 0.1f, 0.1f, 1f);
    public Color colorContador = Color.white;
    public Color colorBotonReintentar = new Color(0.15f, 0.55f, 0.85f, 1f);
    public Color colorBotonMenu = new Color(0.25f, 0.25f, 0.25f, 1f);
    public Color colorBotonBloqueado = new Color(0.3f, 0.3f, 0.3f, 0.5f);

    private bool muerto = false;

    // Llama a este método cuando la vida llegue a 0.
    // Puede estar en el Pez o en cualquier otro objeto: busca al Pez solo.
    public void Morir()
    {
        if (muerto) return;
        muerto = true;

        DesactivarPez();
        CambiarMusica();
        CrearMenu();
        Time.timeScale = 0f;
    }

    GameObject ObtenerPez()
    {
        if (GetComponent<ControladorPez>() != null) return gameObject;

        var controlador = FindFirstObjectByType<ControladorPez>();
        if (controlador != null) return controlador.gameObject;

        return GameObject.Find("Pez");
    }

    void DesactivarPez()
    {
        GameObject pez = ObtenerPez();
        if (pez == null) return;

        var controlador = pez.GetComponent<ControladorPez>();
        if (controlador != null) controlador.enabled = false;

        var rb = pez.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        foreach (var col in pez.GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;

        var sr = pez.GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        foreach (Transform hijo in pez.transform)
            hijo.gameObject.SetActive(false);
    }

    void CambiarMusica()
    {
        // Apagar la música principal
        if (musicaPrincipal == null)
        {
            GameObject mt = GameObject.Find("Main Theme");
            if (mt != null) musicaPrincipal = mt.GetComponent<AudioSource>();
        }

        if (musicaPrincipal != null)
        {
            foreach (var a in musicaPrincipal.GetComponentsInChildren<AudioSource>(true))
                a.Stop();
        }

        // Poner la música elegida
        if (musicaMuerte != null)
        {
            var go = new GameObject("MusicaMuerte");
            var audio = go.AddComponent<AudioSource>();
            audio.clip = musicaMuerte;
            audio.volume = volumenMusicaMuerte;
            audio.loop = repetirMusicaMuerte;
            audio.playOnAwake = false;
            audio.ignoreListenerPause = true;
            audio.Play();
        }
    }

    // ---------- MENÚ POR CÓDIGO ----------

    void CrearMenu()
    {
        AsegurarEventSystem();

        var canvasGO = new GameObject("MenuMuerteUI");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        var control = canvasGO.AddComponent<MenuMuerteControl>();

        var fondo = CrearElemento("Fondo", canvasGO.transform);
        var imgFondo = fondo.AddComponent<Image>();
        imgFondo.color = colorFondo;
        Estirar(fondo.GetComponent<RectTransform>());

        Font fuente = fuentePersonalizada != null
            ? fuentePersonalizada
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Contador: ARRIBA del todo, centrado
        var contador = CrearElemento("Contador", fondo.transform);
        var txtContador = contador.AddComponent<Text>();
        txtContador.text = segundosParaReintentar.ToString();
        txtContador.font = fuente;
        txtContador.fontSize = 150;
        txtContador.fontStyle = FontStyle.Bold;
        txtContador.alignment = TextAnchor.MiddleCenter;
        txtContador.color = colorContador;
        txtContador.horizontalOverflow = HorizontalWrapMode.Overflow;
        txtContador.verticalOverflow = VerticalWrapMode.Overflow;
        var outContador = contador.AddComponent<Outline>();
        outContador.effectColor = Color.black;
        outContador.effectDistance = new Vector2(5, -5);
        var rtContador = contador.GetComponent<RectTransform>();
        Anclar(rtContador, new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(400, 220));

        // Título: en el centro
        var titulo = CrearElemento("Titulo", fondo.transform);
        var txtTitulo = titulo.AddComponent<Text>();
        txtTitulo.text = textoTitulo;
        txtTitulo.font = fuente;
        txtTitulo.fontSize = 170;
        txtTitulo.fontStyle = FontStyle.Bold;
        txtTitulo.alignment = TextAnchor.MiddleCenter;
        txtTitulo.color = colorTitulo;
        txtTitulo.horizontalOverflow = HorizontalWrapMode.Overflow;
        txtTitulo.verticalOverflow = VerticalWrapMode.Overflow;
        var outTitulo = titulo.AddComponent<Outline>();
        outTitulo.effectColor = Color.black;
        outTitulo.effectDistance = new Vector2(6, -6);
        var rtTitulo = titulo.GetComponent<RectTransform>();
        Anclar(rtTitulo, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1600, 300));

        // Reintentar: ABAJO A LA IZQUIERDA
        Button btnReintentar; Text txtBtnReintentar; Image imgReintentar;
        CrearBoton("BotonReintentar", fondo.transform, textoReintentar, colorBotonReintentar,
            fuente, new Vector2(0f, 0f), new Vector2(100, 100),
            out btnReintentar, out txtBtnReintentar, out imgReintentar);

        // Menú inicio: ABAJO A LA DERECHA
        Button btnMenu; Text txtBtnMenu; Image imgMenu;
        CrearBoton("BotonMenuInicio", fondo.transform, textoMenuInicio, colorBotonMenu,
            fuente, new Vector2(1f, 0f), new Vector2(-100, 100),
            out btnMenu, out txtBtnMenu, out imgMenu);

        control.Configurar(segundosParaReintentar, txtContador, btnReintentar, imgReintentar,
            txtBtnReintentar, colorBotonBloqueado, escenaMenuInicio);

        btnReintentar.onClick.AddListener(control.Reiniciar);
        btnMenu.onClick.AddListener(control.IrAlMenuInicio);
    }

    void CrearBoton(string nombre, Transform padre, string texto, Color color, Font fuente,
                    Vector2 anclaje, Vector2 posicion,
                    out Button boton, out Text textoBoton, out Image imagen)
    {
        var go = CrearElemento(nombre, padre);
        imagen = go.AddComponent<Image>();
        imagen.color = color;

        boton = go.AddComponent<Button>();
        boton.targetGraphic = imagen;

        var colores = boton.colors;
        colores.disabledColor = Color.white;
        boton.colors = colores;

        Anclar(go.GetComponent<RectTransform>(), anclaje, posicion, tamanoBotones);

        var txtObj = CrearElemento("Texto", go.transform);
        textoBoton = txtObj.AddComponent<Text>();
        textoBoton.text = texto;
        textoBoton.font = fuente;
        textoBoton.fontSize = tamanoTextoBotones;
        // Si el texto no cabe en el botón, se reduce solo lo justo
        textoBoton.resizeTextForBestFit = true;
        textoBoton.resizeTextMinSize = 20;
        textoBoton.resizeTextMaxSize = tamanoTextoBotones;
        textoBoton.horizontalOverflow = HorizontalWrapMode.Wrap;
        textoBoton.verticalOverflow = VerticalWrapMode.Truncate;
        textoBoton.fontStyle = FontStyle.Bold;
        textoBoton.alignment = TextAnchor.MiddleCenter;
        textoBoton.color = Color.white;
        Estirar(txtObj.GetComponent<RectTransform>());
    }

    // Pega el elemento a una esquina/borde de la pantalla
    void Anclar(RectTransform rt, Vector2 anclaje, Vector2 posicion, Vector2 tamano)
    {
        rt.anchorMin = anclaje;
        rt.anchorMax = anclaje;
        rt.pivot = anclaje;
        rt.sizeDelta = tamano;
        rt.anchoredPosition = posicion;
    }

    void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    GameObject CrearElemento(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go;
    }

    void AsegurarEventSystem()
    {
        var es = FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
        }

        var antiguo = es.GetComponent<StandaloneInputModule>();
        if (antiguo != null) Destroy(antiguo);

        if (es.GetComponent<InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<InputSystemUIInputModule>();
    }
}

// Controla la cuenta atrás y los botones. Vive en el propio canvas del menú.
public class MenuMuerteControl : MonoBehaviour
{
    private float tiempoRestante;
    private int ultimoNumero = -1;
    private bool bloqueado = false;
    private string escenaMenu;
    private Color colorBloqueado;

    private Text txtContador;
    private Button btnReintentar;
    private Image imgReintentar;
    private Text txtBtnReintentar;

    public void Configurar(int segundos, Text contador, Button reintentar, Image imgReint,
                           Text txtReint, Color colBloqueado, string escena)
    {
        tiempoRestante = segundos;
        ultimoNumero = segundos;
        txtContador = contador;
        btnReintentar = reintentar;
        imgReintentar = imgReint;
        txtBtnReintentar = txtReint;
        colorBloqueado = colBloqueado;
        escenaMenu = escena;
    }

    void Update()
    {
        if (!bloqueado)
        {
            tiempoRestante -= Time.unscaledDeltaTime;

            if (tiempoRestante <= 0f)
            {
                Bloquear();
            }
            else
            {
                int numero = Mathf.CeilToInt(tiempoRestante);
                if (numero != ultimoNumero)
                {
                    ultimoNumero = numero;
                    txtContador.text = numero.ToString();
                }
            }
        }

        if (Keyboard.current == null) return;

        if (!bloqueado &&
            (Keyboard.current.enterKey.wasPressedThisFrame ||
             Keyboard.current.rKey.wasPressedThisFrame))
            Reiniciar();

        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.mKey.wasPressedThisFrame)
            IrAlMenuInicio();
    }

    void Bloquear()
    {
        bloqueado = true;

        // Se borra el texto del contador
        txtContador.gameObject.SetActive(false);

        // Reintentar bloqueado
        btnReintentar.interactable = false;
        imgReintentar.color = colorBloqueado;
        txtBtnReintentar.color = new Color(1f, 1f, 1f, 0.35f);
    }

    public void Reiniciar()
    {
        if (bloqueado) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void IrAlMenuInicio()
    {
        Time.timeScale = 1f;
        if (!string.IsNullOrEmpty(escenaMenu))
            SceneManager.LoadScene(escenaMenu);
        else
            SceneManager.LoadScene(0);
    }
}