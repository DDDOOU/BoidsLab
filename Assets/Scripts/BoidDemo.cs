using UnityEngine;

namespace BoidsLab
{
    public sealed class BoidDemo : MonoBehaviour
    {
        public Flock Model { get; private set; }
        private Camera view;
        private Material paint;
        private bool paused, links = true;
        private int selected = 0, population = 120, seed = 9;
        private Vector2? target;
        private bool repel;
        private float debt;
        private Vector2 scroll;
        private Rect board;
        private GUIStyle title, muted;
        private const float Tick = 1f / 60f;
        private static readonly Color Ink = new Color(.045f, .075f, .108f);

        public void Initialize()
        {
            if (view != null) return;
            Model = new Flock(population, seed);
            view = gameObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Ink;
            view.cullingMask = 0;
            view.allowHDR = false;
            paint = new Material(Shader.Find("Hidden/Internal-Colored"));
            paint.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            paint.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            paint.SetInt("_Cull", 0);
            paint.SetInt("_ZWrite", 0);
        }
        private void Awake() => Initialize();
        private void OnDestroy() { if (paint != null) { if (Application.isPlaying) Destroy(paint); else DestroyImmediate(paint); } }
        private void OnApplicationFocus(bool focused) { if (!focused) target = null; }
        private void Toggle() { paused = !paused; debt = 0; target = null; }
        private void Rebuild(int count, bool defaults)
        {
            var prev = Model;
            Model = new Flock(count, seed);
            if (!defaults) { Model.Separation=prev.Separation; Model.Alignment=prev.Alignment; Model.Cohesion=prev.Cohesion; Model.Radius=prev.Radius; }
            selected = Mathf.Clamp(selected, 0, Model.Count-1); debt=0; target=null;
        }
        private void Update()
        {
            if (paused) return;
            debt = Mathf.Min(debt + Time.unscaledDeltaTime, Tick*6);
            while (debt >= Tick) { Model.Step(Tick,target,repel); debt -= Tick; }
        }
        private void OnPostRender() => DrawBoard(Screen.width, Screen.height, board);
        public void DrawBoard(int width, int height, Rect area)
        {
            if (area.width < 4 || area.height < 4 || paint == null || !paint.SetPass(0)) return;
            GL.PushMatrix(); GL.LoadPixelMatrix(0,width,height,0);
            Vector2 Project(Vector2 p) => new Vector2(area.x+p.x/Flock.Width*area.width,area.yMax-p.y/Flock.Height*area.height);
            void Vertex(Vector2 p) => GL.Vertex3(p.x,p.y,0);
            void Line(Vector2 a,Vector2 b) { Vertex(Project(a)); Vertex(Project(b)); }
            GL.Begin(GL.LINES);
            GL.Color(new Color(.25f,.41f,.55f,.24f));
            for(int x=0;x<=24;x+=2) Line(new Vector2(x,0),new Vector2(x,14));
            for(int y=0;y<=14;y+=2) Line(new Vector2(0,y),new Vector2(24,y));
            var center=Model.Position[selected];
            if(links)
            {
                GL.Color(new Color(.4f,.88f,1f,.55f));
                for(int k=0;k<64;k++)
                {
                    float a=k*Mathf.PI/32, b=(k+1)*Mathf.PI/32;
                    Vector2 p=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Model.Radius;
                    Vector2 q=center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*Model.Radius;
                    if(InBounds(p)&&InBounds(q)) Line(p,q);
                }
                for(int i=0;i<Model.Count;i++)
                {
                    Vector2 d=Flock.Delta(center,Model.Position[i]);
                    if(i!=selected && d.sqrMagnitude<Model.Radius*Model.Radius && InBounds(center+d)) Line(center,center+d);
                }
            }
            if(target.HasValue)
            {
                var p=target.Value; GL.Color(repel?new Color(1,.45f,.28f):new Color(.4f,1,.72f));
                Line(p-Vector2.right*.22f,p+Vector2.right*.22f); Line(p-Vector2.up*.22f,p+Vector2.up*.22f);
            }
            GL.End();
            GL.Begin(GL.TRIANGLES);
            for(int i=0;i<Model.Count;i++)
            {
                Vector2 p=Model.Position[i], f=Model.Velocity[i].normalized, s=new Vector2(-f.y,f.x);
                if(f==Vector2.zero) f=Vector2.right;
                bool active=i==selected;
                float size=active?1.4f:1f;
                var nose=Project(p+f*.29f*size); var tail=Project(p-f*.12f*size);
                var left=Project(p+(-f*.23f+s*.16f)*size); var right=Project(p+(-f*.23f-s*.16f)*size);
                GL.Color(active?new Color(1,.83f,.36f):new Color(.56f,.92f,1));
                Vertex(nose); Vertex(left); Vertex(tail);
                GL.Color(active?new Color(.97f,.57f,.2f):new Color(.23f,.64f,.92f));
                Vertex(nose); Vertex(tail); Vertex(right);
            }
            GL.End(); GL.PopMatrix();
        }
        private static bool InBounds(Vector2 p)=>p.x>=0 && p.y>=0 && p.x<=Flock.Width && p.y<=Flock.Height;
        private void OnGUI()
        {
            if (title==null)
            {
                title=new GUIStyle(GUI.skin.label){fontSize=24,fontStyle=FontStyle.Bold}; title.normal.textColor=new Color(.72f,.93f,1);
                muted=new GUIStyle(GUI.skin.label){wordWrap=true}; muted.normal.textColor=new Color(.72f,.82f,.9f);
            }
            var e=Event.current;
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Space){Toggle();e.Use();}
            float scale=Mathf.Clamp(Mathf.Min(Screen.width/920f,Screen.height/590f),.5f,1.5f);
            var prev=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            float sidebar=Mathf.Clamp(w*.25f,150,224);
            var space=new Rect(sidebar+26,59,Mathf.Max(1,w-sidebar-38),Mathf.Max(1,h-106));
            float unit=Mathf.Min(space.width/Flock.Width,space.height/Flock.Height);
            var stage=new Rect(space.center.x-unit*12,space.center.y-unit*7,unit*24,unit*14);
            board=new Rect(stage.x*scale,stage.y*scale,stage.width*scale,stage.height*scale);
            if(e.rawType==EventType.MouseUp) target=null;
            if(stage.Contains(e.mousePosition) && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag))
            {
                var p=new Vector2((e.mousePosition.x-stage.x)/unit,(stage.yMax-e.mousePosition.y)/unit);
                if(e.button==2 || (e.button==0 && e.shift))
                {
                    int best=selected;float dist=float.PositiveInfinity;
                    for(int i=0;i<Model.Count;i++){float d=Flock.Delta(p,Model.Position[i]).sqrMagnitude;if(d<dist){dist=d;best=i;}}
                    selected=best;target=null;e.Use();
                }
                else if(!paused && (e.button==0 || e.button==1)) { target=p;repel=e.button==1;e.Use(); }
            }
            else if(e.type==EventType.MouseDrag) target=null;
            GUI.Label(new Rect(12,9,w-24,36),"BOIDS / FLOCK STUDY",title);
            GUI.Box(new Rect(12,58,sidebar,Mathf.Max(28,h-104)),GUIContent.none);
            GUILayout.BeginArea(new Rect(21,67,sidebar-18,Mathf.Max(20,h-122)));
            scroll=GUILayout.BeginScrollView(scroll);
            GUILayout.BeginHorizontal(); if(GUILayout.Button(paused?"Play":"Pause"))Toggle(); GUI.enabled=paused;
            if(GUILayout.Button("Step"))Model.Step(Tick); GUI.enabled=true; if(GUILayout.Button("Reset")){seed=9;population=120;Rebuild(population,true);} GUILayout.EndHorizontal();
            GUILayout.Space(7);
            Model.Separation=Slider("Separation",Model.Separation,0,3);
            Model.Alignment=Slider("Alignment",Model.Alignment,0,3);
            Model.Cohesion=Slider("Cohesion",Model.Cohesion,0,3);
            Model.Radius=Slider("Neighbor radius",Model.Radius,1,5);
            GUILayout.Space(7);
            population=Mathf.RoundToInt(Slider("Population",population,1,300));
            if(GUILayout.Button("Apply count / reshuffle")){seed++;Rebuild(population,false);}
            links=GUILayout.Toggle(links,"Show selected neighborhood");
            Model.Rules(selected,out _,out _,out _,out int count);
            GUILayout.Label($"Live: {Model.Count}   Selected: #{selected+1}\nNeighbors: {count}",muted);
            GUILayout.EndScrollView(); GUILayout.EndArea();
            GUI.Label(new Rect(12,h-39,w-24,35),"Hold LMB: attract   |   Hold RMB: repel   |   Shift+click / MMB: inspect   |   Space: pause",muted);
            GUI.matrix=prev;
        }
        private static float Slider(string label,float value,float min,float max)
        { GUILayout.Label($"{label}  {value:0.##}");return GUILayout.HorizontalSlider(value,min,max); }
    }
}
