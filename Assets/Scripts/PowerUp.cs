// PowerUp.cs
// Objeto coleccionable que da un poder temporal a la nave:
//   Escudo  -> absorbe un golpe
//   Triple  -> dispara 3 balas en abanico
//   Bomba   -> destruye todos los enemigos de la pantalla
using UnityEngine;

public class PowerUp : MonoBehaviour
{
    public enum Tipo { Escudo, Triple, Bomba }

    public Tipo tipo = Tipo.Escudo;
    public float velocidad = 3f;
    bool recogido;

    void Update()
    {
        transform.position += Vector3.down * velocidad * Time.deltaTime;
        transform.Rotate(0f, 0f, 90f * Time.deltaTime);

        if (transform.position.y < -GameManager.Instancia.MitadAlto - 2f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (recogido) return;

        Jugador jugador = otro.GetComponent<Jugador>();
        if (jugador == null) return;

        recogido = true;
        GameManager.Instancia.AplicarPowerUp(tipo, jugador);
        Destroy(gameObject);
    }
}
