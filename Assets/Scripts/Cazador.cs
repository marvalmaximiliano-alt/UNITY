// Cazador.cs
// Nave enemiga: baja hasta la parte alta de la pantalla, se mueve de lado a lado
// y dispara hacia abajo. Aguanta varios disparos y da muchos puntos.
// Si pasa demasiado tiempo sin que lo destruyas, se va.
using UnityEngine;

public class Cazador : MonoBehaviour
{
    public GameObject prefabBala;
    public float velocidad = 2.5f;
    public int vida = 4;
    public int puntos = 100;

    float baseX;
    float tiempoZigzag;
    float proximoDisparo;
    float alturaObjetivo;
    float edad;
    bool destruido;

    void Start()
    {
        GameManager gm = GameManager.Instancia;
        baseX = transform.position.x;
        alturaObjetivo = gm.MitadAlto - 2.5f;
        proximoDisparo = Time.time + 1.5f;
    }

    void Update()
    {
        GameManager gm = GameManager.Instancia;
        edad += Time.deltaTime;
        Vector3 p = transform.position;

        if (edad > 14f)
        {
            // se retira hacia arriba
            p.y += velocidad * 2f * Time.deltaTime;
            transform.position = p;
            if (p.y > gm.MitadAlto + 3f) Destroy(gameObject);
            return;
        }

        if (p.y > alturaObjetivo)
        {
            p.y -= velocidad * Time.deltaTime;
        }
        else
        {
            tiempoZigzag += Time.deltaTime;
            float amplitud = gm.MitadAncho - 2f;
            p.x = Mathf.Clamp(baseX + Mathf.Sin(tiempoZigzag * 1.2f) * amplitud * 0.8f, -amplitud, amplitud);

            if (Time.time >= proximoDisparo)
            {
                proximoDisparo = Time.time + Mathf.Max(0.7f, 1.8f - 0.1f * gm.Nivel);
                Instantiate(prefabBala, p + Vector3.down * 0.8f, Quaternion.identity, gm.Contenedor);
                GestorAudio.Disparo();
            }
        }
        transform.position = p;
    }

    void OnTriggerEnter(Collider otro)
    {
        if (destruido) return;

        Bala bala = otro.GetComponent<Bala>();
        if (bala != null)
        {
            Destroy(bala.gameObject);
            vida--;
            if (vida <= 0)
            {
                Morir();
            }
            else
            {
                GestorAudio.Explosion();
                GameManager.Instancia.Explosion(transform.position, MaterialVisual(), 3);
            }
            return;
        }

        Jugador jugador = otro.GetComponent<Jugador>();
        if (jugador != null) jugador.Golpeado();
    }

    // La bomba lo destruye de golpe
    public void Detonar()
    {
        if (destruido) return;
        Morir();
    }

    void Morir()
    {
        destruido = true;
        GameManager gm = GameManager.Instancia;
        gm.RegistrarEliminacion(puntos);
        GestorAudio.Explosion();
        gm.Explosion(transform.position, MaterialVisual(), 12);
        gm.SoltarPowerUp(transform.position);
        Destroy(gameObject);
    }

    Material MaterialVisual()
    {
        Renderer r = GetComponentInChildren<Renderer>();
        return r != null ? r.sharedMaterial : null;
    }
}
