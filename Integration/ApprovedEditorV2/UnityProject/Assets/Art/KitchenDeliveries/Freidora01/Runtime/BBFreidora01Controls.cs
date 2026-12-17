using UnityEngine;
[DisallowMultipleComponent]
public sealed class BBFreidora01Controls : MonoBehaviour
{
    [SerializeField] Transform basket, thermostat, drain;
    [SerializeField] Vector3 basketDown,basketUp;
    [SerializeField] Quaternion thermostatOff,thermostatOn,drainClosed,drainOpen;
    float basketTarget,heatTarget,drainTarget,basketValue,heatValue,drainValue;
    public float BasketLift => basketValue;
    public float Thermostat => heatValue;
    public float DrainOpening => drainValue;
    public bool CanHeat => drainValue<.001f&&drainTarget<.001f;
    public void Configure(Transform b,Transform t,Transform d,Vector3 down,Vector3 up,Quaternion off,Quaternion on,Quaternion closed,Quaternion open){
        basket=b;thermostat=t;drain=d;basketDown=down;basketUp=up;thermostatOff=off;thermostatOn=on;drainClosed=closed;drainOpen=open;ResetPose();
    }
    public void LiftBasket(bool lifted)=>basketTarget=lifted?1:0;
    public void SetThermostat(float value)=>heatTarget=CanHeat?Mathf.Clamp01(value):0;
    public void SetDrain(bool open){drainTarget=open?1:0;if(open)heatTarget=0;}
    void Update()=>Advance(Time.deltaTime);
    public void Advance(float dt){
        dt=Mathf.Max(0,dt);
        basketValue=Mathf.MoveTowards(basketValue,basketTarget,dt/.7f);
        heatValue=Mathf.MoveTowards(heatValue,heatTarget,dt/.5f);
        drainValue=Mathf.MoveTowards(drainValue,drainTarget,dt/.5f);
        if(basket)basket.localPosition=Vector3.Lerp(basketDown,basketUp,Mathf.SmoothStep(0,1,basketValue));
        if(thermostat)thermostat.localRotation=Quaternion.Slerp(thermostatOff,thermostatOn,Mathf.SmoothStep(0,1,heatValue));
        if(drain)drain.localRotation=Quaternion.Slerp(drainClosed,drainOpen,Mathf.SmoothStep(0,1,drainValue));
    }
    void ResetPose(){basketTarget=heatTarget=drainTarget=basketValue=heatValue=drainValue=0;if(basket)basket.localPosition=basketDown;if(thermostat)thermostat.localRotation=thermostatOff;if(drain)drain.localRotation=drainClosed;}
    void OnDisable()=>ResetPose();
}
