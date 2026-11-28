// BalaEnemiga.cs
// Disparo de los Cazadores: cae en linea recta y hace daño a la nave si la toca.
using UnityEngine;

public class BalaEnemiga : MonoBehaviour
{
    public float velocidad = 7f;
    bool usada;

    void Update()
    {
        transform.position += Vector3.down * velocidad * Time.deltaTime;

        if (transform.position.y < -GameManager.Instancia.MitadAlto - 1f)
            Destroy(gameObject);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (usada) return;

        Jugador jugador = otro.GetComponent<Jugador>();
        if (jugador == null) return;

        usada = true;
        jugador.Golpeado();
        Destroy(gameObject);
    }
}
