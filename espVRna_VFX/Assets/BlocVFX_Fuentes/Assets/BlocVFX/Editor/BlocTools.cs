#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlocVFX.Editor
{
    internal static class BlocTools
    {
        const string Base = "Assets/BlocVFX";
        const string Menu = "Herramientas/Bloc VFX/";
        static string[] Paths()
        {
            string[] ids = AssetDatabase.FindAssets("t:Prefab",new[]{Base+"/Prefabs"});
            string[] paths = Array.ConvertAll(ids,AssetDatabase.GUIDToAssetPath);
            Array.Sort(paths,StringComparer.Ordinal);
            return paths;
        }

        [MenuItem(Menu+"Comprobar paquete")]
        public static void Validate()
        {
            if (!(GraphicsSettings.currentRenderPipeline is RenderPipelineAsset asset) ||
                asset.GetType().Name!="UniversalRenderPipelineAsset")
                throw new InvalidOperationException("Bloc VFX necesita URP en el nivel de calidad activo.");
            var paths=Paths();
            if (paths.Length!=11) throw new InvalidDataException("Deben existir 11 prefabs en "+Base+"/Prefabs.");
            int total=0;
            for (int i=0; i<paths.Length;i++)
            {
                string path=paths[i];
                GameObject go=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!go.TryGetComponent(out BlocEffect fx) || (int)fx.kind!=i)
                        throw new InvalidDataException(path+" · Efecto o índice incorrecto.");
                    if (i==8 && (fx.route==null || fx.route.Length<4 || Array.Exists(fx.route,x=>x==null)))
                        throw new InvalidDataException(path+" · Ruta incompleta.");
                    var layers=go.GetComponentsInChildren<BlocLayer>(true);
                    if (layers.Length<2) throw new InvalidDataException(path+" · Faltan capas.");
                    foreach (var l in layers)
                    {
                        if (!l.material || !l.material.shader || !l.material.shader.isSupported ||
                            ShaderUtil.ShaderHasError(l.material.shader))
                            throw new InvalidDataException(path+" · Revisa el material de "+l.name);
                        if (l.material.GetFloat("_Mode")<3.5f)
                        {
                            Texture tex=l.material.GetTexture("_MainTex");
                            if (!tex || tex.width<1024 || tex.height!=tex.width)
                                throw new InvalidDataException(path+" · Atlas ausente o reducido a menos de 1024 px.");
                        }
                        l.Prepare();
                        if (!l.System || !l.System.TryGetComponent(out ParticleSystemRenderer renderer) ||
                            renderer.sharedMaterial!=l.material || l.System.main.maxParticles!=l.capacity)
                            throw new InvalidDataException(path+" · Error al montar "+l.name);
                        total++;
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(go); }
            }
            Debug.Log($"Bloc VFX · 11 prefabs y {total} capas comprobados. Abre Demo/BlocDemo y pulsa Play para comprobar la imagen.");
        }

        [MenuItem(Menu+"Crear copias con Particle System")]
        static void BuildCopies()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Sal de Play antes de guardar prefabs.");
            Validate();
            string folder=AssetDatabase.GenerateUniqueAssetPath("Assets/BlocVFX_Natius");
            string guid=AssetDatabase.CreateFolder("Assets",Path.GetFileName(folder));
            folder=AssetDatabase.GUIDToAssetPath(guid);
            foreach (var path in Paths())
            {
                GameObject go=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (var layer in go.GetComponentsInChildren<BlocLayer>(true)) layer.Prepare();
                    string dest=folder+"/"+Path.GetFileName(path);
                    PrefabUtility.SaveAsPrefabAsset(go,dest,out bool success);
                    if (!success) throw new IOException("No se pudo guardar "+dest);
                }
                finally { PrefabUtility.UnloadPrefabContents(go); }
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
            Debug.Log("Bloc VFX · Copias creadas en "+folder+". Mantén los componentes BlocEffect y BlocLayer.");
        }
    }

    [CustomEditor(typeof(BlocEffect))]
    internal sealed class BlocEffectInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var fx=(BlocEffect)target;
            EditorGUILayout.HelpBox("El padre controla la dinámica. Ajusta la emisión, el tamaño, el color y la opacidad en cada hijo BlocLayer. Pulsa Play para ver el efecto.",MessageType.Info);
            DrawDefaultInspector();
            if (!Application.isPlaying || !fx.isActiveAndEnabled || fx.Layers==null) return;
            int n=0;
            foreach (var layer in fx.Layers) if (layer) n+=layer.LiveCount;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Partículas activas",n.ToString());
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reiniciar")) fx.RestartEffect();
            if (GUILayout.Button("Detener")) fx.StopEffect();
            if (GUILayout.Button("Limpiar")) fx.StopEffect(true);
            EditorGUILayout.EndHorizontal();
        }
    }
}
#endif
