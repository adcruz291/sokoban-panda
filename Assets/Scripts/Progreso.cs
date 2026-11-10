using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Lo que se guarda entre partidas (PlayerPrefs): tesoros encontrados por nivel y personaje elegido.
public static class Progreso
{
    static string Clave(string nivel) => "tesoros:" + nivel;

    public static HashSet<string> Encontrados(string nivel) =>
        new(PlayerPrefs.GetString(Clave(nivel), "").Split(';').Where(s => s != ""));

    // Devuelve true si es un tesoro nuevo.
    public static bool Registrar(string nivel, (int x, int y) celda)
    {
        var encontrados = Encontrados(nivel);
        if (!encontrados.Add($"{celda.x}_{celda.y}")) return false;
        PlayerPrefs.SetString(Clave(nivel), string.Join(";", encontrados));
        PlayerPrefs.Save();
        return true;
    }

    public static int TotalTesoros() => Niveles.DeIslas.Sum(n => Encontrados(n.Nombre).Count);

    public static int Personaje
    {
        get // una skin bloqueada (o que ya no existe) vuelve al panda
        {
            int i = PlayerPrefs.GetInt("personaje", 0);
            return i >= 0 && i < Panda.Skins.Length && Panda.Skins[i].Tesoros <= TotalTesoros() ? i : 0;
        }
        set
        {
            PlayerPrefs.SetInt("personaje", value);
            PlayerPrefs.Save();
        }
    }
}
