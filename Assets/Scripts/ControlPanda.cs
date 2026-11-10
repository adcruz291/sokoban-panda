using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento libre con WASD/flechas. Caminar contra una caja la empuja; Shift + retroceder la jala;
// Espacio salta a la caja de enfrente; E (mantener) usa lo que está en la mano sobre la celda de enfrente: golpea en
// ciclo lo que se rompe y mientras golpea no camina; 1-9 eligen casilla de la barra. Las reglas las decide el Tablero.
[RequireComponent(typeof(CharacterController))]
public class ControlPanda : MonoBehaviour
{
    const float Velocidad = 3.5f, Gravedad = 25f, EsperaEmpuje = 0.2f;
    public JuegoConcepto Juego;
    CharacterController cc;
    float vy, contraCaja;
    (int x, int y) mirada = (0, 1);

    public (int x, int y) Mirada => mirada;

    void Awake() => cc = GetComponent<CharacterController>();

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || !cc.enabled || Juego.Ocupado) return;
        for (int i = 0; i < 9; i++)
            if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame) Juego.Elegir(i);
        if (k.eKey.isPressed && Juego.Accion(mirada, k.eKey.wasPressedThisFrame)) return; // golpeando: no camina
        if (Juego.EnMenu) return; // con el crafteo abierto, las flechas son del menú
        float Eje(bool mas, bool menos) => (mas ? 1 : 0) - (menos ? 1 : 0);
        var mov = new Vector3(Eje(k.dKey.isPressed || k.rightArrowKey.isPressed, k.aKey.isPressed || k.leftArrowKey.isPressed), 0,
            Eje(k.wKey.isPressed || k.upArrowKey.isPressed, k.sKey.isPressed || k.downArrowKey.isPressed)).normalized;
        bool jalando = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;

        if (mov != Vector3.zero)
        {
            var d = Cardinal(mov);
            if (jalando && d == Tablero.Menos(mirada) && Juego.Jalar(mirada)) return;
            if (!jalando)
            {
                mirada = d;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mov), 15f * Time.deltaTime);
            }
        }
        vy = cc.isGrounded ? -2f : vy - Gravedad * Time.deltaTime;
        cc.Move(((jalando ? Vector3.zero : mov * Velocidad) + Vector3.up * vy) * Time.deltaTime);

        bool empujando = !jalando && mov != Vector3.zero && (cc.collisionFlags & CollisionFlags.Sides) != 0 && Juego.CajaEnfrente(mirada);
        contraCaja = empujando ? contraCaja + Time.deltaTime : 0f;
        if (contraCaja > EsperaEmpuje)
        {
            contraCaja = 0f;
            Juego.Empujar(mirada);
        }
        if (k.spaceKey.wasPressedThisFrame) Juego.Subir(mirada);
    }

    // Dirección de la cuadrícula del eje dominante (+z del mundo es la fila de arriba).
    public static (int x, int y) Cardinal(Vector3 v) => Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? (v.x > 0 ? 1 : -1, 0) : (0, v.z > 0 ? -1 : 1);
}
