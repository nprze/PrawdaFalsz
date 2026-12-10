using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color TowerBoard=Color32From(28,43,56), TowerGrid=Color32From(51,66,79);
        static readonly Color[] TowerColors={
            Color32From(222,159,83),Color32From(111,160,184),
            Color32From(184,115,123),Color32From(150,175,124)
        };
        AYSTowerStack tower;

        void StartPhoneGame() => tower??=new AYSTowerStack();

        internal void UpdatePhoneGame()
        {
            if(tower!=null&&isActiveAndEnabled&&game.PhoneOpen&&phonePage==PhonePage.TowerStack&&
                Application.isFocused&&!game.Paused&&!game.HideGui&&!game.Reviewing)
                tower.Advance(Time.unscaledDeltaTime);
        }

        void ReleasePhoneGame()
        {
            tower?.Dispose();
            tower=null;
        }

        void PhoneTowerStack(Rect display)
        {
            if(tower==null)return;

            var board=new Rect(display.x+13,display.y+104,display.width-26,display.height-213);
            Text(new Rect(board.x,display.y+39,board.width,29),"Tower Stack",Face.System,25,PhoneInk,true);
            Text(new Rect(board.x,display.y+74,board.width*.5f,21),$"Wynik: {tower.Score}",Face.System,15,PhoneBlue,true);
            Text(new Rect(board.center.x,display.y+74,board.width*.5f,21),$"Rekord: {tower.Best}",
                Face.System,15,PhoneMuted,false,TextAnchor.UpperRight);

            Shape(board,TowerBoard,12);
            GUI.BeginGroup(new Rect(board.x+2,board.y+2,board.width-4,board.height-4));
            float width=board.width-4,height=board.height-4;
            float unit=Mathf.Min(width/8.5f,height/9.3f);
            float originX=width*.5f, originY=height+tower.ViewBottom*unit;
            int firstLine=Mathf.CeilToInt(tower.ViewBottom);
            for(float line=originY-firstLine*unit;line>=0;line-=unit)
                Rule(8,line,width-16,TowerGrid);

            TowerBlock(new Rect(originX-AYSTowerStack.BaseWidth*unit*.5f,originY-AYSTowerStack.BaseHeight*unit*.5f,
                AYSTowerStack.BaseWidth*unit,AYSTowerStack.BaseHeight*unit),0,Color32From(135,153,167));
            for(int i=0;i<tower.Blocks.Count;i++)
            {
                var body=tower.Blocks[i];
                DrawTowerPiece(body.position,body.rotation,TowerColors[i%TowerColors.Length]);
            }
            if(tower.CanDrop)
                DrawTowerPiece(tower.NextPosition,0,TowerColors[tower.Score%TowerColors.Length]);
            GUI.EndGroup();

            var control=new Rect(board.x,board.yMax+9,board.width,41);
            if(tower.Lost)
            {
                var banner=new Rect(board.x+11,board.y+15,board.width-22,53);
                Shape(banner,WithAlpha(Night,.94f),8);
                Text(banner,"Wieża się przewróciła",Face.System,17,Cream,true,TextAnchor.MiddleCenter);
                Shape(control,PhoneBlue,8);
                if(Link(control,"Zagraj ponownie",Face.System,16,Cream,WithAlpha(PhoneBlue,.8f),center:true))
                    tower.Restart();
            }
            else
            {
                Shape(control,tower.CanDrop?PhoneBlue:PhoneMuted,8);
                if(tower.CanDrop)
                {
                    bool pressed=Link(control,"Upuść klocek",Face.System,16,Cream,Petrol,center:true);
                    if(Hit(board)||pressed)tower.Drop();
                }
                else Text(control,"Klocek spada…",Face.System,16,Cream,false,TextAnchor.MiddleCenter);
            }

            void DrawTowerPiece(Vector2 position,float angle,Color color)
            {
                float x=originX+position.x*unit,y=originY-position.y*unit;
                float blockWidth=AYSTowerStack.BlockWidth*unit,blockHeight=AYSTowerStack.BlockHeight*unit;
                TowerBlock(new Rect(x-blockWidth*.5f,y-blockHeight*.5f,blockWidth,blockHeight),angle,color);
            }
        }

        static void TowerBlock(Rect block,float angle,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var transform=GUI.matrix;
            // Keep the pivot in the board's local GUI coordinates.
            var pivot=block.center;
            GUI.matrix=transform*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,-angle),Vector3.one)*
                Matrix4x4.Translate(-pivot);
            Shape(block,color,3);
            Rule(block.x+4,block.y+3,block.width-8,WithAlpha(Cream,.31f));
            GUI.matrix=transform;
        }
    }
}
