using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BistroBuilder.Editor.Savic;
using BistroBuilder.FurnitureFinishes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BistroBuilder.Marmiton.Editor
{
    /// <summary>
    /// Publica el lavavajillas y el fregadero del marmiton en el catalogo, prepara el "Fregadero doble" que ya existia
    /// para que tambien se pueda fregar en el y guarda el perfil que carga el juego. Se puede repetir.
    /// </summary>
    public static class MarmitonCatalogo
    {
        private const string Catalogo = "Assets/Data/Restaurant/EditMode/Catalog/RestaurantPlaceableCatalog_Main.asset";
        private const string FregaderoDoble = "Assets/Art/DiningCollection/Fregadero/Furniture.prefab";
        private const string Puesto = "PuestoMarmiton";
        private const string Perfil = "Assets/Resources/BistroBuilder/Kitchen/MarmitonPerfil.asset";

        public static void Publicar(GameObject marmiton, GameObject lavavajillas, GameObject fregadero)
        {
            // Los muebles se modelaron con el frente en +X; en el juego el frente es +Z.
            Mueble(lavavajillas, "Lavavajillas", "bb_kitchen_lavavajillas_01", "Lavavajillas",
                "Lavavajillas industrial de puerta abatible. El marmitón lo usa antes que el fregadero.", 980, false);
            Mueble(fregadero, "Fregadero", "bb_kitchen_fregadero_01", "Fregadero de una pila",
                "Fregadero de una pila para lavar a mano. Se coloca junto a una pared.", 320, true);
            PrepararFregaderoDoble(fregadero);

            Directory.CreateDirectory(Path.GetDirectoryName(Perfil));
            var perfil = Crear<MarmitonPerfil>(Perfil);
            float zancada = VelocidadAlAndar(marmiton);
            perfil.Configurar(marmiton, zancada);
            EditorUtility.SetDirty(perfil);
            AssetDatabase.SaveAssets();
            Debug.Log("MARMITON_CATALOGO=PASS|andar " + zancada.ToString("F2") + " m/s");
        }

        private static Bounds Medir(IEnumerable<Renderer> rs)
        {
            Renderer[] a = rs.ToArray();
            Bounds b = a[0].bounds;
            foreach (Renderer r in a) b.Encapsulate(r.bounds);
            return b;
        }

        private static bool EsPieza(Renderer r) => r.name == "agua" || r.name == "espuma" || r.name == "chorro";

        private static void Mueble(GameObject origen, string nombre, string id, string titulo, string descripcion, int precio, bool pared)
        {
            string carpeta = MarmitonMontaje.Raiz + "/Catalogo/" + nombre + "/";
            Directory.CreateDirectory(carpeta);
            var catalogo = AssetDatabase.LoadAssetAtPath<RestaurantPlaceableCatalogDefinition>(Catalogo);
            bool registrado = catalogo.TryGetItem(id, out RestaurantPlaceableItemDefinition previo);
            if (registrado && AssetDatabase.GetAssetPath(previo) != carpeta + "Item.asset") throw new InvalidOperationException("Identificador repetido: " + id);
            var item = Crear<RestaurantPlaceableItemDefinition>(carpeta + "Item.asset");
            var editable = Crear<RestaurantEditableObjectDefinition>(carpeta + "Editable.asset");
            Editar(editable, d =>
            {
                d.FindProperty("definitionId").stringValue = id;
                d.FindProperty("displayName").stringValue = titulo;
                d.FindProperty("description").stringValue = descripcion;
                d.FindProperty("canResize").boolValue = false;
                d.FindProperty("useCustomGridSize").boolValue = true;
                d.FindProperty("customGridSize").floatValue = 0.05f;
            });

            var raiz = new GameObject(nombre);
            try
            {
                var producto = new GameObject("Product");
                producto.transform.SetParent(raiz.transform, false);
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(origen);
                visual.transform.SetParent(producto.transform, false);
                visual.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                Bounds b = Medir(visual.GetComponentsInChildren<Renderer>(true).Where(r => !EsPieza(r)));
                visual.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
                Vector3 medida = b.size;
                var caja = producto.AddComponent<BoxCollider>();
                caja.center = Vector3.up * medida.y * 0.5f;
                caja.size = medida;
                Debug.Log($"MARMITON_MUEBLE|{id}|{medida.x:F3} x {medida.z:F3} x {medida.y:F3}");

                Editar(item, d =>
                {
                    d.FindProperty("itemId").stringValue = id;
                    d.FindProperty("displayName").stringValue = titulo;
                    d.FindProperty("description").stringValue = descripcion;
                    d.FindProperty("category").intValue = (int)RestaurantPlaceableItemCategory.KitchenEquipment;
                    d.FindProperty("placementScope").intValue = (int)RestaurantPlaceableEnvironmentScope.InteriorOnly;
                    d.FindProperty("allowedRoomUses").intValue = (int)BistroBuilderRoomUse.Kitchen;
                    d.FindProperty("catalogSubcategory").stringValue = "support";
                    d.FindProperty("kitchenEquipment").intValue = (int)BistroBuilderKitchenEquipment.Washing;
                    d.FindProperty("wallMountFromCenteredRoot").boolValue = pared;
                    d.FindProperty("dimensionsCentimeters").vector3Value = medida * 100f;
                    d.FindProperty("editableDefinition").objectReferenceValue = editable;
                    d.FindProperty("originalAppearance").intValue = (int)BistroBuilderOriginalAppearance.Textured;
                    if (!registrado) d.FindProperty("purchasePrice").intValue = precio;
                });
                var colocable = raiz.AddComponent<RestaurantPlaceableObject>();
                Editar(colocable, d => d.FindProperty("itemDefinition").objectReferenceValue = item);
                Editar(raiz.GetComponent<RestaurantEditableObject>(), d =>
                {
                    d.FindProperty("definition").objectReferenceValue = editable;
                    d.FindProperty("editingEnabled").boolValue = true;
                });
                raiz.GetComponent<RestaurantPlacementFootprint>().ConfigureRuntime(Vector3.zero, new Vector2(medida.x, medida.z), 0f, true, 0.002f);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, carpeta + "Placeable.prefab");
                Editar(item, d => d.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<RestaurantPlaceableObject>());
            }
            finally { Object.DestroyImmediate(raiz); }

            Foto(item, carpeta + "FotoCatalogo.png");
            if (!registrado)
                Editar(catalogo, d =>
                {
                    SerializedProperty items = d.FindProperty("items");
                    items.GetArrayElementAtIndex(items.arraySize++).objectReferenceValue = item;
                });
            AssetDatabase.SaveAssets();
            var alta = SavicEditorContext.Instance.LegacyAdoption.AdoptOne(carpeta + "Item.asset");
            if (!alta.Succeeded) throw new InvalidOperationException("SAVIC: " + id + " · " + alta.Message);
        }

        /// <summary>La foto del catalogo sale del mismo estudio que el resto; el acabado solo existe mientras se hace.</summary>
        private static void Foto(RestaurantPlaceableItemDefinition item, string ruta)
        {
            Renderer cuerpo = item.Prefab.GetComponentsInChildren<MeshRenderer>(true).First(r => !EsPieza(r));
            string camino = AnimationUtility.CalculateTransformPath(cuerpo.transform, item.Prefab.transform);
            var acabado = ScriptableObject.CreateInstance<FurnitureFinishDefinition>();
            var perfil = ScriptableObject.CreateInstance<FurnitureFinishProfile>();
            // Un asset guardado no puede apuntar a un acabado que solo esta en memoria: se fotografia una copia.
            RestaurantPlaceableItemDefinition copia = Object.Instantiate(item);
            Sprite foto = null;
            try
            {
                acabado.EditorConfigure(item.ItemId + "_foto", "Original", FurnitureSurfaceFamily.Metal, cuerpo.sharedMaterial, FurnitureFinishChannel.BaseColorMap, new[] { "Published" });
                var zona = new FurnitureFinishProfile.ZoneDefinition("surface_0", "Original", FurnitureSurfaceFamily.Metal, true, FurnitureFinishChannel.None,
                    new[] { new FurnitureFinishProfile.SlotBinding(camino, 0) });
                zona.EditorSetOptions(new[] { acabado.FinishId });
                perfil.EditorConfigure(item.ItemId, item.DisplayName, item.Prefab.gameObject, new[] { zona }, new[]
                {
                    new FurnitureFinishProfile.VariantDefinition("original", "Original", new[] { new FurnitureFinishProfile.ZoneFinishBinding("surface_0", acabado) })
                }, "original");
                perfil.EditorSetPhotographyContext("Dining");
                perfil.EditorSetAvailableFinishes(new[] { acabado });
                Editar(copia, d => d.FindProperty("finishProfile").objectReferenceValue = perfil);
                foto = BistroBuilderInspectorFinishPhotography.Bake(copia, new FurnitureFinishConfiguration { variantId = "original" });
                File.WriteAllBytes(ruta, foto.texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(copia);
                if (foto != null) { Object.DestroyImmediate(foto.texture); Object.DestroyImmediate(foto); }
                Object.DestroyImmediate(perfil);
                Object.DestroyImmediate(acabado);
            }
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
            var t = (TextureImporter)AssetImporter.GetAtPath(ruta);
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.mipmapEnabled = false;
            t.maxTextureSize = 1024;
            t.SaveAndReimport();
            var icono = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            Editar(item, d =>
            {
                d.FindProperty("catalogIcon").objectReferenceValue = icono;
                d.FindProperty("inspectorPreview").objectReferenceValue = icono;
            });
        }

        /// <summary>
        /// Anade al fregadero doble el puesto de trabajo del marmiton (con el agua de una de sus dos pilas), sin tocar su modelo.
        /// Medidas del mueble: borde delantero en z 0,343, tablero a 0,805 y pila de 47 x 48 cm centrada en (0,015; 0,04).
        /// </summary>
        private static void PrepararFregaderoDoble(GameObject fregadero)
        {
            GameObject raiz = PrefabUtility.LoadPrefabContents(FregaderoDoble);
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(fregadero);
            try
            {
                Transform viejo = raiz.transform.Find(Puesto);
                if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
                var puesto = new GameObject(Puesto).transform;
                puesto.SetParent(raiz.transform, false);
                puesto.localRotation = Quaternion.Euler(0f, -90f, 0f);
                Renderer[] rs = modelo.GetComponentsInChildren<Renderer>(true);
                Bounds cuerpo = Medir(rs.Where(r => !EsPieza(r)));
                Bounds agua = rs.First(r => r.name == "agua").bounds;
                // Mismo hueco entre el marmiton y el borde, y la pila de su fregadero sobre la pila de este.
                // Con el giro de -90 grados el +X del puesto es el +Z del mueble y su +Z es el -X.
                puesto.localPosition = new Vector3(0.015f + agua.center.z, 0f, 0.3434f - cuerpo.max.x);

                var pila = new GameObject("Pila").transform;
                pila.SetParent(puesto, false);
                Vector3 escala = new Vector3(0.465f / agua.size.x, 1f, 0.455f / agua.size.z);
                Vector3 centro = puesto.InverseTransformPoint(raiz.transform.TransformPoint(new Vector3(0.015f, 0.772f, 0.04f)));
                pila.localScale = escala;
                pila.localPosition = centro - Vector3.Scale(escala, new Vector3(agua.center.x, agua.center.y, agua.center.z));
                var piezas = new Dictionary<string, Renderer>();
                foreach (Renderer r in rs.Where(r => r.name == "agua" || r.name == "espuma"))
                {
                    var o = new GameObject(r.name, typeof(MeshFilter), typeof(MeshRenderer));
                    o.transform.SetParent(pila, false);
                    o.transform.localPosition = modelo.transform.InverseTransformPoint(r.transform.position);
                    o.transform.localRotation = Quaternion.Inverse(modelo.transform.rotation) * r.transform.rotation;
                    o.transform.localScale = r.transform.lossyScale;
                    o.GetComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var n = o.GetComponent<MeshRenderer>();
                    n.sharedMaterials = r.sharedMaterials;
                    n.enabled = false;
                    piezas[r.name] = n;
                }
                var ef = puesto.gameObject.AddComponent<EfectoLavado>();
                var suyo = new SerializedObject(modelo.GetComponent<EfectoLavado>());
                ef.Configurar(piezas["agua"], piezas["espuma"].transform, null,
                    (Material)suyo.FindProperty("materialEspuma").objectReferenceValue, (Material)suyo.FindProperty("materialPompa").objectReferenceValue, true);
                puesto.gameObject.AddComponent<MuebleMarmiton>().Configurar("fregadero", new (string, Transform)[0], ef);
                PrefabUtility.SaveAsPrefabAsset(raiz, FregaderoDoble);
            }
            finally
            {
                Object.DestroyImmediate(modelo);
                PrefabUtility.UnloadPrefabContents(raiz);
            }
        }

        /// <summary>Lo que retrocede el pie apoyado en un segundo de la animacion de andar: a esa velocidad no patina.</summary>
        private static float VelocidadAlAndar(GameObject marmiton)
        {
            var o = (GameObject)PrefabUtility.InstantiatePrefab(marmiton);
            try
            {
                var a = o.GetComponentInChildren<Animator>();
                AnimationClip clip = a.runtimeAnimatorController.animationClips.First(c => c.name == "Andar");
                Transform[] pies = a.GetComponentsInChildren<Transform>().Where(t => t.name.EndsWith("LeftToeBase") || t.name.EndsWith("RightToeBase")).ToArray();
                const int n = 60;
                var p = new Vector3[2, n + 1];
                for (int i = 0; i <= n; i++)
                {
                    clip.SampleAnimation(a.gameObject, clip.length * i / n);
                    for (int k = 0; k < 2; k++) p[k, i] = o.transform.InverseTransformPoint(pies[k].position);
                }
                var v = new List<float>();
                float ritmo = MarmitonDatosGestos.FotogramasPorSegundo / clip.frameRate;
                for (int i = 0; i < n; i++)
                {
                    int k = p[0, i].y + p[0, i + 1].y < p[1, i].y + p[1, i + 1].y ? 0 : 1;
                    v.Add((p[k, i].z - p[k, i + 1].z) / (clip.length / n) * ritmo);
                }
                v.Sort();
                return Mathf.Clamp(v[v.Count / 2], 0.4f, 2.5f);
            }
            finally { Object.DestroyImmediate(o); }
        }

        private static void Editar(Object o, Action<SerializedObject> cambio)
        {
            var d = new SerializedObject(o);
            cambio(d);
            d.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(o);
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
