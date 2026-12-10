using System;
using UnityEngine;

namespace AreYouSure
{
    public sealed class AYSStage05Atmosphere : MonoBehaviour
    {
        [Serializable]
        public sealed class Person
        {
            public Transform root,chest,head,leftArm,rightArm,leftElbow,rightElbow;
            Driven sway,nod,upperL,upperR,elbowL,elbowR;
            float talking;

            public void Configure(Transform other)
            {
                var heading=Vector3.ProjectOnPlane(other.position-root.position,Vector3.up).normalized;
                var sideways=Vector3.Cross(Vector3.up,heading);
                sway=new Driven(chest,heading);
                nod=new Driven(head,sideways);
                upperL=new Driven(leftArm,sideways);
                upperR=new Driven(rightArm,sideways);
                elbowL=new Driven(leftElbow,sideways);
                elbowR=new Driven(rightElbow,sideways);
            }

            public void Animate(float time,float dt,bool speaks,bool listens,int variation)
            {
                talking=Mathf.MoveTowards(talking,speaks?1:0,dt*2.7f);
                float phase=variation==0?.45f:2.55f;
                float rhythm=Mathf.Sin(time*1.13f+phase);
                float gesture=.31f+.69f*Mathf.SmoothStep(0,1,.5f+Mathf.Sin(time*2.05f+phase)*.5f);
                sway.Angle(rhythm*1.23f);
                nod.Angle(Mathf.Sin(time*.94f+phase)*2.34f+talking*gesture*2.8f+(listens?Mathf.Sin(time*.81f+phase)*1.9f:0));
                float reach=talking*gesture;
                upperL.Angle(variation==0?-6f*reach:Mathf.Sin(time+phase)*.9f);
                upperR.Angle(variation==1?-8.8f*reach:Mathf.Sin(time*.91f+phase)*.6f);
                elbowL.Angle(variation==0?-24f*reach:Mathf.Sin(time*1.1f+phase)*1.3f);
                elbowR.Angle(variation==1?-32f*reach:Mathf.Sin(time*.97f+phase)*1.5f);
            }
        }

        readonly struct Driven
        {
            readonly Transform part;
            readonly Quaternion rest;
            readonly Vector3 axis;

            public Driven(Transform p,Vector3 worldAxis)
            {
                part=p;
                rest=p?p.localRotation:Quaternion.identity;
                axis=p?p.InverseTransformDirection(worldAxis):Vector3.up;
            }

            public void Angle(float degrees)
            {
                if(part)part.localRotation=rest*Quaternion.AngleAxis(degrees,axis);
            }
        }

        public bool deferWindow;
        public Person marta,kamil;
        public Transform fanRotor;
        public Vector3 fanWorldAxis=Vector3.forward;
        public AYSHud hud;
        public AYSAudio audioRig;
        float fanTurns;
        Driven rotor;
        Renderer windowGlass;

        void Awake()
        {
            if(!deferWindow){marta.Configure(kamil.root);kamil.Configure(marta.root);}
            rotor=new Driven(fanRotor,fanWorldAxis);
            var window=deferWindow?null:GameObject.Find("S04V_InteractiveWindow_Glazing");
            if(window)window.TryGetComponent(out windowGlass);
        }

        void Update()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            float t=Time.unscaledTime;
            int speaker=deferWindow?-1:hud.WindowSpeaker;
            if(!deferWindow){
            marta.Animate(t,dt,speaker==0,speaker==1,0);
            kamil.Animate(t,dt,speaker==1,speaker==0,1);
            }
            fanTurns=Mathf.Repeat(fanTurns+dt*320,360);
            rotor.Angle(fanTurns);
            audioRig.SetFocus(speaker>=0 || hud.game.Station && hud.game.Station.source==Source.Radio,dt);
        }

        public Transform SpeakerHead(int speaker)=>deferWindow?null:speaker==0?marta.head:kamil.head;

        public Vector2 SpeakerPane(Camera eye,float anchor)
        {
            if(!windowGlass)return new Vector2(0,1);
            var box=windowGlass.bounds;
            Vector3 center=box.center;
            float left=eye.WorldToViewportPoint(new Vector3(box.min.x,center.y,center.z)).x;
            float right=eye.WorldToViewportPoint(new Vector3(box.max.x,center.y,center.z)).x;
            float middle=eye.WorldToViewportPoint(center).x;
            float low=Mathf.Clamp01(Mathf.Min(left,right));
            float high=Mathf.Clamp01(Mathf.Max(left,right));
            return anchor<middle?new Vector2(low,middle-.018f):new Vector2(middle+.018f,high);
        }
    }
}
