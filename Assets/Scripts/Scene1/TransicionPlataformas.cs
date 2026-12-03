using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Al terminar la ronda de transición (GestorRondas.rondaTransicion):
///  1) congela al pez y limpia los proyectiles enemigos,
///  2) hace subir una superficie desde abajo de la pantalla,
///  3) el pez baja hasta ella, lanza la bomba de humo y se transforma
///     en el personaje de plataformas,
///  4) activa el control de plataformas y la cámara lateral.
/// </summary>
public class TransicionPlataformas : MonoBehaviour
{
    [Header("Referencias (si se dejan vacías se buscan solas)")]
    public GestorRondas gestor;
    public ControladorPez pez;
    public Camera camara;

    [Header("Personaje de plataformas")]
    [Tooltip("Sprite del personaje. Se crea el objeto entero por código con él")]
    public Sprite spritePersonaje;
    [Tooltip("Opcional: prefab propio (con Animator, etc.). Si lo asignas, se ignora el sprite")]
    public GameObject prefabPersonaje;
    public float escalaPersonaje = 1f;

    [Header("Superficie")]
    [Tooltip("Opcional: sprite para el suelo (se repite en mosaico). Vacío = bloque de color liso")]
    public Sprite spriteSuperficie;
    public Color colorSuperficie = new Color(0.35f, 0.6f, 0.25f, 1f);
    [Tooltip("Altura del suelo en unidades de mundo")]
    public float alturaSuperficie = 1.5f;
    [Tooltip("Longitud total del suelo hacia la derecha")]
    public float longitudSuelo = 80f;
    public float duracionSubida = 1f;

    [Header("Transformación")]
    [Tooltip("A qué altura sobre el suelo se detiene el pez antes de la bomba de humo")]
    public float alturaAparicion = 1.2f;
    public float velocidadDescensoPez = 9f;
    public Color colorNiebla = new Color(0.85f, 0.92f, 1f, 0.9f);
    public float tamanoNiebla = 3f;
    [Range(1, 12)] public int cantidadNubes = 7;
    public float duracionPuff = 0.25f;
    public float duracionDisolver = 0.7f;

    private bool enCurso;
    private static Sprite spriteBlanco;
    private static Sprite spriteCirculoSuave;

    void Start()
    {
        if (gestor == null) gestor = FindFirstObjectByType<GestorRondas>();
        if (gestor != null && gestor.alCompletarRondaTransicion != null)
            gestor.alCompletarRondaTransicion.AddListener(Iniciar);
    }

    void OnDestroy()
    {
        if (gestor != null && gestor.alCompletarRondaTransicion != null)
            gestor.alCompletarRondaTransicion.RemoveListener(Iniciar);
    }

    /// <summary>Se llama sola desde GestorRondas, pero también puedes llamarla a mano para probar.</summary>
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
        if (pez == null || camara == null)
        {
            Debug.LogError("TransicionPlataformas: falta el ControladorPez o la cámara.");
            yield break;
        }

        // Capa y orden de dibujo del pez, para que todo salga en la misma capa
        int capaID = 0, orden = 0;
        if (pez.objetoPezGrande != null)
        {
            var srPez = pez.objetoPezGrande.GetComponentInChildren<SpriteRenderer>(true);
            if (srPez != null) { capaID = srPez.sortingLayerID; orden = srPez.sortingOrder; }
        }

