using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BistroBuilder.CameraSystem;

// Shared presentation only. Every quantity, command and persistence operation
// belongs to the existing inventory, suppliers and reservations services.
public abstract partial class BistroBuilderManagementView : MonoBehaviour
{
    protected Canvas canvas;
    protected RectTransform surface,body,modal;
    protected CanvasGroup bodyGroup;
    protected TMP_FontAsset font;
    protected TMP_Text modalError;
    protected float sx=1,sy=1,unit=1;
    protected Vector2 size;
    protected int confirmationGeneration;
    protected string message="";
    protected bool dirty=true;
    private Texture2D decoration,titleArt;
    private BistroBuilderProfessionalCameraController cameraController;
    private RestaurantEditInteractionController editController;
    private bool cameraBefore,editBefore,gated;
    private string module;
    protected Action closed;
    public bool IsOpen=>surface!=null&&surface.gameObject.activeSelf;
    public bool HasModal=>modal!=null;
    public virtual bool HasUnsavedForm=>false;
    protected virtual void DiscardForm(){}
    protected virtual long Revision=>0;
    private long revision=long.MinValue;
    protected void Initialize(string title,Action onClosed)
    {
        module=title;closed=onClosed;canvas=GetComponentInParent<Canvas>(true).rootCanvas;
        cameraController=FindFirstObjectByType<BistroBuilderProfessionalCameraController>();
        editController=FindFirstObjectByType<RestaurantEditInteractionController>();
        font=TMP_FontAsset.CreateFontAsset(Resources.Load<Font>("BistroBuilder/UI/Personal/RobotoCondensed-Variable"));
        font.name=title+" Roboto Condensed";font.boldStyle=.4f;font.boldSpacing=0;
        font.fallbackFontAssetTable=new(){BistroBuilderTypography.Body};
        decoration=Resources.Load<Texture2D>("BistroBuilder/UI/Personal/decoracion-referencia-hd");
        titleArt=Resources.Load<Texture2D>("BistroBuilder/UI/Management/"+title.ToLowerInvariant()+"-title");
        surface=new GameObject("Contenido "+title+" aprobado",typeof(RectTransform),typeof(BistroBuilderUiThemeScope)).GetComponent<RectTransform>();
        surface.SetParent(transform,false);Stretch(surface);surface.gameObject.SetActive(false);
    }
    public void Invalidate()=>dirty=true;
    public virtual void Open()
    {
        if(IsOpen)return;surface.gameObject.SetActive(true);transform.SetAsLastSibling();
        if(!gated){if(cameraController!=null){cameraBefore=cameraController.enabled;cameraController.enabled=false;}
        if(editController!=null){editBefore=editController.enabled;editController.enabled=false;}gated=true;}
        Invalidate();
    }
    public void Close()
    {
        DismissModal();DiscardForm();if(surface!=null)surface.gameObject.SetActive(false);RestoreInput();closed?.Invoke();
    }
    public bool TryCloseForNavigation()
    {
        if(!IsOpen)return true;
        if(HasUnsavedForm){Guard(Close);return false;}
        if(HasModal)return false;
        Close();return true;
    }
    protected void RequestClose(){if(HasUnsavedForm)Guard(Close);else Close();}
    protected void Guard(Action continuation)
    {
        Confirm("Cambios sin guardar","Tienes cambios en el formulario. Puedes seguir revisándolos o descartarlos.","Descartar cambios",()=>{DismissModal();DiscardForm();continuation();Invalidate();});
    }
    protected void Navigate(Action continuation){if(HasUnsavedForm)Guard(continuation);else{DismissModal();continuation();Invalidate();}}
    protected virtual void OnDestroy(){RestoreInput();if(font!=null)Destroy(font);}
    private void RestoreInput(){if(!gated)return;if(cameraController!=null)cameraController.enabled=cameraBefore;if(editController!=null)editController.enabled=editBefore;gated=false;}
    protected virtual void LateUpdate()
    {
        if(!IsOpen)return;
        if (BistroBuilderManagementDropdown.HasOpenList && Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true){if(BistroBuilderManagementDropdown.TryConsumeEscape())return;if(HasModal)DismissModal();else RequestClose();return;}
        float scale=Mathf.Max(.01f,canvas.scaleFactor);var root=(RectTransform)transform;
        root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;
        root.offsetMin=new(0,BistroBuilderHudAppearance.FooterHeight/scale);root.offsetMax=new(0,-BistroBuilderHudAppearance.HeaderHeight/scale);
        var next=root.rect.size;bool resized=(next-size).sqrMagnitude>.25f;
        if(resized){size=next;dirty=true;if(modal!=null)DismissModal();}
        long current=Revision;if(current!=revision){revision=current;dirty=true;}
        if(!dirty||modal!=null||size.x<1||size.y<1)return;
        var selected=EventSystem.current?.currentSelectedGameObject;
        var input=selected!=null?selected.GetComponent<TMP_InputField>():null;
        string focus=input!=null&&input.isFocused?input.name:null;int caret=input!=null?input.caretPosition:0;
        // Keep fields and their caret stable while editing; domain invalidations
        // are revalidated when the user reviews a command.
        if(focus!=null&&!resized&&!RebuildWhileTyping(focus))return;
        sx=size.x/1280;sy=size.y/564;unit=Mathf.Min(sx,sy);dirty=false;Clear(surface);
        body=Box(surface,module,0,0,1280,564,0,new Color32(49,44,37,255),new Color32(41,39,35,255));
        body.GetComponent<BistroBuilderPersonalSurface>().raycastTarget=true;bodyGroup=body.gameObject.AddComponent<CanvasGroup>();
        Draw();
        if(focus!=null){var field=body.GetComponentsInChildren<TMP_InputField>().FirstOrDefault(f=>f.name==focus);if(field!=null){field.ActivateInputField();field.caretPosition=caret;}}
    }
    protected virtual bool RebuildWhileTyping(string name)=>name.StartsWith("Buscar",StringComparison.Ordinal);
    protected abstract void Draw();
    protected RectTransform Sidebar(string[] labels,int active,Action<int> change,string[] glyphs=null)
    {
        var rail=Box(body,"Lateral",0,0,240,564,0,new Color32(48,43,35,255),new Color32(57,48,36,255));
        Box(rail,"Separador",239,0,1,564,0,Edge,Edge);
        if (titleArt != null && BistroBuilderInterfaceLanguage.Selected == 0)Art(rail,module,titleArt,new Rect(0,0,1,1),16,6,218,67);
        else
        {
            var title = Label(rail,module,module,20,9,218,65,36,Ivory,overrideFont:BistroBuilderTypography.Title);
            if (BistroBuilderInterfaceLanguage.Selected != 0)
            {
                title.enableAutoSizing = true;
                title.fontSizeMin = title.fontSize * .7f;
                title.fontSizeMax = title.fontSize;
                title.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }
        if(decoration!=null){Art(rail,"Planta y luz",decoration,new Rect(0,0,92f/489,101f/241),0,327,239,237);
        var c=new Color32(53,46,36,255);Box(rail,"Degradado",0,327,239,57,0,c,new Color(c.r/255f,c.g/255f,c.b/255f,0));}
        for(int i=0;i<labels.Length;i++){int n=i;var b=Button(rail,labels[i],"",10,93+i*55,228,47,()=>Navigate(()=>change(n)),i==active?ButtonStyle.Selected:ButtonStyle.Rail);
        Icon(b,glyphs!=null?glyphs[i]:"rules",18,14,20,Ivory);Label(b,"Texto",labels[i],48,0,172,47,19,Ivory,bold:true);}
        return rail;
    }
    protected void Heading(string title,string subtitle)
    {
        Label(body,"Título",title,260,13,720,37,26,Ivory,bold:true);Label(body,"Subtítulo",subtitle,260,48,760,25,16,Brass);
        Button(body,"Cerrar "+module,"×",1224,16,36,32,RequestClose,textSize:22);
        if(message!="")Label(body,"Aviso",message,260,536,1000,25,15,Ivory);
    }
    protected RectTransform Tray(RectTransform p,string title,float x,float y,float w,float h,string glyph="rules")
    {var r=Box(p,title,x,y,w,h,14,Stone,Coal,Edge);Icon(r,glyph,15,13,20,Ivory);Label(r,"Cabecera",title,44,0,w-58,43,19,Ivory,bold:true);return Box(r,"Marfil",1,43,w-2,h-45,12,Cream,Paper,Ivory);}
    protected void Para(RectTransform p,string name,string text,float x,float y,float w,float h,float fs=17,Color? color=null,bool bold=false)
    {var t=Label(p,name,text,x,y,w,h,fs,color??GoldInk,bold:bold);t.textWrappingMode=TextWrappingModes.Normal;}
    protected void ModalFailure(string error){if(modalError!=null)modalError.text=error;message=error;}
    protected void TableHeader(RectTransform p,string[] titles,float[] columns,float y,float width)
    {var r=Box(p,"Columnas",0,y,width,32,0,Stone,Coal);for(int i=0;i<titles.Length;i++)Label(r,titles[i],titles[i],columns[i]+12,0,(i+1<columns.Length?columns[i+1]:width)-columns[i]-20,32,14,Ivory,bold:true);}
    public static T Find<T>()where T:UnityEngine.Object=>FindFirstObjectByType<T>(FindObjectsInactive.Include);
    protected static string TimeOfDay(int minute)=>(minute/60).ToString("00")+":"+(minute%60).ToString("00");
    protected static string ShortId(string id)=>string.IsNullOrEmpty(id)?"—":id.Length>16?id.Substring(0,16)+"…":id;
}
