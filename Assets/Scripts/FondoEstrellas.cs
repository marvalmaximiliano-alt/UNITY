// FondoEstrellas.cs
// Fondo del juego con varias capas (de atras hacia adelante):
//   1) Nebulosa animada (shader propio "StarRush/Nebulosa")
//   2) Dos planetas grandes que se desplazan despacio
//   3) Estrellas que caen a distintas velocidades (parallax)
// Usa unscaledDeltaTime para seguir moviendose incluso en el menu (cuando el tiempo del juego esta detenido).
using UnityEngine;

public class FondoEstrellas : MonoBehaviour
{
    public Material material;           // material de las estrellas
    public Material materialNebulosa;   // material con el shader de nebulosa
    public int cantidad = 70;

    Transform[] puntos;
    float[] velocidades;
    Transform[] planetas;

    void Start()
    {
        GameManager gm = GameManager.Instancia;

        CrearNebulosa(gm);
        CrearPlanetas(gm);

        puntos = new Transform[cantidad];
        velocidades = new float[cantidad];

        for (int i = 0; i < cantidad; i++)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform);

            float tam = Random.Range(0.04f, 0.16f);
            q.transform.localScale = new Vector3(tam, tam, tam);
            q.transform.position = new Vector3(
                Random.Range(-gm.MitadAncho, gm.MitadAncho),
                Random.Range(-gm.MitadAlto, gm.MitadAlto),
                5f);
            q.GetComponent<Renderer>().sharedMaterial = material;

            puntos[i] = q.transform;
            velocidades[i] = tam * 25f;     // las mas grandes parecen mas cercanas y van mas rapido
        }
    }

    void CrearNebulosa(GameManager gm)
    {
        if (materialNebulosa == null) return;
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Nebulosa";
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(transform);
        q.transform.position = new Vector3(0f, 0f, 12f);
        q.transform.localScale = new Vector3(gm.MitadAncho * 2.4f, gm.MitadAlto * 2.4f, 1f);
        q.GetComponent<Renderer>().sharedMaterial = materialNebulosa;
    }

    void CrearPlanetas(GameManager gm)
    {
        planetas = new Transform[2];
        float[] escalas = { 0.09f, 0.05f };
        Vector3[] posiciones =
        {
            new Vector3(-gm.MitadAncho * 0.55f, gm.MitadAlto * 0.35f, 9f),
            new Vector3(gm.MitadAncho * 0.6f, -gm.MitadAlto * 0.5f, 10f)
        };

        for (int i = 0; i < 2; i++)
        {
            Transform luna;
            Transform p = Mundo.CrearPlaneta(transform, out luna);
            Destroy(luna.gameObject);
            p.localScale = new Vector3(escalas[i], escalas[i], escalas[i]);
            p.position = posiciones[i];
            planetas[i] = p;
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instancia;

        for (int i = 0; i < puntos.Length; i++)
        {
            Vector3 p = puntos[i].position;
            p.y -= velocidades[i] * Time.unscaledDeltaTime;
            if (p.y < -gm.MitadAlto - 0.5f)
            {
                p.y = gm.MitadAlto + 0.5f;
                p.x = Random.Range(-gm.MitadAncho, gm.MitadAncho);
            }
            puntos[i].position = p;
        }

        for (int i = 0; i < planetas.Length; i++)
        {
            Vector3 p = planetas[i].position;
            p.y -= 0.25f * Time.unscaledDeltaTime;
            if (p.y < -gm.MitadAlto - 10f)
            {
                p.y = gm.MitadAlto + 10f;
                p.x = Random.Range(-gm.MitadAncho * 0.7f, gm.MitadAncho * 0.7f);
            }
            planetas[i].position = p;
        }
    }
}
