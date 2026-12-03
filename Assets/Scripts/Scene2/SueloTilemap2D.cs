using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class SueloTilemap2D : MonoBehaviour
{
    [Header("Configuracion")]
    public bool generarColisionesAlIniciar = true;

    [Tooltip("Tilemaps que NO deben ser solidos (fondos, decoracion...).")]
    public Tilemap[] tilemapsExcluidos;

    [Header("Ajuste")]
    [Tooltip("Ajusta el collider respecto al dibujo (en unidades). Ej: X = 1 lo mueve un bloque a la derecha.")]
    public Vector2 ajusteManual = Vector2.zero;

    [Tooltip("Si esta activado, el collider usa el tamano real del sprite de cada bloque.")]
    public bool usarTamanoDelSprite = true;

    private const string NOMBRE_CONTENEDOR = "COLISIONES_SOLIDAS";

    private void Awake()
    {
        foreach (Tilemap tm in ObtenerTilemaps())
        {
            // Desactivar colliders antiguos para evitar duplicados
            TilemapCollider2D antiguo = tm.GetComponent<TilemapCollider2D>();
            if (antiguo != null)
                antiguo.enabled = false;

            CompositeCollider2D comp = tm.GetComponent<CompositeCollider2D>();
            if (comp != null)
                comp.enabled = false;
        }
    }

    private void Start()
    {
        if (generarColisionesAlIniciar)
            ReconstruirColisiones();
    }

    private List<Tilemap> ObtenerTilemaps()
    {
        var lista = new List<Tilemap>();

        foreach (Tilemap tm in GetComponentsInChildren<Tilemap>(true))
        {
            if (tilemapsExcluidos != null && System.Array.IndexOf(tilemapsExcluidos, tm) >= 0)
                continue;

            // Los Tilemaps con Pinchos2D conservan su propio collider (no se convierten en suelo)
            if (tm.GetComponent<Pinchos2D>() != null)
                continue;

            lista.Add(tm);
        }

        return lista;
    }

    [ContextMenu("Reconstruir colisiones solidas")]
    public void ReconstruirColisiones()
    {
        int total = 0;

        foreach (Tilemap tm in ObtenerTilemaps())
            total += ConstruirColisionesDe(tm);

        Debug.Log("SueloTilemap2D: se han creado " + total + " bloques solidos en total.");
    }

    private int ConstruirColisionesDe(Tilemap tm)
    {
        // Borrar contenedor anterior
        Transform anterior = tm.transform.Find(NOMBRE_CONTENEDOR);
        if (anterior != null)
        {
            anterior.gameObject.SetActive(false);

            if (Application.isPlaying)
                Destroy(anterior.gameObject);
            else
                DestroyImmediate(anterior.gameObject);
        }

        GameObject contenedor = new GameObject(NOMBRE_CONTENEDOR);
        contenedor.layer = tm.gameObject.layer;
        contenedor.transform.SetParent(tm.transform, false);
        contenedor.transform.localPosition = Vector3.zero;
        contenedor.transform.localRotation = Quaternion.identity;
        contenedor.transform.localScale = Vector3.one;

        // Rigidbody estatico + Composite: fusiona todos los bloques en un solo collider continuo
        Rigidbody2D rb = contenedor.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        CompositeCollider2D composite = contenedor.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        composite.generationType = CompositeCollider2D.GenerationType.Synchronous;

        Vector3 tamanoCasilla = tm.cellSize;
        Vector3 anclaje = Vector3.Scale(tm.tileAnchor, tamanoCasilla);
        int total = 0;

        foreach (Vector3Int posicion in tm.cellBounds.allPositionsWithin)
        {
            if (!tm.HasTile(posicion))
                continue;

            // Posicion donde Unity dibuja el pivote del sprite de este bloque
            Vector3 origen = tm.CellToLocal(posicion) + anclaje;

            Vector2 centro;
            Vector2 tamano = new Vector2(tamanoCasilla.x, tamanoCasilla.y);

            Sprite sprite = tm.GetSprite(posicion);

            if (sprite != null)
            {
                // Centro real del dibujo (tiene en cuenta el pivote del sprite)
                Matrix4x4 matriz = tm.GetTransformMatrix(posicion);
                Vector3 centroSprite = matriz.MultiplyPoint3x4(sprite.bounds.center);
                centro = origen + centroSprite;

                if (usarTamanoDelSprite)
                    tamano = new Vector2(sprite.bounds.size.x, sprite.bounds.size.y);
            }
            else
            {
                centro = tm.GetCellCenterLocal(posicion);
            }

            centro += ajusteManual;

            GameObject bloque = new GameObject("Bloque_" + posicion.x + "_" + posicion.y);
            bloque.layer = tm.gameObject.layer;
            bloque.transform.SetParent(contenedor.transform, false);
            bloque.transform.localPosition = centro;

            BoxCollider2D caja = bloque.AddComponent<BoxCollider2D>();
            caja.size = tamano;
            caja.offset = Vector2.zero;
            caja.isTrigger = false;
            caja.compositeOperation = Collider2D.CompositeOperation.Merge;

            total++;
        }

        composite.GenerateGeometry();
        return total;
    }
}