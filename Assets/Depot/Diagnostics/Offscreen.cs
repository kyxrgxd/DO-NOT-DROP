#if DEPOT_TEST
using System;
using System.Reflection;
using UnityEngine;
namespace Depot
{
    public sealed partial class DepotInterface
    {
        internal void PrintCover(bool portrait)
        {
            ui = Screen.width / (portrait ? 838f : 1120f);
            w = Screen.width / ui;
            h = Screen.height / ui;
            style ??= new GUIStyle { richText = false, clipping = TextClipping.Clip };
            if (!falloff) falloff = Darkroom();
            Box(0,0,w,h,Color.white,falloff);
            Box(0,0,w*.71f,h,C("010103FB"),fade);
            TitleMark(w*.07f, h*.5f-119);
        }
    }

    public sealed partial class DepotGame
    {
        // Unity 6000.6 internal IMGUI entry points. Only the diagnostic player uses them.
        object stateObj;
        void PaintFrame()
        {
            var api=typeof(GUIUtility);
            var flags=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
            var tr=RenderTexture.active;
            RenderTexture.active=eye.targetTexture;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            var save = GL.sRGBWrite;
            GL.sRGBWrite = true;
            bool began=false;
            try
            {
                var tp=api.Assembly.GetType("UnityEngine.ObjectGUIState");
                stateObj ??= Activator.CreateInstance(tp,true);
                api.GetMethod("BeginContainer",flags).Invoke(null,new object[]{stateObj});
                began=true;
                Event.current=new Event {type=EventType.Repaint, mousePosition=new Vector2(-1,-1)};
                api.GetMethod("ResetGlobalState",flags).Invoke(null,null);
                // The offscreen player does not receive IMGUI repaint events.
                GUI.BeginGroup(new Rect(0,0,Screen.width,Screen.height));
                if (mode is "cover" or "banner") screen.PrintCover(mode == "cover");
                else screen.DrawInterface();
                GUI.EndGroup();
            }
            catch (Exception e) { Debug.LogException(e); Application.Quit(4); }
            finally
            {
                if(began) api.GetMethod("EndContainer",flags).Invoke(null,null);
                GL.sRGBWrite=save;
                GL.PopMatrix();
                RenderTexture.active=tr;
            }
        }
    }
}
#endif
