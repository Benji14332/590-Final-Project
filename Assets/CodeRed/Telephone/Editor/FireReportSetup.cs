using UnityEditor;
using UnityEngine;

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
        var component = phone.GetComponentInChildren<EmergencyTelephone>(true);
        if (!component) component = phone.GetComponentInParent<EmergencyTelephone>();
        if (!component) component = Undo.AddComponent<EmergencyTelephone>(phone);
        Selection.activeGameObject = component.gameObject;
        Debug.Log("Place this phone outside the first-floor exit. Check Building Address and Other Address in the Inspector.", component);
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
