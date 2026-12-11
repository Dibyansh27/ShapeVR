using System.Collections;
using Oculus.Interaction;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine;

public class PuzzleDashboard : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private GameObject buttonPrefab;
    [SerializeField] private AudioClip hoverSound, grabSound, placeSound, wrongSound, completeSound;
    private AudioSource speaker;
    private OVRCameraRig rig;
    private bool handsVisible = true;
    private Coroutine messageFade;
    private OVRInput.Controller vibrating;
    private static float carriedSeconds;
    private bool reloading;
    private float finishedSeconds;
    private int remaining;
    private float startedAt;

    private void Start()
    {
        remaining = FindObjectsByType<ShapeSocket>(FindObjectsSortMode.None).Length;
        startedAt = Time.time - carriedSeconds;
        carriedSeconds = 0f;
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.volume = 0.55f;
        rig = FindFirstObjectByType<OVRCameraRig>();
        if (rig != null)
            CreateWristMenu();
        CreateButton("Reset", -0.125f, ResetScene);
        CreateButton("Restart", 0.125f, RestartTask);
        InvokeRepeating(nameof(RefreshLabel), 0f, 1f);
    }

    public void RecordPlacement()
    {
        if (remaining == 0)
            return;

        remaining--;
        if (remaining == 0)
        {
            finishedSeconds = Time.time - startedAt;
            CancelInvoke(nameof(RefreshLabel));
        }

        RefreshLabel();
    }

    private void CreateButton(string caption, float offset, System.Action action)
    {
        Vector3 position = transform.position + transform.rotation * new Vector3(offset, -0.085f, -0.27f);
        GameObject button = Instantiate(buttonPrefab, position, transform.rotation);
        button.name = caption + " Button";
        button.GetComponentInChildren<TMP_Text>().text = caption;
        button.GetComponent<PointableUnityEventWrapper>().WhenSelect.AddListener(_ => action());
    }

    private void CreateWristMenu()
    {
        Transform menu = new GameObject("Left wrist menu").transform;
        menu.SetParent(rig.leftHandAnchor, false);
        menu.localPosition = new Vector3(-0.035f, 0.075f, -0.065f);
        menu.localRotation = Quaternion.Euler(65f, 0f, 0f);
        AddWristButton(menu, "Reset", 0.035f, ResetScene);
        AddWristButton(menu, "Restart", 0f, RestartTask);
        AddWristButton(menu, "Hands", -0.035f, ToggleHands);
    }

    private void AddWristButton(Transform menu, string caption, float y, System.Action action)
    {
        GameObject button = Instantiate(buttonPrefab, menu, false);
        button.name = caption;
        button.transform.localPosition = new Vector3(0f, y, 0f);
        button.transform.localScale *= 0.55f;
        button.GetComponentInChildren<TMP_Text>().text = caption;
        button.GetComponent<PointableUnityEventWrapper>().WhenSelect.AddListener(_ => action());
    }

    private void ToggleHands()
    {
        handsVisible = !handsVisible;
        foreach (HandVisual visual in rig.GetComponentsInChildren<HandVisual>(true))
            visual.ForceOffVisibility = !handsVisible;
    }

    public enum Cue { Hover, Grab, Place, Wrong, Complete }

    public void PlayCue(Cue cue, Vector3 position)
    {
        AudioClip clip = cue switch
        {
            Cue.Hover => hoverSound,
            Cue.Grab => grabSound,
            Cue.Place => placeSound,
            Cue.Wrong => wrongSound,
            _ => completeSound
        };
        if (speaker != null && clip != null)
            speaker.PlayOneShot(clip);
        var active = OVRInput.GetActiveController() & OVRInput.Controller.Touch;
        if (active == OVRInput.Controller.None || rig == null)
            return;
        StopPulse();
        vibrating = active;
        if (active == OVRInput.Controller.Touch)
        {
            float left = (position - rig.leftControllerAnchor.position).sqrMagnitude;
            float right = (position - rig.rightControllerAnchor.position).sqrMagnitude;
            vibrating = left < right ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
        }
        OVRInput.SetControllerVibration(0.5f, cue == Cue.Hover ? 0.12f : 0.4f, vibrating);
        Invoke(nameof(StopPulse), 0.07f);
    }

    private void StopPulse()
    {
        CancelInvoke(nameof(StopPulse));
        if (vibrating != OVRInput.Controller.None)
            OVRInput.SetControllerVibration(0f, 0f, vibrating);
        vibrating = OVRInput.Controller.None;
    }

    private void OnDisable() => StopPulse();

    public void ShowMessage(TMP_Text text, string message, bool persistent = false)
    {
        if (messageFade != null)
            StopCoroutine(messageFade);
        messageFade = StartCoroutine(FadeMessage(text, message, persistent));
    }

    private IEnumerator FadeMessage(TMP_Text text, string message, bool persistent)
    {
        text.text = message;
        text.alpha = 0f;
        while (text.alpha < 1f)
        {
            text.alpha = Mathf.MoveTowards(text.alpha, 1f, Time.deltaTime * 8f);
            yield return null;
        }
        if (persistent)
            yield break;
        yield return new WaitForSeconds(1.5f);
        while (text.alpha > 0f)
        {
            text.alpha = Mathf.MoveTowards(text.alpha, 0f, Time.deltaTime * 4f);
            yield return null;
        }
    }

    public void ResetScene()
    {
        Reload(remaining == 0 ? finishedSeconds : Time.time - startedAt);
    }

    public void RestartTask()
    {
        Reload(0f);
    }

    private void Reload(float elapsed)
    {
        if (reloading)
            return;

        reloading = true;
        carriedSeconds = elapsed;
        SceneManager.LoadSceneAsync(gameObject.scene.buildIndex);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearSession()
    {
        carriedSeconds = 0f;
    }

    private void RefreshLabel()
    {
        int elapsed = Mathf.FloorToInt(Time.time - startedAt);
        label.text = $"Objects remaining: {remaining}    Time: {elapsed / 60:00}:{elapsed % 60:00}";
    }
}
