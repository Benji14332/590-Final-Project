using UnityEditor;
using UnityEngine;
namespace World3DWorks {
[CustomEditor(typeof(ExteriorFinish))]
public sealed class ExteriorFinishEditor : Editor {
 public override void OnInspectorGUI() {
   var finish=(ExteriorFinish)target;
   var labels=new string[finish.finishes.Length+1];
   labels[0]="Original";
   for(int i=0;i<finish.finishes.Length;i++)labels[i+1]=finish.finishes[i].name;
   int next=EditorGUILayout.Popup("Exterior finish",finish.Current,labels);
   if(next==finish.Current)return;
   Undo.RecordObject(finish,"Change exterior finish");
   foreach(var wall in finish.walls)Undo.RecordObject(wall.renderer,"Change exterior finish");
   finish.SetFinish(next);
   EditorUtility.SetDirty(finish);
   PrefabUtility.RecordPrefabInstancePropertyModifications(finish);
   foreach(var wall in finish.walls)PrefabUtility.RecordPrefabInstancePropertyModifications(wall.renderer);
 }
}
}
