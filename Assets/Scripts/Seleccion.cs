// Lo que eligió el jugador en el menú de inicio (sobrevive a la carga de escena por ser estático).
public static class Seleccion
{
    public const string EscenaMenu = "Menu", EscenaConcepto = "Concepto", EscenaClasicos = "Sokoban";
    public static int NivelClasico;
    public static int NivelIslas; // índice en Niveles.DeIslas (0 = concepto)
}
