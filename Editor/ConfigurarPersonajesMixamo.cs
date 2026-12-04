// ─────────────────────────────────────────────────────────────
// ConfigurarPersonajesMixamo.cs  (va en la carpeta Assets/Editor)
//
// Configura solos los archivos de Mixamo cuando los arrastras a:
//   Assets/Resources/Personajes   → personajes
//   Assets/Resources/Animaciones  → animaciones
//
// Hace automáticamente lo que normalmente se hace a mano:
//   - Rig → Animation Type: Humanoid
//   - Animaciones en bucle (Loop Time) y sin desplazarse del asiento
//   - Extrae las texturas de cada personaje a su propia carpeta
// ─────────────────────────────────────────────────────────────
using System.IO;
using UnityEditor;
using UnityEngine;

public class ConfigurarPersonajesMixamo : AssetPostprocessor
{
    private static bool EsPersonaje(string ruta) { return ruta.Replace('\\', '/').Contains("/Resources/Personajes/"); }
    private static bool EsAnimacion(string ruta) { return ruta.Replace('\\', '/').Contains("/Resources/Animaciones/"); }

    private void OnPreprocessModel()
    {
        if (!EsPersonaje(assetPath) && !EsAnimacion(assetPath)) return;
        var importador = (ModelImporter)assetImporter;
        if (importador.animationType != ModelImporterAnimationType.Human)
        {
            importador.animationType = ModelImporterAnimationType.Human;
            importador.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
        if (EsAnimacion(assetPath))
        {
            // En las animaciones no hacen falta materiales
            importador.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }

    // Las texturas de relieve (Normal) se marcan como Normal Map
    private void OnPreprocessTexture()
    {
        if (!EsPersonaje(assetPath)) return;
        if (Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant().Contains("normal"))
            ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
    }

    private void OnPreprocessAnimation()
    {
        if (!EsAnimacion(assetPath)) return;
        var importador = (ModelImporter)assetImporter;
        var clips = importador.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = true;
            c.lockRootRotation = true;        // no gira
            c.lockRootHeightY = true;         // no sube ni baja
            c.lockRootPositionXZ = true;      // no se desplaza
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
        }
        importador.clipAnimations = clips;
    }

    private static void OnPostprocessAllAssets(string[] importados, string[] borrados, string[] movidos, string[] origenes)
    {
        foreach (var ruta in importados)
        {
            if (!EsPersonaje(ruta) || !ruta.ToLowerInvariant().EndsWith(".fbx")) continue;
            string rutaFija = ruta;
            EditorApplication.delayCall += () => ExtraerTexturas(rutaFija);
        }
    }

    private static void ExtraerTexturas(string ruta)
    {
        var importador = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (importador == null) return;
        string carpetaPadre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        string nombre = "Texturas_" + Path.GetFileNameWithoutExtension(ruta);
        string carpeta = carpetaPadre + "/" + nombre;
        if (AssetDatabase.IsValidFolder(carpeta)) return;   // ya se extrajeron antes

        AssetDatabase.CreateFolder(carpetaPadre, nombre);
        if (importador.ExtractTextures(carpeta))
        {
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
            Debug.Log("Voces que Transforman: texturas extraídas para " + Path.GetFileName(ruta));
        }
    }
}
