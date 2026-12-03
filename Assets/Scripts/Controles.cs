using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class MostrarControles : MonoBehaviour
{
    [Header("FUENTE Y TAMAÑOS")]
    [SerializeField] private Font fuenteTTF;               // Waterline.ttf (si se deja vacío, se busca en Resources)
    [SerializeField] private TMP_FontAsset fuente;         // opcional: si lo asignas, tiene prioridad
    [SerializeField] private int tamañoTitulo = 48;
    [SerializeField] private int tamañoControles = 27;
    [SerializeField] private int tamañoBoton = 32;

    [Header("TEXTOS")]
    [SerializeField] private string titulo = "CONTROLES";

    [TextArea(4, 8)]
    [SerializeField] private string controles =
        "WASD - Mover al personaje\n" +
        "RATÓN - Apuntar\n" +
        "CLIC IZQUIERDO - Disparar\n" +
        "R - Recargar arma\n" +
        "ESC - Pausar el juego";

    [Header("BOTÓN")]
    [SerializeField] private string textoBoton = "EMPEZAR";

    private GameObject canvasGO;
    private bool partidaComenzada = false;
    private TMP_FontAsset fuenteCreada;

    private TMP_FontAsset Fuente
    {
        get
        {
            // 1) Si has asignado un TMP Font Asset a mano, se usa ese.
            if (fuente != null)
                return fuente;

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

    private void Awake()
    {
        PausarJuego();
    }

    private void Start()
    {
        PausarJuego();
        CrearMenu();
    }

    private void LateUpdate()
    {
        if (!partidaComenzada)
        {
            PausarJuego();
        }
    }

    private void PausarJuego()
    {
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    private void CrearMenu()
    {
        // CANVAS
        canvasGO = new GameObject("Canvas_Controles");

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        // EVENT SYSTEM
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventGO = new GameObject("EventSystem");
            eventGO.AddComponent<EventSystem>();

            // Compatible con el sistema clásico de entrada.
            eventGO.AddComponent<StandaloneInputModule>();
        }

        // PANEL
        GameObject panel = new GameObject("Panel_Controles");
        panel.transform.SetParent(canvasGO.transform, false);

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image fondo = panel.AddComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.94f);

        // TÍTULO
        CrearTexto(
            "Titulo",
            titulo,
            panel.transform,
            new Vector2(0.5f, 0.78f),
            new Vector2(1000, 100),
            tamañoTitulo,
            TextAlignmentOptions.Center
        );

        // CONTROLES
        CrearTexto(
            "Lista_Controles",
            controles,
            panel.transform,
            new Vector2(0.5f, 0.48f),
            new Vector2(1100, 350),
            tamañoControles,
            TextAlignmentOptions.Center
        );

        // BOTÓN
        GameObject botonGO = new GameObject("Boton_Empezar");
        botonGO.transform.SetParent(panel.transform, false);

        RectTransform botonRect = botonGO.AddComponent<RectTransform>();
        botonRect.anchorMin = new Vector2(0.5f, 0.17f);
        botonRect.anchorMax = new Vector2(0.5f, 0.17f);
        botonRect.sizeDelta = new Vector2(350, 85);

        Image botonImagen = botonGO.AddComponent<Image>();
        botonImagen.color = new Color(0.12f, 0.12f, 0.12f, 1f);

        Button boton = botonGO.AddComponent<Button>();
        boton.targetGraphic = botonImagen;
        boton.onClick.AddListener(EmpezarPartida);

        ColorBlock colores = boton.colors;
        colores.normalColor = new Color(0.12f, 0.12f, 0.12f);
        colores.highlightedColor = new Color(0.3f, 0.3f, 0.3f);
        colores.pressedColor = new Color(0.5f, 0.5f, 0.5f);
        boton.colors = colores;

        // TEXTO DEL BOTÓN
        CrearTexto(
            "Texto_Boton",
            textoBoton,
            botonGO.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(350, 85),
            tamañoBoton,
            TextAlignmentOptions.Center
        );
    }

    private void CrearTexto(
        string nombre,
        string contenido,
        Transform padre,
        Vector2 posicion,
        Vector2 tamaño,
        int tamañoFuente,
        TextAlignmentOptions alineacion)
    {
        GameObject textoGO = new GameObject(nombre);
        textoGO.transform.SetParent(padre, false);

        RectTransform rect = textoGO.AddComponent<RectTransform>();

        rect.anchorMin = posicion;
        rect.anchorMax = posicion;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = tamaño;

        TextMeshProUGUI texto = textoGO.AddComponent<TextMeshProUGUI>();

        texto.text = contenido;
        texto.fontSize = tamañoFuente;
        texto.alignment = alineacion;
        texto.color = Color.white;
        texto.enableWordWrapping = true;

        TMP_FontAsset f = Fuente;

        if (f != null)
        {
            texto.font = f;
        }
    }

    public void EmpezarPartida()
    {
        if (partidaComenzada)
            return;

        partidaComenzada = true;

        // Reactivar el juego y el sonido.
        Time.timeScale = 1f;
        AudioListener.pause = false;

        // Eliminar toda la interfaz.
        if (canvasGO != null)
        {
            Destroy(canvasGO);
        }
    }

    private void OnDestroy()
    {
        if (!partidaComenzada)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}