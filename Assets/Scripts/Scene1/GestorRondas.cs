using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public class GrupoEnemigos
{
    [Tooltip("Prefab del enemigo (Enemigo, Enemigo2, pulpo...)")]
    public GameObject prefab;
    [Min(1)] public int cantidad = 1;
    [Tooltip("Márcalo para que este enemigo avance hasta la mitad de la pantalla")]
    public bool irAMitadPantalla = false;
}

[System.Serializable]
public class Ronda
{
    public string nombre = "Ronda";
    [Tooltip("Sonido que se reproduce al empezar esta ronda")]
    public AudioClip sonidoInicio;
    [Tooltip("Enemigos de esta ronda. Puedes mezclar tipos")]
    public List<GrupoEnemigos> grupos = new List<GrupoEnemigos>();
}

public class EnemigoRonda : MonoBehaviour
{
    [HideInInspector] public GestorRondas gestor;
    [HideInInspector] public GrupoEnemigos grupo;
    [HideInInspector] public int hueco = -1;
    private bool muerto;
    private bool liberado;

    public void MarcarMuerto()
    {
        if (muerto) return;
        muerto = true;
        Liberar();
        if (gestor != null) gestor.EnemigoMatado();
    }

    void Liberar()
    {
        if (liberado) return;
        liberado = true;
        if (gestor != null) gestor.LiberarHueco(hueco);
    }

    void OnDestroy()
    {
        Liberar();
        if (!muerto)
        {
            muerto = true;
            if (gestor != null) gestor.EnemigoMatado();
        }
    }
}

public class EnemigoEntrada : MonoBehaviour
{
    [HideInInspector] public Vector3 destino;
    [HideInInspector] public float velocidad = 5f;
    [HideInInspector] public float amplitudBalanceo = 0.3f;
    [HideInInspector] public float frecuenciaBalanceo = 1f;
    [HideInInspector] public bool cederControlAlLlegar = false;
    [HideInInspector] public List<MonoBehaviour> pausados = new List<MonoBehaviour>();

    private bool llegado;
    private float fase;

    void Start()
    {
        fase = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        if (!llegado)
        {
            transform.position = Vector3.MoveTowards(transform.position, destino, velocidad * Time.deltaTime);
            if ((transform.position - destino).sqrMagnitude < 0.0001f)
            {
                llegado = true;
                EnemigoDisparador d = GetComponent<EnemigoDisparador>();
                if (d != null) d.activo = true;

                if (cederControlAlLlegar)
                {
                    foreach (MonoBehaviour mb in pausados)
                        if (mb != null) mb.enabled = true;
                    pausados.Clear();
                    enabled = false;
                }
            }
        }
        else if (amplitudBalanceo > 0f)
        {
            float y = destino.y + Mathf.Sin(Time.time * frecuenciaBalanceo + fase) * amplitudBalanceo;
            transform.position = new Vector3(destino.x, y, destino.z);
        }
    }
}

public class EnemigoDisparador : MonoBehaviour
{
    [HideInInspector] public GameObject proyectil;
    [HideInInspector] public Vector2 direccion = Vector2.left;
    [HideInInspector] public float velocidad = 8f;
    [HideInInspector] public float cadencia = 1.5f;
    [HideInInspector] public float retrasoInicial = 0.3f;
    [HideInInspector] public bool apuntarAlJugador = false;
    [HideInInspector] public float vidaProyectil = 5f;
    [HideInInspector] public bool activo = false;

    private Transform jugador;

    IEnumerator Start()
    {
        if (proyectil == null) yield break;

        if (apuntarAlJugador)
        {
            GameObject j = GameObject.FindGameObjectWithTag("Player");
            if (j != null) jugador = j.transform;
        }

        while (!activo) yield return null;
        yield return new WaitForSeconds(retrasoInicial);

        while (true)
        {
            Disparar();
            yield return new WaitForSeconds(cadencia);
        }
    }

    void Disparar()
    {
        Vector2 dir = direccion;
        if (apuntarAlJugador && jugador != null)
            dir = ((Vector2)(jugador.position - transform.position)).normalized;

        GameObject p = Instantiate(proyectil, transform.position, Quaternion.identity);

        float angulo = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        p.transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.linearVelocity = dir * velocidad;
        }
        else
        {
            ProyectilSimple s = p.AddComponent<ProyectilSimple>();
            s.direccion = dir;
            s.velocidad = velocidad;
        }

