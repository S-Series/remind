using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CelestialFrameV3Idle : MonoBehaviour
{
    [Serializable]
    public sealed class Ring
    {
        public Transform pivot;
        public Vector3 localAxis=Vector3.down;
        public float degreesPerSecond=1.5f;
        [NonSerialized] public Quaternion rest;
        [NonSerialized] public double angle;
    }
    [Min(0)] public float speedMultiplier=1;
    public bool useUnscaledTime=true;
    public Ring[] rings=Array.Empty<Ring>();

    void Awake()
    {
        if(rings==null || rings.Length==0)FindRings();
        foreach(var r in rings)if(r!=null && r.pivot!=null)r.rest=r.pivot.localRotation;
    }
    [ContextMenu("Find Five Rings")]
    public void FindRings()
    {
        string[] names={"MainBand","InnerA","InnerB","OuterMedium","OuterThin"};
        float[] speeds={1.5f,-3f,3f,-1.5f,1.5f};
        var all=GetComponentsInChildren<Transform>(true);
        rings=new Ring[names.Length];
        for(int i=0;i<names.Length;i++)
        {
            Transform pivot=null;
            foreach(var t in all)if(t.name=="Spin_"+names[i]){pivot=t;break;}
            rings[i]=new Ring{pivot=pivot,degreesPerSecond=speeds[i],localAxis=Vector3.down,
                rest=pivot!=null?pivot.localRotation:Quaternion.identity};
        }
    }
    void Update()
    {
        double dt=useUnscaledTime?Time.unscaledDeltaTime:Time.deltaTime;
        foreach(var r in rings)
        {
            if(r==null || r.pivot==null || r.localAxis.sqrMagnitude<.00001f)continue;
            r.angle=(r.angle+r.degreesPerSecond*speedMultiplier*dt)%360;
            r.pivot.localRotation=r.rest*Quaternion.AngleAxis((float)r.angle,r.localAxis.normalized);
        }
    }
}
