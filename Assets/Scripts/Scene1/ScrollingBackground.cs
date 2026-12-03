
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ScrollingBackground : MonoBehaviour
{
    [Header("ESCENARIO")]
    public Transform escenarioCompleto;

    [Header("CAMARA")]
    public Camera camara;

    [Header("FONDO")]
    public Tilemap tilemapFondo;

    [Header("TERRENOS - SOLO 5")]
    public Tilemap[] tilemapsTerreno;

    [Header("MOVIMIENTO")]
    public float velocidadScroll = 4f;

    [Header("GENERACION")]
    public float margenGeneracion = 15f;
    public float distanciaEliminar = 20f;
    public int maxSegmentos = 60;
    public int generacionesPorFrame = 2;

    private class Segmento
    {
        public GameObject grupo;
    }

    private readonly List<Segmento> segmentos =
        new List<Segmento>();

    private float siguienteX;
    private bool iniciado;

    void Start()
    {
        Inicializar();
    }

    void Inicializar()
    {
        if (camara == null)
            camara = Camera.main;

        if (escenarioCompleto == null ||
            camara == null ||
            tilemapFondo == null ||
            tilemapsTerreno == null ||
            tilemapsTerreno.Length == 0)
        {
            Debug.LogError(
                "ScrollingBackground: revisa las referencias del Inspector."
            );
            return;
        }

        float bordeDerecho = float.NegativeInfinity;

        foreach (Tilemap mapa in tilemapsTerreno)
        {
            if (mapa == null)
                continue;

            if (mapa.GetUsedTilesCount() == 0)
                continue;

            Bounds b = ObtenerBounds(mapa);

            if (b.size.x > 0)
                bordeDerecho = Mathf.Max(bordeDerecho, b.max.x);
        }

        if (float.IsNegativeInfinity(bordeDerecho))
        {
            Debug.LogError("No se encontraron terrenos con casillas.");
            return;
        }

        siguienteX = bordeDerecho;
        iniciado = true;
    }

    void Update()
    {
        if (!iniciado)
            return;

        if (escenarioCompleto == null || camara == null)
            return;

        float movimiento = velocidadScroll * Time.deltaTime;

        // MOVER TODO EL GRID HACIA LA IZQUIERDA.
        escenarioCompleto.position +=
            Vector3.left * movimiento;

        // Actualizar la posición mundial del siguiente tramo.
        siguienteX -= movimiento;

        GenerarSiguientes();
        LimpiarSegmentos();
    }

    void GenerarSiguientes()
    {
        float bordeDerechoCamara =
            camara.transform.position.x +
            camara.orthographicSize * camara.aspect;

        float limite = bordeDerechoCamara + margenGeneracion;

        int creados = 0;

        while (siguienteX < limite &&
               segmentos.Count < maxSegmentos &&
               creados < generacionesPorFrame)
        {
            if (!CrearSegmento())
                break;

            creados++;
        }
    }

    bool CrearSegmento()
    {
        List<Tilemap> disponibles = new List<Tilemap>();

        foreach (Tilemap mapa in tilemapsTerreno)
        {
            if (mapa != null && mapa.GetUsedTilesCount() > 0)
                disponibles.Add(mapa);
        }

        if (disponibles.Count == 0)
            return false;

        Tilemap plantilla =
            disponibles[Random.Range(0, disponibles.Count)];

        // Crear grupo dentro del Grid.
        GameObject grupo = new GameObject("SegmentoGenerado");
        grupo.transform.SetParent(escenarioCompleto, true);

        // Copiar el terreno conservando su posición mundial.
        Tilemap terreno = Instantiate(
            plantilla,
            escenarioCompleto,
            true
        );

        terreno.gameObject.name =
            plantilla.gameObject.name + "_Copia";

        Bounds boundsTerreno = ObtenerBounds(terreno);

        if (boundsTerreno.size.x <= 0)
        {
            Destroy(terreno.gameObject);
            Destroy(grupo);
            return false;
        }

        // Colocar el terreno justo después del anterior.
        terreno.transform.position +=
            Vector3.right * (siguienteX - boundsTerreno.min.x);

        boundsTerreno = ObtenerBounds(terreno);

        // Meter el terreno en el grupo que se moverá con el Grid.
        terreno.transform.SetParent(grupo.transform, true);

        // Crear el fondo detrás de este tramo.
        CrearFondo(grupo.transform, boundsTerreno);

        segmentos.Add(new Segmento
        {
            grupo = grupo
        });

        siguienteX = boundsTerreno.max.x;

        return true;
    }

    void CrearFondo(Transform grupo, Bounds boundsTerreno)
    {
        if (tilemapFondo == null)
            return;

        Bounds boundsPlantilla = ObtenerBounds(tilemapFondo);

        float anchoFondo = boundsPlantilla.size.x;

        if (anchoFondo <= 0)
            return;

        float posicionX = boundsTerreno.min.x;

        int cantidad = Mathf.Clamp(
            Mathf.CeilToInt(boundsTerreno.size.x / anchoFondo),
            1,
            30
        );

        TilemapRenderer rendererTerreno =
            grupo.GetComponentInChildren<TilemapRenderer>();

        for (int i = 0; i < cantidad; i++)
        {
            Tilemap fondo = Instantiate(
                tilemapFondo,
                escenarioCompleto,
                true
            );

            fondo.gameObject.name = "Tilemap5_Fondo_" + i;

            Bounds b = ObtenerBounds(fondo);

            fondo.transform.position +=
                Vector3.right * (posicionX - b.min.x);

            fondo.transform.SetParent(grupo, true);

            posicionX += anchoFondo;

            TilemapRenderer rendererFondo =
                fondo.GetComponent<TilemapRenderer>();

            if (rendererFondo != null && rendererTerreno != null)
            {
                rendererFondo.sortingLayerID =
                    rendererTerreno.sortingLayerID;

                rendererFondo.sortingOrder =
                    rendererTerreno.sortingOrder - 1;
            }
        }
    }

    Bounds ObtenerBounds(Tilemap mapa)
    {
        mapa.CompressBounds();

        BoundsInt celdas = mapa.cellBounds;

        Vector3 min = mapa.CellToWorld(
            new Vector3Int(
                celdas.xMin,
                celdas.yMin,
                celdas.zMin
            )
        );

        Vector3 max = mapa.CellToWorld(
            new Vector3Int(
                celdas.xMax,
                celdas.yMax,
                celdas.zMax
            )
        );

        return new Bounds(
            (min + max) * 0.5f,
            max - min
        );
    }

    void LimpiarSegmentos()
    {
        float limiteIzquierdo =
            camara.transform.position.x -
            camara.orthographicSize * camara.aspect -
            distanciaEliminar;

        for (int i = segmentos.Count - 1; i >= 0; i--)
        {
            Segmento segmento = segmentos[i];

            if (segmento.grupo == null)
            {
                segmentos.RemoveAt(i);
                continue;
            }

            Bounds boundsGrupo = ObtenerBoundsGrupo(segmento.grupo);

            if (boundsGrupo.size.x > 0 &&
                boundsGrupo.max.x < limiteIzquierdo)
            {
                Destroy(segmento.grupo);
                segmentos.RemoveAt(i);
            }
        }
    }

    Bounds ObtenerBoundsGrupo(GameObject grupo)
    {
        Tilemap[] mapas =
            grupo.GetComponentsInChildren<Tilemap>(true);

        bool primero = true;
        Bounds total = new Bounds();

        foreach (Tilemap mapa in mapas)
        {
            Bounds b = ObtenerBounds(mapa);

            if (b.size.x <= 0)
                continue;

            if (primero)
            {
                total = b;
                primero = false;
            }
            else
            {
                total.Encapsulate(b);
            }
        }

        return primero ? new Bounds() : total;
    }
}