        Destroy(p, vidaProyectil);
    }
}

public class ProyectilSimple : MonoBehaviour
{
    public Vector2 direccion;
    public float velocidad = 8f;

    void Update()
    {
        transform.position += (Vector3)(direccion * velocidad * Time.deltaTime);
    }
}

public class GestorRondas : MonoBehaviour
{
    [Header("Rondas")]
    public Ronda[] rondas = new Ronda[5];

    [Header("Tiempos")]
    public float esperaInicial = 1.5f;
    public float pausaEntreRondas = 3f;
    public float retrasoEntreEnemigos = 0.6f;
    public float tiempoReposicion = 2f;

    [Header("Posiciones en el lado derecho")]
    [Min(1)] public int maxEnemigosEnPantalla = 5;
    public float margenDerecha = 1.5f;
    public float zigzagX = 1f;
    public float margenVertical = 1.2f;
    public float distanciaFuera = 2f;
    public float velocidadEntrada = 5f;
    public float amplitudBalanceo = 0.3f;
    public float frecuenciaBalanceo = 1f;

    [Header("Disparo por defecto (para enemigos simples)")]
    public bool disparoAutomatico = true;
    public GameObject proyectilPrefab;
    public float velocidadProyectil = 8f;
    public float cadenciaDisparo = 1.5f;
    public float retrasoPrimerDisparo = 0.3f;
    public bool apuntarAlJugador = false;

    [Header("Mensajes en pantalla")]
    public bool mostrarMensajes = true;
    public Font fuenteMensajes;
    public string textoFinal = "¡NIVEL COMPLETADO!";

    [Tooltip("Color del título de ronda y mensajes centrales")]
    public Color colorTitulo = Color.yellow;

    [Tooltip("Color del contador de ronda y enemigos en la esquina")]
    public Color colorMensaje = Color.white;

    [Tooltip("Multiplicador de tamaño para el título/mensaje central (1 = tamaño normal)")]
    [Min(0.1f)] public float tamanoMensajeCentral = 1f;

    [Tooltip("Multiplicador de tamaño para el contador de la esquina (1 = tamaño normal)")]
    [Min(0.1f)] public float tamanoContadorEsquina = 1f;

    [Header("Sonidos")]
    [Range(0f, 1f)]
    [Tooltip("Volumen del sonido al empezar cada ronda")]
    public float volumenInicioRonda = 1f;

    [Tooltip("Sonido que se reproduce al completar una ronda")]
    public AudioClip sonidoRondaCompletada;

    [Range(0f, 1f)]
    [Tooltip("Volumen del sonido al completar ronda")]
    public float volumenRondaCompletada = 1f;

    [Header("Eventos")]
    public UnityEvent alEmpezarRonda;
    public UnityEvent alCompletarTodasLasRondas;

    [Header("Transición a plataformas")]
    [Tooltip("Al superar esta ronda se corta el bucle y se lanza el evento de abajo (0 = desactivado)")]
    public int rondaTransicion = 5;
    public UnityEvent alCompletarRondaTransicion;

    public int RondaActual { get; private set; } = 0;
    public bool Terminado { get; private set; } = false;

    private int totalARonda;
    private int muertosRonda;
    private string mensajeActual = "";
    private bool esTituloRonda = false;
    private GUIStyle estilo;
    private AudioSource audioSource;

