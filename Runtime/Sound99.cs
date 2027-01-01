using System;
using UnityEngine;
using System.Collections.Generic;

// Local points supplement EFT's day/night, wind and rain. Never changes the
// listener, global mixer or other maps. All sources die with this scene.
public sealed class PassageSound99 : MonoBehaviour {
    public PassageSound99(IntPtr pointer) : base(pointer) { }
 sealed class Point99 {
  public AudioSource src;
  public AudioLowPassFilter filter;
  public float cutoff=20000;
  public float gain, target, retry, offset;
  public int family;
  public Audio.SpatialSystem.ISpatialAudioRoom room;
 }
 readonly List<Point99> points=new List<Point99>();
 readonly PassageAudio bank=new PassageAudio();
 readonly System.Random random=new System.Random(234177);
 AudioSource[] glass;
 int channel;
 float next;
 AudioClip[] breaking;
 AudioSource Source(AudioClip clip,Vector3 position,float max){
  var obj=new GameObject(clip.name);obj.transform.SetParent(transform,false);obj.transform.position=position;
  var src=obj.AddComponent<AudioSource>();src.clip=clip;src.playOnAwake=false;src.volume=0;
  src.spatialBlend=1;src.spread=12;src.dopplerLevel=0;src.rolloffMode=AudioRolloffMode.Linear;
  var lp=obj.AddComponent<AudioLowPassFilter>();lp.cutoffFrequency=20000;lp.lowpassResonanceQ=1;
  src.minDistance=1.25f;src.maxDistance=max;src.priority=186;
  return src;
 }
 int lastFrame=-1;
 public Vector3 Ear99 {get; private set;}
 Camera.CameraCallback preCull;
 public string Setup(){
        preCull = (Action<Camera>)Before99;
  Camera.onPreCull+=preCull;
  return bank.Install(gameObject);
 }
 void Update(){
  if(!PassageClimate.Ready93||AudioListener.pause||!Camera.main)return;
  if(glass==null)Build();
  foreach(var p in points){
   var s=p.src;
   if(!s || !s.isActiveAndEnabled)continue;
   float factor=1-Mathf.Exp(-Time.unscaledDeltaTime*8);
   s.volume=Mathf.Lerp(s.volume,p.target,factor);
   if(Mathf.Abs(p.cutoff-p.filter.cutoffFrequency)>4)
    p.filter.cutoffFrequency=Mathf.Exp(Mathf.Lerp(Mathf.Log(p.filter.cutoffFrequency),Mathf.Log(p.cutoff),factor));
   if(p.target>0 && !s.isPlaying && Time.unscaledTime>=p.retry && s.clip && s.clip.loadState==AudioDataLoadState.Loaded){
    // Creaks are one-shots. Do not retrigger every time a doorway comes into range.
    if(s.loop){
     p.retry=Time.unscaledTime+.8f;
     s.time=(Time.unscaledTime+p.offset)%s.clip.length;
    }else{
     p.retry=Time.unscaledTime+s.clip.length+9f+(float)random.NextDouble()*18f;
     s.time=0;
    }
    s.Play();
   }
   if(p.target==0 && s.volume<.001f && s.isPlaying)s.Stop();
  }
 }
 void Build(){
  breaking=bank.Get("glass_break_big1","glass_break_big2","glass_break_big3");
  glass=new AudioSource[breaking.Length==0?0:3];
  for(int i=0;i<glass.Length;i++)glass[i]=Source(breaking[i%breaking.Length],Vector3.zero,13);
  var breeze=bank["amb_wind_from_glass_loop"];
  var drip=bank["amb_water_drips_fast"];
  void Place(AudioClip clip,int type,float x,float y,float z,float level,float radius){
   if(!clip)return;
   var s=Source(clip,new Vector3(x,y,z),radius);s.loop=type!=4;
   points.Add(new Point99{src=s,gain=level,family=type,filter=s.GetComponent<AudioLowPassFilter>(),
    offset=(float)random.NextDouble()*clip.length,retry=s.loop?0:Time.unscaledTime+2+(float)random.NextDouble()*10});
  }
  Place(bank["small_metal_creak_2"],4,-21.5f,7.6f,-7,.16f,10);
  Place(bank["small_metal_creak_5"],4,-37.4f,7.8f,-14.5f,.14f,12);
  Place(bank["small_metal_creak_8"],4,-57f,3.32f,51f,.18f,13);
  Place(breeze,1,-26.8f,5.9f,-13.6f,.19f,9);
  Place(breeze,1,-8.4f,5.7f,-3.3f,.21f,11);
  Place(breeze,1,-29.3f,1.96f,-33.5f,.18f,10);
  Place(drip,3,-23.18f,-1.7f,-22.3f,.18f,8);
  Place(drip,3,40.5f,-1.9f,12f,.15f,8);
  Place(drip,3,-39.2f,-1.77f,55.8f,.17f,11);
 }
 public void Shatter(Vector3 position){
  if(glass==null)Build();
  if(glass.Length==0)return;
  var s=glass[channel++%glass.Length];s.transform.position=position;
  float transmission=Path104(Ear99,position,out float cutoff);
  Audio.SpatialSystem.ISpatialAudioRoom room=null;
  PassazhAmbientPath.Resolve(Ear99,position,ref room,ref transmission,ref cutoff);
  s.GetComponent<AudioLowPassFilter>().cutoffFrequency=cutoff;
  s.clip=breaking[random.Next(breaking.Length)];s.volume=.42f*transmission;s.Play();
 }
 int obstacleMask;
 readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit> hits104=new(16);
 // Small aperture at the source. A difference in elevation alone does
 // not imply a ceiling (e.g. stairwells, balconies and the courtyard).
 float Path104(Vector3 ear,Vector3 position,out float cutoff){
  if(obstacleMask==0)obstacleMask=LayerMask.GetMask("Terrain","HighPolyCollider","LowPolyCollider","TransparentCollider","DoorLowPolyCollider");
  var delta=position-ear;
  if(delta.sqrMagnitude<.36f){cutoff=20000;return 1;}
  var right=Vector3.Cross(Vector3.up,delta);
  right=right.sqrMagnitude<.0001f?Vector3.right:right.normalized;
  var up=Vector3.Cross(delta.normalized,right);
  float blocked=0,slabs=0;
  for(int j=0;j<5;j++){
   var ray=delta+(j==0?Vector3.zero:j==1?right*.31f:j==2?-right*.31f:j==3?up*.21f:-up*.21f);
   int n=Physics.RaycastNonAlloc(ear,ray.normalized,hits104,ray.magnitude-.21f,obstacleMask,QueryTriggerInteraction.Ignore);
   if(n==0)continue;
   float weight=j==0?.4f:.15f;
   blocked+=weight;
   if(Mathf.Abs(ray.y)<1.85f)continue;
   for(int k=0;k<n;k++){
    var h=hits104[k];
    if(Mathf.Abs(h.normal.y)<.8f||Mathf.Abs(h.point.y-ear.y)<.48f)continue;
    slabs+=weight;break;
   }
  }
  cutoff=20000*Mathf.Pow(.11f,blocked)*Mathf.Pow(.42f,slabs);
  return Mathf.Pow(.34f,blocked)*Mathf.Pow(.32f,slabs);
 }
 void Before99(Camera cam){
  if(!PassageClimate.Ready93 || !cam || cam.cameraType!=CameraType.Game || cam.orthographic || cam!=Camera.main || lastFrame==Time.frameCount)return;
  lastFrame=Time.frameCount;
  if(Time.unscaledTime>=next){
   next=Time.unscaledTime+.10f;
   var ear=cam.transform.position;Ear99=ear;
   var wet=Mathf.Clamp01(Shader.GetGlobalFloat("_PassazhRain")*2.35f);
   foreach(var p in points){
    var delta=p.src.transform.position-ear;
    var d=delta.magnitude;
    if(d>=p.src.maxDistance){p.target=0;continue;}
    float transmission=Path104(ear,p.src.transform.position,out p.cutoff);
    PassazhAmbientPath.Resolve(ear,p.src.transform.position,ref p.room,ref transmission,ref p.cutoff);
    p.target=p.gain*transmission*(p.family==3?.6f+.4f*wet:1f);
   }
  }
 } 
 void OnDestroy(){if(preCull!=null)Camera.onPreCull-=preCull;bank.Dispose();}
}
