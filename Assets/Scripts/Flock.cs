using System;
using UnityEngine;

namespace BoidsLab
{
    public sealed class Flock
    {
        public const float Width = 24, Height = 14, MinSpeed = 1.5f, MaxSpeed = 4.5f;
        public Vector2[] Position { get; private set; }
        public Vector2[] Velocity { get; private set; }
        private Vector2[] nextP, nextV;
        public int Count => Position.Length;
        public float Radius = 3.0f, Separation = 1.65f, Alignment = 1.05f, Cohesion = .8f;

        public Flock(int count, int seed)
        {
            count = Mathf.Clamp(count, 1, 300);
            Position = new Vector2[count]; Velocity = new Vector2[count];
            nextP = new Vector2[count]; nextV = new Vector2[count];
            var rng = new System.Random(seed);
            for (int i=0;i<count;i++)
            {
                int group=i%3;
                var center = group==0 ? new Vector2(6,4) : group==1 ? new Vector2(12,10) : new Vector2(19,5);
                float a=(float)rng.NextDouble()*2*Mathf.PI, r=Mathf.Sqrt((float)rng.NextDouble())*2.2f;
                Position[i]=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                a=group*2.05f+(float)rng.NextDouble()*1.3f-.65f;
                Velocity[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(2.5f+(float)rng.NextDouble());
            }
        }

        public static Vector2 Delta(Vector2 a, Vector2 b)
        {
            var d=b-a;
            d.x-=Width*Mathf.Round(d.x/Width); d.y-=Height*Mathf.Round(d.y/Height);
            return d;
        }
        public void Rules(int i, out Vector2 separate, out Vector2 align, out Vector2 gather, out int neighbors)
        {
            separate=align=gather=Vector2.zero; neighbors=0;
            int near=0;
            float radius2=Radius*Radius, personal=Mathf.Min(1.15f,Radius), personal2=personal*personal;
            for(int j=0;j<Count;j++)
            {
                if(i==j) continue;
                Vector2 d=Delta(Position[i],Position[j]); float d2=d.sqrMagnitude;
                if (d2>=radius2) continue;
                neighbors++; align+=Velocity[j]; gather+=d;
                if(d2<personal2)
                {
                    float length=Mathf.Sqrt(d2);
                    Vector2 away=length>1e-5f ? -d/length : (i<j ? Vector2.left : Vector2.right);
                    separate+=away*(1-length/personal); near++;
                }
            }
            if(near>0) separate/=near;
            if(neighbors>0) { align=(align/neighbors-Velocity[i])/MaxSpeed; gather/=neighbors*Radius; }
        }
        public void Step(float dt, Vector2? target=null, bool repel=false)
        {
            if (dt<=0) return;
            for(int i=0;i<Count;i++)
            {
                Rules(i,out var s,out var a,out var c,out _);
                Vector2 force=4f*(Separation*s+Alignment*a+Cohesion*c);
                if(target.HasValue)
                {
                    Vector2 d=Delta(Position[i],target.Value);
                    force+=d.normalized*(repel ? -8f*Mathf.Clamp01(1-d.magnitude/5f) : 1.9f);
                }
                Vector2 v=Velocity[i]+Vector2.ClampMagnitude(force,9)*dt;
                float speed=v.magnitude;
                if(speed<.0001f) v=Velocity[i].sqrMagnitude>1e-8f ? Velocity[i].normalized*MinSpeed : Vector2.right*MinSpeed;
                else v*=Mathf.Clamp(speed,MinSpeed,MaxSpeed)/speed;
                Vector2 p=Position[i]+v*dt;
                nextP[i]=new Vector2(Mathf.Repeat(p.x,Width),Mathf.Repeat(p.y,Height)); nextV[i]=v;
            }
            var old=Position;Position=nextP;nextP=old;
            old=Velocity;Velocity=nextV;nextV=old;
        }
    }
}
