using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ZonaLenta : MonoBehaviour
{
    [Tooltip("1 = velocidad normal, 0.4 = va al 40% de velocidad")]
    [Range(0.05f, 1f)]
    public float multiplicadorVelocidad = 0.4f;

    void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        ControladorPez pez = other.GetComponentInParent<ControladorPez>();
        if (pez != null)
            pez.EntrarZonaLenta(multiplicadorVelocidad);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        ControladorPez pez = other.GetComponentInParent<ControladorPez>();
        if (pez != null)
            pez.SalirZonaLenta(multiplicadorVelocidad);
    }
}