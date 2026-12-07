using UnityEngine;
using UnityEngine.SceneManagement;

// attaches the floor 3 and floor 2 scripts, and does it again after a scene reload so a restart keeps them
public static class FloorFeatureInstaller
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnFirstScene()
    {
        InstallAll();

        // the first scene has already loaded here, so this only fires for later loads
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            InstallAll();
    }

    // every install checks for an existing component, so calling this twice is safe
    private static void InstallAll()
    {
        CrouchButton.Install();
        SmokeExposure.Install();
        SmokeBlindness.Install();
        SmokeFeedback.Install();
        FireHeat.Install();
        FloorAlarm.Install();
        EvacAnnouncement.Install();
        ElevatorCall.Install();
        ElevatorTrap.Install();
        ElevatorLure.Install();
    }
}
