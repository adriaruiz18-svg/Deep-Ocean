using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Proyectil : MonoBehaviour
{
    [Header("Configuración del Proyectil")]
    public int daño = 1;
    public float tiempoDeVida = 3f;

    [Tooltip("Margen extra alrededor del enemigo para detectar el impacto")]
    public float margenImpacto = 0.1f;

    private Rigidbody2D rb;
    private bool yaImpacto;
    private float muereEn;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.isTrigger = true;
    }

    // Se ejecuta cada vez que el proyectil nace o se reutiliza desde el pool
    void OnEnable()
    {
        yaImpacto = false;
        muereEn = Time.time + tiempoDeVida;
    }

    // La velocidad es SIEMPRE la que se pide: no depende de cómo se esté moviendo quien dispara.
    public void Lanzar(Vector2 direccion, float velocidad)
    {
        yaImpacto = false;
        muereEn = Time.time + tiempoDeVida;
        rb.angularVelocity = 0f;
        rb.linearVelocity = direccion.normalized * velocidad;
    }

    // En vez de Destroy, lo devolvemos al pool para reutilizarlo
    void Retirar()
    {
        rb.linearVelocity = Vector2.zero;
        PoolObjetos.Devolver(gameObject);
    }

    // ---------- Detección 1: física (Triggers y Colisiones) ----------
    void OnTriggerEnter2D(Collider2D other)
    {
        IntentarImpactar(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        IntentarImpactar(collision.collider);
    }

    void IntentarImpactar(Collider2D other)
    {
        if (yaImpacto) return;

        Enemigo e1 = other.GetComponentInParent<Enemigo>();
        if (e1 != null) { ImpactarEnemigo1(e1); return; }

        Enemigo2 e2 = other.GetComponentInParent<Enemigo2>();
        if (e2 != null) { ImpactarEnemigo2(e2); return; }

        EnemigoSubeBaja pulpo = other.GetComponentInParent<EnemigoSubeBaja>();
        if (pulpo != null) { ImpactarPulpo(pulpo); return; }

        EnemigoRafaga rafaga = other.GetComponentInParent<EnemigoRafaga>();
        if (rafaga != null) { ImpactarRafaga(rafaga); return; }
    }

    // ---------- Detección 2: área del sprite ----------
    // Misma comprobación que antes, pero recorriendo las listas de RegistroEnemigos
    // y con los renderers cacheados: ya no busca por toda la escena ni reserva memoria cada frame.
    void Update()
    {
        if (yaImpacto) return;

        if (Time.time >= muereEn)
        {
            Retirar();
            return;
        }

        Vector2 pos = transform.position;

        var lista1 = RegistroEnemigos.enemigos1;
        for (int i = 0; i < lista1.Count; i++)
        {
            Enemigo e = lista1[i];
            if (e == null || e.EstaMuerto) continue; // un enemigo que ya explota no absorbe balas
            if (VerificarImpactoBounds(e.Renderers, pos))
            {
                ImpactarEnemigo1(e);
                return;
            }
        }

        var lista2 = RegistroEnemigos.enemigos2;
        for (int i = 0; i < lista2.Count; i++)
        {
            Enemigo2 e2 = lista2[i];
            if (e2 == null || e2.EstaMuerto) continue;
            if (VerificarImpactoBounds(e2.Renderers, pos))
            {
                ImpactarEnemigo2(e2);
                return;
            }
        }

        var listaPulpos = RegistroEnemigos.pulpos;
        for (int i = 0; i < listaPulpos.Count; i++)
        {
            EnemigoSubeBaja pulpo = listaPulpos[i];
            if (pulpo == null || pulpo.EstaMuerto) continue;
            if (VerificarImpactoBounds(pulpo.Renderers, pos))
            {
                ImpactarPulpo(pulpo);
                return;
            }
        }

        var listaRafagas = RegistroEnemigos.rafagas;
        for (int i = 0; i < listaRafagas.Count; i++)
        {
            EnemigoRafaga rafaga = listaRafagas[i];
            if (rafaga == null || rafaga.EstaMuerto) continue;
            if (VerificarImpactoBounds(rafaga.Renderers, pos))
            {
                ImpactarRafaga(rafaga);
                return;
            }
        }
    }

    bool VerificarImpactoBounds(Renderer[] renders, Vector2 pos)
    {
        if (renders == null || renders.Length == 0) return false;

        bool hayBounds = false;
        Bounds b = default;
        for (int i = 0; i < renders.Length; i++)
        {
            Renderer r = renders[i];
            if (r == null) continue;

            if (!hayBounds) { b = r.bounds; hayBounds = true; }
            else b.Encapsulate(r.bounds);
        }
        if (!hayBounds) return false;

        b.Expand(margenImpacto * 2f);

        return (pos.x >= b.min.x && pos.x <= b.max.x &&
                pos.y >= b.min.y && pos.y <= b.max.y);
    }

    void ImpactarEnemigo1(Enemigo enemigo)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        enemigo.RecibirDaño(daño);
        Retirar();
    }

    void ImpactarEnemigo2(Enemigo2 enemigo)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        enemigo.RecibirDaño(daño);
        Retirar();
    }

    void ImpactarPulpo(EnemigoSubeBaja pulpo)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        pulpo.RecibirDaño(daño);
        Retirar();
    }

    void ImpactarRafaga(EnemigoRafaga enemigo)
    {
        if (yaImpacto) return;
        yaImpacto = true;

        enemigo.RecibirDaño(daño);
        Retirar();
    }
}