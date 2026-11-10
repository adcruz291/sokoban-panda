using System;
using System.Collections.Generic;
using UnityEngine;

// Efectos de sonido sintetizados por código (ondas + envolventes + ruido filtrado): sin archivos de audio.
// Un clip por efecto, creado la primera vez que suena; una sola AudioSource que sobrevive a los cambios de escena.
public static class Sonidos
{
    const int Frecuencia = 44100;
    const float Volumen = 0.5f;
    static AudioSource fuente;
    static readonly Dictionary<string, AudioClip> clips = new();

    // "Plink" ascendente al recoger; cada material con su tono, el tesoro con un brillito extra.
    public static void Recoger(Objeto o)
    {
        float f = o switch
        {
            Objeto.Madera => 660f, Objeto.Piedra => 587f, Objeto.Cuerda => 740f, Objeto.Hierro => 880f, Objeto.Llave => 988f, _ => 1047f,
        };
        bool tesoro = o == Objeto.Tesoro;
        Tocar("recoger" + o, tesoro ? 0.6f : 0.35f, t =>
        {
            float nota = t < 0.08f ? f : t < 0.2f || !tesoro ? f * 1.5f : f * 2f;
            return (Seno(nota, t) * 0.7f + Seno(nota * 2, t) * 0.2f) * Envolvente(t, 0.005f, 9f);
        });
    }

    // Golpe de herramienta: madera = "toc" grave; piedra = "clac" más agudo y con más ruido.
    public static void Golpe(bool madera) => Tocar(madera ? "golpeMadera" : "golpePiedra", 0.2f, t =>
        (Seno(madera ? 170f : 380f, t) * 0.6f + Ruido(t, madera ? 0.25f : 0.5f)) * Envolvente(t, 0.002f, madera ? 28f : 35f));

    // Arpegio mayor (do-mi-sol-do) al craftear.
    public static void Craftear() => Tocar("craftear", 0.7f, t =>
    {
        float[] notas = { 523f, 659f, 784f, 1047f };
        int i = Mathf.Min((int)(t / 0.09f), notas.Length - 1);
        return Seno(notas[i], t) * 0.6f * Envolvente(t - i * 0.09f, 0.005f, 6f);
    });

    // Tres tablones que se asientan.
    public static void Puente() => Tocar("puente", 0.6f, t =>
    {
        float local = t % 0.18f;
        return (Seno(230f, local) * 0.6f + Ruido(local, 0.3f)) * Envolvente(local, 0.002f, 30f);
    });

    // Silbido de dos notas al dar una orden al compañero.
    public static void Silbido() => Tocar("silbido", 0.4f, t =>
        Seno(t < 0.16f ? 1320f : 1760f, t) * 0.35f * Envolvente(t < 0.16f ? t : t - 0.16f, 0.02f, 9f));

    // La caja se asienta: golpe sordo.
    public static void Caja() => Tocar("caja", 0.25f, t => (Seno(105f, t) * 0.8f + Ruido(t, 0.2f)) * Envolvente(t, 0.003f, 18f));

    // La herramienta se rompe: chasquido y un "boing" que baja.
    public static void Rota() => Tocar("rota", 0.5f, t =>
        (Seno(Mathf.Lerp(640f, 180f, t * 2f), t) * 0.5f + Ruido(t, t < 0.05f ? 0.8f : 0.1f)) * Envolvente(t, 0.002f, 6f));

    // Fanfarria corta (sol-do-mi-sol-do) con acorde final.
    public static void Victoria() => Tocar("victoria", 1.8f, t =>
    {
        float[] notas = { 392f, 523f, 659f, 784f, 1047f };
        if (t < 0.6f)
        {
            int i = (int)(t / 0.12f);
            return Seno(notas[i], t) * 0.5f * Envolvente(t - i * 0.12f, 0.005f, 5f);
        }
        float s = t - 0.6f;
        return (Seno(523f, s) + Seno(659f, s) + Seno(784f, s)) * 0.22f * Envolvente(s, 0.01f, 2.2f);
    });

    static void Tocar(string nombre, float segundos, Func<float, float> onda)
    {
        if (!fuente)
        {
            var go = new GameObject("Sonidos");
            UnityEngine.Object.DontDestroyOnLoad(go);
            fuente = go.AddComponent<AudioSource>();
        }
        if (!clips.TryGetValue(nombre, out var clip) || !clip)
        {
            int n = (int)(segundos * Frecuencia);
            var datos = new float[n];
            for (int i = 0; i < n; i++) datos[i] = Mathf.Clamp(onda(i / (float)Frecuencia), -1f, 1f);
            clip = clips[nombre] = AudioClip.Create(nombre, n, 1, Frecuencia, false);
            clip.SetData(datos, 0);
        }
        fuente.PlayOneShot(clip, Volumen);
    }

    static float Seno(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
    static float Envolvente(float t, float ataque, float caida) => t < 0 ? 0 : t < ataque ? t / ataque : Mathf.Exp(-(t - ataque) * caida);

    // Ruido "suave": hash por muestra pasado por una media de 4 muestras (filtra lo más agudo).
    static float Ruido(float t, float cantidad)
    {
        int i = (int)(t * Frecuencia);
        float suma = 0;
        for (int k = 0; k < 4; k++) suma += Mathf.Repeat(Mathf.Sin((i - k) * 12.9898f) * 43758.5453f, 1f) * 2f - 1f;
        return suma / 4f * cantidad;
    }
}
