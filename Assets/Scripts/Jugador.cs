// Jugador.cs
// La nave del jugador: se mueve de izquierda a derecha y dispara hacia arriba.
// Tambien gestiona los poderes temporales (escudo y disparo triple).
using UnityEngine;

public class Jugador : MonoBehaviour
{
    public float velocidad = 12f;       // unidades por segundo
    public float cadencia = 0.22f;      // segundos entre disparos
    public GameObject prefabBala;

    public float EscudoRestante { get { return escudo; } }
    public float TripleRestante { get { return triple; } }

    float proximoDisparo;
    float invulnerable;                 // tiempo que queda de invulnerabilidad tras un golpe
    float escudo;
    float triple;
    Renderer[] renderers;
    GameObject burbuja;                 // anillo de esferas que representa el escudo

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
        CrearBurbuja();
    }

    // El escudo es un anillo de 12 esferas azules que gira alrededor de la nave
    void CrearBurbuja()
    {
        burbuja = new GameObject("Escudo");
        burbuja.transform.SetParent(transform, false);
        Material m = Mundo.Mat("luzAzul");
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            Mundo.Prim(PrimitiveType.Sphere, burbuja.transform,
                       new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 1.25f,
                       new Vector3(0.22f, 0.22f, 0.22f), m);
        }
        burbuja.AddComponent<GiroConstante>().velocidad = new Vector3(0f, 0f, 160f);
        burbuja.SetActive(false);
    }

    // Deja la nave lista al empezar una partida
    public void Reiniciar()
    {
        gameObject.SetActive(true);
        invulnerable = 0f;
        proximoDisparo = 0f;
        escudo = 0f;
        triple = 0f;
        burbuja.SetActive(false);
        transform.rotation = Quaternion.identity;
        transform.position = new Vector3(0f, -GameManager.Instancia.MitadAlto + 1.3f, 0f);
        MostrarRenderers(true);
    }

    public void ActivarEscudo(float segundos)
    {
        escudo = segundos;
        burbuja.SetActive(true);
    }

    public void ActivarTriple(float segundos)
    {
        triple = segundos;
    }

    void Update()
    {
        GameManager gm = GameManager.Instancia;
        if (gm == null || !gm.Jugando) return;

        // --- Movimiento ---
        float h = Entrada.Horizontal();
        float limite = gm.MitadAncho - 0.9f;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x + h * velocidad * Time.deltaTime, -limite, limite);
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, 0f, -h * 15f);   // se inclina al moverse

        // --- Disparo ---
        if (Entrada.Disparar() && Time.time >= proximoDisparo)
        {
            proximoDisparo = Time.time + cadencia;
            Vector3 origen = transform.position + Vector3.up * 0.9f;
            if (triple > 0f)
            {
                for (int a = -1; a <= 1; a++)
                    Instantiate(prefabBala, origen, Quaternion.Euler(0f, 0f, -a * 12f), gm.Contenedor);
            }
            else
            {
                Instantiate(prefabBala, origen, Quaternion.identity, gm.Contenedor);
            }
            GestorAudio.Disparo();
        }

        // --- Poderes ---
        if (escudo > 0f)
        {
            escudo -= Time.deltaTime;
            if (escudo <= 0f) burbuja.SetActive(false);
        }
        if (triple > 0f) triple -= Time.deltaTime;

        // --- Parpadeo mientras es invulnerable ---
        if (invulnerable > 0f)
        {
            invulnerable -= Time.deltaTime;
            MostrarRenderers(invulnerable <= 0f || ((int)(invulnerable * 12f)) % 2 == 0);
        }
    }

    // Lo llaman asteroides, cazadores y balas enemigas cuando tocan la nave
    public void Golpeado()
    {
        if (invulnerable > 0f) return;

        if (escudo > 0f)
        {
            // el escudo absorbe el golpe
            escudo = 0f;
            burbuja.SetActive(false);
            invulnerable = 0.8f;
            GestorAudio.Estrella();
            GameManager.Instancia.Sacudir(0.25f, 0.2f);
            return;
        }

        invulnerable = 1.5f;
        GameManager.Instancia.PerderVida();
    }

    void MostrarRenderers(bool visible)
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = visible;
    }
}
