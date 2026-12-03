using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lista de enemigos vivos. Cada enemigo se apunta al nacer y se borra al destruirse.
/// Así Proyectil no tiene que buscar por toda la escena (FindObjectsByType) en cada frame.
/// </summary>
public static class RegistroEnemigos
{
    public static readonly List<Enemigo> enemigos1 = new List<Enemigo>();
    public static readonly List<Enemigo2> enemigos2 = new List<Enemigo2>();
    public static readonly List<EnemigoSubeBaja> pulpos = new List<EnemigoSubeBaja>();
    public static readonly List<EnemigoRafaga> rafagas = new List<EnemigoRafaga>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        enemigos1.Clear();
        enemigos2.Clear();
        pulpos.Clear();
        rafagas.Clear();
    }
}