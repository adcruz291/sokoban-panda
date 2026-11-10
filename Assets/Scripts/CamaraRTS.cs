using UnityEngine;
using UnityEngine.InputSystem;

// Cámara RTS: V alterna entre seguir al panda y ver todo el nivel; la rueda hace zoom.
// Las cinemáticas la enfocan temporalmente en un punto y luego la sueltan.
public class CamaraRTS : MonoBehaviour
{
    const float DistanciaSeguir = 9f;
    Transform objetivo;
    Vector3 centro;
    Vector3? foco;
    float distanciaGeneral, distanciaFoco, zoom = 1f;
    bool seguir = true;

    public bool Siguiendo => seguir;

    public void Configurar(Transform panda, Vector3 centroNivel, float tamano, float angulo = 60f)
    {
        objetivo = panda;
        centro = centroNivel;
        foco = null;
        distanciaGeneral = tamano * 1.1f + 2f;
        transform.rotation = Quaternion.Euler(angulo, 0f, 0f);
        transform.position = Destino();
    }

    public void Enfocar(Vector3 punto, float distancia)
    {
        foco = punto;
        distanciaFoco = distancia;
    }

    public void Soltar() => foco = null;

    Vector3 Destino()
    {
        if (foco is Vector3 f) return f - transform.forward * distanciaFoco;
        return (seguir && objetivo ? objetivo.position : centro) - transform.forward * ((seguir ? DistanciaSeguir : distanciaGeneral) * zoom);
    }

    void LateUpdate()
    {
        if (foco == null && Keyboard.current?.vKey.wasPressedThisFrame == true) seguir = !seguir;
        float rueda = Mouse.current?.scroll.ReadValue().y ?? 0f;
        if (foco == null && rueda != 0f) zoom = Mathf.Clamp(zoom - Mathf.Sign(rueda) * 0.1f, 0.5f, 1.6f);
        transform.position = Vector3.Lerp(transform.position, Destino(), 1f - Mathf.Exp(-6f * Time.deltaTime));
    }
}