        // 1) Congelar al pez y limpiar proyectiles
        pez.enabled = false;
        var rbPez = pez.GetComponent<Rigidbody2D>();
        if (rbPez != null)
        {
            rbPez.linearVelocity = Vector2.zero;
            rbPez.simulated = false; // sin colisiones mientras sube el suelo
        }
        foreach (var p in FindObjectsByType<ProyectilEnemigo>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        foreach (var p in FindObjectsByType<ProyectilSimple>(FindObjectsSortMode.None)) Destroy(p.gameObject);

        // 2) Subida de la superficie
        LimitesCamara(out float izq, out float der, out float abajo, out float arriba);
        float xInicioSuelo = izq - 1f;
        float yFinalSuelo = abajo + alturaSuperficie; // borde superior del suelo
        GameObject superficie = CrearSuperficie(xInicioSuelo, abajo, capaID, orden, out BoxCollider2D colSuelo);

        float t = 0f;
        while (t < duracionSubida)
        {
            t += Time.deltaTime;
            float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duracionSubida));
            superficie.transform.position = new Vector3(xInicioSuelo, Mathf.Lerp(abajo, yFinalSuelo, p), 0f);
            yield return null;
        }
        superficie.transform.position = new Vector3(xInicioSuelo, yFinalSuelo, 0f);

        // 3) El pez baja hasta el suelo
        Vector3 destino = new Vector3(pez.transform.position.x, yFinalSuelo + alturaAparicion, pez.transform.position.z);
        while ((pez.transform.position - destino).sqrMagnitude > 0.001f)
        {
            pez.transform.position = Vector3.MoveTowards(pez.transform.position, destino, velocidadDescensoPez * Time.deltaTime);
            yield return null;
        }

        // 4) Bomba de humo + cambio de personaje
        Vector3 posHumo = pez.transform.position;
        yield return StartCoroutine(Humo(posHumo, capaID, orden, () =>
        {
            pez.gameObject.SetActive(false);

            colSuelo.enabled = true;
            CrearPared(izq - 0.5f, (abajo + arriba) * 0.5f);
            CrearPared(xInicioSuelo + longitudSuelo + 0.5f, (abajo + arriba) * 0.5f);

            GameObject personaje = CrearPersonaje(posHumo, capaID, orden);

            var seguir = camara.GetComponent<CamaraSeguir>();
            if (seguir == null) seguir = camara.gameObject.AddComponent<CamaraSeguir>();
            seguir.objetivo = personaje.transform;
            seguir.minX = camara.transform.position.x;
        }));
    }

    // ---------- PERSONAJE ----------

    GameObject CrearPersonaje(Vector3 pos, int capaID, int orden)
    {
        GameObject go;
        if (prefabPersonaje != null)
        {
            go = Instantiate(prefabPersonaje, pos, Quaternion.identity);
        }
        else
        {
            go = new GameObject("PersonajePlataformas");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * escalaPersonaje;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spritePersonaje;
            sr.sortingLayerID = capaID;
            sr.sortingOrder = orden + 1;

            var col = go.AddComponent<BoxCollider2D>();
            if (spritePersonaje != null)
            {
                Bounds b = spritePersonaje.bounds;
                col.size = new Vector2(b.size.x * 0.75f, b.size.y * 0.95f);
                col.offset = b.center;
            }
        }

        if (go.GetComponent<ControladorPlataformas>() == null)
            go.AddComponent<ControladorPlataformas>();

        return go;
    }

    // ---------- SUPERFICIE ----------

    GameObject CrearSuperficie(float izq, float y, int capaID, int orden, out BoxCollider2D col)
    {
        // El origen del objeto es la esquina SUPERIOR izquierda del suelo
        var raiz = new GameObject("Superficie");
        raiz.transform.position = new Vector3(izq, y, 0f);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(raiz.transform, false);
        visual.transform.localPosition = new Vector3(longitudSuelo * 0.5f, -alturaSuperficie * 0.5f, 0f);

        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sortingLayerID = capaID;
        sr.sortingOrder = orden - 1;

        if (spriteSuperficie != null)
        {
            sr.sprite = spriteSuperficie;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(longitudSuelo, alturaSuperficie);
        }
        else
        {
            sr.sprite = ObtenerSpriteBlanco();
            sr.color = colorSuperficie;
            visual.transform.localScale = new Vector3(longitudSuelo, alturaSuperficie, 1f);
        }

        col = raiz.AddComponent<BoxCollider2D>();
        col.size = new Vector2(longitudSuelo, alturaSuperficie);
        col.offset = new Vector2(longitudSuelo * 0.5f, -alturaSuperficie * 0.5f);
        col.enabled = false; // se activa al terminar de subir

        return raiz;
    }

    void CrearPared(float x, float yCentro)
    {
        var go = new GameObject("ParedInvisible");
        go.transform.position = new Vector3(x, yCentro, 0f);
        var b = go.AddComponent<BoxCollider2D>();
        b.size = new Vector2(1f, 60f);
    }

    // ---------- HUMO ----------

    IEnumerator Humo(Vector3 centro, int capaID, int orden, System.Action alMedio)
    {
        if (pez != null && pez.sonidoBombaHumo != null)
            AudioSource.PlayClipAtPoint(pez.sonidoBombaHumo, camara.transform.position, pez.volumenBombaHumo);

        Sprite sprite = (pez != null && pez.spriteNiebla != null) ? pez.spriteNiebla : ObtenerSpriteCirculo();

        var nubes = new List<SpriteRenderer>();
        var escalas = new List<Vector3>();

        for (int i = 0; i < cantidadNubes; i++)
        {
            var go = new GameObject("NieblaTransformacion");
            Vector2 jitter = Random.insideUnitCircle * tamanoNiebla * 0.35f;
            go.transform.position = centro + (Vector3)jitter;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            Vector3 escala = Vector3.one * tamanoNiebla * Random.Range(0.8f, 1.3f);
            go.transform.localScale = escala * 0.2f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = colorNiebla;
            sr.sortingLayerID = capaID;
            sr.sortingOrder = orden + 10;

            nubes.Add(sr);
            escalas.Add(escala);
        }

        // Las nubes se hinchan y tapan el cambio
        float t = 0f;
        while (t < duracionPuff)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionPuff);
            for (int i = 0; i < nubes.Count; i++)
                nubes[i].transform.localScale = escalas[i] * Mathf.Lerp(0.2f, 1f, p);
            yield return null;
        }

        alMedio?.Invoke(); // aquí se cambia pez -> personaje

        // Se disuelven
        t = 0f;
        while (t < duracionDisolver)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionDisolver);
            for (int i = 0; i < nubes.Count; i++)
            {
                Color c = colorNiebla;
                c.a = Mathf.Lerp(colorNiebla.a, 0f, p);
                nubes[i].color = c;
                nubes[i].transform.localScale = escalas[i] * Mathf.Lerp(1f, 1.4f, p);
            }
            yield return null;
        }

        foreach (var n in nubes) if (n != null) Destroy(n.gameObject);
    }

    // ---------- UTILIDADES ----------

    void LimitesCamara(out float izq, out float der, out float abajo, out float arriba)
    {
        if (camara == null || !camara.orthographic)
        {
            izq = -8f; der = 8f; abajo = -3f; arriba = 3f;
            return;
        }
        float mitadAlto = camara.orthographicSize;
        float mitadAncho = mitadAlto * camara.aspect;
        Vector3 c = camara.transform.position;
        izq = c.x - mitadAncho;
        der = c.x + mitadAncho;
        abajo = c.y - mitadAlto;
        arriba = c.y + mitadAlto;
    }

    static Sprite ObtenerSpriteBlanco()
    {
        if (spriteBlanco != null) return spriteBlanco;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        spriteBlanco = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return spriteBlanco;
    }

    static Sprite ObtenerSpriteCirculo()
    {
        if (spriteCirculoSuave != null) return spriteCirculoSuave;

        int tam = 64;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 centro = new Vector2(tam / 2f, tam / 2f);
        float radio = tam / 2f;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), centro) / radio;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();

        spriteCirculoSuave = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), tam);
        return spriteCirculoSuave;
    }
}

/// <summary>Cámara lateral sencilla: sigue al personaje en X y nunca retrocede más allá de minX.</summary>
public class CamaraSeguir : MonoBehaviour
{
    public Transform objetivo;
    public float suavizado = 8f;
    public float minX;

    void LateUpdate()
    {
        if (objetivo == null) return;

        float x = Mathf.Max(objetivo.position.x, minX);
        Vector3 p = transform.position;
        p.x = Mathf.Lerp(p.x, x, 1f - Mathf.Exp(-suavizado * Time.deltaTime));
        transform.position = p;
    }
}
