using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.Marmiton;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BistroBuilder.Marmiton.Editor
{
    /// <summary>
    /// Monta el marmiton a partir de los FBX: importacion, materiales, animator, prefabs, muebles del catalogo y perfil del juego.
    /// Se puede repetir las veces que haga falta (menu Bistro Builder > Marmiton > Montar).
    /// </summary>
    public static class MarmitonMontaje
    {
        public const string Raiz = "Assets/Art/Characters/MeshyMarmiton";
        private const string Muebles = Raiz + "/Muebles";
        private const string Efecto = Raiz + "/EfectoLavado";
        private const string Mat = Raiz + "/Materiales";
        private const string Prefabs = Raiz + "/Prefabs";
        private const string Personaje = Raiz + "/MeshyMarmiton_gestos.fbx";

        [MenuItem("Bistro Builder/Marmiton/Montar")]
        public static void Montar()
        {
            foreach (string c in new[] { Mat, Prefabs }) Directory.CreateDirectory(c);
            AssetDatabase.Refresh();
            ImportarModelos();
            ImportarTexturas();

            Material piel = Lit("Marmiton", Raiz + "/Marmiton_BaseColor.png", null, Raiz + "/Marmiton_Normal.png", 0f, 0.25f);
            Material lava = Lit("Lavavajillas", Muebles + "/lavavajillas_BaseColor.png", Muebles + "/lavavajillas_MetallicSmoothness.png", null, 1f, 1f);
            Material freg = Lit("Fregadero", Muebles + "/fregadero_BaseColor.png", Muebles + "/fregadero_MetallicSmoothness.png", null, 1f, 1f);
            Material espo = Lit("Esponja", Muebles + "/esponja_BaseColor.png", null, null, 0f, 0.05f);
            Material plat = Lit("Plato", null, null, null, 0f, 0.7f, new Color(0.93f, 0.93f, 0.91f));
            Material jabo = Lit("Jabon", null, null, null, 0f, 0.4f, new Color(0.95f, 0.97f, 1f));
            Material agua = Lit("Agua", null, null, null, 0f, 0.95f, new Color(0.50f, 0.74f, 0.80f, 0.5f), true);
            Material copo = Particula("EspumaCopo", Efecto + "/espuma_copo.png");
            Material pompa = Particula("Pompa", Efecto + "/pompa.png");

            MarmitonDatosGestos datos = CrearDatos();
            AnimatorController control = CrearAnimator();

            GameObject plato = Envolver("MarmitonPlato", Muebles + "/plato.fbx", new Dictionary<string, Material>(), plat);
            GameObject esponja = Envolver("MarmitonEsponja", Muebles + "/esponja.fbx", new Dictionary<string, Material> { { "jabon", jabo } }, espo);
            GameObject pLava = Mueble("Lavavajillas", "lavavajillas", new[] { "puerta", "cesta" }, new Dictionary<string, Material>(), lava, null, null);
            GameObject pFreg = Mueble("Fregadero", "fregadero", new string[0],
                new Dictionary<string, Material> { { "agua", agua }, { "chorro", agua }, { "espuma", jabo } }, freg, copo, pompa);
            GameObject pMarm = PrefabMarmiton(piel, control, datos, plato, esponja);
            AssetDatabase.SaveAssets();
            MarmitonCatalogo.Publicar(pMarm, pLava, pFreg);
            Debug.Log("MARMITON: montaje terminado en " + Raiz);
        }

        private static void ImportarModelos()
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
            var quiero = new Dictionary<string, (string nombre, bool bucle)>
            {
                { "BBAS_Idle_Loop_PiesFijos", ("Reposo", true) }, { "BBAS_Walk_Loop", ("Andar", true) },
                { "BBAS_G_Marmiton_AbrirLavavajillas", ("AbrirLavavajillas", false) }, { "BBAS_G_Marmiton_ColocarPlatos", ("ColocarPlatos", false) },
                { "BBAS_G_Marmiton_CerrarLavavajillas", ("CerrarLavavajillas", false) }, { "BBAS_G_Marmiton_PlatosAlFregadero", ("PlatosAlFregadero", false) },
                { "BBAS_G_Marmiton_LavarPlatos", ("LavarPlatos", true) }
            };
            var clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation c in imp.defaultClipAnimations)
            {
                string corto = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                if (!quiero.TryGetValue(corto, out (string nombre, bool bucle) q) || clips.Any(x => x.name == q.nombre)) continue;
                c.name = q.nombre;
                c.loopTime = q.bucle;
                clips.Add(c);
            }
            if (clips.Count < 7) Debug.LogError("MARMITON: faltan clips en el FBX: " + string.Join(", ", imp.defaultClipAnimations.Select(x => x.takeName)));
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();

            foreach (string n in new[] { "lavavajillas", "fregadero", "esponja", "plato" })
            {
                var m = (ModelImporter)AssetImporter.GetAtPath(Muebles + "/" + n + ".fbx");
                m.materialImportMode = ModelImporterMaterialImportMode.None;
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = false;
                m.SaveAndReimport();
            }
        }

        private static void ImportarTexturas()
        {
            Textura(Raiz + "/Marmiton_Normal.png", t => t.textureType = TextureImporterType.NormalMap);
            foreach (string n in new[] { "lavavajillas", "fregadero", "esponja" })
                Textura(Muebles + "/" + n + "_MetallicSmoothness.png", t => { t.sRGBTexture = false; t.alphaIsTransparency = false; });
            foreach (string n in new[] { "espuma_copo", "pompa" })
                Textura(Efecto + "/" + n + ".png", t => { t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; });
        }

        internal static void Textura(string ruta, System.Action<TextureImporter> cambio)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(ruta);
            cambio(t);
            t.SaveAndReimport();
        }

        private static Material Guardar(string nombre, Shader shader)
        {
            string ruta = (nombre.StartsWith("Assets/") ? nombre : Mat + "/" + nombre) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            return m;
        }

        internal static Material Lit(string nombre, string color, string metal, string normal, float metalico, float liso, Color? tinte = null, bool transparente = false)
        {
            Material m = Guardar(nombre, Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", tinte ?? Color.white);
            if (color != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            m.SetFloat("_Metallic", metalico);
            m.SetFloat("_Smoothness", liso);
            if (metal != null)
            {
                m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(metal));
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (normal != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.EnableKeyword("_NORMALMAP");
            }
            if (transparente) Transparente(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Material Particula(string nombre, string textura)
        {
            Material m = Guardar(nombre, Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(textura));
            m.SetColor("_BaseColor", Color.white);
            Transparente(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Transparente(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        private static MarmitonDatosGestos CrearDatos()
        {
            string ruta = Raiz + "/MarmitonDatosGestos.asset";
            var d = AssetDatabase.LoadAssetAtPath<MarmitonDatosGestos>(ruta);
            if (d == null)
            {
                d = ScriptableObject.CreateInstance<MarmitonDatosGestos>();
                AssetDatabase.CreateAsset(d, ruta);
            }
            JsonUtility.FromJsonOverwrite(File.ReadAllText(Raiz + "/marmiton_pistas.json"), d);
            EditorUtility.SetDirty(d);
            return d;
        }

        private static AnimatorController CrearAnimator()
        {
            string ruta = Raiz + "/Marmiton.controller";
            AssetDatabase.DeleteAsset(ruta);
            AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            AnimatorStateMachine m = c.layers[0].stateMachine;
            foreach (AnimationClip clip in AssetDatabase.LoadAllAssetsAtPath(Personaje).OfType<AnimationClip>().Where(x => !x.name.StartsWith("__")))
            {
                AnimatorState s = m.AddState(clip.name);
                s.motion = clip;
                s.writeDefaultValues = true;
                // El FBX sale a 24 fps y los gestos estan hechos a 30: sin esto van un 25 % mas lentos.
                s.speed = MarmitonDatosGestos.FotogramasPorSegundo / clip.frameRate;
                if (clip.name == "Reposo") m.defaultState = s;
            }
            return c;
        }

        private static GameObject Instancia(string fbx, Transform padre, Dictionary<string, Material> porNombre, Material resto)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            o.transform.SetParent(padre, false);
            foreach (Renderer r in o.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(porNombre.TryGetValue(r.name, out Material x) ? x : resto, r.sharedMaterials.Length).ToArray();
            return o;
        }

        private static GameObject GuardarPrefab(GameObject o)
        {
            GameObject p = PrefabUtility.SaveAsPrefabAsset(o, Prefabs + "/" + o.name + ".prefab");
            Object.DestroyImmediate(o);
            return p;
        }

        private static GameObject Envolver(string nombre, string fbx, Dictionary<string, Material> porNombre, Material resto)
        {
            var o = new GameObject(nombre);
            Instancia(fbx, o.transform, porNombre, resto);
            return GuardarPrefab(o);
        }

        private static Transform Hijo(GameObject o, string nombre) =>
            o.GetComponentsInChildren<Transform>(true).First(t => t.name == nombre);

        private static GameObject Mueble(string nombre, string pieza, string[] moviles, Dictionary<string, Material> porNombre, Material resto, Material copo, Material pompa)
        {
            var o = new GameObject(nombre);
            GameObject modelo = Instancia(Muebles + "/" + pieza + ".fbx", o.transform, porNombre, resto);
            EfectoLavado ef = null;
            if (copo != null)
            {
                ef = o.AddComponent<EfectoLavado>();
                ef.Configurar(Hijo(modelo, "agua").GetComponent<Renderer>(), Hijo(modelo, "espuma"), Hijo(modelo, "chorro").gameObject, copo, pompa, true);
            }
            o.AddComponent<MuebleMarmiton>().Configurar(pieza, moviles.Select(n => (n, Hijo(modelo, n))).ToArray(), ef);
            return GuardarPrefab(o);
        }

        private static void Poner(Object o, string campo, Object valor)
        {
            var s = new SerializedObject(o);
            s.FindProperty(campo).objectReferenceValue = valor;
            s.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject PrefabMarmiton(Material piel, RuntimeAnimatorController control, MarmitonDatosGestos datos, GameObject plato, GameObject esponja)
        {
            var o = new GameObject("Marmiton");
            GameObject modelo = Instancia(Personaje, o.transform, new Dictionary<string, Material>(), piel);
            var a = modelo.GetComponent<Animator>();
            a.runtimeAnimatorController = control;
            a.applyRootMotion = false;
            foreach (SkinnedMeshRenderer r in modelo.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
            var g = o.AddComponent<MarmitonGestos>();
            Poner(g, "animator", a);
            Poner(g, "datos", datos);
            Poner(g, "platoPrefab", plato);
            Poner(g, "esponjaPrefab", esponja);
            return GuardarPrefab(o);
        }
    }
}
