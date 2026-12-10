using UnityEngine;

namespace AreYouSure
{
    public sealed class AYSStation : MonoBehaviour
    {
        public Source source;
        public Transform cameraPoint, lookAt, playerPoint, tuningKnob, frequencyPointer;
        public Transform volumeKnob, markerPoint;
        Quaternion volumeRest;
        public Vector3 pointerTravelAxis=Vector3.right;
        public float pointerTravelSpan=.109f;
        public float fieldOfView = 52;
        public Renderer screenRenderer;
        public int screenMaterialSlot;
        public Vector3 knobLocalAxis=Vector3.forward;
        public Vector3 volumeLocalAxis=Vector3.forward;
        public int readableSlots=3;
        Renderer display;
        public Renderer ScreenRenderer => screenRenderer ? screenRenderer : display;
        MaterialPropertyBlock displayBlock;
        Texture2D bulletin;
        public static string Label(Source s) => s switch {
            Source.Phone=>"Telefon",Source.Computer=>"Komputer",Source.TV=>"Telewizor",
            Source.Radio=>"Radio",Source.Newspaper=>"Gazeta",_=>"Główne okno"
        };
        public string[] Channels => source switch {
            Source.Phone=>new[]{"Wiadomość 1","Wiadomość 2","Wiadomość 3"},
            Source.Computer=>new[]{"Serwis lokalny","Archiwum","Komunikaty"},
            Source.TV=>new[]{"Kanał 1","Kanał 2"},
            Source.Radio=>new[]{"88,4 FM","94,2 FM","103,6 FM"},
            Source.Newspaper=>new[]{"Pierwsza strona"},
            _=>new[]{"Pierwsza wypowiedź","Druga wypowiedź","Dalsza rozmowa"}
        };
        Vector3 pointerRest;
        Quaternion knobRest;
        float targetFrequency=88.4f,visualFrequency=88.4f,frequencyVelocity;
        void Awake()
        {
            if(frequencyPointer) pointerRest=frequencyPointer.localPosition;
            if(tuningKnob) knobRest=tuningKnob.localRotation;
            if(volumeKnob)volumeRest=volumeKnob.localRotation;
            SetVolume(PlayerPrefs.GetFloat("AYS07.radio",.7f));
            string screen=source switch { Source.Phone=>"Phone_Screen",Source.Computer=>"PC_Monitor_Screen",Source.TV=>"TV_Screen",_=>null };
            display=screenRenderer;
            if(!display && screen!=null && GameObject.Find(screen) is GameObject go)go.TryGetComponent(out display);
            if(display)
            {
                displayBlock=new MaterialPropertyBlock();
                bulletin=new Texture2D(96,64,TextureFormat.RGB24,false) {name="Local bulletin raster"};
            }
        }
        public void Present(Story content,Texture2D photo,int channel)
        {
            if(!display || !bulletin)return;
            bool visual=photo && System.Array.Exists(content.fragments,f=>f.Visual);
            if(!visual)
            {
                var colors=new Color32[96*64];
                var band=new[]{new Color32(102,126,133,255),new Color32(125,110,85,255),new Color32(136,104,96,255)}[channel];
                for(int y=0;y<64;y++)for(int x=0;x<96;x++)
                {
                    bool headline=y>=48 && y<60 && x>=5 && x<91;
                    bool lines=y>=17 && y<43 && y%6<=1 && x>9 && x<75+7*(y/6%3);
                    colors[y*96+x]=headline?band:lines?new Color32(143,149,137,255):new Color32(35,47,51,255);
                }
                bulletin.SetPixels32(colors);bulletin.Apply();
            }
            ReadScreenBlock();
            displayBlock.SetTexture("_BaseMap",visual?photo:bulletin);
            displayBlock.SetColor("_BaseColor",Color.white);
            displayBlock.SetFloat("_ScreenStrength",.83f);
            WriteScreenBlock();
        }
        // Puts a live picture (the TV film) on the device screen in the room.
        void ReadScreenBlock()
        {
            // The block is not kept across a script reload in Play mode, while the renderer is.
            displayBlock ??= new MaterialPropertyBlock();
            if(screenRenderer)display.GetPropertyBlock(displayBlock,screenMaterialSlot);
            else display.GetPropertyBlock(displayBlock);
        }
        void WriteScreenBlock()
        {
            if(screenRenderer){
                var content=displayBlock.GetTexture("_BaseMap");
                if(content)displayBlock.SetFloat("_ImageAspect",(float)content.width/content.height);
                display.SetPropertyBlock(displayBlock,screenMaterialSlot);
                display.enabled=true;
            }
            else display.SetPropertyBlock(displayBlock);
        }
        public void ShowPicture(Texture picture)
        {
            if(!display||!picture)return;
            ReadScreenBlock();
            displayBlock.SetTexture("_BaseMap",picture);
            displayBlock.SetColor("_BaseColor",Color.white);
            displayBlock.SetFloat("_ScreenStrength",.83f);
            WriteScreenBlock();
        }
        void OnDestroy(){if(bulletin)Destroy(bulletin);}
        public void SetVolume(float value)
        {
            if(volumeKnob)volumeKnob.localRotation=volumeRest*Quaternion.AngleAxis(Mathf.Lerp(-106,106,Mathf.Clamp01(value)),volumeLocalAxis);
        }

        public void Tune(float mhz) => targetFrequency=Mathf.Clamp(mhz,87.5f,108f);

        void Update()
        {
            if(source!=Source.Radio)return;
            visualFrequency=Mathf.SmoothDamp(visualFrequency,targetFrequency,ref frequencyVelocity,.11f);
            float t=Mathf.InverseLerp(87.5f,108,visualFrequency);
            if(tuningKnob) tuningKnob.localRotation=knobRest * Quaternion.AngleAxis(Mathf.Lerp(-130,130,t),knobLocalAxis);
            if(frequencyPointer) frequencyPointer.localPosition=pointerRest + pointerTravelAxis*((t-.5f)*pointerTravelSpan);
        }

        public Rect ScreenRect(Camera camera)
        {
            if(!display)return new Rect(.23f,.22f,.54f,.54f);
            var b=display.bounds;
            var lo=new Vector2(1,1);
            var hi=Vector2.zero;
            for(int i=0;i<8;i++)
            {
                var corner=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                var viewport=camera.WorldToViewportPoint(corner);
                lo=Vector2.Min(lo,viewport);hi=Vector2.Max(hi,viewport);
            }
            return Rect.MinMaxRect(lo.x,1-hi.y,hi.x,1-lo.y);
        }
    }
}
