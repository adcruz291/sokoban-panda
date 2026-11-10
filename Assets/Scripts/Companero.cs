using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// El compañero: sigue al jugador por el NavMesh (camina cerca, corre si se aleja y, si se queda sin camino, lo
// alcanza de un saltito) y camina a donde se le ordena. Qué hace al llegar lo deciden las reglas (JuegoConcepto).
[RequireComponent(typeof(NavMeshAgent))]
public class Companero : MonoBehaviour
{
    const float Cerca = 1.6f, Lejos = 5f;
    public Transform Lider;
    public bool Ocupado;   // cumpliendo una orden: no sigue
    public bool Esperando; // "ir aquí": se queda hasta nueva orden
    public bool Llego;     // resultado del último Ir
    NavMeshAgent agente;
    float sinCamino;

    void Awake() => agente = GetComponent<NavMeshAgent>();

    void Update()
    {
        if (Ocupado || Esperando || !Lider || !agente.enabled || !agente.isOnNavMesh) return;
        float d = Vector3.Distance(Plano(transform.position), Plano(Lider.position));
        agente.speed = d > Lejos ? 5.5f : 3.5f;
        if (d > Cerca) agente.SetDestination(Lider.position);
        else if (agente.hasPath) agente.ResetPath();
        bool atorado = d > Cerca && !agente.pathPending && agente.pathStatus != NavMeshPathStatus.PathComplete;
        sinCamino = atorado ? sinCamino + Time.deltaTime : 0f;
        if (sinCamino > 1.5f) Alcanzar();
    }

    // Aparece detrás del jugador (cuando el jugador sube a donde él no puede caminar).
    public void Alcanzar()
    {
        sinCamino = 0f;
        if (!NavMesh.SamplePosition(Lider.position - Lider.forward, out var punto, 2f, NavMesh.AllAreas)) return;
        agente.Warp(punto.position);
        GetComponent<Panda>().Saltito();
    }

    // Camina hasta "destino"; Llego dice si lo logró (sin camino o tras 15 s, no).
    public IEnumerator Ir(Vector3 destino)
    {
        Ocupado = true;
        Llego = false;
        agente.speed = 4.5f;
        if (!agente.isOnNavMesh || !agente.SetDestination(destino)) yield break;
        while (agente.pathPending) yield return null;
        if (agente.pathStatus != NavMeshPathStatus.PathComplete) yield break;
        for (float t = 0; t < 15f && (agente.pathPending || agente.remainingDistance > 0.12f); t += Time.deltaTime) yield return null;
        Llego = agente.remainingDistance <= 0.12f;
        agente.ResetPath();
    }

    public void Mirar(Vector3 punto)
    {
        var hacia = Plano(punto - transform.position);
        if (hacia.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(hacia);
    }

    // Para moverlo a mano (empujar, subir): sin agente; al reactivarlo vuelve a pegarse al NavMesh.
    public void Pausar(bool pausa) => agente.enabled = !pausa;

    static Vector3 Plano(Vector3 v) => new(v.x, 0, v.z);
}
