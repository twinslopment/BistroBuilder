using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.Marmiton;
using BistroBuilder.Marmiton.Editor;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BistroBuilder.Cocinero.Editor
{
    /// <summary>
    /// Monta el cocinero a partir de los FBX de BB Anim Studio: importacion, materiales, animator, objetos y perfil del juego.
    /// Se puede repetir las veces que haga falta (menu Bistro Builder > Cocinero > Montar).
    /// </summary>
    public static class CocineroMontaje
    {
        private const string Raiz = "Assets/Art/Characters/MeshyCook";
        private const string Objetos = Raiz + "/Objetos/";
        private const string Mat = Raiz + "/Materiales/";
        private const string Prefabs = Raiz + "/Prefabs/";
        private const string Personaje = Raiz + "/MeshyCook_gestos.fbx";
        private const string Perfil = "Assets/Resources/BistroBuilder/Kitchen/CocineroPerfil.asset";
        private const string Plato = MarmitonMontaje.Raiz + "/Prefabs/MarmitonPlato.prefab";

        // clip: (nombre en el juego, primer fotograma, ultimo, bucle). Los tramos coinciden con los de cocinero_pistas.json.
        private static readonly Dictionary<string, (string nombre, int desde, int hasta, bool bucle)> Clips = new Dictionary<string, (string, int, int, bool)>
        {
            { "BBAS_Idle_Loop_PiesFijos", ("Reposo", 0, 0, true) },
            { "BBAS_Walk_Loop", ("Andar", 0, 0, true) },
            { "BBAS_G_Cocinero_Cortar", ("Cortar", 1, 87, true) },
            { "BBAS_G_Cocinero_EmplatarEspatula", ("EmplatarEspatula", 1, 128, false) },
            { "BBAS_G_Cocinero_CogerSarten", ("CogerSarten", 1, 46, false) },
            { "BBAS_G_Cocinero_Cocinar", ("Cocinar", 1, 55, true) },
            { "BBAS_G_Cocinero_DejarSarten", ("DejarSarten", 20, 74, false) },
            { "BBAS_G_Cocinero_EncenderFuego", ("EncenderFuego", 1, 92, false) },
            { "BBAS_G_Cocinero_ApagarFuego", ("ApagarFuego", 1, 92, false) },
            { "BBAS_G_Cocinero_Sazonar", ("Sazonar", 1, 152, false) },
            { "BBAS_G_Cocinero_RemoverOlla", ("RemoverOlla", 1, 65, true) }
        };

        [MenuItem("Bistro Builder/Cocinero/Montar")]
        public static void Montar()
        {
            foreach (string c in new[] { Mat, Prefabs, Path.GetDirectoryName(Perfil) }) Directory.CreateDirectory(c);
            AssetDatabase.Refresh();
            ImportarPersonaje();
            foreach (string f in Directory.GetFiles(Objetos, "*.fbx"))
            {
                var m = (ModelImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = false;
                m.SaveAndReimport();
            }
            foreach (string f in Directory.GetFiles(Objetos, "*_MetallicSmoothness.png"))
                MarmitonMontaje.Textura(f.Replace('\\', '/'), t => { t.sRGBTexture = false; t.alphaIsTransparency = false; });
            MarmitonMontaje.Textura(Raiz + "/vapor.png", t => { t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; });
            MarmitonMontaje.Textura(Raiz + "/Cocinero_Normal.png", t => t.textureType = TextureImporterType.NormalMap);

            Material piel = MarmitonMontaje.Lit(Mat + "Cocinero", Raiz + "/Cocinero_BaseColor.jpg", null, Raiz + "/Cocinero_Normal.png", 0f, 0.22f);
            Material zanahoria = Pintado("zanahoria"), cebolla = Pintado("cebolla"), filete = Pintado("pieza");
            Material cebollaDentro = MarmitonMontaje.Lit(Mat + "CebollaInterior", null, null, null, 0f, 0.45f, new Color(0.93f, 0.91f, 0.80f));
            Material zanahoriaDentro = MarmitonMontaje.Lit(Mat + "ZanahoriaInterior", null, null, null, 0f, 0.45f, new Color(0.95f, 0.50f, 0.13f));
            Material caldo = MarmitonMontaje.Lit(Mat + "Caldo", null, null, null, 0f, 0.86f, new Color(0.66f, 0.36f, 0.12f));
            Material mando = MarmitonMontaje.Lit(Mat + "Mando", null, null, null, 0f, 0.4f, new Color(0.05f, 0.05f, 0.055f));
            Material vapor = MarmitonMontaje.Particula(Mat + "Vapor", Raiz + "/vapor.png");
            Material llama = MarmitonMontaje.Particula(Mat + "Llama", Raiz + "/vapor.png");
            // La llama suma luz en vez de taparla.
            llama.SetFloat("_Blend", 2f);
            llama.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);

            var materiales = new Dictionary<string, Material[]>
            {
                { "tabla", new[] { Pintado("tabla") } },
                { "picado", new[] { cebolla, cebollaDentro, zanahoria, zanahoriaDentro } },
                { "cuchillo", new[] { Pintado("cuchillo") } }, { "zanahoria", new[] { zanahoria } }, { "espatula", new[] { Pintado("espatula") } },
                { "pieza", new[] { filete } }, { "comida", new[] { filete } }, { "olla", new[] { Pintado("olla") } }, { "caldo", new[] { caldo } },
                { "cucharon", new[] { Pintado("cucharon") } }, { "salero", new[] { Pintado("salero") } }, { "mando", new[] { mando } },
                { "sarten", new[] { Pintado("sarten_acero"), Pintado("sarten_antiadherente"), Pintado("sarten_mango") } }
            };
            var objetos = new List<CocineroPerfil.Objeto>
            {
                new CocineroPerfil.Objeto { nombre = "plato", prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Plato) }
            };
            foreach (string f in Directory.GetFiles(Objetos, "*.fbx"))
            {
                string n = Path.GetFileNameWithoutExtension(f);
                objetos.Add(new CocineroPerfil.Objeto { nombre = n, prefab = Envolver(n, f.Replace('\\', '/'), materiales) });
            }

            CocineroDatos datos = Crear<CocineroDatos>(Raiz + "/CocineroDatos.asset");
            JsonUtility.FromJsonOverwrite(File.ReadAllText(Raiz + "/cocinero_pistas.json"), datos);
            EditorUtility.SetDirty(datos);
            var perfil = Crear<CocineroPerfil>(Perfil);
            perfil.Configurar(PrefabCocinero(piel, CrearAnimator()), datos, objetos.ToArray(), vapor, llama);
            EditorUtility.SetDirty(perfil);
            AssetDatabase.SaveAssets();
            foreach (CocineroDatos.Gesto g in datos.gestos)
                foreach (MarmitonDatosGestos.Pieza p in g.piezas)
                    if (perfil.Prefab(p.nombre) == null) Debug.LogError("COCINERO: falta el objeto " + p.nombre + " de " + g.gesto);
            Debug.Log("COCINERO_MONTAJE=PASS|" + objetos.Count + " objetos|" + datos.gestos.Length + " gestos");
        }

        private static Material Pintado(string n) =>
            MarmitonMontaje.Lit(Mat + n, Objetos + n + "_BaseColor.png", Objetos + n + "_MetallicSmoothness.png", null, 1f, 1f);

        private static void ImportarPersonaje()
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(Personaje);
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            imp.animationRotationError = 0.1f;
            imp.animationPositionError = 0.05f;
            imp.animationScaleError = 0.5f;
            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation c in imp.defaultClipAnimations)
            {
                string corto = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                if (!Clips.TryGetValue(corto, out (string nombre, int desde, int hasta, bool bucle) q) || clips.Any(x => x.name == q.nombre)) continue;
                Debug.Log($"COCINERO_CLIP|{q.nombre}|{c.firstFrame}-{c.lastFrame}");
                if (q.hasta > 0)
                {
                    float primero = c.firstFrame;
                    c.firstFrame = primero + q.desde - 1;
                    c.lastFrame = primero + q.hasta - 1;
                }
                c.name = q.nombre;
                c.loopTime = q.bucle;
                clips.Add(c);
            }
            if (clips.Count < Clips.Count)
                Debug.LogError("COCINERO: faltan clips en el FBX: " + string.Join(", ", imp.defaultClipAnimations.Select(x => x.takeName)));
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();
        }

        private static AnimatorController CrearAnimator()
        {
            string ruta = Raiz + "/Cocinero.controller";
            AssetDatabase.DeleteAsset(ruta);
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            AnimatorStateMachine m = c.layers[0].stateMachine;
            foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(Personaje).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__")))
            {
                AnimatorState s = m.AddState(clip.name);
                s.motion = clip;
                s.writeDefaultValues = true;
                // El FBX sale a 24 fps y los gestos estan hechos a 30.
                s.speed = MarmitonDatosGestos.FotogramasPorSegundo / clip.frameRate;
                if (clip.name == "Reposo") m.defaultState = s;
            }
            return c;
        }

        private static GameObject Envolver(string nombre, string fbx, Dictionary<string, Material[]> materiales)
        {
            var o = new GameObject("Cocinero_" + nombre);
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            modelo.transform.SetParent(o.transform, false);
            foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
            {
                string clave = materiales.Keys.First(k => r.name.StartsWith(k));
                r.sharedMaterials = r.sharedMaterials.Select((_, i) => materiales[clave][Mathf.Min(i, materiales[clave].Length - 1)]).ToArray();
            }
            GameObject p = PrefabUtility.SaveAsPrefabAsset(o, Prefabs + o.name + ".prefab");
            Object.DestroyImmediate(o);
            return p;
        }

        private static GameObject PrefabCocinero(Material piel, RuntimeAnimatorController control)
        {
            var o = new GameObject("Cocinero");
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Personaje));
            modelo.transform.SetParent(o.transform, false);
            foreach (SkinnedMeshRenderer r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterials = Enumerable.Repeat(piel, r.sharedMaterials.Length).ToArray();
                r.updateWhenOffscreen = true;
            }
            var a = modelo.GetComponent<Animator>();
            a.runtimeAnimatorController = control;
            a.applyRootMotion = false;
            var s = new SerializedObject(o.AddComponent<CocineroGestos>());
            s.FindProperty("animator").objectReferenceValue = a;
            s.ApplyModifiedPropertiesWithoutUndo();
            GameObject p = PrefabUtility.SaveAsPrefabAsset(o, Prefabs + "Cocinero.prefab");
            Object.DestroyImmediate(o);
            return p;
        }

        private static T Crear<T>(string ruta) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(ruta);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, ruta);
            return a;
        }
    }
}
