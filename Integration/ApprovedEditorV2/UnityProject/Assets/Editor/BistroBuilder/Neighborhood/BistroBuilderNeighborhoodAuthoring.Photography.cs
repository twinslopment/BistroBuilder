using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private const string PhotoFolder = "Assets/Art/TilosMaterials";
    private const string DaylightPath = PhotoFolder + "/daylight.hdr";
    private const string DaylightReflectionPath = PhotoFolder + "/daylight_reflection.hdr";
    private const string GreenBranches = "Tilo · hojas verdes";
    private const string GoldenBranches = "Tilo · hojas doradas";
    private readonly Dictionary<string, (Texture2D Color, Texture2D Normal, Texture2D Surface)> photography = new();
    private readonly bool photoFinishes;

    private readonly struct MaterialProfile
    {
        public readonly string Family;
        public readonly float Frequency, Tint, Bump, Gloss, Occlusion;
        public readonly bool PackedGloss;

        public MaterialProfile(string family, float frequency, float tint, float bump, float gloss,
            float occlusion = .70f, bool packedGloss = true)
        {
            Family = family;
            Frequency = frequency;
            Tint = tint;
            Bump = bump;
            Gloss = gloss;
            Occlusion = occlusion;
            PackedGloss = packedGloss;
        }
    }

    private static void ConfigurePhotoImporters()
    {
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(PhotoFolder + "/PolyHaven.sources.json") == null)
            throw new InvalidOperationException("Falta el inventario local de materiales fotográficos de los Tilos.");
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",new[] { PhotoFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path == DaylightPath || !(AssetImporter.GetAtPath(path) is TextureImporter texture))
                continue;

            bool normal = path.EndsWith("/normal.png",StringComparison.Ordinal);
            bool packed = path.EndsWith("/surface.png",StringComparison.Ordinal);
            bool leaves = path.EndsWith("/leaves/color.png",StringComparison.Ordinal);
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var wrap = path.StartsWith(PhotoFolder + "/leaves/",StringComparison.Ordinal) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            var alpha = leaves ? TextureImporterAlphaSource.FromInput :
                packed ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (texture.textureType == type && texture.sRGBTexture == (!normal && !packed) &&
                texture.alphaSource == alpha && texture.alphaIsTransparency == leaves &&
                texture.mipMapsPreserveCoverage == leaves && texture.textureCompression == TextureImporterCompression.CompressedHQ &&
                texture.filterMode == FilterMode.Trilinear && texture.wrapMode == wrap &&
                texture.anisoLevel == 8 && texture.mipmapEnabled && texture.maxTextureSize == 1024)
                continue;

            texture.textureType = type;
            texture.sRGBTexture = !normal && !packed;
            texture.alphaSource = alpha;
            texture.alphaIsTransparency = leaves;
            texture.mipMapsPreserveCoverage = leaves;
            texture.alphaTestReferenceValue = .45f;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
            texture.mipmapEnabled = true;
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = wrap;
            texture.anisoLevel = 8;
            texture.maxTextureSize = 1024;
            texture.SaveAndReimport();
        }

        if (!(AssetImporter.GetAtPath(DaylightPath) is TextureImporter sky))
            throw new InvalidOperationException("Falta el HDRI diurno del barrio.");
        if (sky.textureShape == TextureImporterShape.TextureCube &&
            sky.generateCubemap == TextureImporterGenerateCubemap.AutoCubemap &&
            sky.mipmapEnabled && !sky.sRGBTexture)
            return;
        sky.textureShape = TextureImporterShape.TextureCube;
        sky.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        sky.mipmapEnabled = true;
        sky.sRGBTexture = false;
        sky.maxTextureSize = 1024;
        sky.SaveAndReimport();
    }

    private static MaterialProfile FindPhotoProfile(string key) => key switch
    {
        "Asfalto" => new("road",.50f,.12f,1.10f,.83f,.59f),
        "Asfalto oscuro" => new("road",.64f,.31f,1.23f,.72f,.84f),
        "Marca vial" => new("paving",5.72f,.69f,.21f,.68f,.21f),
        "Junta" => new("soil",.89f,.47f,.84f,.61f,.80f),
        "Piedra clara" or "Piedra media" or "Piedra tostada" => new("paving",.72f,.86f,.88f,.82f,.75f),
        "Bordillo" or "Caliza" or "Cornisa" => new("stone",.81f,.82f,.77f,.87f,.65f),
        "Ocre" or "Rosa" or "Verde salvia" or "Marfil" or "Arena" => new("stucco",.73f,.90f,1.14f,.84f,.68f),
        "Adoquín rojo" => new("setts",.74f,.65f,1.10f,.81f,.86f),
        "Grava" => new("gravel",1.09f,.19f,1.11f,.82f,.84f),
        "Tierra" => new("soil",.87f,.19f,.98f,.72f,.81f),
        "Hierba" or "Hierba oscura" => new("grass",.60f,.27f,1.23f,.72f,.77f),
        "Ladrillo" or "Ladrillo oscuro" => new("brick",.79f,.12f,1.18f,.92f,.86f),
        "Teja" or "Teja clara" => new("terracotta",.67f,.18f,1.13f,.88f,.88f),
        "Pizarra" => new("slate",.73f,.12f,.99f,.92f,.81f),
        "Madera" => new("timber",.66f,.18f,.86f,.86f,.68f),
        "Corteza" => new("bark",.85f,.09f,1.09f,.75f,.84f),
        "Verde botella" or "Azul petróleo" or "Burdeos" => new("joinery",1.24f,.92f,.38f,.72f,.39f),
        "Forja" or "Bronce" or "Zinc" or "Cromo" => new("metal",2.79f,.96f,.26f,.70f,.39f,false),
        "Caucho" => new("road",3.83f,.73f,.24f,.65f,.36f),
        "Verde automóvil" or "Rojo automóvil" or "Marfil automóvil" => new("metal",1.65f,.95f,.035f,.84f,.15f,false),
        "Cristal automóvil" or "Vidrio" or "Vidrio encendido" => new("metal",1.82f,.93f,.018f,.84f,.10f,false),
        "Difusor" or "Difusor coche" or "Piloto" => new("stucco",3.12f,.81f,.065f,.78f,.11f,false),
        "Olivo" or "Hoja clara" or "Hoja oscura" or "Copa dorada" or "Hoja fresca" => new("grass",3.15f,.61f,.31f,.75f,.46f),
        "Flor" => new("stucco",3.55f,.84f,.11f,.65f,.29f),
        _ => default
    };

    private void ConfigurePhotographicMaterial(Material material, string key, Color32 color)
    {
        var profile = FindPhotoProfile(key);
        if (profile.Family == null)
            throw new InvalidOperationException($"Falta la superficie fotográfica de {key}.");
        Color grade = profile.Family switch
        {
            "road" => new Color(.96f,1.09f,1.23f),
            "grass" => new Color(.96f,1.25f,1.12f),
            "terracotta" => new Color(1.44f,1.15f,1.03f),
            _ => Color.white
        };
        BindPhoto(material,profile,Color.Lerp(Color.white,color,profile.Tint)*grade);
    }

    private void BindPhoto(Material material, MaterialProfile profile, Color tint)
    {
        if (!photography.TryGetValue(profile.Family,out var maps))
        {
            string stem = PhotoFolder + "/" + profile.Family + "/";
            maps = (
                AssetDatabase.LoadAssetAtPath<Texture2D>(stem + (profile.Family == "leaves" ? "color.png" : "color.jpg")),
                AssetDatabase.LoadAssetAtPath<Texture2D>(stem + "normal.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(stem + "surface.png")
            );
            if (maps.Color == null || maps.Normal == null || maps.Surface == null ||
                Mathf.Max(maps.Color.width,maps.Color.height) < 1024)
                throw new InvalidOperationException($"Juego de mapas PBR incompleto para {profile.Family}.");
            photography.Add(profile.Family,maps);
        }
        material.SetColor("_BaseColor",tint);
        material.SetTexture("_BaseMap",maps.Color);
        material.SetTextureScale("_BaseMap",Vector2.one*profile.Frequency);
        material.SetTexture("_BumpMap",maps.Normal);
        material.SetFloat("_BumpScale",profile.Bump);
        material.EnableKeyword("_NORMALMAP");
        material.SetTexture("_OcclusionMap",maps.Surface);
        material.SetFloat("_OcclusionStrength",profile.Occlusion);
        material.EnableKeyword("_OCCLUSIONMAP");
        if (profile.PackedGloss)
        {
            material.SetTexture("_MetallicGlossMap",maps.Surface);
            material.SetFloat("_Smoothness",profile.Gloss);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
    }

    private void BuildBranchMaterials()
    {
        BranchMaterial(GreenBranches,new Color(.73f,.89f,.65f));
        BranchMaterial(GoldenBranches,new Color(1f,.91f,.57f));
    }

    private void BranchMaterial(string name, Color tint)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        BindPhoto(material,new MaterialProfile("leaves",1f,0,.65f,.71f,.68f),tint);
        material.SetFloat("_AlphaClip",1f);
        material.SetFloat("_Cutoff",.45f);
        material.SetFloat("_Cull",(float)CullMode.Off);
        material.SetOverrideTag("RenderType","TransparentCutout");
        material.EnableKeyword("_ALPHATEST_ON");
        material.renderQueue = (int)RenderQueue.AlphaTest;
        palette.Add(name,SaveAsset(material,name));
    }

    private (Material Sky, Texture Reflection) CreatePhotoSky()
    {
        var texture = AssetDatabase.LoadAssetAtPath<Cubemap>(DaylightPath);
        var reflection = AssetDatabase.LoadAssetAtPath<Cubemap>(DaylightReflectionPath);
        var shader = Shader.Find("Skybox/Cubemap");
        if (texture == null || reflection == null || shader == null)
            throw new InvalidOperationException("El HDRI del barrio requiere una textura cúbica.");
        var sky = new Material(shader);
        sky.SetTexture("_Tex",texture);
        sky.SetFloat("_Exposure",.88f);
        sky.SetFloat("_Rotation",124f);
        return (SaveAsset(sky,"Cielo de los Tilos"),reflection);
    }
}
