using UnityEngine;
namespace ShadowHitchhiker
{
    public sealed class Slasher : MonoBehaviour
    {
        private readonly Puppet rig=new Puppet();
        private readonly Senses eyes=new Senses();
        private readonly Lifecycle cycle=new Lifecycle();
        private BoneArt spurs;
        private LimbBehaviour chest,target;
        private bool started,finished;
        public bool Spent;
        private float seek;
        [HideInInspector] public bool Changing;
        [HideInInspector] public float ConversionTime;
        [HideInInspector] public Vector3[] OriginalShape;
        [HideInInspector] public Vector2 OriginalSockets;
        internal static void Register()
        {
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Human"),
                NameOverride="Slasher",
                DescriptionOverride="Two scythe arms, a sudden rush. Cut off one leg and it will drag itself forward. Cut off both blades to stop it.",
                CategoryOverride=Mod.ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite("art-slasher.png",2,true),
                BeforeSpawn=Setup,AfterSpawn=Setup
            });
        }
        private static void Setup(GameObject g)
        {
            if(!g.GetComponent<Slasher>())g.AddComponent<Slasher>();
        }
        private void Start(){if(!started)Wake(!Changing);}
        internal bool Wake(bool mature)
        {
            if(started)return false;
            var person=GetComponent<PersonBehaviour>();
            Changing=!mature;
            if(!person||(Changing&&person.IsAlive()))return false;
            chest=Senses.Part(person,"UpperBody");
            if(!chest||!cycle.TryLatch(person.GetInstanceID(),Time.time))return false;
            if(mature)
            {
                var head=Senses.Part(person,"Head");
                if(head)head.Health=0;
                person.Braindead=true;
            }
            started=true;
            rig.Bind(chest,null);
            rig.Scythes(mature);
            if(mature)rig.Decay(Puppet.ChangeTime);
            else{
                ConversionTime=Mathf.Clamp(ConversionTime,0,Puppet.ChangeTime);
                rig.ConvertStep(ConversionTime,ConversionTime,true);
            }
            spurs=new BoneArt(person,rig,Build.Ripper);
            spurs.Remember(this);
            spurs.Show(rig.Growth,0);
            if(Spent)End();
            return true;
        }
        private void FixedUpdate()
        {
            if(!started||finished)return;
            if(!chest||!chest.Person||!chest.PhysicalBehaviour||chest.PhysicalBehaviour.isDisintegrated||
                chest.Person.IsAlive()||rig.BrokenSpine()){
                End();return;
            }
            if(!chest.PhysicalBehaviour.rigidbody || chest.PhysicalBehaviour.rigidbody.bodyType!=RigidbodyType2D.Dynamic||
                chest.PhysicalBehaviour.rigidbody.constraints==RigidbodyConstraints2D.FreezeAll||chest.Frozen)return;
            if(rig.Blades==0){Vox.At(chest,Cue.Fade);End();return;}
            if(Changing){
                float before=ConversionTime;
                ConversionTime=Mathf.Min(Puppet.ChangeTime,before+Time.fixedDeltaTime);
                rig.ConvertStep(before,ConversionTime,true);
                spurs.Show(rig.Growth,0);
                if(ConversionTime>=8.56f)rig.Move(null);
                if(ConversionTime>=Puppet.ChangeTime)Changing=false;
                return;
            }
            rig.Paint();
            if(Time.time>=seek){
                seek=Time.time+.145f;
                target=eyes.Find(chest.transform.position,8f,chest.Person,null);
            }
            if(!Senses.Living(target))target=null;
            spurs.Show(rig.Growth,rig.Attack);
            rig.Move(target);
        }
        private void End()
        {
            if(finished)return;
            finished=Spent=true;target=null;
            if(spurs!=null)spurs.Stop();
            cycle.Release(Time.time);
        }
        private void OnDestroy(){End();}
    }
}
