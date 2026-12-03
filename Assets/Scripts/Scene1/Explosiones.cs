using UnityEngine;

/// <summary>
/// Explosión de partículas compartida por todos los enemigos.
/// Antes cada enemigo tenía su copia del código y creaba un Material nuevo (con Shader.Find)
/// en cada muerte, sin destruirlo nunca: fuga de memoria y tirón en cada explosión.
/// Ahora el material se crea una sola vez.
/// </summary>
public static class Explosiones
{
    private static Material materialParticulas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        materialParticulas = null;
    }

    /// <summary>
    /// Lanza el trigger "Explosion" del Animator. Devuelve true si se pudo reproducir.
    /// Si el Animator no existe o no tiene ese parámetro, devuelve false (sin spam de avisos de Unity).
    /// </summary>
    public static bool ReproducirAnimacion(Animator anim, string trigger = "Explosion")
    {
        if (anim == null || anim.runtimeAnimatorController == null) return false;

        bool existe = false;
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == trigger && p.type == AnimatorControllerParameterType.Trigger) { existe = true; break; }
        }

        if (!existe)
        {
            Debug.LogWarning("Explosiones: el Animator de '" + anim.gameObject.name +
                             "' no tiene un parámetro Trigger llamado '" + trigger + "'.");
            return false;
        }

        anim.ResetTrigger(trigger);
        anim.SetTrigger(trigger);
        return true;
    }

    /// <summary>
    /// Duración del clip de explosión del Animator (busca un clip cuyo nombre contenga "explos").
    /// Así el enemigo desaparece justo cuando termina la animación y no se corta ni se queda de más.
    /// </summary>
    public static float DuracionAnimacion(Animator anim, float porDefecto)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return porDefecto;

        foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name.ToLowerInvariant().Contains("explos"))
                return clip.length / Mathf.Max(0.01f, Mathf.Abs(anim.speed)) + 0.05f;
        }
        return porDefecto;
    }

    public static void Crear(Vector3 posicion, GameObject prefab = null)
    {
        if (prefab != null)
        {
            GameObject e = Object.Instantiate(prefab, posicion, Quaternion.identity);
            Object.Destroy(e, 3f);
            return;
        }

        GameObject go = new GameObject("Explosion");
        go.transform.position = posicion;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 0.7f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.yellow, new Color(1f, 0.3f, 0f));
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBurst(0, new ParticleSystem.Burst(0f, 50));

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        if (materialParticulas == null)
            materialParticulas = new Material(Shader.Find("Sprites/Default"));
        rend.sharedMaterial = materialParticulas;
        rend.sortingOrder = 20;

        ps.Play();
        Object.Destroy(go, 2f);
    }
}