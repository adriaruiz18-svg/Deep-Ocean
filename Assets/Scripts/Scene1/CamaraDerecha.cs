using UnityEngine;

public class CamaraDerecha : MonoBehaviour
{
    public float velocidad = 5f;
    public Transform personaje;

    void LateUpdate()
    {
        float movimientoX = velocidad * Time.deltaTime;

        transform.position += new Vector3(movimientoX, 0f, 0f);

        if (personaje != null)
        {
            personaje.position += new Vector3(movimientoX, 0f, 0f);
        }
    }
}