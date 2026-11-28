// PostProceso.cs
// Efectos de pantalla (post-procesado de URP) creados por codigo:
//   Bloom (resplandor en lo que brilla), Vineta (bordes oscuros) y ajuste de color.
// Va en un objeto de la escena; se activa solo al empezar.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostProceso : MonoBehaviour
{
    public float bloom = 1.2f;
    public float vineta = 0.3f;

    void Start()
    {
        // Activar el post-procesado en la camara
        Camera cam = Camera.main;
        if (cam != null)
        {
            UniversalAdditionalCameraData datos = cam.GetComponent<UniversalAdditionalCameraData>();
            if (datos == null) datos = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            datos.renderPostProcessing = true;
        }

        // Volumen global con los efectos
        Volume volumen = gameObject.AddComponent<Volume>();
        volumen.isGlobal = true;
        volumen.priority = 5f;

        VolumeProfile perfil = ScriptableObject.CreateInstance<VolumeProfile>();

        Bloom b = perfil.Add<Bloom>(true);
        b.threshold.Override(0.9f);
        b.intensity.Override(bloom);
        b.scatter.Override(0.65f);

        Vignette v = perfil.Add<Vignette>(true);
        v.intensity.Override(vineta);
        v.smoothness.Override(0.4f);

        ColorAdjustments c = perfil.Add<ColorAdjustments>(true);
        c.saturation.Override(12f);
        c.contrast.Override(8f);

        volumen.sharedProfile = perfil;
    }
}
