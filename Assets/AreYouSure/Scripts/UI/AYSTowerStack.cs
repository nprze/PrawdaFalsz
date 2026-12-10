using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AreYouSure
{
    internal sealed class AYSTowerStack : IDisposable
    {
        internal const float BlockWidth=2.65f, BlockHeight=.56f, BaseWidth=3.55f, BaseHeight=.28f;
        const float Step=1f/120f, SweepAmplitude=2.65f, LowestView=-.77f;
        const float InitialSweepSpeed=1.65f, DropCarry=.27f, SettleTime=.28f;
        const int PointsPerLevel=3;
        internal const float BoardWidth=8.5f;
        internal const int MaxLevel=8;
        readonly List<(Rigidbody2D body,BoxCollider2D collider)> blocks=new();
        readonly List<(Vector2 position,float rotation)> previousPoses=new();
        readonly Scene scene;
        readonly PhysicsScene2D physics;
        readonly PhysicsMaterial2D contactMaterial;
        Rigidbody2D falling;
        GameObject runRoot;
        float phase,accumulator,targetViewBottom,settledFor;
        bool motionFinished;

        internal AYSTowerStack()
        {
            scene=SceneManager.CreateScene("Tower Stack",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics=scene.GetPhysicsScene2D();
            contactMaterial=new PhysicsMaterial2D("Tower Stack contacts")
            {
                friction=.30f,
                bounciness=0f,
                hideFlags=HideFlags.HideAndDontSave
            };
            Restart();
        }

        internal int BlockCount=>blocks.Count;
        internal int Score { get; private set; }
        internal int Best { get; private set; }
        internal int Level=>LevelForScore(Score);
        internal bool Lost { get; private set; }
        internal bool CanDrop=>!Lost&&!falling;
        internal float ViewBottom { get; private set; }
        internal Vector2 NextPosition=>new(Mathf.Sin(phase)*SweepAmplitude,Top+2.55f);
        internal Vector2 NextVelocity=>new(Mathf.Cos(phase)*SweepAmplitude*SweepSpeed*DropCarry,0);
        internal float NextWidth=>BlockWidth*WidthMultiplier(Level);
        float SweepSpeed=>InitialSweepSpeed*SpeedMultiplier(Level);

        internal static int LevelForScore(int points)=>Mathf.Min(MaxLevel,1+points/PointsPerLevel);
        internal static float SpeedMultiplier(int level)=>1f+(level-1)*.12f;
        internal static float WidthMultiplier(int level)=>1f-(level-1)*.055f;

        internal (Vector2 position,float rotation,float width) GetBlockPose(int index)
        {
            var (body,collider)=blocks[index];
            float width=collider.size.x;
            if(motionFinished)return (body.position,body.rotation,width);
            var (position,rotation)=previousPoses[index];
            float blend=accumulator/Step;
            return (Vector2.Lerp(position,body.position,blend),Mathf.LerpAngle(rotation,body.rotation,blend),width);
        }

        float Top
        {
            get
            {
                float top=BaseHeight*.5f;
                for(int i=0;i<Score;i++)
                    top=Mathf.Max(top,blocks[i].collider.bounds.max.y);
                return top;
            }
        }

        internal void Restart()
        {
            if(runRoot)
            {
                runRoot.SetActive(false);
                UnityEngine.Object.Destroy(runRoot);
            }

            runRoot=new GameObject("Tower blocks") { hideFlags=HideFlags.HideInHierarchy };
            SceneManager.MoveGameObjectToScene(runRoot,scene);
            AddBody("Base",Vector2.zero,new Vector2(BaseWidth,BaseHeight),RigidbodyType2D.Static,out _);
            blocks.Clear();
            previousPoses.Clear();
            falling=null;
            Score=0;
            Lost=false;
            motionFinished=false;
            ViewBottom=targetViewBottom=LowestView;
            phase=-Mathf.PI*.5f;
            accumulator=settledFor=0;
        }

        Rigidbody2D AddBody(string name,Vector2 position,Vector2 size,RigidbodyType2D type,out BoxCollider2D collider)
        {
            var bodyObject=new GameObject(name);
            SceneManager.MoveGameObjectToScene(bodyObject,scene);
            bodyObject.transform.SetParent(runRoot.transform,false);
            bodyObject.transform.position=position;

            var body=bodyObject.AddComponent<Rigidbody2D>();
            body.bodyType=type;
            body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            collider=bodyObject.AddComponent<BoxCollider2D>();
            collider.size=size;
            collider.sharedMaterial=contactMaterial;
            return body;
        }

        internal void Drop()
        {
            if(!CanDrop)return;
            settledFor=0;
            falling=AddBody("Block",NextPosition,new Vector2(NextWidth,BlockHeight),RigidbodyType2D.Dynamic,out var collider);
            falling.gravityScale=1f;
            falling.linearDamping=0f;
            falling.angularDamping=0f;
            falling.linearVelocity=NextVelocity;
            blocks.Add((falling,collider));
            previousPoses.Add((falling.position,falling.rotation));
        }

        internal void Advance(float elapsed)
        {
            if(motionFinished)return;
            elapsed=Mathf.Min(elapsed,.1f);
            if(!Lost)ViewBottom=Mathf.MoveTowards(ViewBottom,targetViewBottom,elapsed*4f);
            if(CanDrop)phase+=elapsed*SweepSpeed;
            accumulator+=elapsed;
            while(accumulator>=Step)
            {
                accumulator-=Step;
                for(int i=0;i<blocks.Count;i++)
                    previousPoses[i]=(blocks[i].body.position,blocks[i].body.rotation);
                physics.Simulate(Step);
                if(!Lost)CheckStack();
            }
            if(Lost)motionFinished=!HasMotionNearBoard();
        }

        bool HasMotionNearBoard()
        {
            foreach(var (body,collider) in blocks)
            {
                if(!body.IsSleeping() && (collider.bounds.max.y>=LowestView-BlockWidth || body.linearVelocity.y>0))
                    return true;
            }
            return false;
        }

        void CheckStack()
        {
            foreach(var (_,collider) in blocks)
            {
                var bounds=collider.bounds;
                // The board floor stays at the base when the camera scrolls up.
                if(bounds.max.y<LowestView || bounds.max.x<-BoardWidth*.5f || bounds.min.x>BoardWidth*.5f)
                {
                    Lost=true;
                    return;
                }
            }

            // A tall stack can be steady without every body entering Box2D's sleep state.
            if(!falling)return;
            bool steady=blocks[^1].collider.IsTouchingLayers();
            foreach(var (body,_) in blocks)
            {
                if(body.linearVelocity.sqrMagnitude<=.0225f && Mathf.Abs(body.angularVelocity)<=7f)continue;
                steady=false;
                break;
            }
            settledFor=steady?settledFor+Step:0;
            if(settledFor<SettleTime)return;

            Score++;
            Best=Mathf.Max(Best,Score);
            falling=null;
            phase=Score%2==0?-Mathf.PI*.5f:Mathf.PI*.5f;
            targetViewBottom=Mathf.Max(LowestView,Top-5.8f);
        }

        public void Dispose()
        {
            if(runRoot)runRoot.SetActive(false);
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(contactMaterial);
        }
    }
}
