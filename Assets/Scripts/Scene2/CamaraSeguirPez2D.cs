using UnityEngine;

public class CamaraSeguirPez2D : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform objetivo;

    [Header("Seguimiento")]
    public Vector3 desplazamiento = new Vector3(0f, 1f, -10f);
    public float suavizado = 5f;

    [Header("Zoom")]
    [Tooltip("Mas grande = la camara se ve mas lejos.")]
    public float tamanoCamara = 7f;

    [Header("Limites (opcional)")]
    public bool usarLimites = false;
    public float limiteIzquierdo = -50f;
    public float limiteDerecho = 50f;
    public float limiteInferior = -50f;
    public float limiteSuperior = 50f;

    void Start()
    {
        Camera cam = GetComponent<Camera>();
        if (cam != null && cam.orthographic)
            cam.orthographicSize = tamanoCamara;

        // Si no se asigna el objetivo, lo busca automaticamente
        if (objetivo == null)
        {
            MovimientoPez2D pez = FindFirstObjectByType<MovimientoPez2D>();
            if (pez != null)
                objetivo = pez.transform;
        }
    }

    void LateUpdate()
    {
        if (objetivo == null)
            return;

        Vector3 posicionDeseada = objetivo.position + desplazamiento;

        if (usarLimites)
        {
            posicionDeseada.x = Mathf.Clamp(posicionDeseada.x, limiteIzquierdo, limiteDerecho);
            posicionDeseada.y = Mathf.Clamp(posicionDeseada.y, limiteInferior, limiteSuperior);
        }

        transform.position = Vector3.Lerp(
            transform.position,
            posicionDeseada,
            suavizado * Time.deltaTime
        );
    }
}