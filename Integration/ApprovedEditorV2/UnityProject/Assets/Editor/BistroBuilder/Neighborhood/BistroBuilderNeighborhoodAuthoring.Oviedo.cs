using TMPro;
using UnityEditor;
using UnityEngine;

internal sealed partial class BistroBuilderNeighborhoodAuthoring
{
    private const string OviedoBrick = "Ladrillo Oviedo terracota";
    private const string OviedoHeader = "Ladrillo Oviedo sardinel";
    private const string OviedoSand = "Ladrillo Oviedo arena";
    private const string OviedoRed = "Ladrillo Oviedo rojizo";
    private const string OviedoMetal = "Aluminio marrón";
    private const string OviedoWindow = "Cristal Oviedo oscuro";
    private const string OviedoCurtain = "Visillo";
    private const string OviedoRoller = "Persiana marfil";
    private const string OviedoGranite = "Granito portal";
    private const string OviedoSlate = "Piedra antracita";

    private void BuildOviedoPalette()
    {
        AddMaterial(OviedoBrick,0xAB7359,.17f,.22f);
        AddMaterial(OviedoHeader,0x9F674F,.16f,.22f);
        AddMaterial(OviedoSand,0xA5997D,.17f,.17f);
        AddMaterial(OviedoRed,0x986A60,.19f,.19f);
        AddMaterial("Ladrillo Oviedo tostado",0xA48566,.18f,.17f);
        AddMaterial(OviedoMetal,0x3D352E,.41f,metallic:.29f);
        AddMaterial(OviedoWindow,0x455056,.62f,metallic:.18f);
        AddMaterial(OviedoCurtain,0x817970,.24f,.13f);
        AddMaterial("Visillo claro",0xA59F93,.19f,.12f);
        AddMaterial(OviedoRoller,0xBDB8AF,.29f,.15f);
        AddMaterial(OviedoGranite,0x8E8980,.26f,.37f);
        AddMaterial(OviedoSlate,0x353C3E,.27f,.25f);
        AddMaterial("Adoquín gris",0x777978,.22f,.21f);
        AddMaterial("Adoquín gris claro",0x878786,.21f,.19f);
        AddMaterial("Adoquín gris oscuro",0x666D71,.23f,.24f);
        AddMaterial("Losa rosada",0xA5867D,.26f,.23f);
        AddMaterial("Pintura amarilla",0xBFA65E,.21f,.19f);
        AddMaterial("Persiana azul",0x2D3E4E,.28f,.13f);
        AddMaterial("Verde local",0x4C7044,.37f);
        AddMaterial("Azul rótulo",0x213952,.33f);
        AddMaterial("Rojo señal",0xA7352E,.35f);
        AddMaterial("Vidrio comercial",0x303D40,.75f,metallic:.10f);
        AddMaterial("Blanco rotulación",0xCECEC4,.37f);
        AddMaterial("Café rotulación",0x4E352C,.34f);
        AddMaterial("Naranja furgón",0xC67724,.59f,metallic:.11f);
        AddMaterial("Azul reparto",0x2B5188,.48f);
        AddMaterial("Rojo reparto",0xB3443D,.49f);
        AddMaterial("Amarillo reparto",0xC99B40,.51f);
        AddMaterial("Blanco furgón",0xC7C6BD,.65f,metallic:.13f);
        AddMaterial("Forja oscura",0x25272A,.41f,metallic:.32f);
        AddMaterial("Latón envejecido",0x80704C,.31f,metallic:.30f);
        AddMaterial("Lona terraza",0xDAD6C9,.21f,.07f);
        var print = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        print.SetColor("_BaseColor",new Color(.7f,.72f,.73f));
        print.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/Dishes/Inbox/pollo_al_ajillo.jpg"));
        print.SetFloat("_Smoothness",.35f);
        palette.Add("Foto de reparto",SaveAsset(print,"Foto de reparto"));
    }

    private Material CreateOviedoSky()
    {
        var shader = Shader.Find("BistroBuilder/Cielo de Oviedo");
        if (shader == null)
            throw new System.InvalidOperationException("Falta el cielo de la escena de Oviedo.");
        var sky = new Material(shader);
        sky.SetFloat("_Exposure",1.02f);
        return SaveAsset(sky,"Cielo cubierto de Oviedo");
    }

