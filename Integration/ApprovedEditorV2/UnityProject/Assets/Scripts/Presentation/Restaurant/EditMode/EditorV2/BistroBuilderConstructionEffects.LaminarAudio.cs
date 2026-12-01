using UnityEngine;

/// <summary>A small owned Foley layer; global volume stays with the existing options AudioListener.</summary>
public sealed partial class BistroBuilderConstructionEffects
{
    AudioSource laminarMotionAudio,laminarSealAudio;
    AudioClip laminarMotionClip,laminarSealClip;
    float laminarAudioStart=-2;bool laminarAudioSealed;
    void InitializeLaminarAudio()
    {
        var go=new GameObject("K2_LaminarFoley");go.transform.SetParent(transform,false);
        laminarMotionAudio=go.AddComponent<AudioSource>();laminarSealAudio=go.AddComponent<AudioSource>();
        foreach(var source in new[]{laminarMotionAudio,laminarSealAudio}){source.playOnAwake=false;source.spatialBlend=0;source.volume=0;source.priority=160;}
        laminarMotionClip=BuildLaminarFoley(false);laminarSealClip=BuildLaminarFoley(true);
        laminarMotionAudio.clip=laminarMotionClip;laminarMotionAudio.loop=true;laminarSealAudio.clip=laminarSealClip;
    }
    static AudioClip BuildLaminarFoley(bool seal)
    {
        const int rate=24000;float duration=seal?.105f:.50f;var samples=new float[Mathf.RoundToInt(rate*duration)];
        uint state=0x4b32464fu;float filtered=0;
        for(int i=0;i<samples.Length;i++)
        {
            state=1664525u*state+1013904223u;
            float noise=(state>>8)/8388607.5f-1;filtered=Mathf.Lerp(filtered,noise,.16f);
            float t=i/(float)rate,edge=Mathf.Sin(Mathf.PI*i/(samples.Length-1));
            if(seal)
                samples[i]=edge*edge*(filtered*.16f*Mathf.Exp(-t*18)+Mathf.Sin(t*1256.637f)*.15f*Mathf.Exp(-t*28)+Mathf.Sin(t*2199.115f)*.055f*Mathf.Exp(-t*35));
            else
                samples[i]=edge*edge*(noise-filtered)*.10f*(.78f+.22f*Mathf.Sin(t*Mathf.PI*24));
        }
        var clip=AudioClip.Create(seal?"K2_MineralSeal":"K2_FineLamellae",samples.Length,1,rate,false);
        clip.hideFlags=HideFlags.DontSave;clip.SetData(samples,0);return clip;
    }
    void UpdateLaminarAudio()
    {
        if(laminarMotionAudio==null)return;
        bool active=SelectedIndex==4&&confirmation.Count>0&&!inspection&&EffectsEnabled&&Time.unscaledTime>=started+demoDelay;
        if(!active){StopLaminarAudio();return;}
        if(laminarAudioStart!=started){StopLaminarAudio();laminarAudioStart=started;laminarAudioSealed=false;}
        float p=Progress,sealStart=NormalDuration-Configuration.laminarSealSeconds;
        if(p*NormalDuration<sealStart)
        {
            laminarMotionAudio.pitch=PlaybackRate;laminarMotionAudio.volume=.10f*Mathf.Clamp01(p/.05f);
            if(!laminarMotionAudio.isPlaying)laminarMotionAudio.Play();
        }
        else
        {
            laminarMotionAudio.Stop();
            if(!laminarAudioSealed){laminarAudioSealed=true;laminarSealAudio.pitch=PlaybackRate;laminarSealAudio.volume=.25f;laminarSealAudio.Play();}
        }
    }
    void StopLaminarAudio()
    {
        if(laminarMotionAudio!=null)laminarMotionAudio.Stop();
        if(laminarSealAudio!=null)laminarSealAudio.Stop();
        laminarAudioStart=-2;laminarAudioSealed=false;
    }
    void DisposeLaminarAudio()
    {
        StopLaminarAudio();if(laminarMotionClip!=null)Destroy(laminarMotionClip);if(laminarSealClip!=null)Destroy(laminarSealClip);
    }
}
