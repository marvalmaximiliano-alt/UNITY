// Bala.cs
// El disparo de la nave: avanza en la direccion en la que fue disparado (por eso el
// disparo triple puede salir en abanico) y se destruye al salir de la pantalla.
// (Quien detecta el choque con enemigos son los scripts Asteroide y Cazador.)
using UnityEngine;

public class Bala : MonoBehaviour
{
    public float velocidad = 20f;

    void Update()
    {
        transform.position += transform.up * velocidad * Time.deltaTime;

        GameManager gm = GameManager.Instancia;
        Vector3 p = transform.position;
        if (p.y > gm.MitadAlto + 1f || Mathf.Abs(p.x) > gm.MitadAncho + 1f)
            Destroy(gameObject);
    }
}
