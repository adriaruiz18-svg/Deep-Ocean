using UnityEngine;

/// <summary>
/// Convierte un objeto de la escena en una plataforma solida.
/// Añadir al objeto que contiene el SpriteRenderer de la plataforma.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Plataforma2D : MonoBehaviour
{
    [Tooltip("Si esta activado, el collider se ajusta al tamaño del sprite al iniciar.")]
    public bool ajustarColliderAlSprite = true;

    private void Reset()
    {
        ConfigurarCollider();
    }

    private void Awake()
    {
        ConfigurarCollider();

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Static;
        rb.simulated = true;
    }

    private void ConfigurarCollider()
    {
        BoxCollider2D caja = GetComponent<BoxCollider2D>();
        if (caja == null)
            caja = gameObject.AddComponent<BoxCollider2D>();

        caja.enabled = true;
        caja.isTrigger = false;

        if (!ajustarColliderAlSprite)
            return;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null || sr.sprite == null)
            return;

        caja.size = sr.sprite.bounds.size;
        caja.offset = sr.sprite.bounds.center;
    }
}
