using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    /// <summary>Baked once into loop clips, never synthesizes or allocates in Update or the audio callback.</summary>
    public static class CartoonMusicSynth
    {
        private static readonly int[] Tempos={104,164,70,88,184,112};
        private static readonly int[][] Melodies={new[]{0,4,7,9,7,4,2,5,0,4,7,12,9,7,4,2},new[]{0,2,3,7,3,2,0,-1,0,3,7,10,7,3,2,-1},new[]{0,4,7,11,9,7,4,2,5,9,12,16,12,9,7,2},new[]{0,0,7,0,-2,0,5,0,0,0,3,0,-5,0,-2,0},new[]{0,7,12,7,4,7,9,7,5,9,12,9,2,7,11,7},new[]{0,0,4,7,12,7,9,7,5,9,7,4,2,7,4,0}};
        private static float Frequency(float midi)=>440*Mathf.Pow(2,(midi-69)/12);
        private static float Tone(float time,float hz,float harmonic)=>Mathf.Sin(time*hz*2*Mathf.PI)+harmonic*Mathf.Sin(time*hz*4*Mathf.PI);
        public static AudioClip Loop(EArenaMusicState state)
        {
            const int rate=22050;int mode=(int)state;float tempo=Tempos[mode],beatSeconds=60/tempo;int count=Mathf.RoundToInt(16*beatSeconds*rate);var samples=new float[count];
            for(int i=0;i<count;i++)
            {
                float time=i/(float)rate,beat=time/beatSeconds;float subdivisions=mode==1?4:mode==2?.5f:mode==3?1:2;
                int step=Mathf.FloorToInt(beat*subdivisions);float phase=Mathf.Repeat(beat*subdivisions,1),local=phase*beatSeconds/subdivisions;
                float midi=(mode==3?36:mode==4?65:mode==2?60:mode==5?60:64)+Melodies[mode][step%16];
                float env=Mathf.Min(1,phase*35)*Mathf.Exp(-phase*(mode==2?2.4f:mode==3?5:mode==5?3:9));
                float lead=Tone(local,Frequency(midi),mode==3?.48f:mode==5?.3f:.12f)*env;
                if(mode==2)lead=(Tone(local,Frequency(midi),.15f)+Tone(local,Frequency(midi-12),.1f)*.3f)*env*.65f;
                if(mode==5)lead+=Tone(local,Frequency(midi-5),.18f)*env*.25f;
                float bassPhase=Mathf.Repeat(beat,1),bass=Tone(bassPhase*beatSeconds,Frequency(mode==3?24:36+(Mathf.FloorToInt(beat)%2==0?0:7)),.2f)*Mathf.Exp(-bassPhase*7)*Mathf.Min(1,bassPhase*60);
                float rhythm=mode==2?0:Mathf.Sin(bassPhase*500)*Mathf.Exp(-bassPhase*45)*.08f;
                float seam=Mathf.Min(1,time/.018f)*Mathf.Min(1,(count-i)/(rate*.045f));samples[i]=Mathf.Clamp((lead*.22f+bass*.16f+rhythm)*seam,-.85f,.85f);
            }
            var clip=AudioClip.Create("Fallback_"+state+"_"+Tempos[mode]+"BPM",count,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public static AudioClip RecordScratch()
        {
            const int rate=22050,count=3308;var samples=new float[count];uint noise=77661;float phase=0,previous=0;
            for(int i=0;i<count;i++){float n=i/(float)count;noise=noise*1664525+1013904223;float white=(noise&65535)/32768f-1;phase+=(1800-1500*n+Mathf.Sin(n*28)*320)*2*Mathf.PI/rate;float envelope=Mathf.Sin(n*Mathf.PI)*Mathf.Min(1,n*40);samples[i]=Mathf.Clamp((Mathf.Sin(phase)*.24f+(white-previous*.7f)*.45f)*envelope,-.7f,.7f);previous=white;}
            var clip=AudioClip.Create("ComedyRecordScratch_150ms",count,1,rate,false);clip.SetData(samples,0);return clip;
        }
    }
}
