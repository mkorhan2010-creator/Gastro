using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARRaycastManager))]
public class FoodPlacer : MonoBehaviour
{
    ARRaycastManager raycastManager;
    Camera cam;
    Transform dragged;
    static List<ARRaycastHit> hits = new List<ARRaycastHit>();

    void Awake()
    {
        raycastManager = GetComponent<ARRaycastManager>();
        cam = Camera.main;
    }

    void Update()
    {
        if (Input.touchCount == 0) { dragged = null; return; }

        Touch touch = Input.GetTouch(0);

        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (EventSystem.current.IsPointerOverGameObject(touch.fingerId)) break;

                Ray ray = cam.ScreenPointToRay(touch.position);
                if (Physics.Raycast(ray, out RaycastHit physHit))
                {
                    var food = physHit.collider.GetComponentInParent<DraggableFood>();
                    if (food != null) dragged = food.transform;
                }
                break;

            case TouchPhase.Moved:
                if (dragged != null &&
                    raycastManager.Raycast(touch.position, hits, TrackableType.PlaneWithinPolygon))
                {
                    Vector3 targetPos = hits[0].pose.position;

                    // Eğer tabak tanımlıysa, yemek sadece tabağın içinde sürüklenebilir
                    var plate = PlateSurface.Instance;
                    if (plate != null && plate.isSet && plate.keepInsidePlate)
                    {
                        targetPos = plate.ClampInside(targetPos);
                    }

                    var draggable = dragged.GetComponent<DraggableFood>();
                    if (draggable != null)
                    {
                        draggable.MoveOnSurface(targetPos);
                    }
                    else
                    {
                        dragged.position = targetPos;
                    }
                }
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                dragged = null;
                break;
        }
    }
}