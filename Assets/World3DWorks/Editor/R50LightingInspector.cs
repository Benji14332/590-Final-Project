using System;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using World3DWorks.R46;
[CustomEditor(typeof(R46BuildingControls))]public class R50LightingInspector:Editor {
 int lightIndex,windowIndex;
 void Edit(R46BuildingControls c,Action action){Undo.RecordObject(c,"Adjust building lights");action();EditorUtility.SetDirty(c);if(PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);if(c.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(c.gameObject.scene);SceneView.RepaintAll();}
 public override void OnInspectorGUI(){var c=(R46BuildingControls)target;EditorGUILayout.LabelField(c.model,EditorStyles.boldLabel);EditorGUILayout.HelpBox("Brightness x1 = supplied default. Overall and selected multipliers are multiplied. Presets reset individual settings; overall brightness is retained.",MessageType.Info);
 EditorGUI.BeginChangeCheck();float master=EditorGUILayout.Slider("Overall brightness",c.MasterMultiplier,0,4);if(EditorGUI.EndChangeCheck())Edit(c,()=>c.SetMasterMultiplier(master));
 EditorGUILayout.BeginHorizontal();if(GUILayout.Button("All ON"))Edit(c,()=>c.SetAllLights(true));if(GUILayout.Button("All OFF"))Edit(c,()=>c.SetAllLights(false));if(GUILayout.Button("Reset overall x1"))Edit(c,()=>c.SetMasterMultiplier(1));EditorGUILayout.EndHorizontal();
 var keys=c.LightChannels;if(keys.Length>0){lightIndex=Mathf.Clamp(lightIndex,0,keys.Length-1);lightIndex=EditorGUILayout.Popup("Selected light",lightIndex,keys);string key=keys[lightIndex];EditorGUI.BeginChangeCheck();float m=EditorGUILayout.Slider("Selected brightness",c.ChannelMultiplier(key),0,4);if(EditorGUI.EndChangeCheck())Edit(c,()=>c.SetChannelMultiplier(key,m));EditorGUILayout.LabelField("Actual output","x"+(c.ChannelFactor(key)/.7f).ToString("0.00"));if(GUILayout.Button(c.ChannelMultiplier(key)>0?"Selected light OFF":"Selected light ON"))Edit(c,()=>c.ToggleChannel(key));}
 int previousDetail = c.AutomaticQuality ? 0 : c.quality + 1;
 int detail = EditorGUILayout.Popup("Detail", previousDetail, new[] {"Auto", "High", "Mid", "Low"});
 if(detail != previousDetail) Edit(c, () => {
   if(detail == 0) c.SetAutomaticQuality();
   else c.SetQuality(detail - 1);
 });
 if(c.windows.Length>0){windowIndex=Mathf.Clamp(windowIndex,0,c.windows.Length-1);windowIndex=EditorGUILayout.IntSlider("Selected window",windowIndex,0,c.windows.Length-1);int state=EditorGUILayout.Popup("Covering",c.windows[windowIndex].state,new[]{"Open","Half","Closed"});if(state!=c.windows[windowIndex].state)Edit(c,()=>c.SetWindow(windowIndex,state));}
 EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Day ON / Open"))Edit(c,()=>c.ApplyPreset(1));if(GUILayout.Button("Night ON / Open"))Edit(c,()=>c.ApplyPreset(3));EditorGUILayout.EndHorizontal();
 }
}
