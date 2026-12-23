using UnityEngine;

namespace BlockyTidy
{
    internal sealed class CabinSound
    {
        readonly AudioSource source;
        readonly AudioClip pick,success,error;
        public CabinSound(GameObject root)
        {
            source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            pick=Tone(620,.09f);
            success=Tone(880,.32f);
            error=Tone(175,.16f);
        }

        static AudioClip Tone(float hz,float seconds)
        {
            const int rate=22050;
            var data=new float[(int)(rate*seconds)];
            float phase=0;
            for(int i=0;i<data.Length;i++)
            {
                float f=(float)i/data.Length;
                phase+=2*Mathf.PI*hz/rate*(seconds>.2f && f>.35f?1.5f:1f);
                data[i]=.14f*Mathf.Sin(phase)*Mathf.Min(1,i/120f)*(1-f)*(1-f);
            }
            var clip=AudioClip.Create("Cabin tone",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        public void Pick()=>source.PlayOneShot(pick);
        public void Error()=>source.PlayOneShot(error);
        public void Complete(bool won)
        {
            source.PlayOneShot(success);
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if(won && SystemInfo.supportsVibration) Handheld.Vibrate();
#endif
        }
        public void Dispose()
        {
            Object.Destroy(pick); Object.Destroy(success); Object.Destroy(error);
        }
    }
}
