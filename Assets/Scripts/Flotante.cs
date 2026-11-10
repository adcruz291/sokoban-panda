using UnityEngine;

// Materiales y llave flotando y girando para distinguirlos del escenario.
public class Flotante : MonoBehaviour
{
    public float Altura = 0.55f;
    float fase;

    void Start() => fase = transform.position.x * 1.3f + transform.position.z * 0.7f;

    void Update()
    {
        var p = transform.localPosition;
        p.y = Altura + Mathf.Sin(Time.time * 2f + fase) * 0.12f;
        transform.localPosition = p;
        transform.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
    }
}