    private List<GrupoEnemigos> pendientes = new List<GrupoEnemigos>();
    private bool[] huecoOcupado;
    private int[] ordenHuecos;
    private float proximoSpawn;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        StartCoroutine(BucleRondas());
    }

    IEnumerator BucleRondas()
    {
        yield return new WaitForSeconds(esperaInicial);

        for (int i = 0; i < rondas.Length; i++)
        {
            RondaActual = i + 1;
            Ronda ronda = rondas[i];

            if (ronda.sonidoInicio != null && audioSource != null)
                audioSource.PlayOneShot(ronda.sonidoInicio, volumenInicioRonda);

            string nombre = string.IsNullOrEmpty(ronda.nombre) ? "Ronda" : ronda.nombre;
            mensajeActual = nombre.Contains((i + 1).ToString()) ? nombre : nombre + " " + (i + 1);
            esTituloRonda = true;
            alEmpezarRonda?.Invoke();

            yield return new WaitForSeconds(1.5f);
            mensajeActual = "";
            esTituloRonda = false;

            PrepararRonda(ronda);

            Coroutine spawner = StartCoroutine(SpawnContinuo());

            while (muertosRonda < totalARonda)
                yield return null;

            StopCoroutine(spawner);

            if (sonidoRondaCompletada != null && audioSource != null)
                audioSource.PlayOneShot(sonidoRondaCompletada, volumenRondaCompletada);

            // Ronda de transición: pasamos al modo plataformas en vez de seguir con más rondas
            if (rondaTransicion > 0 && RondaActual == rondaTransicion)
            {
                mensajeActual = "¡Ronda superada!";
                esTituloRonda = false;
                yield return new WaitForSeconds(pausaEntreRondas);
                mensajeActual = "";
                Terminado = true;
                alCompletarRondaTransicion?.Invoke();
                yield break;
            }

            if (i < rondas.Length - 1)
            {
                mensajeActual = "¡Ronda superada!";
                esTituloRonda = false;
                yield return new WaitForSeconds(pausaEntreRondas);
                mensajeActual = "";
            }
        }

        Terminado = true;
        mensajeActual = textoFinal;
        esTituloRonda = false;
        alCompletarTodasLasRondas?.Invoke();
    }

    void PrepararRonda(Ronda ronda)
    {
        pendientes.Clear();
        totalARonda = 0;
        muertosRonda = 0;

        foreach (GrupoEnemigos g in ronda.grupos)
        {
            if (g.prefab == null) continue;
            for (int n = 0; n < g.cantidad; n++)
                pendientes.Add(g);
            totalARonda += g.cantidad;
        }

        int total = Mathf.Max(1, maxEnemigosEnPantalla);
        huecoOcupado = new bool[total];
        ordenHuecos = new int[total];
        int arriba = total - 1, abajo = 0;
        for (int k = 0; k < total; k++)
            ordenHuecos[k] = (k % 2 == 0) ? arriba-- : abajo++;

        proximoSpawn = Time.time;
    }

    IEnumerator SpawnContinuo()
    {
        while (pendientes.Count > 0)
        {
            if (Time.time >= proximoSpawn)
            {
                int hueco = BuscarHuecoLibre();
                if (hueco >= 0)
                {
                    GrupoEnemigos g = pendientes[0];
                    pendientes.RemoveAt(0);
                    CrearEnemigo(g, hueco);
                    proximoSpawn = Time.time + retrasoEntreEnemigos;
                }
            }
            yield return null;
        }
    }

    int BuscarHuecoLibre()
    {
        for (int k = 0; k < ordenHuecos.Length; k++)
        {
            int h = ordenHuecos[k];
            if (!huecoOcupado[h]) return h;
        }
        return -1;
    }

    void CrearEnemigo(GrupoEnemigos grupo, int hueco)
    {
        huecoOcupado[hueco] = true;

        Vector3 destino = grupo.irAMitadPantalla ? PosicionMitad(hueco) : PosicionHueco(hueco);
        Vector3 inicio = PosicionFuera(destino);

        GameObject e = Instantiate(grupo.prefab, inicio, Quaternion.identity);

        // Aseguramos que el Rigidbody2D sea Kinematic para que la gravedad no los tire hacia abajo
        Rigidbody2D rb = e.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
        }

        EnemigoRonda marca = e.AddComponent<EnemigoRonda>();
        marca.gestor = this;
        marca.grupo = grupo;
        marca.hueco = hueco;

        // Comprobación específica para Enemigo2
        Enemigo2 enemigo2 = e.GetComponent<Enemigo2>();
        if (grupo.irAMitadPantalla && enemigo2 != null)
        {
            enemigo2.ConfigurarEntrada(destino, velocidadEntrada);
        }
        else
        {
            // Para el pulpo (EnemigoSubeBaja) o enemigos normales
            EnemigoEntrada entrada = e.AddComponent<EnemigoEntrada>();
            entrada.destino = destino;
            entrada.velocidad = velocidadEntrada;
            entrada.amplitudBalanceo = 0f;
            entrada.frecuenciaBalanceo = frecuenciaBalanceo;
            entrada.cederControlAlLlegar = true;

            foreach (MonoBehaviour mb in e.GetComponents<MonoBehaviour>())
            {
                if (mb is EnemigoRonda || mb is EnemigoEntrada || mb is EnemigoDisparador) continue;
                if (mb.enabled)
                {
                    mb.enabled = false;
                    entrada.pausados.Add(mb);
                }
            }
        }

        // Si es un enemigo simple que requiere disparo automático
        if (disparoAutomatico && proyectilPrefab != null)
        {
            if (e.GetComponent<Enemigo2>() == null && e.GetComponent<EnemigoSubeBaja>() == null)
            {
                EnemigoDisparador d = e.GetComponent<EnemigoDisparador>();
                if (d == null) d = e.AddComponent<EnemigoDisparador>();
                d.proyectil = proyectilPrefab;
                d.velocidad = velocidadProyectil;
                d.cadencia = cadenciaDisparo;
                d.retrasoInicial = retrasoPrimerDisparo;
                d.apuntarAlJugador = apuntarAlJugador;
                d.direccion = Vector2.left;
                d.activo = false;
            }
        }
    }

    public void LiberarHueco(int hueco)
    {
        if (huecoOcupado != null && hueco >= 0 && hueco < huecoOcupado.Length)
            huecoOcupado[hueco] = false;
    }

    public void EnemigoMatado()
    {
        if (Terminado) return;
        muertosRonda = Mathf.Min(muertosRonda + 1, totalARonda);
        proximoSpawn = Mathf.Max(proximoSpawn, Time.time + tiempoReposicion);
    }

    void LimitesCamara(out float izq, out float der, out float abajo, out float arriba)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            izq = -8f; der = 8f; abajo = -3f; arriba = 3f;
            return;
        }
        float mitadAlto = cam.orthographicSize;
        float mitadAncho = mitadAlto * cam.aspect;
        Vector3 c = cam.transform.position;
        izq = c.x - mitadAncho;
        der = c.x + mitadAncho;
        abajo = c.y - mitadAlto;
        arriba = c.y + mitadAlto;
    }

    Vector3 PosicionHueco(int hueco)
    {
        LimitesCamara(out float izq, out float der, out float abajo, out float arriba);

        int total = Mathf.Max(1, huecoOcupado.Length);
        float t = total == 1 ? 0.5f : (float)hueco / (total - 1);
        float y = Mathf.Lerp(abajo + margenVertical, arriba - margenVertical, t);
        float x = der - margenDerecha - (hueco % 2 == 0 ? 0f : zigzagX);
        return new Vector3(x, y, 0f);
    }

    Vector3 PosicionMitad(int hueco)
    {
        LimitesCamara(out float izq, out float der, out float abajo, out float arriba);
        Vector3 p = PosicionHueco(hueco);
        p.x = (izq + der) * 0.5f;
        return p;
    }

    Vector3 PosicionFuera(Vector3 destino)
    {
        LimitesCamara(out float izq, out float der, out float abajo, out float arriba);
        return new Vector3(der + distanciaFuera, destino.y, 0f);
    }

    void OnGUI()
    {
        if (!mostrarMensajes) return;

        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label);
            estilo.alignment = TextAnchor.MiddleCenter;
            estilo.fontStyle = FontStyle.Bold;
        }

        if (fuenteMensajes != null && estilo.font != fuenteMensajes)
            estilo.font = fuenteMensajes;

        int sizeCentral = Mathf.Max(8, Mathf.RoundToInt(Screen.height * 0.08f * tamanoMensajeCentral));
        int sizeEsquina = Mathf.Max(8, Mathf.RoundToInt(Screen.height * 0.035f * tamanoContadorEsquina));

        if (RondaActual > 0 && !Terminado)
        {
            var esquina = new GUIStyle(estilo)
            {
                fontSize = sizeEsquina,
                alignment = TextAnchor.UpperRight
            };
            esquina.normal.textColor = colorMensaje;
            int restantes = Mathf.Max(0, totalARonda - muertosRonda);
            GUI.Label(new Rect(0, 10, Screen.width - 20, sizeEsquina * 2f),
                "Ronda " + RondaActual + "/" + rondas.Length + "  -  Enemigos: " + restantes, esquina);
        }

        if (!string.IsNullOrEmpty(mensajeActual))
        {
            estilo.fontSize = sizeCentral;
            estilo.normal.textColor = Color.black;
            GUI.Label(new Rect(3, 3, Screen.width, Screen.height), mensajeActual, estilo);

            estilo.normal.textColor = esTituloRonda ? colorTitulo : colorMensaje;
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), mensajeActual, estilo);
        }
    }
}