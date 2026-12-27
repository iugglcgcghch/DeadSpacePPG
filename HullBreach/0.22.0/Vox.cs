using UnityEngine;
namespace ShadowHitchhiker
{
    internal enum Cue
    {
            Cut,Focus,Turn,Grip,Dot,Rig,Vitals,
            Creeper,Nest,Host,Hands,Slasher,Scythes,Infector,
            Probe,Axe,Split,Feelers,Leaper,Tail,Lurker,
            Volley,Spitter,Acid,Puker,Bile,Caustic,Rush,
            Fault,Swarmer,Cling,Brood,Swarm,Burrow,Brute,
            Maul,Spore,Divider,Scatter,Rehost,Guardian,Root,
            Pod,Hunter,Regrow,Sever,Fade,Expire,Tiny,
            ClickA,ClickB,TickA,TickB,TapA,TapB,DragA,
            DragB,StepA,StepB,ScrapeA,ScrapeB,BootA,BootB,
            PaceA,PaceB,MassA,MassB,Fold,Skull,Chirr,
            Hush,Rasp,Bubble,Thorax,Low,Heave,Spasm,
            Hollow,Flutter,Pant,Howl,Valve
    }
    internal static class Vox
    {
        private static readonly string[] files={
            "fx-cut.wav","fx-focus.wav","fx-turn.wav","fx-grip.wav",
            "fx-dot.wav","fx-rig.wav","fx-vitals.wav","fx-creeper.wav",
            "fx-nest.wav","fx-host.wav","fx-hands.wav","fx-slasher.wav",
            "fx-scythes.wav","fx-infector.wav","fx-probe.wav","fx-axe.wav",
            "fx-split.wav","fx-feelers.wav","fx-leaper.wav","fx-tail.wav",
            "fx-lurker.wav","fx-volley.wav","fx-spitter.wav","fx-acid.wav",
            "fx-puker.wav","fx-bile.wav","fx-caustic.wav","fx-rush.wav",
            "fx-fault.wav","fx-swarmer.wav","fx-cling.wav","fx-brood.wav",
            "fx-swarm.wav","fx-burrow.wav","fx-brute.wav","fx-maul.wav",
            "fx-spore.wav","fx-divider.wav","fx-scatter.wav","fx-rehost.wav",
            "fx-guardian.wav","fx-root.wav","fx-pod.wav","fx-hunter.wav",
            "fx-regrow.wav","fx-sever.wav","fx-fade.wav","fx-expire.wav",
            "fx-tiny.wav","fx-clicka.wav","fx-clickb.wav","fx-ticka.wav",
            "fx-tickb.wav","fx-tapa.wav","fx-tapb.wav","fx-draga.wav",
            "fx-dragb.wav","fx-stepa.wav","fx-stepb.wav","fx-scrapea.wav",
            "fx-scrapeb.wav","fx-boota.wav","fx-bootb.wav","fx-pacea.wav",
            "fx-paceb.wav","fx-massa.wav","fx-massb.wav","fx-fold.wav",
            "fx-skull.wav","fx-chirr.wav","fx-hush.wav","fx-rasp.wav",
            "fx-bubble.wav","fx-thorax.wav","fx-low.wav","fx-heave.wav",
            "fx-spasm.wav","fx-hollow.wav","fx-flutter.wav","fx-pant.wav",
            "fx-howl.wav","fx-valve.wav"
        };
        private static readonly float[] gains={
            0.73f,0.74f,0.49f,0.32f,0.23f,0.24f,0.32f,0.47f,0.47f,
            0.41f,0.38f,0.54f,0.52f,0.43f,0.37f,0.51f,0.57f,0.39f,
            0.53f,0.37f,0.38f,0.52f,0.46f,0.38f,0.48f,0.48f,0.36f,
            0.49f,0.36f,0.28f,0.27f,0.59f,0.35f,0.48f,0.66f,0.55f,
            0.46f,0.54f,0.52f,0.42f,0.51f,0.27f,0.37f,0.58f,0.46f,
            0.36f,0.37f,0.55f,0.25f,0.243f,0.224f,0.218f,0.201f,0.21f,
            0.19f,0.265f,0.253f,0.24f,0.226f,0.26f,0.25f,0.276f,0.25f,
            0.328f,0.312f,0.417f,0.39f,0.18f,0.335f,0.26f,0.204f,0.263f,
            0.245f,0.225f,0.306f,0.291f,0.25f,0.252f,0.233f,0.223f,0.27f,
            0.151f
        };
        private static readonly float[] intervals={
            0.045f,0.045f,0.048f,0.1f,0.085f,0.35f,0.4f,0.18f,0.19f,
            0.25f,0.16f,0.137f,0.23f,0.18f,0.155f,0.16f,0.27f,0.15f,
            0.19f,0.16f,0.28f,0.12f,0.19f,0.152f,0.215f,0.18f,0.25f,
            0.16f,0.25f,0.19f,0.145f,0.26f,0.18f,0.155f,0.31f,0.18f,
            0.245f,0.23f,0.265f,0.245f,0.255f,0.164f,0.14f,0.208f,0.34f,
            0.19f,0.24f,0.265f,0.19f,0.075f,0.076f,0.077f,0.067f,0.109f,
            0.101f,0.15f,0.151f,0.105f,0.109f,0.126f,0.127f,0.135f,0.135f,
            0.148f,0.149f,0.164f,0.161f,0.228f,0.66f,0.64f,0.53f,0.68f,
            0.68f,0.65f,0.85f,0.8f,0.6f,0.69f,0.52f,0.6f,0.81f,
            0.95f
        };
        private static readonly AudioClip[] samples=new AudioClip[files.Length];
        private static readonly float[] after=new float[files.Length];
        private static float window,last,nextBreath;
        private static int background;
        private static int starts;
        internal static event System.Action<PhysicalBehaviour,AudioClip,float> Played;
        internal static void Load(){
            window=last=nextBreath=0;starts=background=0;
            for(int i=0;i<samples.Length;i++){
                after[i]=0;
                samples[i]=ModAPI.LoadSound(files[i]);
            }
        }
        internal static bool At(LimbBehaviour part,Cue id){
            return part&&At(part.PhysicalBehaviour,id);
        }
        internal static bool At(PhysicalBehaviour emitter,Cue id){
            int i=(int)id;
            if(!emitter||emitter.isDisintegrated||!emitter.isActiveAndEnabled||!samples[i]||!emitter.MainAudioSource)return false;
            float now=Time.time;
            if(now<last){
                window=nextBreath=0;starts=background=0;
                for(int k=0;k<after.Length;k++)after[k]=0;
            }
            last=now;
            if(now<after[i])return i<=(int)Cue.Focus;
            if(now>=window){window=now+.098f;starts=background=0;}
            bool direct=i<=(int)Cue.Dot;
            bool soft=i>=(int)Cue.ClickA;
            bool breathing=i>=(int)Cue.Skull;
            if(!direct&&starts>=5||soft&&background>=2||breathing&&now<nextBreath)return false;
            if(breathing)nextBreath=now+.657f;
            float level=gains[i]*(direct||starts<2?1f:.76f);
            if(soft)background++;else if(!direct)starts++;
            after[i]=now+intervals[i];
            emitter.PlayClipOnce(samples[i],level);
            var notify=Played;
            if(notify!=null)notify(emitter,samples[i],level);
            return true;
        }
    }
}
