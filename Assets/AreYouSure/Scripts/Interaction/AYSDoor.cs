using UnityEngine;

namespace AreYouSure
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class AYSDoor : MonoBehaviour
    {
        [SerializeField] Quaternion closedRotation;
        [SerializeField] float openingAngle=92;
        [SerializeField,Range(.5f,.8f)] float duration=.68f;
        [SerializeField] bool startsOpen;
        [SerializeField] bool locked;
        [SerializeField] bool cabinet;
        [SerializeField] Transform liftStay;
        [SerializeField] Vector3 stayCabinetAnchor,stayDoorAnchor;
        BoxCollider panel;
        AYSAudio audioRig;
        float progress,target,speed;
        readonly Collider[] obstacles=new Collider[32];

        public bool Locked=>locked;
        public bool IsCabinet=>cabinet;
        public bool TargetOpen=>target>.5f;
        public float Openness=>progress;
        public string Prompt=>locked ? "Drzwi wejściowe · zamknięte" :
            (TargetOpen ? "[E] Zamknij " : "[E] Otwórz ")+(cabinet ? "szafkę" : "drzwi");

        public void Configure(Quaternion rest,float openBy,bool openAtStart,bool isLocked)
        {
            closedRotation=rest;openingAngle=openBy;startsOpen=openAtStart;locked=isLocked;
            progress=target=!locked && startsOpen?1:0;
            transform.rotation=Pose(progress);
        }

        public void ConfigureLift(Transform stay,Vector3 cabinetAnchor,Vector3 doorAnchor)
        {
            cabinet=true;
            liftStay=stay;
            stayCabinetAnchor=cabinetAnchor;
            stayDoorAnchor=doorAnchor;
            Configure(transform.rotation,82,false,false);
            UpdateStay();
        }

        void Awake()
        {
            panel=GetComponent<BoxCollider>();
            audioRig=FindFirstObjectByType<AYSAudio>();
            progress=target=!locked && startsOpen?1:0;
            transform.rotation=Pose(progress);
            UpdateStay();
        }

        public bool Toggle()
        {
            if(locked)return false;
            target=TargetOpen?0:1;
            if(audioRig)audioRig.Door(SoundOrigin(target==1?1.06f:.62f),false);
            return true;
        }

        void FixedUpdate()
        {
            if(locked || Mathf.Abs(progress-target)<.00025f)return;
            float next=Mathf.SmoothDamp(progress,target,ref speed,duration*.38f,8,Time.fixedDeltaTime);
            if(Mathf.Abs(next-target)<.009f)next=target;
            float mid=(next+progress)*.5f;
            if(Blocked(mid) || Blocked(next))
            {
                speed=0;
                return;
            }
            progress=next;
            transform.rotation=Pose(progress);
            UpdateStay();
            if(progress==target && audioRig)audioRig.Door(SoundOrigin(1.03f),progress==0);
        }

        Vector3 SoundOrigin(float height)=>transform.position+Vector3.up*(cabinet?-.20f:height);
        Quaternion Pose(float fraction)=>Quaternion.AngleAxis(openingAngle*fraction,cabinet?Vector3.right:Vector3.up)*closedRotation;

        void UpdateStay()
        {
            if(!liftStay)return;
            Vector3 end=transform.TransformPoint(stayDoorAnchor);
            Vector3 direction=end-stayCabinetAnchor;
            liftStay.SetPositionAndRotation((end+stayCabinetAnchor)*.5f,Quaternion.FromToRotation(Vector3.up,direction));
            liftStay.localScale=new Vector3(.012f,direction.magnitude*.5f,.012f);
        }
        public Vector3 CenterAt(float fraction)=>transform.position+Pose(fraction)*Vector3.Scale(panel.center,transform.lossyScale);

        bool Blocked(float fraction)
        {
            var rotation=Pose(fraction);
            Vector3 scale=transform.lossyScale;
            Vector3 full=Vector3.Scale(panel.size*.5f,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
            Vector3 center=CenterAt(fraction);
            // End clearances exclude the hinge and jamb while leaving the player inside the safety envelope.
            Vector3 extent=new(Mathf.Max(.014f,full.x-.023f),Mathf.Max(.014f,full.y-.023f),Mathf.Max(.014f,full.z-.028f));
            int count=Physics.OverlapBoxNonAlloc(center,extent,obstacles,rotation,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=obstacles[i];
                if(hit==panel || hit.transform.IsChildOf(transform))continue;
                return true;
            }
            return false;
        }
    }
}
