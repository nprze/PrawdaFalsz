using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color TowerSurface=Color32From(20,27,36),TowerBoard=Color32From(12,18,26);
        static readonly Color TowerText=Color32From(236,243,249),TowerMuted=Color32From(173,190,204);
        static readonly Color TowerButton=Color32From(37,71,91),TowerButtonHover=Color32From(52,93,115);
        static readonly Color TowerInactive=Color32From(31,43,55);
        static readonly Color[] TowerColors={
            Color32From(222,159,83),Color32From(111,160,184),
            Color32From(184,115,123),Color32From(150,175,124)
        };
        const int TowerTiltStep=2,TowerTileSize=96,TowerTilePadding=4;
        readonly Dictionary<(int tilt,float width),Texture2D> towerTiltTextures=new();
        AYSTowerStack tower;
        int? towerBestFromClosedGame;
        float towerRewardTime;
        bool towerLeveledUp;
        int? TowerRoundBest=>tower!=null?Mathf.Max(tower.Best,towerBestFromClosedGame.GetValueOrDefault()):towerBestFromClosedGame;
        float TowerRewardDuration=>towerLeveledUp?.95f:.55f;

        void StartPhoneGame() => tower??=new AYSTowerStack();

        internal void UpdatePhoneGame()
        {
            if(tower==null || !isActiveAndEnabled || !game.PhoneOpen || phonePage!=PhonePage.TowerStack ||
                !Application.isFocused || game.Paused || game.HideGui || game.Reviewing)return;
            AdvanceTower(Time.unscaledDeltaTime);
        }

        void AdvanceTower(float elapsed)
        {
            towerRewardTime=Mathf.Max(0,towerRewardTime-elapsed);
            int previousScore=tower.Score, previousLevel=tower.Level;
            tower.Advance(elapsed);
            if(tower.Score==previousScore)return;
            towerLeveledUp=tower.Level!=previousLevel;
            towerRewardTime=TowerRewardDuration;
            game.audioRig?.TowerPoint(towerLeveledUp);
        }

        void ReleasePhoneGame()
        {
            towerBestFromClosedGame=TowerRoundBest;
            tower?.Dispose();
            tower=null;
            towerRewardTime=0;
            foreach(var texture in towerTiltTextures.Values)Destroy(texture);
            towerTiltTextures.Clear();
        }

        void PhoneTowerStack(Rect display)
        {
            if(tower==null)return;

            var board=new Rect(display.x+13,display.y+104,display.width-26,display.height-213);
            Text(new Rect(board.x,display.y+39,board.width,29),"Tower Stack",Face.System,25,TowerText,true);
            float statWidth=board.width/3;
            Text(new Rect(board.x,display.y+74,statWidth,21),$"{tower.Score} pkt",Face.System,15,TowerText,true);
            Text(new Rect(board.x+statWidth,display.y+74,statWidth,21),$"Poziom {tower.Level}/{AYSTowerStack.MaxLevel}",
                Face.System,14,TowerText,false,TextAnchor.UpperCenter);
            Text(new Rect(board.xMax-statWidth,display.y+74,statWidth,21),$"Rekord {TowerRoundBest}",
                Face.System,14,TowerMuted,false,TextAnchor.UpperRight);

            Shape(board,TowerBoard,12);
            var playfield=new Rect(board.x+2,board.y+2,board.width-4,board.height-4);
            GUI.BeginGroup(playfield);
            float width=playfield.width,height=playfield.height;
            float unit=Mathf.Min(width/AYSTowerStack.BoardWidth,height/9.3f);
            float originX=width*.5f, originY=height+tower.ViewBottom*unit;

            TowerBlock(new Rect(originX-AYSTowerStack.BaseWidth*unit*.5f,originY-AYSTowerStack.BaseHeight*unit*.5f,
                AYSTowerStack.BaseWidth*unit,AYSTowerStack.BaseHeight*unit),0,AYSTowerStack.BaseWidth,Color32From(135,153,167));
            for(int i=0;i<tower.BlockCount;i++)
            {
                var (position,rotation,pieceWidth)=tower.GetBlockPose(i);
                DrawTowerPiece(position,rotation,pieceWidth,TowerColors[i%TowerColors.Length]);
            }
            if(tower.CanDrop)
                DrawTowerPiece(tower.NextPosition,0,tower.NextWidth,TowerColors[tower.Score%TowerColors.Length]);
            if(towerRewardTime>0 && !tower.Lost)
                DrawTowerReward(width,unit,originX,originY);
            GUI.EndGroup();

            var control=new Rect(board.x,board.yMax+9,board.width,41);
            if(tower.Lost)
            {
                var banner=new Rect(board.x+11,board.y+15,board.width-22,53);
                Shape(banner,TowerInactive,8);
                Text(new Rect(banner.x,banner.y+5,banner.width,23),"Koniec próby",Face.System,17,TowerText,true,TextAnchor.MiddleCenter);
                Text(new Rect(banner.x,banner.y+29,banner.width,19),$"{tower.Score} pkt",Face.System,14,TowerMuted,false,TextAnchor.MiddleCenter);
                Shape(control,TowerButton,8);
                if(Link(control,"Zagraj ponownie",Face.System,16,TowerText,TowerButtonHover,center:true))
                {
                    towerRewardTime=0;
                    tower.Restart();
                }
            }
            else
            {
                Shape(control,tower.CanDrop?TowerButton:TowerInactive,8);
                if(tower.CanDrop)
                {
                    bool pressed=Link(control,"Upuść klocek",Face.System,16,TowerText,TowerButtonHover,center:true);
                    if(Hit(board)||pressed)tower.Drop();
                }
                else Text(control,"Klocek spada…",Face.System,16,TowerMuted,false,TextAnchor.MiddleCenter);
            }

            void DrawTowerPiece(Vector2 position,float angle,float pieceWidth,Color color)
            {
                float x=originX+position.x*unit,y=originY-position.y*unit;
                float blockWidth=pieceWidth*unit,blockHeight=AYSTowerStack.BlockHeight*unit;
                TowerBlock(new Rect(x-blockWidth*.5f,y-blockHeight*.5f,blockWidth,blockHeight),angle,pieceWidth,color);
            }
        }

        void DrawTowerReward(float boardWidth,float unit,float originX,float originY)
        {
            Color color=towerLeveledUp?TowerColors[0]:TowerText;
            float labelWidth=towerLeveledUp?116:38;
            var label=new Rect(boardWidth-labelWidth-8,8,labelWidth,25);
            Shape(label,TowerInactive,5);
            Text(label,towerLeveledUp?$"Poziom {tower.Level}  +1":"+1",Face.System,15,color,true,TextAnchor.MiddleCenter);
            if(AYSAccessibility.Current.reduceMotion)return;

            var (position,_,pieceWidth)=tower.GetBlockPose(tower.Score-1);
            float x=originX+position.x*unit,y=originY-position.y*unit;
            float progress=1-towerRewardTime/TowerRewardDuration;
            var spark=WithAlpha(color,.85f*(1-progress));
            for(int i=0;i<3;i++)
            {
                float spread=pieceWidth*unit*.32f+progress*(9+i*6);
                float lift=3+progress*(6+i*7);
                float size=3+(2-i)*(1-progress);
                Shape(new Rect(x-spread,y-lift,size,size),spark,1);
                Shape(new Rect(x+spread,y-lift,size,size),spark,1);
            }
        }

        void TowerBlock(Rect block,float angle,float pieceWidth,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int tilt=Mathf.RoundToInt(Mathf.Repeat(angle,360)/TowerTiltStep)%(360/TowerTiltStep);
            if(tilt==0)
            {
                Shape(block,color,3);
                Rule(block.x+4,block.y+3,block.width-8,WithAlpha(Cream,.31f));
                return;
            }

            // Keep the draw rectangle axis-aligned so the playfield clip remains fixed.
            var key=(tilt,pieceWidth);
            if(!towerTiltTextures.TryGetValue(key,out var texture))
                towerTiltTextures[key]=texture=CreateTowerTiltTexture(tilt*TowerTiltStep,pieceWidth);
            float side=block.size.magnitude*TowerTileSize/(TowerTileSize-TowerTilePadding);
            var draw=new Rect(block.center-Vector2.one*(side*.5f),Vector2.one*side);
            var tint=GUI.color;
            GUI.color=color;
            GUI.DrawTextureWithTexCoords(draw,texture,new Rect(0,0,.5f,1));
            GUI.color=WithAlpha(Cream,.31f);
            GUI.DrawTextureWithTexCoords(draw,texture,new Rect(.5f,0,.5f,1));
            GUI.color=tint;
        }

        static Texture2D CreateTowerTiltTexture(float angle,float pieceWidth)
        {
            const int size=TowerTileSize,stride=size*2;
            var pixels=new Color32[stride*size];
            Vector2 half=new Vector2(pieceWidth,AYSTowerStack.BlockHeight).normalized*
                ((size-TowerTilePadding)*.5f);
            float radius=half.y*.28f;
            float sin=Mathf.Sin(angle*Mathf.Deg2Rad),cos=Mathf.Cos(angle*Mathf.Deg2Rad);
            for(int row=0;row<size;row++)
            for(int col=0;col<size;col++)
            {
                float dx=col+.5f-size*.5f,dy=row+.5f-size*.5f;
                float x=cos*dx+sin*dy,y=-sin*dx+cos*dy;
                float edgeX=Mathf.Abs(x)-half.x+radius,edgeY=Mathf.Abs(y)-half.y+radius;
                float outside=new Vector2(Mathf.Max(edgeX,0),Mathf.Max(edgeY,0)).magnitude;
                float bodyDistance=outside+Mathf.Min(Mathf.Max(edgeX,edgeY),0)-radius;
                float stripeDistance=Mathf.Max(Mathf.Abs(x)-half.x+3,Mathf.Abs(y-half.y+3.5f)-.5f);
                int index=row*stride+col;
                pixels[index]=Mask(bodyDistance);
                pixels[index+size]=Mask(stripeDistance);
            }

            var texture=new Texture2D(stride,size,TextureFormat.RGBA32,false)
            {
                hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;

            static Color32 Mask(float distance)=>new(255,255,255,(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f-distance)));
        }
    }
}
