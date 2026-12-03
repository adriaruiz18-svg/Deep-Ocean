using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Poner en el Tilemap de pinchos (el que tiene el Tilemap Collider 2D).
/// Si el jugador (MovimientoPez2D) toca los pinchos, muere al instante
/// y reaparece en el punto de spawn.
/// </summary>
[DisallowMultipleComponent]
public class Pinchos2D : MonoBehaviour
{
    [Header("Reaparicion")]
    [Tooltip("Arrastra aqui un objeto vacio colocado donde quieres que reaparezca el jugador.")]
    public Transform puntoSpawn;

    [Tooltip("Si no hay punto de spawn, reaparece donde empezo el nivel.")]
    public bool usarPosicionInicialSiNoHaySpawn = true;

    [Tooltip("En vez de teletransportar, recarga toda la escena al morir.")]
    public bool recargarEscena = false;

    [Header("Sonido (opcional)")]
    public AudioClip sonidoMuerte;
    [Range(0f, 1f)] public float volumenMuerte = 1f;

    private MovimientoPez2D jugador;
    private Rigidbody2D rbJugador;
    private Collider2D colJugador;
    private Collider2D[] collidersPinchos;
    private Vector3 posicionInicial;
    private bool inicialGuardada;
    private float ultimaMuerte = -999f;

    private const float TIEMPO_ENTRE_MUERTES = 0.2f;

    void Start()
    {
        collidersPinchos = GetComponents<Collider2D>();
        BuscarJugador();
    }

    void BuscarJugador()
    {
        if (jugador == null)
            jugador = FindFirstObjectByType<MovimientoPez2D>();

        if (jugador == null)
            return;

        AsignarJugador(jugador);
    }

    void AsignarJugador(MovimientoPez2D pez)
    {
        jugador = pez;
        rbJugador = pez.GetComponent<Rigidbody2D>();
        colJugador = pez.GetComponent<Collider2D>();

        if (!inicialGuardada)
        {
            posicionInicial = pez.transform.position;
            inicialGuardada = true;
        }
    }

    // Comprobacion directa cada paso de fisica: funciona aunque el collider sea
    // solido, trigger o este fusionado con un CompositeCollider2D
    void FixedUpdate()
    {
        if (jugador == null || colJugador == null)
        {
            BuscarJugador();

            if (colJugador == null)
                return;
        }

        if (collidersPinchos == null)
            return;

        for (int i = 0; i < collidersPinchos.Length; i++)
        {
            Collider2D c = collidersPinchos[i];

            if (c != null && c.enabled && c.IsTouching(colJugador))
            {
                Morir();
                return;
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TocarPinchos(collision.collider);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TocarPinchos(other);
    }

    void TocarPinchos(Collider2D otro)
    {
        if (otro == null)
            return;

        MovimientoPez2D pez = otro.GetComponentInParent<MovimientoPez2D>();

        if (pez == null)
            return;

        AsignarJugador(pez);
        Morir();
    }

    void Morir()
    {
        // Evita que se dispare dos veces seguidas en el mismo instante
        if (Time.time < ultimaMuerte + TIEMPO_ENTRE_MUERTES)
            return;

        ultimaMuerte = Time.time;

        if (sonidoMuerte != null && jugador != null)
            AudioSource.PlayClipAtPoint(sonidoMuerte, jugador.transform.position, volumenMuerte);

        if (recargarEscena)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        Reaparecer();
    }

    void Reaparecer()
    {
        if (jugador == null)
            return;

        Vector3 destino;

        if (puntoSpawn != null)
        {
            destino = puntoSpawn.position;
        }
        else if (usarPosicionInicialSiNoHaySpawn && inicialGuardada)
        {
            destino = posicionInicial;
        }
        else
        {
            Debug.LogWarning("Pinchos2D: no hay punto de spawn asignado.");
            return;
        }

        destino.z = jugador.transform.position.z;

        if (rbJugador != null)
        {
            rbJugador.linearVelocity = Vector2.zero;
            rbJugador.angularVelocity = 0f;
            rbJugador.position = new Vector2(destino.x, destino.y);
        }

        jugador.transform.position = destino;
        Physics2D.SyncTransforms();
    }

    void OnDrawGizmosSelected()
    {
        if (puntoSpawn == null)
            return;

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(puntoSpawn.position, 0.5f);
        Gizmos.DrawLine(puntoSpawn.position + Vector3.left * 0.5f, puntoSpawn.position + Vector3.right * 0.5f);
        Gizmos.DrawLine(puntoSpawn.position + Vector3.down * 0.5f, puntoSpawn.position + Vector3.up * 0.5f);
    }
}