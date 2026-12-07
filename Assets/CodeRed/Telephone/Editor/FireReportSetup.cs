using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class FireReportSetup
{
    [MenuItem("Tools/Code Red/Set Up Emergency Phone")]
    static void SetUp()
    {
        GameObject phone = Selection.activeGameObject;
        if (!phone || !phone.scene.IsValid() || !HasPhone(phone))
        {
            const string path = "Assets/danthaigames/DS UK Public Telephone/Prefabs/UK Phone Box Clean.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                Debug.LogError("Select the existing phone or booth in the Hierarchy and try again.");
                return;
            }
            var view = SceneView.lastActiveSceneView;
            phone = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(phone, "Place emergency phone");
            if (view)
            {
                phone.transform.position = view.pivot;
                PrefabUtility.RecordPrefabInstancePropertyModifications(phone.transform);
            }
        }
        var component = Configure(phone);
        Selection.activeGameObject = component.gameObject;
        Debug.Log("Emergency phone configured. Place it outside the first-floor exit and check its addresses in the Inspector.", component);
    }

    public static EmergencyTelephone Configure(GameObject phone)
    {
        if (!phone || !HasPhone(phone))
            throw new ArgumentException("Select a phone with Receiver and Key Pad children.", nameof(phone));

        var component = phone.GetComponentInChildren<EmergencyTelephone>(true);
        if (!component) component = phone.GetComponentInParent<EmergencyTelephone>();
        if (!component) component = Undo.AddComponent<EmergencyTelephone>(phone);

        var booth = phone.GetComponentInParent<DSUKPhoneBox>();
        if (!booth) booth = phone.GetComponentInChildren<DSUKPhoneBox>(true);
        if (booth)
        {
            foreach (var part in booth.GetComponentsInChildren<Transform>(true))
            {
                if (part.name != "Door") continue;
                var mesh = part.GetComponent<MeshFilter>();
                if (!mesh || !mesh.sharedMesh)
                    throw new InvalidOperationException("The booth door needs its mesh to configure interaction.");

                var collider = part.GetComponent<BoxCollider>();
                if (!collider)
                {
                    collider = Undo.AddComponent<BoxCollider>(part.gameObject);
                    collider.center = mesh.sharedMesh.bounds.center;
                    collider.size = Vector3.Max(mesh.sharedMesh.bounds.size, Vector3.one * .01f);
                }
                var door = part.GetComponent<XRSimpleInteractable>();
                if (!door) door = Undo.AddComponent<XRSimpleInteractable>(part.gameObject);
                Undo.RecordObject(door, "Connect booth door interaction");
                if (!door.colliders.Contains(collider)) door.colliders.Add(collider);
                bool connected = false;
                for (int i = 0; i < door.selectEntered.GetPersistentEventCount(); i++)
                    connected |= door.selectEntered.GetPersistentTarget(i) == booth
                        && door.selectEntered.GetPersistentMethodName(i) == nameof(DSUKPhoneBox.ToggleDoor);
                if (!connected)
                    UnityEventTools.AddVoidPersistentListener(door.selectEntered, booth.ToggleDoor);
                EditorUtility.SetDirty(door);
                PrefabUtility.RecordPrefabInstancePropertyModifications(door);
                PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                break;
            }
        }
        return component;
    }

    static bool HasPhone(GameObject root)
    {
        bool receiver = false, pad = false;
        foreach (var part in root.GetComponentsInChildren<Transform>(true))
        {
            receiver |= part.name == "Receiver";
            pad |= part.name == "Key Pad";
        }
        return receiver && pad;
    }
}
