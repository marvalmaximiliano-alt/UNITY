// ConstruirJuego.cs
// Añade el menu  Arcade > Construir juego completo
// Al hacer clic crea TODO lo necesario para jugar a "Star Rush" (version final):
//   - materiales con brillo (emision), prefabs (nave, balas, asteroide, estrella, cazador, poderes)
//   - la escena con camara, luces, post-procesado, fondo con shader propio, GameManager, audio
//   - toda la interfaz: menu principal, opciones, como jugar, HUD, pausa y game over
//   - incluye la escena en el Build (y la cinematica, si existe) y los shaders necesarios
// Debe estar dentro de una carpeta llamada "Editor".
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class ConstruirJuego
{
    const string Raiz = "Assets/StarRush";
    static Dictionary<string, Material> materiales = new Dictionary<string, Material>();

    [MenuItem("Arcade/Construir juego completo")]
    public static void Construir()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Escena nueva con camara y luz
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        CrearCarpetas();
        IncluirShadersBasicos();
        CrearMateriales();

        // ---- 1) Prefabs ----
        GameObject prefabBala = CrearPrefabBala();
        GameObject prefabBalaEnemiga = CrearPrefabBalaEnemiga();
        GameObject prefabJugador = CrearPrefabJugador(prefabBala);
        GameObject prefabAsteroide = CrearPrefabAsteroide();
        GameObject prefabEstrella = CrearPrefabEstrella();
        GameObject prefabCazador = CrearPrefabCazador(prefabBalaEnemiga);
        GameObject[] poderes =
        {
            CrearPrefabPoder("PoderEscudo", PowerUp.Tipo.Escudo, "PoderAzul"),
            CrearPrefabPoder("PoderTriple", PowerUp.Tipo.Triple, "PoderVerde"),
            CrearPrefabPoder("PoderBomba", PowerUp.Tipo.Bomba, "PoderNaranja")
        };

        // ---- 2) Camara y luces ----
        ConfigurarCamaraYLuz();

        // ---- 3) Objetos de la escena ----
        var jugadorGO = (GameObject)PrefabUtility.InstantiatePrefab(prefabJugador);
        jugadorGO.name = "Jugador";

        var fondoGO = new GameObject("FondoEstrellas");
        var fondo = fondoGO.AddComponent<FondoEstrellas>();
        fondo.material = M("EstrellaFondo");
        fondo.materialNebulosa = M("Nebulosa");

        var postGO = new GameObject("PostProceso");
        postGO.AddComponent<PostProceso>();

        var audioGO = new GameObject("GestorAudio");
        var audio = audioGO.AddComponent<GestorAudio>();
        audio.clipMusica = Clip("musica");
        audio.clipDisparo = Clip("disparo");
        audio.clipExplosion = Clip("explosion");
        audio.clipEstrella = Clip("estrella");
        audio.clipGolpe = Clip("golpe");
        audio.clipNivel = Clip("nivel");
        audio.clipFinJuego = Clip("gameover");
        audio.clipPowerUp = Clip("powerup");

        var gmGO = new GameObject("GameManager");
        var gm = gmGO.AddComponent<GameManager>();
        gm.prefabAsteroide = prefabAsteroide;
        gm.prefabEstrella = prefabEstrella;
        gm.prefabCazador = prefabCazador;
        gm.prefabsPowerUp = poderes;
        gm.jugador = jugadorGO.GetComponent<Jugador>();

        // ---- 4) Interfaz (Canvas) ----
        ConstruirInterfaz(gm);

        // ---- 5) Guardar escena y añadirla al Build ----
        string rutaEscena = Raiz + "/Escenas/StarRush.unity";
        EditorSceneManager.SaveScene(escena, rutaEscena);

        var escenasBuild = new List<EditorBuildSettingsScene>();
        escenasBuild.Add(new EditorBuildSettingsScene(rutaEscena, true));
        string rutaCine = Raiz + "/Escenas/Cinematica.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(rutaCine) != null)
            escenasBuild.Add(new EditorBuildSettingsScene(rutaCine, true));
        EditorBuildSettings.scenes = escenasBuild.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Listo",
            "Star Rush (version final) esta construido.\n\nPulsa el boton PLAY (triangulo de arriba) para jugar.\n\n" +
            "Escenas en el Build: " + escenasBuild.Count +
            (escenasBuild.Count == 1 ? "\n(Para tener el boton VER INTRO usa antes Arcade > Construir cinematica y vuelve a construir el juego.)" : ""),
            "OK");
    }

    // =====================================================================
    //  PREFABS
    // =====================================================================
    static GameObject CrearPrefabBala()
    {
        var raiz = new GameObject("Bala");
        P(PrimitiveType.Capsule, "Cuerpo", raiz.transform, Vector3.zero, new Vector3(0.18f, 0.35f, 0.18f), M("Bala"));

        var col = raiz.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(0.25f, 0.7f, 0.5f);

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        raiz.AddComponent<Bala>();
        return GuardarPrefab(raiz, "Bala");
    }

    static GameObject CrearPrefabBalaEnemiga()
    {
        var raiz = new GameObject("BalaEnemiga");
        P(PrimitiveType.Capsule, "Cuerpo", raiz.transform, Vector3.zero, new Vector3(0.22f, 0.4f, 0.22f), M("BalaEnemiga"));

        var col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.3f;

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;

        raiz.AddComponent<BalaEnemiga>();
        return GuardarPrefab(raiz, "BalaEnemiga");
    }

    static GameObject CrearPrefabJugador(GameObject prefabBala)
    {
        var raiz = new GameObject("Jugador");
        Transform t = raiz.transform;

        // La nave esta hecha solo con primitivos
        P(PrimitiveType.Cube, "Cuerpo", t, Vector3.zero, new Vector3(0.5f, 1.1f, 0.3f), M("Cian"));
        P(PrimitiveType.Cube, "AlaIzq", t, new Vector3(-0.5f, -0.25f, 0f), new Vector3(0.6f, 0.3f, 0.2f), M("Cian"), new Vector3(0f, 0f, 25f));
        P(PrimitiveType.Cube, "AlaDer", t, new Vector3(0.5f, -0.25f, 0f), new Vector3(0.6f, 0.3f, 0.2f), M("Cian"), new Vector3(0f, 0f, -25f));
        P(PrimitiveType.Sphere, "Cabina", t, new Vector3(0f, 0.2f, -0.2f), new Vector3(0.35f, 0.45f, 0.3f), M("Blanco"));
        GameObject llama = P(PrimitiveType.Cube, "Llama", t, new Vector3(0f, -0.75f, 0f), new Vector3(0.22f, 0.35f, 0.1f), M("Naranja"));
        PulsoEscala pulso = llama.AddComponent<PulsoEscala>();
        pulso.amplitud = 0.3f;
        pulso.frecuencia = 30f;

        // Luz del motor: ilumina de naranja a lo que pasa cerca
        var luzGO = new GameObject("LuzMotor");
        luzGO.transform.SetParent(t, false);
        luzGO.transform.localPosition = new Vector3(0f, -1.2f, -0.6f);
        var luz = luzGO.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.55f, 0.2f);
        luz.range = 7f;
        luz.intensity = 3f;

        var col = raiz.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1.3f, 1.2f, 0.6f);

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var jugador = raiz.AddComponent<Jugador>();
        jugador.prefabBala = prefabBala;
        return GuardarPrefab(raiz, "Jugador");
    }

    static GameObject CrearPrefabAsteroide()
    {
        var raiz = new GameObject("Asteroide");
        Transform t = raiz.transform;

        P(PrimitiveType.Sphere, "Roca", t, Vector3.zero, Vector3.one, M("Asteroide"));
        P(PrimitiveType.Sphere, "Crater1", t, new Vector3(0.2f, 0.2f, -0.42f), new Vector3(0.28f, 0.28f, 0.1f), M("Crater"));
        P(PrimitiveType.Sphere, "Crater2", t, new Vector3(-0.22f, -0.1f, -0.42f), new Vector3(0.2f, 0.2f, 0.1f), M("Crater"));
        P(PrimitiveType.Sphere, "Crater3", t, new Vector3(0.05f, -0.28f, -0.44f), new Vector3(0.15f, 0.15f, 0.1f), M("Crater"));

        var col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f;

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = false;     // dinamico sin gravedad: asi detecta bien a la nave y a las balas
        rb.useGravity = false;

        raiz.AddComponent<Asteroide>();
        return GuardarPrefab(raiz, "Asteroide");
    }

    static GameObject CrearPrefabEstrella()
    {
        var raiz = new GameObject("Estrella");
        Transform t = raiz.transform;

        // Estrella de 8 puntas = dos cuadrados girados 45 grados
        P(PrimitiveType.Cube, "Cuadrado1", t, Vector3.zero, new Vector3(0.6f, 0.6f, 0.2f), M("Amarillo"));
        P(PrimitiveType.Cube, "Cuadrado2", t, Vector3.zero, new Vector3(0.6f, 0.6f, 0.2f), M("Amarillo"), new Vector3(0f, 0f, 45f));

        var col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f;

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;

        raiz.AddComponent<Estrella>();
        return GuardarPrefab(raiz, "Estrella");
    }

    static GameObject CrearPrefabCazador(GameObject prefabBalaEnemiga)
    {
        var raiz = new GameObject("Cazador");
        Transform t = raiz.transform;

        P(PrimitiveType.Cube, "Cuerpo", t, Vector3.zero, new Vector3(1.5f, 0.7f, 0.5f), M("Enemigo"));
        P(PrimitiveType.Sphere, "Cabina", t, new Vector3(0f, 0.1f, -0.25f), new Vector3(0.7f, 0.7f, 0.5f), M("EnemigoLuz"));
        P(PrimitiveType.Cube, "AlaIzq", t, new Vector3(-1.1f, 0.15f, 0f), new Vector3(1.0f, 0.3f, 0.3f), M("Enemigo"), new Vector3(0f, 0f, 25f));
        P(PrimitiveType.Cube, "AlaDer", t, new Vector3(1.1f, 0.15f, 0f), new Vector3(1.0f, 0.3f, 0.3f), M("Enemigo"), new Vector3(0f, 0f, -25f));
        P(PrimitiveType.Cube, "Canon", t, new Vector3(0f, -0.55f, 0f), new Vector3(0.2f, 0.6f, 0.2f), M("EnemigoLuz"));

        var col = raiz.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(1.9f, 1.1f, 0.6f);

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;

        var cazador = raiz.AddComponent<Cazador>();
        cazador.prefabBala = prefabBalaEnemiga;
        return GuardarPrefab(raiz, "Cazador");
    }

    static GameObject CrearPrefabPoder(string nombre, PowerUp.Tipo tipo, string claveMaterial)
    {
        var raiz = new GameObject(nombre);
        Transform t = raiz.transform;

        P(PrimitiveType.Sphere, "Nucleo", t, Vector3.zero, new Vector3(0.7f, 0.7f, 0.7f), M(claveMaterial));
        P(PrimitiveType.Cube, "Aro1", t, Vector3.zero, new Vector3(1.1f, 1.1f, 0.15f), M(claveMaterial));
        P(PrimitiveType.Cube, "Aro2", t, Vector3.zero, new Vector3(1.1f, 1.1f, 0.15f), M(claveMaterial), new Vector3(0f, 0f, 45f));

        var col = raiz.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f;

        var rb = raiz.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = false;

        var poder = raiz.AddComponent<PowerUp>();
        poder.tipo = tipo;
        return GuardarPrefab(raiz, nombre);
    }

    // =====================================================================
    //  CAMARA Y LUCES
    // =====================================================================
    static void ConfigurarCamaraYLuz()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.06f);
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
        }

        // Luz principal: viene desde arriba-izquierda-adelante para dar volumen a las formas
        GameObject solGO = GameObject.Find("Directional Light");
        if (solGO != null)
        {
            solGO.transform.rotation = Quaternion.Euler(40f, 25f, 0f);
            Light sol = solGO.GetComponent<Light>();
            if (sol != null)
            {
                sol.color = new Color(1f, 0.96f, 0.9f);
                sol.intensity = 1.3f;
                sol.shadows = LightShadows.None;
            }
        }

        // Luz ambiente azulada (el espacio)
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.26f, 0.40f);
    }

    // =====================================================================
    //  INTERFAZ
    // =====================================================================
    static void ConstruirInterfaz(GameManager gm)
    {
        // Canvas
        var canvasGO = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        // EventSystem (necesario para que funcionen los botones con el mouse)
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        System.Type tipoNuevo = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (tipoNuevo != null)
        {
            Component modulo = esGO.AddComponent(tipoNuevo);
            var metodo = tipoNuevo.GetMethod("AssignDefaultActions");
            if (metodo != null) metodo.Invoke(modulo, null);
        }
        else
        {
            esGO.AddComponent<StandaloneInputModule>();
        }

        Color cian = new Color(0.3f, 0.95f, 1f);
        Color blanco = Color.white;
        Color amarillo = new Color(1f, 0.9f, 0.2f);
        Color rojo = new Color(1f, 0.3f, 0.3f);
        Color fondoOscuro = new Color(0f, 0f, 0.05f, 0.7f);
        Color botonColor = new Color(0.1f, 0.45f, 0.7f, 1f);
        Vector2 centro = new Vector2(0.5f, 0.5f);
        Vector2 botonTam = new Vector2(480f, 90f);

        // ---------- MENU PRINCIPAL ----------
        GameObject menu = CrearPanel("PanelMenu", canvasGO.transform, fondoOscuro, true);
        CrearTexto("Titulo", menu.transform, "STAR RUSH", 150, TextAnchor.MiddleCenter, cian, centro, new Vector2(0, 340), new Vector2(1400, 180));
        CrearTexto("Subtitulo", menu.transform, "Esquiva asteroides, derrota cazadores y recoge estrellas", 46, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, 225), new Vector2(1600, 70));
        gm.botonJugar = CrearBoton("BotonJugar", menu.transform, "JUGAR", new Vector2(0, 110), botonTam, botonColor);
        gm.botonOpciones = CrearBoton("BotonOpciones", menu.transform, "OPCIONES", new Vector2(0, 0), botonTam, botonColor);
        gm.botonAyuda = CrearBoton("BotonAyuda", menu.transform, "CÓMO JUGAR", new Vector2(0, -110), botonTam, botonColor);
        gm.botonIntro = CrearBoton("BotonIntro", menu.transform, "VER INTRO", new Vector2(0, -220), botonTam, botonColor);
        gm.botonSalir = CrearBoton("BotonSalir", menu.transform, "SALIR", new Vector2(0, -330), botonTam, botonColor);
        CrearTexto("Pista", menu.transform, "ENTER para jugar     A / D o FLECHAS: mover     ESPACIO: disparar     P: pausa", 32, TextAnchor.MiddleCenter, amarillo, centro, new Vector2(0, -430), new Vector2(1800, 50));
        CrearTexto("Equipo", menu.transform, "Equipo: escribe aquí los nombres de los integrantes", 30, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, -490), new Vector2(1800, 50));

        // ---------- OPCIONES ----------
        GameObject opciones = CrearPanel("PanelOpciones", canvasGO.transform, fondoOscuro, true);
        CrearTexto("TituloOpciones", opciones.transform, "OPCIONES", 120, TextAnchor.MiddleCenter, cian, centro, new Vector2(0, 320), new Vector2(1200, 150));
        gm.textoMusica = CrearTexto("TextoMusica", opciones.transform, "MÚSICA: 70%", 54, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, 150), new Vector2(700, 80));
        gm.botonMusicaMenos = CrearBoton("MusicaMenos", opciones.transform, "-", new Vector2(-480, 150), new Vector2(120, 90), botonColor);
        gm.botonMusicaMas = CrearBoton("MusicaMas", opciones.transform, "+", new Vector2(480, 150), new Vector2(120, 90), botonColor);
        gm.textoEfectos = CrearTexto("TextoEfectos", opciones.transform, "EFECTOS: 80%", 54, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, 30), new Vector2(700, 80));
        gm.botonEfectosMenos = CrearBoton("EfectosMenos", opciones.transform, "-", new Vector2(-480, 30), new Vector2(120, 90), botonColor);
        gm.botonEfectosMas = CrearBoton("EfectosMas", opciones.transform, "+", new Vector2(480, 30), new Vector2(120, 90), botonColor);
        gm.botonPantalla = CrearBoton("BotonPantalla", opciones.transform, "PANTALLA COMPLETA", new Vector2(0, -110), new Vector2(760, 90), botonColor);
        gm.textoPantalla = gm.botonPantalla.GetComponentInChildren<Text>();
        gm.botonOpcionesVolver = CrearBoton("BotonVolverOpciones", opciones.transform, "VOLVER", new Vector2(0, -270), botonTam, botonColor);

        // ---------- COMO JUGAR ----------
        GameObject ayuda = CrearPanel("PanelAyuda", canvasGO.transform, fondoOscuro, true);
        CrearTexto("TituloAyuda", ayuda.transform, "CÓMO JUGAR", 110, TextAnchor.MiddleCenter, cian, centro, new Vector2(0, 380), new Vector2(1200, 140));
        CrearTexto("TextoAyuda", ayuda.transform,
            "A / D o FLECHAS: mover la nave        ESPACIO: disparar        P: pausa\n\n" +
            "Destruye asteroides y naves Cazadoras para ganar puntos.\n" +
            "Encadena eliminaciones sin que te golpeen y sube el COMBO (hasta x4).\n" +
            "Cada 5 estrellas recogidas te dan una vida extra.\n\n" +
            "PODERES:   AZUL = escudo      VERDE = disparo triple      NARANJA = bomba\n\n" +
            "Cada 300 puntos subes de nivel y todo se vuelve más difícil.",
            40, TextAnchor.UpperCenter, blanco, centro, new Vector2(0, 90), new Vector2(1750, 650));
        gm.botonAyudaVolver = CrearBoton("BotonVolverAyuda", ayuda.transform, "VOLVER", new Vector2(0, -400), botonTam, botonColor);

        // ---------- HUD ----------
        GameObject hud = CrearPanel("PanelHUD", canvasGO.transform, Color.clear, false);
        gm.textoPuntos = CrearTexto("TextoPuntos", hud.transform, "PUNTOS: 0", 52, TextAnchor.UpperLeft, blanco, new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 70));
        gm.textoRecord = CrearTexto("TextoRecord", hud.transform, "RÉCORD: 0", 36, TextAnchor.UpperLeft, amarillo, new Vector2(0, 1), new Vector2(40, -100), new Vector2(700, 50));
        gm.textoNivel = CrearTexto("TextoNivel", hud.transform, "NIVEL 1", 52, TextAnchor.UpperCenter, cian, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(500, 70));
        gm.textoCombo = CrearTexto("TextoCombo", hud.transform, "", 44, TextAnchor.UpperCenter, amarillo, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(700, 60));
        gm.textoVidas = CrearTexto("TextoVidas", hud.transform, "VIDAS: 3", 52, TextAnchor.UpperRight, rojo, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 70));
        gm.textoPoderes = CrearTexto("TextoPoderes", hud.transform, "", 38, TextAnchor.LowerLeft, cian, new Vector2(0, 0), new Vector2(40, 30), new Vector2(1000, 60));
        gm.textoBanner = CrearTexto("TextoBanner", hud.transform, "NIVEL 2", 100, TextAnchor.MiddleCenter, amarillo, centro, new Vector2(0, 200), new Vector2(1500, 140));
        gm.textoBanner.gameObject.SetActive(false);

        // ---------- PAUSA ----------
        GameObject pausa = CrearPanel("PanelPausa", canvasGO.transform, fondoOscuro, true);
        CrearTexto("TituloPausa", pausa.transform, "PAUSA", 130, TextAnchor.MiddleCenter, cian, centro, new Vector2(0, 200), new Vector2(1000, 160));
        CrearTexto("AyudaPausa", pausa.transform, "Pulsa P para continuar", 44, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, 90), new Vector2(1000, 70));
        gm.botonReanudar = CrearBoton("BotonReanudar", pausa.transform, "CONTINUAR", new Vector2(0, -30), botonTam, botonColor);
        gm.botonMenuPausa = CrearBoton("BotonMenuPausa", pausa.transform, "MENÚ PRINCIPAL", new Vector2(0, -160), botonTam, botonColor);

        // ---------- GAME OVER ----------
        GameObject over = CrearPanel("PanelGameOver", canvasGO.transform, new Color(0.1f, 0f, 0f, 0.78f), true);
        CrearTexto("TituloGameOver", over.transform, "GAME OVER", 140, TextAnchor.MiddleCenter, rojo, centro, new Vector2(0, 260), new Vector2(1400, 180));
        gm.textoFinal = CrearTexto("TextoFinal", over.transform, "PUNTOS: 0\nNIVEL: 1\nRÉCORD: 0", 56, TextAnchor.MiddleCenter, blanco, centro, new Vector2(0, 60), new Vector2(1000, 240));
        gm.botonReintentar = CrearBoton("BotonReintentar", over.transform, "REINTENTAR", new Vector2(0, -130), botonTam, botonColor);
        gm.botonMenuFin = CrearBoton("BotonMenuFin", over.transform, "MENÚ PRINCIPAL", new Vector2(0, -260), botonTam, botonColor);
        CrearTexto("AyudaGameOver", over.transform, "o pulsa ESPACIO para reintentar", 36, TextAnchor.MiddleCenter, amarillo, centro, new Vector2(0, -360), new Vector2(1200, 60));

        gm.panelMenu = menu;
        gm.panelOpciones = opciones;
        gm.panelAyuda = ayuda;
        gm.panelHUD = hud;
        gm.panelPausa = pausa;
        gm.panelGameOver = over;
    }

    static GameObject CrearPanel(string nombre, Transform padre, Color color, bool conFondo)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        if (conFondo)
        {
            var img = go.AddComponent<Image>();
            img.color = color;
        }
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return go;
    }

    static Text CrearTexto(string nombre, Transform padre, string contenido, int tamano, TextAnchor alineacion,
                           Color color, Vector2 ancla, Vector2 posicion, Vector2 tamanoCaja)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = contenido;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var rt = t.rectTransform;
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = ancla;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamanoCaja;
        return t;
    }

    static Button CrearBoton(string nombre, Transform padre, string texto, Vector2 posicion, Vector2 tamano, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        var boton = go.AddComponent<Button>();
        boton.targetGraphic = img;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = posicion;
        rt.sizeDelta = tamano;

        CrearTexto("Texto", go.transform, texto, 44, TextAnchor.MiddleCenter, Color.white,
                   new Vector2(0.5f, 0.5f), Vector2.zero, tamano);
        return boton;
    }

    // =====================================================================
    //  HERRAMIENTAS
    // =====================================================================
    // Crea un primitivo sin collider (el collider lo ponemos solo en la raiz de cada prefab)
    static GameObject P(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        return P(tipo, nombre, padre, pos, escala, mat, Vector3.zero);
    }

    static GameObject P(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat, Vector3 rot)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = rot;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static GameObject GuardarPrefab(GameObject temporal, string nombre)
    {
        string ruta = Raiz + "/Prefabs/" + nombre + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temporal, ruta);
        Object.DestroyImmediate(temporal);
        return prefab;
    }

    static AudioClip Clip(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + nombre + ".wav");
    }

    static void CrearCarpetas()
    {
        if (!AssetDatabase.IsValidFolder(Raiz)) AssetDatabase.CreateFolder("Assets", "StarRush");
        foreach (string sub in new string[] { "Prefabs", "Materiales", "Escenas" })
            if (!AssetDatabase.IsValidFolder(Raiz + "/" + sub)) AssetDatabase.CreateFolder(Raiz, sub);
    }

    // Pone los shaders que usamos por codigo en la lista "Always Included Shaders",
    // para que tambien funcionen en el build (.exe) y no salgan en rosa.
    public static void IncluirShadersBasicos()
    {
        IncluirShader("Universal Render Pipeline/Lit");
        IncluirShader("Universal Render Pipeline/Unlit");
        IncluirShader("StarRush/Nebulosa");
    }

    static void IncluirShader(string nombre)
    {
        Shader sh = Shader.Find(nombre);
        if (sh == null) return;
        Object gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (gs == null) return;

        var so = new SerializedObject(gs);
        SerializedProperty lista = so.FindProperty("m_AlwaysIncludedShaders");
        if (lista == null) return;
        for (int i = 0; i < lista.arraySize; i++)
            if (lista.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;

        lista.arraySize++;
        lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = sh;
        so.ApplyModifiedProperties();
    }

    // ---- Materiales: con luz (Lit) y brillo propio (emision). Funciona en URP y en Built-in ----
    static Material M(string nombre) { return materiales[nombre]; }

    static void CrearMateriales()
    {
        materiales.Clear();
        Brillante("Cian", new Color(0.2f, 0.9f, 1f), 0.5f);
        Brillante("Blanco", new Color(0.95f, 0.98f, 1f), 0.6f);
        Brillante("Naranja", new Color(1f, 0.5f, 0.1f), 3.0f);
        Brillante("Amarillo", new Color(1f, 0.9f, 0.2f), 2.5f);
        Brillante("Bala", new Color(1f, 1f, 0.45f), 3.5f);
        Brillante("Asteroide", new Color(1f, 0.38f, 0.25f), 0.25f);
        Brillante("Crater", new Color(0.4f, 0.12f, 0.1f), 0f);
        Brillante("Enemigo", new Color(0.85f, 0.12f, 0.3f), 0.5f);
        Brillante("EnemigoLuz", new Color(1f, 0.8f, 0.2f), 2.5f);
        Brillante("BalaEnemiga", new Color(1f, 0.15f, 0.1f), 3.5f);
        Brillante("PoderAzul", new Color(0.3f, 0.8f, 1f), 2.5f);
        Brillante("PoderVerde", new Color(0.3f, 1f, 0.4f), 2.5f);
        Brillante("PoderNaranja", new Color(1f, 0.5f, 0.1f), 2.5f);
        SinLuz("EstrellaFondo", new Color(0.8f, 0.85f, 1f));
        CrearNebulosa();
    }

    static Shader BuscarShaderLit()
    {
        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null)
            sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        return sh;
    }

    static Shader BuscarShaderUnlit()
    {
        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null)
            sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        return sh;
    }

    static void Brillante(string nombre, Color color, float emision)
    {
        var mat = new Material(BuscarShaderLit());
        mat.name = nombre;
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.4f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.4f);
        if (emision > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(mat, Raiz + "/Materiales/" + nombre + ".mat");
        materiales[nombre] = mat;
    }

    static void SinLuz(string nombre, Color color)
    {
        var mat = new Material(BuscarShaderUnlit());
        mat.name = nombre;
        mat.color = color;
        AssetDatabase.CreateAsset(mat, Raiz + "/Materiales/" + nombre + ".mat");
        materiales[nombre] = mat;
    }

    // Material con el shader propio de nebulosa (si no esta disponible, usa un fondo liso)
    static void CrearNebulosa()
    {
        Shader sh = Shader.Find("StarRush/Nebulosa");
        Material mat;
        if (sh != null && sh.isSupported)
        {
            mat = new Material(sh);
        }
        else
        {
            mat = new Material(BuscarShaderUnlit());
            mat.color = new Color(0.03f, 0.02f, 0.12f);
        }
        mat.name = "Nebulosa";
        AssetDatabase.CreateAsset(mat, Raiz + "/Materiales/Nebulosa.mat");
        materiales["Nebulosa"] = mat;
    }
}
