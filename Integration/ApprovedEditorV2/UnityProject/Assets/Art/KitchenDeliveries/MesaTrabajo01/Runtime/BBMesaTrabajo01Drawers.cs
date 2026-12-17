using UnityEngine;
[DisallowMultipleComponent]
public sealed class BBMesaTrabajo01Drawers : MonoBehaviour
{
    [SerializeField] Transform[] drawers = new Transform[4];
    [SerializeField] Vector3[] shut = new Vector3[4], open = new Vector3[4];
    readonly float[] target = new float[4], current = new float[4];
    public void Configure(Transform[] parts, Vector3[] closed, Vector3[] opened)
    { drawers=parts;shut=closed;open=opened; }
    public void SetOpen(int index,bool value)
    { if(index<0||index>=4)return;target[index]=value?1:0; }
    public float Openness(int index)=>index>=0&&index<4?current[index]:0;
    void Update()=>Advance(Time.deltaTime);
    public void Advance(float dt)
    { for(int i=0;i<4;i++){if(!drawers[i])continue;current[i]=Mathf.MoveTowards(current[i],target[i],Mathf.Max(0,dt)/.6f);drawers[i].localPosition=Vector3.Lerp(shut[i],open[i],Mathf.SmoothStep(0,1,current[i]));} }
    void OnDisable(){for(int i=0;i<4;i++){target[i]=current[i]=0;if(drawers[i])drawers[i].localPosition=shut[i];}}
}