    private void BuildOviedo()
    {
        Begin("Base de la manzana");
        Box("Hierba oscura",0,-.55f,0,166,.38f,162);
        Box(OviedoGranite,0,-.289f,43,129,.24f,35);
        BuildOviedoGround();

        // The camera in the supplied panorama is at the junction with Manuel Cueto Guisasola.
        Begin("Vivienda · Bloque de ladrillo y locales",15.25f,34.02f);
        OviedoBrickBlock(41.0f,14.1f);

        Begin("Vivienda · Bloque de piedra y galería",-14.05f,34.55f);
        OviedoApartments(17.23f,13.9f,7,OviedoSand,false,true);

        Begin("Vivienda · Cierre de la plaza",-35.20f,43.50f,17);
        OviedoApartments(12.6f,10.2f,5,"Marfil",false,false);

        Begin("Vivienda · Galerías blancas de la plaza",-45.55f,49.55f,17);
        OviedoApartments(11.1f,11.6f,7,"Ladrillo Oviedo tostado",true,false,true);

        Begin("Vivienda · Galerías de ladrillo al este",43.39f,33.7f);
        OviedoApartments(15.0f,13.3f,7,OviedoRed,true,true);

        Begin("Vivienda · Balcones de hormigón",57.05f,34.2f);
        OviedoApartments(12.2f,13.6f,7,OviedoSlate,true,true);

        Begin("Vivienda · Conjunto oriental",68.90f,34.7f);
        OviedoApartments(11.4f,13.7f,6,OviedoSand,true,false);

        Begin("Vivienda · Esquina de la acera sur",22.4f,5.30f,180);
        OviedoCornerHouse(17.1f,10.5f,false);

        Begin("Vivienda · Acera sur",40.0f,3.1f,180);
        OviedoApartments(17.8f,14.4f,7,"Ladrillo Oviedo tostado",true,true);

        Begin("Vivienda · Esquina verde de la plaza",-23.2f,17.2f,-90);
        OviedoCornerHouse(13.65f,11.2f,true);

        Begin("Vivienda · Bloque de esquina oeste",-34.8f,16.6f,180);
        OviedoApartments(9.2f,11.8f,6,OviedoSand,false,false);

        Begin("Terrazas y mobiliario de Manuel Cueto");
        OviedoSquareFurniture();

        Begin("Alumbrado de Miguel Ángel Blanco");
        Vector2[] streetPosts =
        {
            new(-32.8f,25.9f), new(-22.5f,26.0f), new(-15.0f,22.2f), new(-31.9f,36.3f),
            new(-18.9f,35.15f), new(-41.1f,40.45f), new(-7.1f,25.82f), new(16.8f,24.90f),
            new(28.9f,25.78f), new(42.6f,24.8f), new(55.5f,25.58f), new(19.7f,10.7f),
            new(30.3f,10.7f), new(43.7f,11.6f), new(56.15f,11.85f), new(-21.9f,18.45f)
        };
        for (int i=0;i<streetPosts.Length;i++)
            OviedoLantern(streetPosts[i].x,streetPosts[i].y,i%3==0?52f:0f);

        Begin("Furgón de café",-.1f,25.08f,-97);
        group.localScale = Vector3.one*.94f;
        DeliveryVan();

        Begin("Camión frigorífico",14.35f,18.20f,93);
        group.localScale = new Vector3(.89f,.785f,.86f);
        BoxTruck(false);

        Begin("Camión de muebles",24.25f,19.33f,91);
        BoxTruck(true);

        Begin("Furgoneta blanca",34.7f,19.83f,89);
        ServiceVan();

        foreach (var (x,z,yaw,paint) in new[]
        {
            (29.9f,12.69f,91f,"Cristal automóvil"),(35.08f,12.72f,90f,"Rojo automóvil"),
            (47.5f,19.42f,-90f,"Forja oscura"),(51.85f,19.42f,-90f,"Marfil automóvil"),
            (55.45f,12.74f,90f,"Zinc"),
        })
        {
            Begin($"Coche · {x:0.0}",x,z,yaw);
            Car(paint, x>40);
        }
    }

    private void OviedoLabel(string value,Vector3 center,float width,float height,Color color,bool bold=false,float yaw=0)
    {
        var label = new GameObject(value).AddComponent<TextMeshPro>();
        label.gameObject.layer=2;
        label.transform.SetParent(group,false);
        label.transform.localPosition=center;
        label.transform.localRotation=Quaternion.Euler(0,yaw,0);
        label.rectTransform.sizeDelta=new Vector2(width,height);
        label.alignment=TextAlignmentOptions.Center;
        label.color=color;
        label.fontSize=5.8f;
        label.enableAutoSizing=true;
        label.fontSizeMin=1f;
        label.fontSizeMax=5.8f;
        label.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;
        label.text=value;
        label.textWrappingMode=TextWrappingModes.NoWrap;
        if (label.TryGetComponent<MeshRenderer>(out var renderer))
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
