using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using TMPro;
using UnityEngine.EventSystems;

public class MenuPrincipalDeepOcean : MonoBehaviour
{
    [Header("ESCENA")]
    [SerializeField] private string nombreEscenaJuego = "Hit'em up";

    [Header("IMAGEN DE FONDO")]
    [SerializeField] private Sprite imagenFondo;

    [Header("TIPOGRAFIA (Font Asset de TextMeshPro)")]
    [SerializeField] private Font fuenteTTF;                // Waterline.ttf (si se deja vacío, se busca en Resources)
    [SerializeField] private TMP_FontAsset fuenteGeneral;   // por defecto para todo
    [SerializeField] private TMP_FontAsset fuenteBotones;   // opcional: botones
    [SerializeField] private TMP_FontAsset fuenteOpciones;  // opcional: panel de ajustes
    [SerializeField] private float tamanoBotones = 38f;
    [SerializeField] private float tamanoOpciones = 28f;

    [Header("BOTONES DE TEXTO")]
    [SerializeField] private Color colorTexto = Color.white;
    [SerializeField] private Color colorHover = new Color(1f, 0.75f, 0.25f, 1f);
    [SerializeField] private float anchoBotones = 700f;
    [SerializeField] private float altoBotones = 100f;

    [Header("BOTONES DE OPCIONES")]
    [SerializeField] private float anchoBotonesOpciones = 650f;
    [SerializeField] private float altoBotonesOpciones = 70f;

    [Header("PANEL OPCIONES")]
    [SerializeField] private Color colorPanel =
        new Color(0.03f, 0.05f, 0.13f, 0.96f);

    [Header("TRANSICION")]
    [SerializeField] private float duracionFundido = 1.5f;

    [Header("MUSICA")]
    [SerializeField] private AudioClip musicaMenu;

    private Canvas canvas;

    private GameObject raizMenu;
    private GameObject panelPrincipal;
    private GameObject panelOpciones;
    private GameObject pantallaNegra;

    private Image imagenNegra;
    private TMP_Text textoVolumen;
    private TMP_Text textoSonido;

    private AudioSource audioMenu;

    private float volumen = 1f;
    private bool sonidoActivado = true;
    private bool cambiandoEscena = false;

    private TMP_FontAsset fuenteCreada;

    private TMP_FontAsset Fuente
    {
        get
        {
            // 1) Si has asignado un TMP Font Asset a mano, se usa ese.
            if (fuenteGeneral != null)
                return fuenteGeneral;

            // 2) Si no, se crea uno a partir de Waterline.ttf.
            if (fuenteCreada == null)
            {
                Font ttf = fuenteTTF != null
                    ? fuenteTTF
                    : Resources.Load<Font>("Waterline");

                if (ttf != null)
                {
                    fuenteCreada = TMP_FontAsset.CreateFontAsset(ttf);
                }
                else
                {
                    Debug.LogWarning(
                        "No se encontró Waterline.ttf. " +
                        "Ponlo en Assets/Resources o asígnalo en 'Fuente TTF'."
                    );
                }
            }

            return fuenteCreada != null
                ? fuenteCreada
                : TMP_Settings.defaultFontAsset;
        }
    }

    private TMP_FontAsset FuenteBotones
    {
        get { return fuenteBotones != null ? fuenteBotones : Fuente; }
    }

    private TMP_FontAsset FuenteOpciones
    {
        get { return fuenteOpciones != null ? fuenteOpciones : Fuente; }
    }

    // ======================================
    // INICIO
    // ======================================

    private void Start()
    {
        volumen = PlayerPrefs.GetFloat("VolumenJuego", 1f);
        sonidoActivado = PlayerPrefs.GetInt("SonidoActivado", 1) == 1;

        BuscarCanvas();

        if (canvas == null)
        {
            Debug.LogError("No se encuentra el Canvas.");
            return;
        }

        if (EventSystem.current == null)
        {
            Debug.LogError("Falta el EventSystem.");
        }

        CrearMenu();
        ConfigurarMusica();
        ActualizarSonido();
    }

    // ======================================
    // CANVAS
    // ======================================

