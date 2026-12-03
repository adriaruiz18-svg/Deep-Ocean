using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Fundido a negro que NO se destruye al cambiar de escena.
/// Así el fundido a negro de la escena que acaba y el fundido desde negro de la escena que empieza
/// son un solo efecto continuo, sin cortes.
///
/// Se crea solo: FundidoNegro.Obtener()
/// </summary>
public class FundidoNegro : MonoBehaviour
{
    private static FundidoNegro instancia;

    public static FundidoNegro Obtener()
    {
        if (instancia == null)
        {
            GameObject go = new GameObject("FundidoNegro");
            DontDestroyOnLoad(go);
            instancia = go.AddComponent<FundidoNegro>();
        }
        return instancia;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        instancia = null;
    }

    private float alpha;                       // 0 = transparente, 1 = negro total
    private float volumenOriginal = 1f;
    private bool volumenGuardado;

    private float duracionEntrada = -1f;       // >= 0 cuando hay un fundido de entrada pendiente
    private bool audioEntrada;

    private string mensaje = "";
    private GUIStyle estiloMensaje;

    // Dibujamos con OnGUI: va por encima de todo y no depende de cámaras, capas ni Canvas
    void OnGUI()
    {
        if (alpha <= 0.001f && string.IsNullOrEmpty(mensaje)) return;
        if (Event.current.type != EventType.Repaint) return;

        GUI.depth = -10000;

        if (alpha > 0.001f)
        {
            Color previo = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previo;
        }

        if (!string.IsNullOrEmpty(mensaje))
        {
            if (estiloMensaje == null)
            {
                estiloMensaje = new GUIStyle(GUI.skin.label);
                estiloMensaje.alignment = TextAnchor.MiddleCenter;
                estiloMensaje.wordWrap = true;
                estiloMensaje.fontStyle = FontStyle.Bold;
            }
            estiloMensaje.fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height * 0.035f));
            estiloMensaje.normal.textColor = new Color(1f, 0.6f, 0.45f, 1f);
            GUI.Label(new Rect(Screen.width * 0.1f, 0f, Screen.width * 0.8f, Screen.height), mensaje, estiloMensaje);
        }
    }

    /// <summary>Escribe un texto en el centro de la pantalla (por ejemplo, un error). Vacío = lo quita.</summary>
    public void MostrarMensaje(string texto)
    {
        mensaje = texto ?? "";
    }

    /// <summary>Negro -> pantalla normal (también devuelve el volumen a como estaba).</summary>
    public IEnumerator FundirDesdeNegro(float duracion, bool conAudio)
    {
        mensaje = "";
        yield return EntrarDeNegro(Mathf.Max(0.01f, duracion), conAudio);
    }

    /// <summary>Pantalla normal -> negro. Opcionalmente baja también el volumen.</summary>
    public IEnumerator FundirANegro(float duracion, bool conAudio)
    {
        if (!volumenGuardado)
        {
            volumenOriginal = AudioListener.volume;
            volumenGuardado = true;
        }

        float inicio = alpha;
        duracion = Mathf.Max(0.01f, duracion);

        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            alpha = Mathf.Lerp(inicio, 1f, t / duracion);
            if (conAudio) AudioListener.volume = volumenOriginal * (1f - alpha);
            yield return null;
        }

        alpha = 1f;
        if (conAudio) AudioListener.volume = 0f;
    }

    /// <summary>
    /// Deja preparado un fundido desde negro que empieza solo cuando la escena nueva termina de cargar.
    /// Hay que llamarlo justo antes de activar la escena nueva.
    /// </summary>
    public void PrepararEntrada(float duracion, bool conAudio)
    {
        duracionEntrada = Mathf.Max(0.01f, duracion);
        audioEntrada = conAudio;

        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        if (duracionEntrada < 0f) return;

        float d = duracionEntrada;
        duracionEntrada = -1f;
        alpha = 1f;
        StartCoroutine(EntrarDeNegro(d, audioEntrada));
    }

    IEnumerator EntrarDeNegro(float duracion, bool conAudio)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            alpha = Mathf.Lerp(1f, 0f, t / duracion);
            if (conAudio && volumenGuardado) AudioListener.volume = volumenOriginal * (1f - alpha);
            yield return null;
        }

        alpha = 0f;
        if (volumenGuardado)
        {
            AudioListener.volume = volumenOriginal; // volumen de vuelta a como estaba
            volumenGuardado = false;
        }
    }
}