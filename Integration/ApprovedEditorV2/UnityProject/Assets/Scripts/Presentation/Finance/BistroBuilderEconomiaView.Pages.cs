using System;
using TMPro;
using UnityEngine;

public sealed partial class BistroBuilderEconomiaView
{
    private int overviewPage,resultsPage,historyPage;private bool debtTab;
    private void ChapterControls(string[] labels,int selected,Action<int> choose)
    {for(int i=0;i<labels.Length;i++){int n=i;Button(body,"Vista "+labels[i],labels[i],260+i*184,72,174,31,()=>{choose(n);Invalidate();},selected==i?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);}}
    private static bool Named(Transform t,params string[] names)=>Array.IndexOf(names,t.name)>=0;
    private void Y(RectTransform rect,float y){if(rect!=null)rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,-y*sy);}
    private void Overview()
    {
        OverviewLegacy();
        foreach(RectTransform child in work)
        {
            if(child.name=="Contribución por servicio"){child.gameObject.SetActive(overviewPage==1);Y(child,0);}
            else if(child.name=="Cobertura")Y(child,overviewPage==0?286:255);
            else child.gameObject.SetActive(overviewPage==0);
        }
    }
    private void Results()
    {
        ResultsLegacy();
        foreach(var child in work.GetComponentsInChildren<RectTransform>(false))
        {
            if(child.parent!=work)continue;
            if(child.name=="Ir a Caja"||child.name=="Volver a hoy")
            {
                child.SetParent(body,false);float x=child.name=="Ir a Caja"?1030:830;
                child.anchoredPosition=new Vector2(x*sx,-72*sy);child.sizeDelta=new Vector2((child.name=="Ir a Caja"?230:185)*sx,31*sy);
                var caption=child.Find("Texto") as RectTransform;if(caption!=null){caption.anchorMin=Vector2.zero;caption.anchorMax=Vector2.one;caption.offsetMin=new(5*sx,0);caption.offsetMax=new(-5*sx,0);}
            }
            else if(child.name=="Aportación de los servicios"){child.gameObject.SetActive(resultsPage==1);Y(child,0);}
            else child.gameObject.SetActive(resultsPage==0);
        }
    }
    private void History()
    {
        var host=work;
        string[] labels={"Gráfico y balance","Comparación","Servicios y cobertura"};
        for(int i=0;i<labels.Length;i++){int n=i;Button(host,"Histórico "+i,labels[i],i*238,0,226,31,()=>{historyPage=n;Invalidate();},historyPage==i?ButtonStyle.Gold:ButtonStyle.Dark,textSize:17);}
        work=Place(host,"Vista del histórico",0,39,1000,383);HistoryLegacy();
        foreach(RectTransform child in work)
        {
            bool visible=historyPage==0?Named(child,"Evolución del periodo","Balance del periodo","Días"):historyPage==1?Named(child,"Frente al periodo anterior","Calidad del periodo","Destacados"):Named(child,"Aportación de los servicios","Calidad del periodo","Destacados");
            child.gameObject.SetActive(visible);if(!visible)continue;
            if(child.name=="Días"){Y(child,353);child.sizeDelta=new Vector2(child.sizeDelta.x,28*sy);var text=child.GetComponent<TMP_Text>();if(text!=null)text.fontSize=16*unit;}
            else if(child.name=="Frente al periodo anterior"||child.name=="Aportación de los servicios")Y(child,0);
            else if(child.name=="Calidad del periodo")Y(child,historyPage==1?244:254);
            else if(child.name=="Destacados")Y(child,320);
        }
        work=host;
    }
    private void Financing()
    {
        if(debtTab){Debt(0);return;}
        FinancingLegacy();
        var debt=work.Find("Deuda y capacidad");if(debt!=null)debt.gameObject.SetActive(false);
        var conditions=work.Find("Condiciones de la oferta") as RectTransform;
        if(conditions!=null)
        {
            conditions.sizeDelta=new Vector2(conditions.sizeDelta.x,422*sy);
            var paper=conditions.Find("Marfil") as RectTransform;if(paper!=null){paper.sizeDelta=new Vector2(paper.sizeDelta.x,377*sy);var review=paper.Find("Revisar solicitud") as RectTransform;if(review!=null&&review.anchoredPosition.y<-330*sy)Y(review,330);}
        }
        foreach(string name in new[]{"Todos los contratos","Calendario de cuotas"})
        {
            var tray=work.Find(name) as RectTransform;if(tray==null)continue;tray.sizeDelta=new Vector2(tray.sizeDelta.x,416*sy);
            var paper=tray.Find("Marfil") as RectTransform;if(paper!=null){paper.sizeDelta=new Vector2(paper.sizeDelta.x,371*sy);var automatic=paper.Find("Automático") as RectTransform;Y(automatic,336);}
        }
    }
}
