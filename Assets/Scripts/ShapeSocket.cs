using System.Collections;
using Oculus.Interaction;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ShapeSocket : MonoBehaviour
{
    [SerializeField] private Rigidbody matchingPiece;

    [SerializeField] private TMPro.TMP_Text feedback;
    [SerializeField] private Transform doorHinge;
    private bool snapFinished;
    [SerializeField] private PuzzleDashboard dashboard;
    private ShapeSocket[] sockets;
    private BoxCollider zone;
    private Grabbable grabbable;
    private Material pieceMaterial;
    private Color baseColor;
    private bool placed;
    private Vector3 homePosition;
    private Quaternion homeRotation;

    private void Awake()
    {
        zone = GetComponent<BoxCollider>();
        sockets = FindObjectsByType<ShapeSocket>(FindObjectsSortMode.None);
        if (matchingPiece == null)
            return;

        grabbable = matchingPiece.GetComponent<Grabbable>();
        pieceMaterial = matchingPiece.GetComponent<Renderer>().material;
        baseColor = pieceMaterial.color;
        homePosition = matchingPiece.position;
        homeRotation = matchingPiece.rotation;
    }

    private void OnEnable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised += OnGrabEvent;
    }

    private void OnDisable()
    {
        if (grabbable != null)
            grabbable.WhenPointerEventRaised -= OnGrabEvent;
    }

    public bool Accepts(Rigidbody piece)
    {
        return piece != null && piece == matchingPiece;
    }

    private void OnGrabEvent(PointerEvent evt)
    {
        if (placed)
            return;

        if (evt.Type == PointerEventType.Hover && grabbable.SelectingPointsCount == 0)
        {
            pieceMaterial.color = Color.cyan;
            dashboard.PlayCue(PuzzleDashboard.Cue.Hover, matchingPiece.position);
        }
        if (evt.Type == PointerEventType.Unhover && grabbable.PointsCount == 0)
            pieceMaterial.color = baseColor;

        if (evt.Type == PointerEventType.Select)
        {
            pieceMaterial.color = Color.yellow;
            dashboard.PlayCue(PuzzleDashboard.Cue.Grab, matchingPiece.position);
            CancelInvoke(nameof(ReturnHome));
            return;
        }

        if (evt.Type != PointerEventType.Unselect ||
            grabbable.SelectingPointsCount > 0)
            return;

        CancelInvoke(nameof(ReturnHome));

        pieceMaterial.color = baseColor;
        Vector3 releasePoint = matchingPiece.worldCenterOfMass;
        if (zone.bounds.Contains(releasePoint))
        {
            placed = true;
            if (feedback != null)
                dashboard.ShowMessage(feedback, "Correct placement!");
            dashboard.PlayCue(PuzzleDashboard.Cue.Place, releasePoint);
            StartCoroutine(SnapIntoPlace());
        }
        else
        {
            if (feedback != null)
            {
                dashboard.ShowMessage(feedback, "Place each shape on its matching pad");
                foreach (ShapeSocket socket in sockets)
                {
                    if (socket != this && socket.zone.bounds.Contains(releasePoint))
                    {
                        dashboard.ShowMessage(feedback, "Wrong pad - try the matching shape");
                        dashboard.PlayCue(PuzzleDashboard.Cue.Wrong, releasePoint);
                        break;
                    }
                }
            }

            Invoke(nameof(ReturnHome), 1.25f);
        }
    }

    private void ReturnHome()
    {
        if (placed || grabbable.SelectingPointsCount > 0)
            return;

        matchingPiece.linearVelocity = Vector3.zero;
        matchingPiece.angularVelocity = Vector3.zero;
        matchingPiece.position = homePosition;
        matchingPiece.rotation = homeRotation;
    }

    private IEnumerator SnapIntoPlace()
    {
        yield return null;

        foreach (var grab in matchingPiece.GetComponentsInChildren<GrabInteractable>())
            grab.enabled = false;

        foreach (var handGrab in matchingPiece.GetComponentsInChildren<
                     Oculus.Interaction.HandGrab.HandGrabInteractable>())
            handGrab.enabled = false;

        matchingPiece.isKinematic = true;
        Vector3 start = matchingPiece.position;
        Quaternion startRotation = matchingPiece.rotation;
        Vector3 target = zone.bounds.center;
        const float duration = 0.15f;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            matchingPiece.position = Vector3.Lerp(start, target, t);
            matchingPiece.rotation = Quaternion.Slerp(startRotation, transform.rotation, t);
            yield return null;
        }

        matchingPiece.position = target;
        matchingPiece.rotation = transform.rotation;
        transform.parent.GetComponent<Renderer>().material.color = Color.green;
        snapFinished = true;
        if (dashboard != null)
            dashboard.RecordPlacement();
        foreach (ShapeSocket socket in sockets)
        {
            if (!socket.snapFinished)
                yield break;
        }

        if (feedback != null)
            dashboard.ShowMessage(feedback, "Task Completed", true);
        dashboard.PlayCue(PuzzleDashboard.Cue.Complete, matchingPiece.position);

        if (doorHinge != null)
            yield return OpenDoor();
    }

    private IEnumerator OpenDoor()
    {
        Quaternion closed = doorHinge.localRotation;
        Quaternion open = closed * Quaternion.Euler(0f, -80f, 0f);
        const float duration = 0.85f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            doorHinge.localRotation = Quaternion.Slerp(closed, open, t);
            yield return null;
        }
        doorHinge.localRotation = open;
    }
}