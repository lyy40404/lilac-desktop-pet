using System;
using System.Windows;

namespace Lilac {
partial class Pet {
    bool dragRight=true;
    double turnPoint,returnUntil;
    void BeginGrab(Point origin){
        if(pixel&&sprite.Running)dragRight=sprite.Row==1;
        StopMotion();
        if(pixel&&sprite.Performing)sprite.Set(0);
        down=true;drag=false;cursor=origin;
        anchorX=actor.Left;anchorY=actor.Top;
        tip.Hide();bubble.Hide();
    }
    void MoveGrab(Vector delta){
        if(!down||(!drag&&delta.LengthSquared<16))return;
        if(!drag){
            if(Math.Abs(delta.X)>=2)dragRight=delta.X>0;
            turnPoint=delta.X;drag=true;
        }else{
            // Measure backtracking from the most recent extreme so small
            // vertical wobbles do not flip the pet or restart the stride.
            double progress=(delta.X-turnPoint)*(dragRight?1:-1);
            if(progress<=-6){dragRight=!dragRight;turnPoint=delta.X;}
            else if(progress>0)turnPoint=delta.X;
        }
        if(pixel)sprite.DragRun(dragRight);
        actor.Left=anchorX+delta.X;actor.Top=anchorY+delta.Y;
    }
    void EndGrab(bool allowClick){
        if(!down)return;
        bool moved=drag;
        down=drag=false;
        if(actor.IsMouseCaptured)actor.ReleaseMouseCapture();
        if(moved){
            if(pixel){
                sprite.Set(0);
                returnUntil=TimeNow+Sprite.ReturnTime;
                greetAfter=Math.Max(greetAfter,TimeNow+1.3);
            }
            area=MonitorArea(actor.Left+actor.Width*.5,actor.Top+imageHeight*.5);
            Clamp();Save();if(panel.Win.IsVisible)Dock();
        }else if(allowClick){
            Play("clap");if(panel.Win.IsVisible)panel.Win.Hide();else ShowPanel(null);
        }
        Postpone();
    }
}
}
