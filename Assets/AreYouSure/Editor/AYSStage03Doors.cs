using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure.EditorTools
{
    public static class AYSStage03Doors
    {
        public static string Apply()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/AreYouSure/Scenes/AreYouSure_VerticalSlice.unity" || EditorApplication.isPlaying)
                throw new InvalidOperationException("Otwórz scenę główną w Edit Mode.");
            var leaves=GameObject.Find("ARE_YOU_SURE").GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name.StartsWith("SM_Door_") && t.name.EndsWith("_Leaf")).ToArray();
            foreach(var leaf in leaves)
            {
                if(leaf.GetComponent<AYSDoor>())continue;
                bool entry=leaf.name.Contains("_Entry_");
                string prefix=leaf.name.Substring(0,leaf.name.Length-4);
                var firstJamb=leaf.parent.Find(prefix+"Jamb_01").position;
                var lastJamb=leaf.parent.Find(prefix+"Jamb_02").position;
                var axis=Vector3.ProjectOnPlane(lastJamb-firstJamb,Vector3.up).normalized;
                if(Vector3.Dot(axis,(lastJamb+firstJamb)*.5f-leaf.position)<0)axis=-axis;
                var current=Vector3.ProjectOnPlane(leaf.GetComponent<MeshRenderer>().bounds.center-leaf.position,Vector3.up);
                float swing=Vector3.SignedAngle(current,axis,Vector3.up);
                var closed=Quaternion.AngleAxis(swing,Vector3.up)*leaf.rotation;
                var door=leaf.gameObject.AddComponent<AYSDoor>();
                door.Configure(closed,-swing,!entry,entry);
                foreach(var mesh in leaf.GetComponentsInChildren<MeshRenderer>())
                {
                    GameObjectUtility.SetStaticEditorFlags(mesh.gameObject,0);
                    mesh.receiveGI=ReceiveGI.LightProbes;
                    mesh.lightProbeUsage=LightProbeUsage.BlendProbes;
                }
                EditorUtility.SetDirty(door);
            }
            var player=UnityEngine.Object.FindFirstObjectByType<AYSPlayer>();
            player.eyeHeight=1.67f;player.walkSpeed=2.75f;player.fastSpeed=3.95f;player.defaultFov=73;
            var game=UnityEngine.Object.FindFirstObjectByType<AYSGame>();
            var roomTone=GameObject.Find("ARE_YOU_SURE").GetComponentsInChildren<AYSAudio>(true).First();
            roomTone.computer=game.stations.First(s=>s.source==Source.Computer).transform;
            roomTone.television=game.stations.First(s=>s.source==Source.TV).transform;
            roomTone.radio=game.stations.First(s=>s.source==Source.Radio).transform;
            roomTone.street=new Vector3(-4.2f,1.15f,3.55f);
            EditorUtility.SetDirty(roomTone);
            EditorUtility.SetDirty(player);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            return $"{leaves.Length} skrzydeł, w tym 1 wejściowe z blokadą";
        }
    }
}
