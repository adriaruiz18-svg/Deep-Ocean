using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HistoriaFinal : MonoBehaviour
{
    [Header("FUENTE Y TAMAÑO")]
    [SerializeField] private Font fuenteTTF;               // Waterline.ttf (si se deja vacío, se busca en Resources)
    [SerializeField] private TMP_FontAsset fuente;         // opcional: si lo asignas, tiene prioridad
    [SerializeField] private int tamanoTexto = 36;
    [SerializeField] private Color colorTexto = Color.white;

    [Header("TEXTO DE LA HISTORIA")]
    [TextArea(5, 10)]
    [SerializeField] private string historia =
        "Despues de un tiempo buscando ser libre, " +
        "nuestro protagonista se introduce a un submarino enemigo, " +
        "intentando derrotar al malvado Ingeniero " +
        "que crea los robots para atacarle.";

    [Header("TIEMPOS (segundos)")]
    [SerializeField] private float esperaInicial = 0.8f;        // pantalla negra antes de escribir
    [SerializeField] private float caracteresPorSegundo = 30f;  // velocidad de escritura
    [SerializeField] private float tiempoLectura = 3f;          // texto completo en pantalla
    [SerializeField] private float duracionFundidoTexto = 1f;   // el texto desaparece
    [SerializeField] private float duracionFundidoNegro = 2f;   // de negro a ver el juego

    [Header("OPCIONES")]
    [SerializeField] private bool permitirSaltar = true;        // cualquier tecla o clic

    private GameObject canvasGO;
    private Image fondoNegro;
    private TextMeshProUGUI texto;
    private TMP_FontAsset fuenteCreada;

    private TMP_FontAsset Fuente
    {
        get
        {
            if (fuente != null)
                return fuente;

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
        CrearInterfaz();
    }

    private void Start()
    {
        StartCoroutine(Secuencia());
    }

    private void CrearInterfaz()
    {
        canvasGO = new GameObject("Canvas_HistoriaFinal");

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        GameObject negro = new GameObject("FondoNegro");
        negro.transform.SetParent(canvasGO.transform, false);

        RectTransform rectNegro = negro.AddComponent<RectTransform>();
        rectNegro.anchorMin = Vector2.zero;
        rectNegro.anchorMax = Vector2.one;
        rectNegro.offsetMin = Vector2.zero;
        rectNegro.offsetMax = Vector2.zero;

        fondoNegro = negro.AddComponent<Image>();
        fondoNegro.color = Color.black;
        fondoNegro.raycastTarget = true;

        GameObject textoGO = new GameObject("TextoHistoria");
        textoGO.transform.SetParent(canvasGO.transform, false);

        RectTransform rectTexto = textoGO.AddComponent<RectTransform>();
        rectTexto.anchorMin = new Vector2(0.5f, 0.5f);
        rectTexto.anchorMax = new Vector2(0.5f, 0.5f);
        rectTexto.pivot = new Vector2(0.5f, 0.5f);
        rectTexto.anchoredPosition = Vector2.zero;
        rectTexto.sizeDelta = new Vector2(1300, 500);

        texto = textoGO.AddComponent<TextMeshProUGUI>();
        texto.text = historia;
        texto.font = Fuente;
        texto.fontSize = tamanoTexto;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = colorTexto;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.raycastTarget = false;
        texto.maxVisibleCharacters = 0;
    }

    private IEnumerator Secuencia()
    {
        yield return EsperarSaltable(esperaInicial);

        texto.ForceMeshUpdate();
        int total = texto.textInfo.characterCount;
        float acumulado = 0f;

        while (texto.maxVisibleCharacters < total)
        {
            acumulado += Time.unscaledDeltaTime * caracteresPorSegundo;
            texto.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(acumulado));

            if (Saltar())
            {
                texto.maxVisibleCharacters = total;
                yield return null;
                break;
            }

            yield return null;
        }

        texto.maxVisibleCharacters = total;

        yield return EsperarSaltable(tiempoLectura);
        yield return FundidoTexto(1f, 0f, duracionFundidoTexto);

        fondoNegro.raycastTarget = false;
        yield return FundidoNegro(1f, 0f, duracionFundidoNegro);

        Destroy(canvasGO);
    }

    private bool Saltar()
    {
        return permitirSaltar && Input.anyKeyDown;
    }

    private IEnumerator EsperarSaltable(float segundos)
    {
        float t = 0f;

        while (t < segundos)
        {
            t += Time.unscaledDeltaTime;

            if (Saltar())
                yield break;

            yield return null;
        }
    }

    private IEnumerator FundidoTexto(float desde, float hasta, float duracion)
    {
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            texto.alpha = Mathf.Lerp(desde, hasta, Mathf.Clamp01(t / duracion));
            yield return null;
        }

        texto.alpha = hasta;
    }

    private IEnumerator FundidoNegro(float desde, float hasta, float duracion)
    {
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(desde, hasta, Mathf.Clamp01(t / duracion));
            fondoNegro.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }

        fondoNegro.color = new Color(0f, 0f, 0f, hasta);
    }
}
