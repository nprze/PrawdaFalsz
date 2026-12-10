using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AreYouSure
{
    internal sealed class AYSTowerStack : IDisposable
    {
        internal const float BlockWidth=2.65f, BlockHeight=.56f, BaseWidth=3.55f, BaseHeight=.28f;
        const float Step=1f/120f, SweepAmplitude=2.65f;
        static readonly float BlockRadius=new Vector2(BlockWidth,BlockHeight).magnitude*.5f;
        readonly List<Rigidbody2D> blocks=new();
        readonly Scene scene;
        readonly PhysicsScene2D physics;
        readonly PhysicsMaterial2D contactMaterial;
        Rigidbody2D falling;
        GameObject runRoot;
        float phase, accumulator, dropAge, stableTime;
        bool collapseSettled;

        internal AYSTowerStack()
        {
            scene=SceneManager.CreateScene("Tower Stack",new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics=scene.GetPhysicsScene2D();
            contactMaterial=new PhysicsMaterial2D("Tower Stack contacts")
            {
                friction=.4f,
                bounciness=0f,
                hideFlags=HideFlags.HideAndDontSave
            };
            Restart();
        }

        internal IReadOnlyList<Rigidbody2D> Blocks=>blocks;
        internal int Score { get; private set; }
        internal int Best { get; private set; }
        internal bool Lost { get; private set; }
        internal bool CanDrop=>!Lost&&!falling;
        internal float ViewBottom { get; private set; }
        internal Vector2 NextPosition=>new(Mathf.Sin(phase)*SweepAmplitude,Top+2.55f);
        internal Vector2 NextVelocity=>new(Mathf.Cos(phase)*SweepAmplitude*SweepSpeed,0);
        float SweepSpeed=>Mathf.Min(4.5f,1.9f+Score*.12f);

        float Top
        {
            get
            {
                float top=BaseHeight*.5f;
                for(int i=0;i<Score;i++)
                    top=Mathf.Max(top,blocks[i].position.y+BlockHeight*.5f);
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
            AddBody("Base",Vector2.zero,new Vector2(BaseWidth,BaseHeight),RigidbodyType2D.Static);
            blocks.Clear();
            falling=null;
            Score=0;
            Lost=false;
            ViewBottom=-.77f;
            phase=-Mathf.PI*.5f;
            accumulator=0;
            dropAge=0;
            stableTime=0;
            collapseSettled=false;
        }

        Rigidbody2D AddBody(string name,Vector2 position,Vector2 size,RigidbodyType2D type)
        {
            var bodyObject=new GameObject(name);
            SceneManager.MoveGameObjectToScene(bodyObject,scene);
            bodyObject.transform.SetParent(runRoot.transform,false);
            bodyObject.transform.position=position;

            var body=bodyObject.AddComponent<Rigidbody2D>();
            body.bodyType=type;
            body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            var collider=bodyObject.AddComponent<BoxCollider2D>();
            collider.size=size;
            collider.sharedMaterial=contactMaterial;
            return body;
        }

        internal void Drop()
        {
            if(!CanDrop)return;
            falling=AddBody("Block",NextPosition,new Vector2(BlockWidth,BlockHeight),RigidbodyType2D.Dynamic);
            falling.linearVelocity=NextVelocity;
            blocks.Add(falling);
            dropAge=0;
            stableTime=0;
        }

        internal void Advance(float elapsed)
        {
            if(collapseSettled)return;
            elapsed=Mathf.Min(elapsed,.1f);
            if(CanDrop)phase+=elapsed*SweepSpeed;
            if(!Lost)ViewBottom=Mathf.MoveTowards(ViewBottom,Mathf.Max(-.77f,Top-5.8f),elapsed*4f);
            accumulator+=elapsed;
            while(accumulator>=Step)
            {
                accumulator-=Step;
                physics.Simulate(Step);
                if(!Lost)CheckStack();
            }
            if(Lost)collapseSettled=!HasVisibleMotion();
        }

        bool HasVisibleMotion()
        {
            foreach(var block in blocks)
            {
                if(!block.IsSleeping()&&(block.position.y+BlockRadius>=ViewBottom||block.linearVelocity.y>0))
                    return true;
            }
            return false;
        }

        void CheckStack()
        {
            for(int i=0;i<Score;i++)
            {
                var block=blocks[i];
                if(block.position.y<-.3f || Mathf.Abs(Mathf.DeltaAngle(0,block.rotation))>55f)
                {
                    Lost=true;
                    return;
                }
            }

            if(!falling)return;
            dropAge+=Step;
            if(falling.position.y<-.55f || dropAge>6f)
            {
                Lost=true;
                return;
            }

            bool resting=dropAge>.35f && falling.position.y>=Top-BlockHeight*.25f &&
                falling.linearVelocity.sqrMagnitude<.045f && Mathf.Abs(falling.angularVelocity)<13f &&
                Mathf.Abs(Mathf.DeltaAngle(0,falling.rotation))<25f;
            stableTime=resting?stableTime+Step:0;
            if(stableTime<.2f)return;
            Score++;
            Best=Mathf.Max(Best,Score);
            falling=null;
        }

        public void Dispose()
        {
            if(runRoot)runRoot.SetActive(false);
            if(scene.IsValid()&&scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(contactMaterial);
        }
    }
}
