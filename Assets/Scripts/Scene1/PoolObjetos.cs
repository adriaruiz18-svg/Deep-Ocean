using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pool de objetos sencillo: en vez de Instantiate/Destroy constantes (que generan basura y tirones),
/// los objetos se desactivan al "morir" y se reutilizan al pedir uno nuevo.
///
///   GameObject obj = PoolObjetos.Obtener(prefab, posicion, rotacion);
///   PoolObjetos.Devolver(obj);   // en vez de Destroy(obj)
///
/// Si Devolver recibe un objeto que no salió del pool, simplemente lo destruye (no rompe nada).
/// </summary>
public static class PoolObjetos
{
    private static readonly Dictionary<GameObject, Queue<GameObject>> libres = new Dictionary<GameObject, Queue<GameObject>>();
    private static readonly Dictionary<GameObject, GameObject> prefabDe = new Dictionary<GameObject, GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Iniciar()
    {
        libres.Clear();
        prefabDe.Clear();
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    // Al recargar la escena (Reintentar) los objetos del pool se destruyen: vaciamos el registro
    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;
        libres.Clear();
        prefabDe.Clear();
    }

    public static GameObject Obtener(GameObject prefab, Vector3 posicion, Quaternion rotacion)
    {
        if (prefab == null) return null;

        if (!libres.TryGetValue(prefab, out Queue<GameObject> cola))
        {
            cola = new Queue<GameObject>();
            libres[prefab] = cola;
        }

        GameObject go = null;
        while (cola.Count > 0 && go == null)
            go = cola.Dequeue(); // si alguno fue destruido, se salta

        if (go == null)
        {
            go = Object.Instantiate(prefab, posicion, rotacion);
            prefabDe[go] = prefab;
            return go;
        }

        go.transform.SetPositionAndRotation(posicion, rotacion);
        go.SetActive(true);
        return go;
    }

    public static void Devolver(GameObject go)
    {
        if (go == null) return;

        if (!prefabDe.TryGetValue(go, out GameObject prefab) || prefab == null)
        {
            Object.Destroy(go);
            return;
        }

        if (!go.activeSelf) return; // ya estaba devuelto

        go.SetActive(false);

        if (!libres.TryGetValue(prefab, out Queue<GameObject> cola))
        {
            cola = new Queue<GameObject>();
            libres[prefab] = cola;
        }
        cola.Enqueue(go);
    }
}
