using System;
using UnityEngine;
namespace World3DWorks {
public sealed class ExteriorFinish : MonoBehaviour {
 [Serializable] public sealed class Wall {
   public Renderer renderer;
   public Material normal;
   public int slot;
 }
 [SerializeField, Range(0,10)] int finish;
 [HideInInspector] public Wall[] walls;
 [HideInInspector] public Material[] finishes;
 public int Current => finish;
 void OnEnable() => SetFinish(finish);
 public void SetFinish(int index) {
   finish=Mathf.Clamp(index,0,finishes.Length);
   foreach(var wall in walls) {
     var materials=wall.renderer.sharedMaterials;
     materials[wall.slot]=finish==0?wall.normal:finishes[finish-1];
     wall.renderer.sharedMaterials=materials;
   }
 }
 public void Draw() {
   GUILayout.Label("Exterior finish");
   var labels=new string[finishes.Length+1];
   labels[0]="0 · Original";
   for(int i=0;i<finishes.Length;i++)labels[i+1]=(i+1).ToString();
   int next=GUILayout.SelectionGrid(finish,labels,6);
   if(next!=finish)SetFinish(next);
   if(finish>0)GUILayout.Label(finishes[finish-1].name);
 }
}
}