    private void BuscarCanvas()
    {
        canvas = FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            GameObject nuevo = new GameObject(
                "Canvas_Menu",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );

            canvas = nuevo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();

        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        if (canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    // ======================================
    // CREAR MENU
    // ======================================

    private void CrearMenu()
    {
        Transform anterior = canvas.transform.Find("DeepOceanMenu");

        if (anterior != null)
        {
            Destroy(anterior.gameObject);
        }

        raizMenu = CrearObjeto("DeepOceanMenu", canvas.transform);

        AjustarRect(
            raizMenu.GetComponent<RectTransform>(),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );

        CrearFondo();

        panelPrincipal = CrearObjeto(
            "PanelPrincipal",
            raizMenu.transform
        );

        AjustarRect(
            panelPrincipal.GetComponent<RectTransform>(),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );

        // No se crea título porque ya está incluido en la imagen.

        CrearBotonTexto(
            "IniciarPartida",
            "INICIAR PARTIDA",
            panelPrincipal.transform,
            new Vector2(0, -270),
            IniciarPartida,
            tamanoBotones
        );

        CrearBotonTexto(
            "Opciones",
            "OPCIONES",
            panelPrincipal.transform,
            new Vector2(0, -395),
            AbrirOpciones,
            tamanoBotones
        );

        CrearPanelOpciones();

        CrearPantallaNegra();
    }

    // ======================================
    // FONDO
    // ======================================

    private void CrearFondo()
    {
        GameObject fondo = CrearImagen(
            "Fondo",
            raizMenu.transform,
            Color.white
        );

        AjustarRect(
            fondo.GetComponent<RectTransform>(),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );

        Image imagen = fondo.GetComponent<Image>();

        imagen.sprite = imagenFondo;
        imagen.preserveAspect = false;
        imagen.color = imagenFondo != null ? Color.white : Color.black;
        imagen.raycastTarget = false;
    }

    // ======================================
    // BOTONES SOLO CON LETRAS
    // ======================================

    private void CrearBotonTexto(
        string nombre,
        string contenido,
        Transform padre,
        Vector2 posicion,
        UnityAction accion,
        float tamano,
        TMP_FontAsset fuente = null,
        Vector2? dimensiones = null)
    {
        GameObject objeto = new GameObject(
            nombre,
            typeof(RectTransform),
            typeof(TextMeshProUGUI),
            typeof(Button)
        );

        objeto.transform.SetParent(padre, false);

        RectTransform rect = objeto.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensiones ?? new Vector2(anchoBotones, altoBotones);
        rect.anchoredPosition = posicion;

        TMP_Text texto = objeto.GetComponent<TMP_Text>();

        texto.text = contenido;
        texto.font = fuente != null ? fuente : FuenteBotones;
        texto.fontSize = tamano;
        texto.fontStyle = FontStyles.Bold;
        texto.color = colorTexto;
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamano * 0.7f;
        texto.fontSizeMax = tamano;
        texto.raycastTarget = true;

        Button boton = objeto.GetComponent<Button>();

        boton.targetGraphic = texto;
        boton.transition = Selectable.Transition.ColorTint;

        ColorBlock colores = boton.colors;

        colores.normalColor = colorTexto;
        colores.highlightedColor = colorHover;
        colores.pressedColor = colorHover * 0.7f;
        colores.selectedColor = colorHover;
        colores.fadeDuration = 0.2f;

        boton.colors = colores;
        boton.onClick.AddListener(accion);
    }

    // ======================================
    // PANEL DE OPCIONES
    // ======================================

    private void CrearPanelOpciones()
    {
        panelOpciones = CrearImagen(
            "PanelOpciones",
            raizMenu.transform,
            colorPanel
        );

        RectTransform rect = panelOpciones.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(750, 600);
        rect.anchoredPosition = Vector2.zero;

        Vector2 tamBoton = new Vector2(anchoBotonesOpciones, altoBotonesOpciones);

        // Título
        CrearTexto(
            "TituloOpciones",
            panelOpciones.transform,
            "OPCIONES",
            46f,
            new Vector2(0, 230),
            new Vector2(600, 80)
        );

        // Volumen: texto + slider
        textoVolumen = CrearTexto(
            "TextoVolumen",
            panelOpciones.transform,
            "",
            tamanoOpciones,
            new Vector2(0, 120),
            new Vector2(550, 60)
        ).GetComponent<TMP_Text>();

        CrearSlider(); // queda en Y = 45

        // Sonido: texto + botón
        textoSonido = CrearTexto(
            "TextoSonido",
            panelOpciones.transform,
            "",
            tamanoOpciones,
            new Vector2(0, -45),
            new Vector2(550, 60)
        ).GetComponent<TMP_Text>();

        CrearBotonTexto(
            "BotonSonido",
            "ACTIVAR / DESACTIVAR SONIDO",
            panelOpciones.transform,
            new Vector2(0, -125),
            CambiarSonido,
            tamanoOpciones,
            FuenteOpciones,
            tamBoton
        );

        CrearBotonTexto(
            "Volver",
            "VOLVER AL MENU",
            panelOpciones.transform,
            new Vector2(0, -220),
            VolverMenu,
            tamanoOpciones,
            FuenteOpciones,
            tamBoton
        );

        panelOpciones.SetActive(false);
    }

    // ======================================
    // TEXTOS
    // ======================================

    private GameObject CrearTexto(
        string nombre,
        Transform padre,
        string contenido,
        float tamano,
        Vector2 posicion,
        Vector2 dimensiones)
    {
        GameObject objeto = new GameObject(
            nombre,
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );

        objeto.transform.SetParent(padre, false);

        RectTransform rect = objeto.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensiones;
        rect.anchoredPosition = posicion;

        TMP_Text texto = objeto.GetComponent<TMP_Text>();

        texto.text = contenido;
        texto.font = FuenteOpciones;
        texto.fontSize = tamano;
        texto.fontStyle = FontStyles.Bold;
        texto.color = colorTexto;
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamano * 0.7f;
        texto.fontSizeMax = tamano;
        texto.raycastTarget = false;

        return objeto;
    }

    // ======================================
    // SLIDER
    // ======================================

    private void CrearSlider()
    {
        GameObject objeto = CrearObjeto(
            "SliderVolumen",
            panelOpciones.transform
        );

        RectTransform rect = objeto.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(480, 35);
        rect.anchoredPosition = new Vector2(0, 45);

        GameObject fondo = CrearImagen(
            "FondoSlider",
            objeto.transform,
            new Color(0.2f, 0.2f, 0.25f, 1f)
        );

        AjustarRect(
            fondo.GetComponent<RectTransform>(),
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero
        );

        GameObject area = CrearObjeto("FillArea", objeto.transform);

        AjustarRect(
            area.GetComponent<RectTransform>(),
            Vector2.zero, Vector2.one,
            new Vector2(5, 0), new Vector2(-5, 0)
        );

        GameObject relleno = CrearImagen(
            "Fill",
            area.transform,
            colorHover
        );

        AjustarRect(
            relleno.GetComponent<RectTransform>(),
            Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero
        );

        GameObject areaAsa = CrearObjeto(
            "HandleSlideArea",
            objeto.transform
        );

        AjustarRect(
            areaAsa.GetComponent<RectTransform>(),
            Vector2.zero, Vector2.one,
            new Vector2(5, 0), new Vector2(-5, 0)
        );

        GameObject asa = CrearImagen(
            "Handle",
            areaAsa.transform,
            Color.white
        );

        RectTransform rectAsa = asa.GetComponent<RectTransform>();
        rectAsa.sizeDelta = new Vector2(30, 45);

        Slider slider = objeto.AddComponent<Slider>();

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.direction = Slider.Direction.LeftToRight;

        slider.fillRect = relleno.GetComponent<RectTransform>();
        slider.handleRect = rectAsa;
        slider.targetGraphic = asa.GetComponent<Image>();

        slider.SetValueWithoutNotify(volumen);
        slider.onValueChanged.AddListener(CambiarVolumen);

        ActualizarTextoVolumen();
    }

    // ======================================
    // VOLUMEN
    // ======================================

    public void CambiarVolumen(float valor)
    {
        volumen = valor;

        PlayerPrefs.SetFloat("VolumenJuego", volumen);

        AudioListener.volume = sonidoActivado ? volumen : 0f;

        ActualizarTextoVolumen();
    }

    private void ActualizarTextoVolumen()
    {
        if (textoVolumen != null)
        {
            textoVolumen.text =
                "VOLUMEN: " +
                Mathf.RoundToInt(volumen * 100f) + "%";
        }
    }

    // ======================================
    // SONIDO
    // ======================================

    public void CambiarSonido()
    {
        sonidoActivado = !sonidoActivado;

        PlayerPrefs.SetInt(
            "SonidoActivado",
            sonidoActivado ? 1 : 0
        );

        ActualizarSonido();
    }

    private void ActualizarSonido()
    {
        AudioListener.volume = sonidoActivado ? volumen : 0f;

        if (textoSonido != null)
        {
            textoSonido.text = sonidoActivado
                ? "SONIDO: ACTIVADO"
                : "SONIDO: DESACTIVADO";
        }

        if (audioMenu != null)
        {
            audioMenu.mute = !sonidoActivado;
        }
    }

    // ======================================
    // MUSICA
    // ======================================

    private void ConfigurarMusica()
    {
        audioMenu = GetComponent<AudioSource>();

        if (audioMenu == null)
        {
            audioMenu = gameObject.AddComponent<AudioSource>();
        }

        audioMenu.clip = musicaMenu;
        audioMenu.loop = true;
        audioMenu.playOnAwake = false;

        if (musicaMenu != null)
        {
            audioMenu.Play();
        }
    }

    // ======================================
    // PANTALLA NEGRA
    // ======================================

    private void CrearPantallaNegra()
    {
        pantallaNegra = CrearImagen(
            "TransicionNegra",
            raizMenu.transform,
            Color.black
        );

        AjustarRect(
            pantallaNegra.GetComponent<RectTransform>(),
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );

        imagenNegra = pantallaNegra.GetComponent<Image>();

        imagenNegra.color = new Color(0f, 0f, 0f, 0f);

        // Al principio no bloquea los botones.
        imagenNegra.raycastTarget = false;

        // Se coloca por encima de todo.
        pantallaNegra.transform.SetAsLastSibling();
    }

    private IEnumerator FundidoYCargarEscena()
    {
        cambiandoEscena = true;

        // Bloqueamos las interacciones.
        imagenNegra.raycastTarget = true;

        float tiempo = 0f;

        while (tiempo < duracionFundido)
        {
            tiempo += Time.unscaledDeltaTime;

            float alpha = Mathf.Clamp01(
                tiempo / duracionFundido
            );

            imagenNegra.color = new Color(
                0f, 0f, 0f, alpha
            );

            yield return null;
        }

        imagenNegra.color = Color.black;

        PlayerPrefs.Save();

        // Cargamos la escena del juego.
        SceneManager.LoadScene(nombreEscenaJuego);
    }

    // ======================================
    // NAVEGACION
    // ======================================

    public void IniciarPartida()
    {
        if (cambiandoEscena)
            return;

        StartCoroutine(FundidoYCargarEscena());
    }

    public void AbrirOpciones()
    {
        if (cambiandoEscena)
            return;

        panelPrincipal.SetActive(false);
        panelOpciones.SetActive(true);
    }

    public void VolverMenu()
    {
        panelOpciones.SetActive(false);
        panelPrincipal.SetActive(true);
    }

    // ======================================
    // UTILIDADES
    // ======================================

    private GameObject CrearObjeto(
        string nombre,
        Transform padre)
    {
        GameObject objeto = new GameObject(
            nombre,
            typeof(RectTransform)
        );

        objeto.transform.SetParent(padre, false);

        return objeto;
    }

    private GameObject CrearImagen(
        string nombre,
        Transform padre,
        Color color)
    {
        GameObject objeto = new GameObject(
            nombre,
            typeof(RectTransform),
            typeof(Image)
        );

        objeto.transform.SetParent(padre, false);

        objeto.GetComponent<Image>().color = color;

        return objeto;
    }

    private void AjustarRect(
        RectTransform rect,
        Vector2 anclaMin,
        Vector2 anclaMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = anclaMin;
        rect.anchorMax = anclaMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}