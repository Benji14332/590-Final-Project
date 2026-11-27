using System;using System.Linq;using System.Collections.Generic;using UnityEngine;
namespace World3DWorks.R46 {
[ExecuteAlways] public class R46BuildingControls:MonoBehaviour {
 [Serializable]public class Lamp {public string name,channel;public Light light;public float baseline;}
 [Serializable]public class Glow {public string channel;public Material material;public Color baseline;}
 [Serializable]public class Window {public string name;public GameObject[] states;public int state;}
 public string model;public GameObject[] qualities=new GameObject[3];public Lamp[] lamps=Array.Empty<Lamp>();public Glow[] glows=Array.Empty<Glow>();public Window[] windows=Array.Empty<Window>();public int quality,preset=1;public bool night;public float brightness=.7f;
 const float DefaultBrightness=.7f;
 [Serializable]public class ChannelLevel {public string channel;public float multiplier,lastOn=1;}
 [SerializeField]System.Collections.Generic.List<ChannelLevel> channelLevels=new System.Collections.Generic.List<ChannelLevel>();
 ChannelLevel Level(string channel){var v=channelLevels.FirstOrDefault(x=>x.channel==channel);if(v==null){v=new ChannelLevel{channel=channel,multiplier=brightness>0?ChannelFactor(channel)/brightness:1};if(v.multiplier>0)v.lastOn=v.multiplier;channelLevels.Add(v);}return v;}
 void OnEnable(){ var group = GetComponent<LODGroup>(); if (group) { ApplyQuality(); group.RecalculateBounds(); } foreach(var v in channelLevels)WriteChannel(v.channel,brightness*v.multiplier);}
 public string[] LightChannels=>lamps.Where(l=>l.baseline>0).Select(l=>l.channel).Concat(glows.Where(g=>g.baseline.maxColorComponent>0).Select(g=>g.channel)).Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToArray();
 public float MasterMultiplier=>brightness/DefaultBrightness;
 public float ChannelMultiplier(string channel){return Level(channel).multiplier;}
 public void SetMasterMultiplier(float multiplier){var keys=LightChannels;foreach(var key in keys)ChannelMultiplier(key);brightness=DefaultBrightness*Mathf.Clamp(multiplier,0,4);foreach(var key in keys)WriteChannel(key,brightness*ChannelMultiplier(key));}
 public void SetChannelMultiplier(string channel,float multiplier){float m=Mathf.Clamp(multiplier,0,4);var v=Level(channel);v.multiplier=m;if(m>0)v.lastOn=m;WriteChannel(channel,brightness*m);}
 public void ToggleChannel(string channel){SetChannelMultiplier(channel,ChannelMultiplier(channel)>0?0:Level(channel).lastOn);}
 void WriteChannel(string channel,float factor){foreach(var l in lamps)if(l.channel==channel){l.light.intensity=l.baseline*factor;l.light.enabled=factor>0;}foreach(var g in glows)if(g.channel==channel&&g.material){if(g.baseline.maxColorComponent>0)g.material.EnableKeyword("_EMISSION");g.material.SetColor("_EmissionColor",g.baseline*factor);}}
 [SerializeField] private bool automaticQuality;
 public bool AutomaticQuality => automaticQuality;

 public void SetQuality(int lod)
 {
   quality = Mathf.Clamp(lod, 0, 2);
   automaticQuality = false;
   ApplyQuality();
 }

 public void SetAutomaticQuality()
 {
   automaticQuality = true;
   ApplyQuality();
 }

 private void ApplyQuality()
 {
   var group = GetComponent<LODGroup>();
   if (group)
   {
     foreach (var detail in qualities)
       if (detail && !detail.activeSelf) detail.SetActive(true);
     group.ForceLOD(automaticQuality ? -1 : quality);
     return;
   }
   for (int i = 0; i < qualities.Length; i++)
     if (qualities[i]) qualities[i].SetActive(i == quality);
 }
 public void SetWindow(int index,int state){var w=windows[index];w.state=Mathf.Clamp(state,0,2);for(int l=0;l<3;l++)for(int s=0;s<3;s++)if(w.states[l*3+s])w.states[l*3+s].SetActive(s==w.state);}
 public void SetWindows(int state){for(int i=0;i<windows.Length;i++)SetWindow(i,state);}
 public void SetChannel(string channel,float factor){float m=Mathf.Max(0,factor)/Mathf.Max(brightness,DefaultBrightness*.00001f);var v=Level(channel);v.multiplier=m;if(m>0)v.lastOn=m;WriteChannel(channel,Mathf.Max(0,factor));}
 public float ChannelFactor(string channel){var l=lamps.FirstOrDefault(x=>x.channel==channel&&x.light&&x.baseline>0);if(l!=null)return l.light.enabled?l.light.intensity/l.baseline:0;var g=glows.FirstOrDefault(x=>x.channel==channel&&x.material&&x.baseline.maxColorComponent>0);return g==null?0:g.material.GetColor("_EmissionColor").maxColorComponent/g.baseline.maxColorComponent;}
 public void SetAllLights(bool on){foreach(var key in lamps.Select(l=>l.channel).Concat(glows.Select(g=>g.channel)).Distinct())SetChannelMultiplier(key,on?1:0);}
 public void SetLighting(float factor){foreach(var key in lamps.Select(l=>l.channel).Concat(glows.Select(g=>g.channel)).Distinct())SetChannel(key,factor);}
 public void ApplyPreset(int number,int seed=20261101){
   var exterior=GetComponent<World3DWorks.ExteriorFinish>();
   preset=Mathf.Clamp(number,1,exterior ? 4+exterior.finishes.Length : 4);
   night=preset==3||preset==4;
   SetAllLights(true);
   SetWindows(preset==2||preset==4 ? 2 : 0);
   if(exterior)exterior.SetFinish(Mathf.Max(0,preset-4));
 }
}
}
