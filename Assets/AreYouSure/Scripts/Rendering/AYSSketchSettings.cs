using System;
using UnityEngine;

namespace AreYouSure
{
    [Serializable]
    public sealed class AYSSketchSettings
    {
        const string Key="AYS08.sketch";
        public float paint=1,ink=.32f,width=1.20f,grain=.68f,contrast=.47f,tones=.13f,saturation=.94f,focus=.78f;
        static AYSSketchSettings current;
        public static AYSSketchSettings Current
        {
            get
            {
                if(current!=null)return current;
                current=new AYSSketchSettings();
                var json=PlayerPrefs.GetString(Key,"");
                if(json.Length>0)try{JsonUtility.FromJsonOverwrite(json,current);}catch(ArgumentException){}
                return current;
            }
        }

        public void Save()=>PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        public static void RestoreDefaults()=>current=new AYSSketchSettings();
    }
}
