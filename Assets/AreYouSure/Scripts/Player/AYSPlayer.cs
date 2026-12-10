using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class AYSPlayer : MonoBehaviour
    {
        public Camera eye;
        public float sensitivity=.1f,eyeHeight=1.67f,walkSpeed=2.75f,fastSpeed=3.95f,defaultFov=73,range=2.25f;
        [Range(0,1)] public float cameraMotion=.65f;
        public float acceleration=16,deceleration=21;
        public float verticalStep=.016f,lateralStep=.009f,turnRoll=.75f,sprintFov=2.2f;
        public bool controls;
        public AYSStation Hovered { get; private set; }
        public AYSDoor HoveredDoor { get; private set; }
        public bool Busy => progress<1;
        public float ActualSpeed { get; private set; }
        public float BobWeight { get; private set; }

        CharacterController controller;
        AYSAudio audioRig;
        Vector3 velocity;
        float yaw,pitch,fallY,stride,distSinceStep,breathe,roll,progress=1,startFov,destFov,travelTime;
        bool home=true;
        Vector3 start,finish,approach,stationApproach;
        Quaternion from,to;
        bool routed;
        readonly RaycastHit[] hits=new RaycastHit[40];

        void Awake()
        {
            controller=GetComponent<CharacterController>();
            audioRig=FindFirstObjectByType<AYSAudio>();
            yaw=transform.eulerAngles.y;
            cameraMotion=PlayerPrefs.GetFloat("AYS.cameraMotion",cameraMotion);
        }

        public void SetCameraMotion(float strength)
        {
            cameraMotion=Mathf.Clamp01(strength);
            PlayerPrefs.SetFloat("AYS.cameraMotion",cameraMotion);
        }

        void Update()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.06f);
            if(Busy)
            {
                StepTransition(dt);
                return;
            }
            if(!controls || !home)
            {
                Hovered=null;
                HoveredDoor=null;
                return;
            }
            var keyboard=Keyboard.current;
            var mouse=Mouse.current;
            bool mouseLook=mouse!=null && (Cursor.lockState==CursorLockMode.Locked || mouse.rightButton.isPressed);
            Vector2 look=mouseLook ? mouse.delta.ReadValue()*sensitivity : Vector2.zero;
            yaw+=look.x;
            pitch=Mathf.Clamp(pitch-look.y,-82,82);
            transform.rotation=Quaternion.Euler(0,yaw,0);
            Vector2 axis=keyboard==null ? Vector2.zero : new Vector2(
                Axis(keyboard.dKey.isPressed,keyboard.aKey.isPressed),Axis(keyboard.wKey.isPressed,keyboard.sKey.isPressed));
            bool fast=keyboard!=null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            Move(axis,fast,dt);
            SyncEyes(dt,look.x,fast);
            FindInteraction();
        }

        static float Axis(bool positive,bool negative)=>(positive?1:0)-(negative?1:0);

        void SyncEyes(float dt,float turn,bool fast)
        {
            float motion=AYSAccessibility.Current.reduceMotion?0:cameraMotion;
            BobWeight=Mathf.MoveTowards(BobWeight,Mathf.Clamp01((ActualSpeed-.12f)/2.2f),dt*6.5f);
            breathe+=dt;
            float gait=motion*BobWeight;
            float rest=motion*(1-BobWeight);
            var offset=new Vector3(Mathf.Sin(stride*.5f)*lateralStep*gait,
                Mathf.Cos(stride)*verticalStep*gait+Mathf.Sin(breathe*1.63f)*.0032f*rest,0);
            float desiredRoll=(Mathf.Sin(stride*.5f)*.36f*BobWeight-Mathf.Clamp(turn*.19f,-turnRoll,turnRoll))*motion;
            roll=Mathf.Lerp(roll,desiredRoll,1-Mathf.Exp(-11*dt));
            eye.transform.SetPositionAndRotation(transform.position+Vector3.up*eyeHeight+transform.TransformVector(offset),
                Quaternion.Euler(pitch,yaw,roll));
            float targetFov=defaultFov+(fast?sprintFov*Mathf.InverseLerp(walkSpeed,fastSpeed,ActualSpeed)*motion:0);
            eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,targetFov,1-Mathf.Exp(-7*dt));
        }

        public CollisionFlags Move(Vector2 axis,bool fast,float dt)
        {
            if(dt<=0)return CollisionFlags.None;
            var wish=Vector2.ClampMagnitude(axis,1);
            var target=transform.TransformDirection(new Vector3(wish.x,0,wish.y))*(fast?fastSpeed:walkSpeed);
            velocity=Vector3.MoveTowards(velocity,target,(wish.sqrMagnitude>.001f?acceleration:deceleration)*dt);
            fallY=controller.isGrounded ? -1.5f : Mathf.Max(-17,fallY-15*dt);
            var previous=transform.position;
            var flags=controller.Move((velocity+Vector3.up*fallY)*dt);
            var moved=transform.position-previous;
            float distance=new Vector2(moved.x,moved.z).magnitude;
            ActualSpeed=distance/dt;
            if(controller.isGrounded && ActualSpeed>.26f)
            {
                float stepLength=fast?1.14f:.85f;
                stride+=distance*(Mathf.PI*2/stepLength);
                distSinceStep+=distance;
                if(distSinceStep>=stepLength)
                {
                    distSinceStep-=stepLength;
                    if(audioRig)audioRig.Step(IsTile(transform.position));
                }
            }
            else if(ActualSpeed<.1f)distSinceStep=0;
            return flags;
        }

        bool IsTile(Vector3 p)
        {
            if(Physics.Raycast(p+Vector3.up*.12f,Vector3.down,out var hit,.5f,~0,QueryTriggerInteraction.Ignore))
            {
                var surface=hit.collider.GetComponentInParent<AYSFloorSurface>();
                if(surface)return surface.tile;
                // The original reference scene has separate collision boxes named for each floor.
                string floor=hit.collider.name;
                return floor.Contains("Bathroom") || floor.Contains("Kitchen");
            }
            return false;
        }

        void FindInteraction()
        {
            int count=Physics.RaycastNonAlloc(eye.transform.position,eye.transform.forward,hits,range,~0,QueryTriggerInteraction.Collide);
            float best=range;
            Hovered=null;HoveredDoor=null;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if(hit.collider==controller || hit.distance>=best)continue;
                var station=hit.collider.GetComponentInParent<AYSStation>();
                if(hit.collider.isTrigger && !station)continue;
                best=hit.distance;Hovered=station;HoveredDoor=hit.collider.GetComponentInParent<AYSDoor>();
            }
        }

        public bool BeginStation(AYSStation target)
        {
            if(!target || !target.cameraPoint || !target.lookAt || Busy || !home)return false;
            Vector3 p=target.cameraPoint.position;
            stationApproach=target.playerPoint ? target.playerPoint.position+Vector3.up*eyeHeight : eye.transform.position;
            Vector3 gaze=target.lookAt.position-p;
            if(gaze.sqrMagnitude<.008f)gaze=eye.transform.forward;
            ResetMovement();
            home=false;
            Blend(p,Quaternion.LookRotation(gaze,Vector3.up),target.fieldOfView,.48f,stationApproach);
            return true;
        }

        public void Return(bool instant=false)
        {
            home=true;
            var p=transform.position+Vector3.up*eyeHeight;
            var q=Quaternion.Euler(pitch,yaw,0);
            if(instant)
            {
                progress=1;eye.transform.SetPositionAndRotation(p,q);eye.fieldOfView=defaultFov;
                return;
            }
            Blend(p,q,defaultFov,.43f,stationApproach);
        }

        void Blend(Vector3 p,Quaternion q,float fov,float duration,Vector3 via)
        {
            start=eye.transform.position;from=eye.transform.rotation;startFov=eye.fieldOfView;
            var clear=ClearPath(start,p);
            bool blocked=(clear-p).sqrMagnitude>.0009f;
            routed=blocked && (via-start).sqrMagnitude>.0064f && (ClearPath(start,via)-via).sqrMagnitude<.0009f
                && (ClearPath(via,p)-p).sqrMagnitude<.0009f;
            finish=routed?p:clear;to=q;destFov=fov;progress=0;travelTime=routed?duration+.17f:duration;
            approach=routed?via:Vector3.Lerp(start,finish,.48f)+Vector3.up*Mathf.Min(.043f,Vector3.Distance(start,finish)*.054f);
            Hovered=null;HoveredDoor=null;BobWeight=0;roll=0;
        }

        void StepTransition(float dt)
        {
            progress=Mathf.MoveTowards(progress,1,dt/travelTime);
            float t=progress*progress*progress*(progress*(6*progress-15)+10);
            Vector3 next=routed
                ? (t<.5f?Vector3.Lerp(start,approach,2*t):Vector3.Lerp(approach,finish,2*t-1))
                : Vector3.Lerp(Vector3.Lerp(start,approach,t),Vector3.Lerp(approach,finish,t),t);
            eye.transform.SetPositionAndRotation(ClearPath(eye.transform.position,next),UprightBlend(from,to,t));
            eye.fieldOfView=Mathf.Lerp(startFov,destFov,t);
        }

        static Quaternion UprightBlend(Quaternion a,Quaternion b,float t)
        {
            var x=a*Vector3.forward;
            var y=b*Vector3.forward;
            var headingA=Quaternion.Euler(0,Mathf.Atan2(x.x,x.z)*Mathf.Rad2Deg,0);
            var headingB=Quaternion.Euler(0,Mathf.Atan2(y.x,y.z)*Mathf.Rad2Deg,0);
            var pitchA=Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(x.y,-1,1))*Mathf.Rad2Deg,0,0);
            var pitchB=Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(y.y,-1,1))*Mathf.Rad2Deg,0,0);
            var level=Quaternion.Slerp(headingA,headingB,t)*Quaternion.Slerp(pitchA,pitchB,t);
            var uprightAtStart=headingA*pitchA;
            return level*Quaternion.Slerp(Quaternion.Inverse(uprightAtStart)*a,Quaternion.identity,Mathf.Clamp01(t*2.7f));
        }

        Vector3 ClearPath(Vector3 origin,Vector3 destination)
        {
            Vector3 delta=destination-origin;
            float length=delta.magnitude;
            if(length<.001f)return destination;
            Vector3 direction=delta/length;
            int count=Physics.SphereCastNonAlloc(origin,.041f,direction,hits,length,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(hits[i].collider!=controller && hits[i].distance>0)
                    length=Mathf.Min(length,Mathf.Max(0,hits[i].distance-.017f));
            return origin+direction*length;
        }

        void ResetMovement()
        {
            velocity=Vector3.zero;
            fallY=ActualSpeed=BobWeight=distSinceStep=0;
        }

        public void PlaceForReview(Vector3 p,Vector3 forward)
        {
            if(!controller)controller=GetComponent<CharacterController>();
            controller.enabled=false;transform.position=p;controller.enabled=true;
            ResetMovement();
            var angles=Quaternion.LookRotation(forward,Vector3.up).eulerAngles;
            yaw=angles.y;pitch=angles.x>180?angles.x-360:angles.x;
            transform.rotation=Quaternion.Euler(0,yaw,0);
            Return(true);
        }
    }
}
