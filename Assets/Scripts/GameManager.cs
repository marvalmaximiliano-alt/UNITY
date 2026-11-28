// GameManager.cs
// El "cerebro" del juego: controla los estados (menu, jugando, pausa, game over),
// la puntuacion, el combo, las vidas, los niveles, los poderes, la aparicion de enemigos
// y toda la interfaz (menu principal, opciones, ayuda, HUD, pausa y game over).
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public enum Estado { Menu, Jugando, Pausa, GameOver }

    public static GameManager Instancia;

    [Header("Prefabs")]
    public GameObject prefabAsteroide;
    public GameObject prefabEstrella;
    public GameObject prefabCazador;
    public GameObject[] prefabsPowerUp;     // 0 = Escudo, 1 = Triple, 2 = Bomba

    [Header("Jugador")]
    public Jugador jugador;

    [Header("Paneles de la interfaz")]
    public GameObject panelMenu;
    public GameObject panelHUD;
    public GameObject panelPausa;
    public GameObject panelGameOver;
    public GameObject panelOpciones;
    public GameObject panelAyuda;

    [Header("Textos")]
    public Text textoPuntos;
    public Text textoNivel;
    public Text textoVidas;
    public Text textoRecord;
    public Text textoFinal;
    public Text textoBanner;
    public Text textoCombo;
    public Text textoPoderes;
    public Text textoMusica;
    public Text textoEfectos;
    public Text textoPantalla;

    [Header("Botones")]
    public Button botonJugar;
    public Button botonOpciones;
    public Button botonAyuda;
    public Button botonIntro;
    public Button botonSalir;
    public Button botonReanudar;
    public Button botonMenuPausa;
    public Button botonReintentar;
    public Button botonMenuFin;
    public Button botonOpcionesVolver;
    public Button botonAyudaVolver;
    public Button botonMusicaMenos;
    public Button botonMusicaMas;
    public Button botonEfectosMenos;
    public Button botonEfectosMas;
    public Button botonPantalla;

    public Estado estado = Estado.Menu;

    // Propiedades de ayuda para los otros scripts
    public bool Jugando { get { return estado == Estado.Jugando; } }
    public Transform Contenedor { get { return contenedor; } }
    public int Nivel { get { return nivel; } }
    public float MitadAlto { get { return cam.orthographicSize; } }
    public float MitadAncho { get { return cam.orthographicSize * cam.aspect; } }

    // El combo multiplica los puntos: cada 5 eliminaciones seguidas sube 1 (maximo x4)
    public int Multiplicador { get { return Mathf.Min(4, 1 + combo / 5); } }

    Camera cam;
    Vector3 camBase;
    Transform contenedor;       // aqui se guardan enemigos, balas, etc. (para limpiarlos facil)
    int puntos, vidas, nivel, estrellasRecogidas, record, combo;
    float temporizadorSpawn, temporizadorBanner, inicioGameOver;
    float sacudidaRestante, sacudidaTotal = 1f, sacudidaFuerza;

    const int VidasIniciales = 3;
    const int VidasMaximas = 5;
    const int PuntosPorNivel = 300;

    void Awake()
    {
        Instancia = this;
        cam = Camera.main;
        camBase = cam.transform.position;
        contenedor = new GameObject("Contenedor").transform;
        record = PlayerPrefs.GetInt("record", 0);

        // Conectar los botones con sus acciones
        botonJugar.onClick.AddListener(Jugar);
        botonOpciones.onClick.AddListener(AbrirOpciones);
        botonAyuda.onClick.AddListener(AbrirAyuda);
        botonIntro.onClick.AddListener(VerIntro);
        botonSalir.onClick.AddListener(Salir);
        botonReanudar.onClick.AddListener(Reanudar);
        botonMenuPausa.onClick.AddListener(IrAlMenu);
        botonReintentar.onClick.AddListener(Jugar);
        botonMenuFin.onClick.AddListener(IrAlMenu);
        botonOpcionesVolver.onClick.AddListener(VolverAlMenuPrincipal);
        botonAyudaVolver.onClick.AddListener(VolverAlMenuPrincipal);
        botonMusicaMenos.onClick.AddListener(() => CambiarMusica(-0.1f));
        botonMusicaMas.onClick.AddListener(() => CambiarMusica(0.1f));
        botonEfectosMenos.onClick.AddListener(() => CambiarEfectos(-0.1f));
        botonEfectosMas.onClick.AddListener(() => CambiarEfectos(0.1f));
        botonPantalla.onClick.AddListener(CambiarPantalla);
    }

    void Start()
    {
        // El boton de la intro solo aparece si la escena "Cinematica" esta en el Build
        botonIntro.gameObject.SetActive(Application.CanStreamedLevelBeLoaded("Cinematica"));
        IrAlMenu();
    }

    void Update()
    {
        ActualizarSacudida();

        switch (estado)
        {
            case Estado.Menu:
                if (panelMenu.activeSelf)
                {
                    if (Entrada.ConfirmarPresionado()) Jugar();
                }
                else if (Entrada.PausaPresionada())
                {
                    VolverAlMenuPrincipal();
                }
                break;

            case Estado.Jugando:
                if (Entrada.PausaPresionada()) { Pausar(); break; }
                ActualizarSpawn();
                ActualizarBanner();
                ActualizarPoderes();
                break;

            case Estado.Pausa:
                if (Entrada.PausaPresionada()) Reanudar();
                break;

            case Estado.GameOver:
                // Pequeña espera para no reiniciar sin querer si sigues apretando espacio
                if (Time.unscaledTime - inicioGameOver > 1f && Entrada.ConfirmarPresionado()) Jugar();
                break;
        }
    }

    // ------------------------------------------------------------------
    //  Cambios de estado y menus
    // ------------------------------------------------------------------
    public void IrAlMenu()
    {
        LimpiarContenedor();
        estado = Estado.Menu;
        Time.timeScale = 0f;
        jugador.gameObject.SetActive(false);
        MostrarPaneles(true, false, false, false);
        GestorAudio.IniciarMusica();
    }

    public void Jugar()
    {
        LimpiarContenedor();
        puntos = 0;
        vidas = VidasIniciales;
        nivel = 1;
        combo = 0;
        estrellasRecogidas = 0;
        temporizadorSpawn = 1f;
        temporizadorBanner = 0f;
        textoBanner.gameObject.SetActive(false);

        jugador.Reiniciar();
        estado = Estado.Jugando;
        Time.timeScale = 1f;
        MostrarPaneles(false, true, false, false);
        ActualizarHUD();
        GestorAudio.IniciarMusica();
    }

    void Pausar()
    {
        estado = Estado.Pausa;
        Time.timeScale = 0f;
        MostrarPaneles(false, true, true, false);
    }

    public void Reanudar()
    {
        estado = Estado.Jugando;
        Time.timeScale = 1f;
        MostrarPaneles(false, true, false, false);
    }

    void TerminarJuego()
    {
        estado = Estado.GameOver;
        Time.timeScale = 0f;
        inicioGameOver = Time.unscaledTime;

        if (puntos > record)
        {
            record = puntos;
            PlayerPrefs.SetInt("record", record);
            PlayerPrefs.Save();
        }

        textoFinal.text = "PUNTOS: " + puntos + "\nNIVEL: " + nivel + "\nRÉCORD: " + record;
        MostrarPaneles(false, false, false, true);
        GestorAudio.DetenerMusica();
        GestorAudio.FinJuego();
    }

    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void AbrirOpciones()
    {
        panelMenu.SetActive(false);
        panelOpciones.SetActive(true);
        ActualizarOpciones();
    }

    void AbrirAyuda()
    {
        panelMenu.SetActive(false);
        panelAyuda.SetActive(true);
    }

    void VolverAlMenuPrincipal()
    {
        panelOpciones.SetActive(false);
        panelAyuda.SetActive(false);
        panelMenu.SetActive(true);
    }

    // Carga la escena de la cinematica (intro). Al terminar, vuelve a este menu.
    void VerIntro()
    {
        Cinematica.vieneDelMenu = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Cinematica");
    }

    // ------------------------------------------------------------------
    //  Opciones
    // ------------------------------------------------------------------
    void CambiarMusica(float delta)
    {
        GestorAudio.FijarVolumenMusica(GestorAudio.VolumenMusica + delta);
        ActualizarOpciones();
    }

    void CambiarEfectos(float delta)
    {
        GestorAudio.FijarVolumenEfectos(GestorAudio.VolumenEfectos + delta);
        GestorAudio.Disparo();      // suena para que se escuche el nuevo volumen
        ActualizarOpciones();
    }

    void CambiarPantalla()
    {
        Screen.fullScreen = !Screen.fullScreen;
        ActualizarOpciones();
    }

    void ActualizarOpciones()
    {
        textoMusica.text = "MÚSICA: " + Mathf.RoundToInt(GestorAudio.VolumenMusica * 100f) + "%";
        textoEfectos.text = "EFECTOS: " + Mathf.RoundToInt(GestorAudio.VolumenEfectos * 100f) + "%";
        textoPantalla.text = "PANTALLA COMPLETA: " + (Screen.fullScreen ? "SÍ" : "NO");
    }

    // ------------------------------------------------------------------
    //  Puntos, combo, vidas y niveles
    // ------------------------------------------------------------------
    public void SumarPuntos(int cantidad)
    {
        puntos += cantidad;

        int nuevoNivel = 1 + puntos / PuntosPorNivel;
        if (nuevoNivel > nivel)
        {
            nivel = nuevoNivel;
            MostrarBanner("NIVEL " + nivel);
            GestorAudio.Nivel();
        }
        ActualizarHUD();
    }

    // Se llama cada vez que la nave destruye un enemigo: sube el combo y multiplica los puntos
    public void RegistrarEliminacion(int puntosBase)
    {
        combo++;
        SumarPuntos(puntosBase * Multiplicador);
    }

    public void PerderVida()
    {
        vidas--;
        combo = 0;
        GestorAudio.Golpe();
        Sacudir(0.4f, 0.35f);
        ActualizarHUD();
        if (vidas <= 0) TerminarJuego();
    }

    public void RecogerEstrella()
    {
        GestorAudio.Estrella();
        estrellasRecogidas++;

        // Cada 5 estrellas: vida extra
        if (estrellasRecogidas % 5 == 0 && vidas < VidasMaximas)
        {
            vidas++;
            MostrarBanner("¡VIDA EXTRA!");
        }
        SumarPuntos(50);
    }

    // ------------------------------------------------------------------
    //  Poderes
    // ------------------------------------------------------------------
    public void AplicarPowerUp(PowerUp.Tipo tipo, Jugador j)
    {
        GestorAudio.PowerUp();
        switch (tipo)
        {
            case PowerUp.Tipo.Escudo:
                j.ActivarEscudo(8f);
                MostrarBanner("¡ESCUDO!");
                break;
            case PowerUp.Tipo.Triple:
                j.ActivarTriple(10f);
                MostrarBanner("¡DISPARO TRIPLE!");
                break;
            case PowerUp.Tipo.Bomba:
                Bomba();
                break;
        }
    }

    // Destruye todos los enemigos de la pantalla
    void Bomba()
    {
        for (int i = contenedor.childCount - 1; i >= 0; i--)
        {
            Transform hijo = contenedor.GetChild(i);

            Asteroide a = hijo.GetComponent<Asteroide>();
            if (a != null) { a.Detonar(); continue; }

            Cazador c = hijo.GetComponent<Cazador>();
            if (c != null) { c.Detonar(); continue; }

            BalaEnemiga b = hijo.GetComponent<BalaEnemiga>();
            if (b != null) Destroy(b.gameObject);
        }
        Sacudir(0.6f, 0.5f);
        MostrarBanner("¡BOMBA!");
        GestorAudio.Explosion();
    }

    // Los Cazadores a veces sueltan un poder al morir
    public void SoltarPowerUp(Vector3 posicion)
    {
        if (prefabsPowerUp == null || prefabsPowerUp.Length == 0) return;
        if (Random.value > 0.35f) return;
        Instantiate(prefabsPowerUp[Random.Range(0, prefabsPowerUp.Length)], posicion, Quaternion.identity, contenedor);
    }

    // ------------------------------------------------------------------
    //  Aparicion de enemigos y objetos
    // ------------------------------------------------------------------
    void ActualizarSpawn()
    {
        temporizadorSpawn -= Time.deltaTime;
        if (temporizadorSpawn > 0f) return;

        // Mientras mas nivel, mas rapido aparecen
        temporizadorSpawn = Mathf.Max(0.3f, 1.0f - 0.07f * (nivel - 1));

        float x = Random.Range(-MitadAncho + 0.8f, MitadAncho - 0.8f);
        Vector3 posicion = new Vector3(x, MitadAlto + 1f, 0f);
        float velocidad = 3.5f + 0.6f * (nivel - 1) + Random.Range(0f, 1.5f);
        float azar = Random.value;

        if (azar < 0.10f)
        {
            GameObject go = Instantiate(prefabEstrella, posicion, Quaternion.identity, contenedor);
            go.GetComponent<Estrella>().velocidad = velocidad * 0.8f;
        }
        else if (azar < 0.16f && prefabsPowerUp != null && prefabsPowerUp.Length > 0)
        {
            Instantiate(prefabsPowerUp[Random.Range(0, prefabsPowerUp.Length)], posicion, Quaternion.identity, contenedor);
        }
        else if (azar < 0.26f && nivel >= 2 && ContarCazadores() < 1 + nivel / 4)
        {
            GameObject go = Instantiate(prefabCazador, posicion, Quaternion.identity, contenedor);
            go.GetComponent<Cazador>().vida = 3 + nivel / 3;
        }
        else
        {
            // Asteroide (tamaño al azar: los pequeños dan mas puntos, los grandes aguantan 2 balas)
            GameObject go = Instantiate(prefabAsteroide, posicion, Quaternion.identity, contenedor);
            float escala = Random.Range(0.7f, 1.6f);
            go.transform.localScale = new Vector3(escala, escala, escala);

            Asteroide a = go.GetComponent<Asteroide>();
            a.velocidad = velocidad;
            a.deriva = Random.Range(-1.2f, 1.2f);
            a.puntos = escala < 1f ? 20 : 10;
            a.golpes = escala > 1.3f ? 2 : 1;
        }
    }

    int ContarCazadores()
    {
        int n = 0;
        for (int i = 0; i < contenedor.childCount; i++)
            if (contenedor.GetChild(i).GetComponent<Cazador>() != null) n++;
        return n;
    }

    // ------------------------------------------------------------------
    //  Efectos y utilidades
    // ------------------------------------------------------------------
    public void Explosion(Vector3 posicion, Material material, int cantidad)
    {
        for (int i = 0; i < cantidad; i++)
        {
            GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(f.GetComponent<Collider>());
            f.transform.SetParent(contenedor);
            f.transform.position = posicion;
            float tam = Random.Range(0.1f, 0.3f);
            f.transform.localScale = new Vector3(tam, tam, tam);
            if (material != null) f.GetComponent<Renderer>().sharedMaterial = material;
            f.AddComponent<Fragmento>();
        }
    }

    // Sacudida de camara (golpes, bombas)
    public void Sacudir(float fuerza, float duracion)
    {
        sacudidaFuerza = fuerza;
        sacudidaRestante = duracion;
        sacudidaTotal = Mathf.Max(0.01f, duracion);
    }

    void ActualizarSacudida()
    {
        if (sacudidaRestante > 0f)
        {
            sacudidaRestante -= Time.unscaledDeltaTime;
            Vector2 o = Random.insideUnitCircle * sacudidaFuerza * Mathf.Clamp01(sacudidaRestante / sacudidaTotal);
            cam.transform.position = camBase + new Vector3(o.x, o.y, 0f);
        }
        else if (cam.transform.position != camBase)
        {
            cam.transform.position = camBase;
        }
    }

    void LimpiarContenedor()
    {
        for (int i = contenedor.childCount - 1; i >= 0; i--)
        {
            GameObject hijo = contenedor.GetChild(i).gameObject;
            hijo.SetActive(false);
            Destroy(hijo);
        }
    }

    void MostrarPaneles(bool menu, bool hud, bool pausa, bool gameOver)
    {
        panelMenu.SetActive(menu);
        panelHUD.SetActive(hud);
        panelPausa.SetActive(pausa);
        panelGameOver.SetActive(gameOver);
        panelOpciones.SetActive(false);
        panelAyuda.SetActive(false);
    }

    void MostrarBanner(string mensaje)
    {
        textoBanner.text = mensaje;
        textoBanner.gameObject.SetActive(true);
        temporizadorBanner = 1.5f;
    }

    void ActualizarBanner()
    {
        if (temporizadorBanner <= 0f) return;
        temporizadorBanner -= Time.deltaTime;
        if (temporizadorBanner <= 0f) textoBanner.gameObject.SetActive(false);
    }

    void ActualizarPoderes()
    {
        string s = "";
        if (jugador.EscudoRestante > 0f) s += "ESCUDO " + Mathf.CeilToInt(jugador.EscudoRestante) + "s    ";
        if (jugador.TripleRestante > 0f) s += "TRIPLE " + Mathf.CeilToInt(jugador.TripleRestante) + "s";
        textoPoderes.text = s;
    }

    void ActualizarHUD()
    {
        textoPuntos.text = "PUNTOS: " + puntos;
        textoNivel.text = "NIVEL " + nivel;
        textoVidas.text = "VIDAS: " + vidas;
        textoRecord.text = "RÉCORD: " + Mathf.Max(record, puntos);
        textoCombo.text = combo >= 2 ? "COMBO x" + Multiplicador + "  (" + combo + ")" : "";
    }
}
