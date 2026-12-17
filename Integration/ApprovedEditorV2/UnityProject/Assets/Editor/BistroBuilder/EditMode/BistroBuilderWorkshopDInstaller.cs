using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Idempotent publication of native Workshop D surface content and Finance tariffs.</summary>
public static class BistroBuilderWorkshopDInstaller
{
    const string Root="Assets/Resources/BistroBuilder/Construction/WorkshopD";
    readonly struct Spec
    {
        public readonly string role,id,label,pattern;public readonly Color a,b;public readonly int price;
        public Spec(string role,string id,string label,string pattern,string a,string b,int price)
        {this.role=role;this.id=id;this.label=label;this.pattern=pattern;ColorUtility.TryParseHtmlString(a,out this.a);ColorUtility.TryParseHtmlString(b,out this.b);this.price=price;}
    }
    static Spec[] Specs=>new[]{
        new Spec("floor","finish.floor.default","Caliza cálida","stone","#E0CEAD","#B6A487",2200),
        new Spec("floor","finish.floor.oak","Roble natural","wood","#B38A53","#755133",2800),
        new Spec("floor","finish.floor.walnut","Nogal","wood","#795132","#3C291B",3200),
        new Spec("floor","finish.floor.mosaic","Mosaico bistró","mosaic","#E9DFC9","#3D4037",2600),
        // Authored texture (Tools/BistroBuilder/GenerateFloorPearlstone.py): 2048 px, 3x3 tiles of 60 cm, with normal map.
        new Spec("floor","finish.floor.pearlstone","Caliza perla","authored","#CBC4B9","#A8A396",3000),
        // Authored light-oak family (Tools/BistroBuilder/GenerateFloorOak.py): 2048 px = 2 m, with normal maps.
        new Spec("floor","finish.floor.oak_whitewashed","Roble encalado","authored","#C4AB86","#9E8462",3400),
        new Spec("floor","finish.floor.oak_fluted","Roble estriado","authored","#CFB899","#A89070",3600),
        new Spec("floor","finish.floor.oak_strips","Listón de roble","authored","#CAB38E","#A08664",3800),
        new Spec("floor","finish.floor.oak_grooved","Roble con junta","authored","#BEA580","#8A7050",3500),
        new Spec("floor","finish.floor.oak_rustic","Roble rústico","authored","#CAB28C","#9C8260",3000),
        new Spec("wall","finish.wall.default","Enlucido cálido","plaster","#DED2BA","#C6B699",1800),
        new Spec("wall","finish.wall.olive","Oliva suave","plaster","#92977A","#6C7259",2000),
        new Spec("wall","finish.wall.walnut","Madera nogal","wood","#825B39","#4B3323",3200),
        new Spec("wall","finish.wall.tile","Cerámica marfil","tile","#F1E4CC","#D4C1A0",2400),
        new Spec("ceiling","finish.ceiling.ivory","Marfil","plaster","#EAE2CF","#D9CEB7",1800),
        new Spec("ceiling","finish.ceiling.white","Blanco mate","plaster","#F2EEE2","#E5DFD0",1600),
        new Spec("ceiling","finish.ceiling.cream","Crema","plaster","#E1CCAA","#CEB692",1700),
        new Spec("ceiling","finish.ceiling.olive","Oliva claro","plaster","#B9BEA5","#A1A78D",1900),
        new Spec("skirting","finish.skirting.oak","Roble","wood","#B18C5C","#765332",1200),
        new Spec("skirting","finish.skirting.walnut","Nogal","wood","#795334","#473122",1400),
        new Spec("skirting","finish.skirting.ivory","Marfil","plaster","#E7DDC8","#CEBFA3",900),
        new Spec("skirting","finish.skirting.graphite","Grafito","plaster","#5E6258","#3F433C",1100),
        new Spec("exterior","finish.exterior.stone","Piedra clara","stone","#D4C3A4","#A89B81",2600),
        new Spec("exterior","finish.exterior.brick","Terracota","brick","#A7694B","#75452F",2400),
        new Spec("exterior","finish.exterior.plaster","Estuco cálido","plaster","#D4BD93","#B19A72",2000),
        new Spec("exterior","finish.exterior.slate","Pizarra","stone","#6E756D","#424B45",3000)
    };
    [MenuItem("Tools/Bistro Builder/Edit Mode/Install Workshop D")]
    public static void Install()
    {
        Directory.CreateDirectory(Root);AssetDatabase.Refresh();
        var path=Root+"/SurfaceLibrary.asset";var library=AssetDatabase.LoadAssetAtPath<BistroBuilderSurfaceLibrary>(path);
        if(library==null){library=ScriptableObject.CreateInstance<BistroBuilderSurfaceLibrary>();AssetDatabase.CreateAsset(library,path);}
        var tariffs=Resources.Load<BistroBuilderEditFinanceTariffTable>("BistroBuilder/Finance/BB_EditMode_PlaytestTariffs");
        if(tariffs==null)throw new InvalidOperationException("The canonical Finance tariff table is missing.");
        var finance=new SerializedObject(tariffs);var rates=finance.FindProperty("rates");
        foreach(var spec in Specs)
        {
            string key=spec.id.Replace('.','_');string texturePath=Root+"/"+key+".png";
            bool authored=spec.pattern=="authored";
            if(!authored){var texture=Texture(spec);File.WriteAllBytes(texturePath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);}
            else if(!File.Exists(texturePath))throw new InvalidOperationException("Missing authored finish texture: "+texturePath);
            AssetDatabase.ImportAsset(texturePath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=authored?2048:1024;importer.SaveAndReimport();
            var map=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);string matPath=Root+"/"+key+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,matPath);}
            material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",map);material.SetFloat("_Smoothness",spec.pattern=="tile"?.55f:spec.pattern=="wood"?.33f:authored?(spec.id=="finish.floor.pearlstone"?.38f:.32f):.18f);material.SetFloat("_Metallic",0);
            EditorUtility.SetDirty(material);
            if(library.Find(spec.id)==null)library.finishes.Add(new BistroBuilderSurfaceLibrary.Finish{id=spec.id,label=spec.label,roles=new[]{spec.role},material=material,swatch=AssetDatabase.LoadAssetAtPath<Sprite>(texturePath),description=Description(spec)});
            int index=-1;for(int i=0;i<rates.arraySize;i++)if(rates.GetArrayElementAtIndex(i).FindPropertyRelative("definitionId").stringValue==spec.id){index=i;break;}
            // Existing authored prices are preserved; only new content receives provisional tariffs.
            if(index<0)
            {
                index=rates.arraySize;rates.InsertArrayElementAtIndex(index);var rate=rates.GetArrayElementAtIndex(index);
                rate.FindPropertyRelative("definitionId").stringValue=spec.id;rate.FindPropertyRelative("addedSignedCentsPerUnit").longValue=spec.price;
                rate.FindPropertyRelative("modifiedSignedCentsPerUnit").longValue=spec.price/2;rate.FindPropertyRelative("removedSignedCentsPerUnit").longValue=0;
                rate.FindPropertyRelative("unit").enumValueIndex=(int)(spec.role=="skirting"?BistroBuilderEditFinanceRateUnit.Length:BistroBuilderEditFinanceRateUnit.Area);
                rate.FindPropertyRelative("pricedChanges").intValue=(int)BistroBuilderEditFinancePricedChanges.All;
            }
        }
        if(!finance.FindProperty("tariffRevision").stringValue.EndsWith("-workshop-d-20261017",StringComparison.Ordinal))finance.FindProperty("tariffRevision").stringValue+="-workshop-d-20261017";
        finance.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
        if(!tariffs.ValidateConfiguration(out string error))throw new InvalidOperationException(error);
        if(Specs.Any(spec=>library.Find(spec.id)==null) || library.finishes.Any(f=>f.material==null||f.swatch==null))throw new InvalidOperationException("Incomplete architectural finish publication.");
        Directory.CreateDirectory("Logs/WorkshopD20261017");File.WriteAllText("Logs/WorkshopD20261017/content.txt",$"PASS\nFINISHES={library.finishes.Count}\nROLES=5\nPRICES=CANONICAL_FINANCE\n");
        Debug.Log($"WORKSHOP_D_CONTENT=PASS|FINISHES={library.finishes.Count}|ROLES=5");
    }
    static string AuthoredDescription(string id)=>id switch{
        "finish.floor.oak_whitewashed"=>"Tablón ancho de roble claro con el poro relleno en blanco y veta en catedral.",
        "finish.floor.oak_fluted"=>"Roble claro con estrías finas a lo largo de la tabla y veta tranquila.",
        "finish.floor.oak_strips"=>"Listones estrechos de ancho variable en roble claro, con junta clara.",
        "finish.floor.oak_grooved"=>"Tablas de 10 cm con junta profunda y redondeada; roble con nudos.",
        "finish.floor.oak_rustic"=>"Tablón encalado con nudos marcados y veta irregular.",
        _=>"Gran formato 60×60 en caliza gris perla, con vetas finas y juntas discretas."};
    static string Description(Spec s)=>s.pattern=="authored"?AuthoredDescription(s.id):s.pattern=="wood"?"Madera de veta cálida y acabado satinado, con una escala constante en el restaurante.":s.pattern=="mosaic"?"Mosaico bistró de tonos marfil y carbón, con juntas y dibujo geométrico.":s.pattern=="stone"?"Piedra de textura mineral y tono natural, con juntas discretas.":s.pattern=="tile"?"Cerámica marfil de brillo suave y juntas finas.":s.pattern=="brick"?"Terracota de tono cálido y juntas de mortero claras.":"Acabado mate de textura fina y tono uniforme.";
    static Texture2D Texture(Spec s)
    {
        const int n=512;var texture=new Texture2D(n,n,TextureFormat.RGB24,false);var pixels=new Color[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=x/(float)n,v=y/(float)n,noise=Mathf.PerlinNoise(u*21+7,v*21+13),fine=Mathf.PerlinNoise(u*165,v*165)*.035f;Color c;
            if(s.pattern=="wood")
            {
                int row=Mathf.FloorToInt(v*8);float joint=Mathf.Repeat(v*8,1);float grain=Mathf.PerlinNoise(u*8+row*11,v*240);float plank=Mathf.PerlinNoise(row*7.1f,3.2f);
                c=Color.Lerp(s.a,s.b,.15f+grain*.45f+plank*.2f);if(joint<.015f)c*=.65f;
                float cross=Mathf.Repeat(u*2+(row%2)*.5f,1);if(cross<.006f)c*=.7f;
            }
            else if(s.pattern=="mosaic")
            {
                float px=Mathf.Repeat(u*4,1)-.5f,py=Mathf.Repeat(v*4,1)-.5f;
                float radius=Mathf.Sqrt(px*px+py*py),angle=Mathf.Atan2(py,px);bool flower=radius<.12f || radius<.32f && Mathf.Cos(angle*4)>.08f;
                c=flower?s.b:s.a;if(Mathf.Abs(px)>.489f||Mathf.Abs(py)>.489f)c=Color.Lerp(s.a,s.b,.4f);
            }
            else if(s.pattern=="tile" || s.pattern=="brick" || s.pattern=="stone")
            {
                int row=Mathf.FloorToInt(v*4);float fx=Mathf.Repeat(u*(s.pattern=="brick"?2:4)+(s.pattern=="brick"?row%2*.5f:0),1),fy=Mathf.Repeat(v*4,1);
                c=Color.Lerp(s.a,s.b,noise*.55f+Mathf.PerlinNoise(u*4,v*4)*.15f);
                if(fx<.013f||fy<.013f)c=Color.Lerp(s.a,Color.gray,.45f);
            }
            else c=Color.Lerp(s.a,s.b,noise*.4f);
            pixels[y*n+x]=c*(.98f+fine);
        }
        texture.SetPixels(pixels);texture.Apply();return texture;
    }
}
