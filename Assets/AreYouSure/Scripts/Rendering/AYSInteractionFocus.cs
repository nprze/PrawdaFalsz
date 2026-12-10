using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure
{
    [DefaultExecutionOrder(80)]
    public sealed class AYSInteractionFocus : MonoBehaviour
    {
        public AYSGame game;
        public MeshFilter paperSource;
        public Mesh paperMesh;
        public Material[] paperMaterials;
        public bool Active => volume && volume.weight>.02f;
        public Rect PageRect { get; private set; }
        Volume volume;
        VolumeProfile profile;
        DepthOfField focus;
        Transform newspaper;
        Renderer tabletop;
        float page;

        void Awake()
        {
            volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=17;
            volume.weight=0;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=profile;
            focus=profile.Add<DepthOfField>(true);
            focus.mode.value=DepthOfFieldMode.Gaussian;
            focus.highQualitySampling.value=false;
            focus.gaussianMaxRadius.value=1.4f;
            if(!paperSource || !paperMesh)return;
            newspaper=new GameObject("Held folded newsprint").transform;
            newspaper.SetParent(game.player.eye.transform,false);
            // A static renderer points to a different combined mesh in player builds.
            newspaper.gameObject.AddComponent<MeshFilter>().sharedMesh=paperMesh;
            var renderer=newspaper.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=paperMaterials;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            tabletop=paperSource.GetComponent<Renderer>();
            newspaper.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if(tabletop)tabletop.enabled=true;
            if(focus)Destroy(focus);
            if(profile)Destroy(profile);
        }

        void LateUpdate()
        {
            // The carried phone is a screen overlay, so the focus stays on the device behind it.
            var station=game.PhoneOpen?game.BehindPhone:game.Station;
            var camera=game.player.eye;
            if(!camera)return;
            float amount=AYSSketchSettings.Current.focus;
            float target=station && !game.Notebook?amount:0;
            volume.weight=Mathf.MoveTowards(volume.weight,target,Time.unscaledDeltaTime*3.0f);
            focus.active=volume.weight>.002f;
            if(station)
            {
                var src=station.source;
                float depth=Mathf.Max(.20f,Vector3.Dot(station.lookAt.position-camera.transform.position,camera.transform.forward));
                if(src==Source.Window)
                {
                    // Quarter-resolution Gaussian remains available on the school profile.
                    focus.mode.value=game.style.school?DepthOfFieldMode.Gaussian:DepthOfFieldMode.Bokeh;
                    focus.focusDistance.value=depth;
                    focus.aperture.value=Mathf.Lerp(13,5.6f,amount);
                    focus.focalLength.value=39;
                }
                else focus.mode.value=DepthOfFieldMode.Gaussian;
                float start=src==Source.Newspaper?.52f:depth+(src==Source.Radio?-.013f:src==Source.TV?.17f:.09f);
                focus.gaussianStart.value=start;
                focus.gaussianEnd.value=start+(src==Source.Window?2.45f:src==Source.Newspaper?.47f:.34f);
                focus.gaussianMaxRadius.value=Mathf.Lerp(.54f,1.48f,amount);
            }
            if(!newspaper)return;
            bool held=station && station.source==Source.Newspaper && !game.Notebook;
            page=Mathf.MoveTowards(page,held?1:0,Time.unscaledDeltaTime*3.8f);
            bool visible=page>.01f;
            tabletop.enabled=!visible;
            newspaper.gameObject.SetActive(visible);
            if(!visible){PageRect=Rect.zero;return;}
            float span=Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);
            const float size=.54f;
            float distance=.128f/(size*span);
            newspaper.localPosition=new Vector3(-.243f*2*span*distance*camera.aspect,
                -.005f-span*distance*.54f*(1-Mathf.SmoothStep(0,1,page)),distance);
            newspaper.localRotation=Quaternion.Euler(-7,180,0);
            Vector3 a=camera.WorldToViewportPoint(newspaper.TransformPoint(new Vector3(.158f,-.115f,.006f)));
            Vector3 b=camera.WorldToViewportPoint(newspaper.TransformPoint(new Vector3(-.158f,.115f,.006f)));
            PageRect=Rect.MinMaxRect(a.x,1-b.y,b.x,1-a.y);
        }

    }
}
